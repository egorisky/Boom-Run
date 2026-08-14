using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// מה ש-PoolManager צריך לדעת על בריכה בלי להכיר את הטיפוס הגנרי שלה.
/// קיים רק בשביל ההחזרה האוטומטית לפי זמן חיים.
/// </summary>
public interface ITickablePool
{
    void TickLifetimes();
}

/// <summary>
/// בריכת אובייקטים גנרית. במקום ליצור ולהרוס אובייקט בכל שימוש,
/// מחזיקים מלאי קבוע ומשאילים ממנו.
///
/// למה זה חשוב: כל Instantiate מקצה זיכרון, וכל Destroy הופך אותו לאשפה.
/// אוסף הזבל של Unity רץ כשהוא מחליט, ובמובייל זה מתבטא בתקיעות פריים.
/// בריכה מעבירה את כל ההקצאות לרגע האתחול, כשהשחקן ממילא מחכה.
/// </summary>
/// <typeparam name="T">רכיב כלשהו שיושב על הפריפאב</typeparam>
public class SimpleObjectPool<T> : ITickablePool where T : Component
{
    private readonly T prefab;
    private readonly Transform parent;
    private readonly bool allowGrowth;

    // תקרה מספרית, מעל allowGrowth ולא במקומו: 0 פירושו בלי תקרה.
    // allowGrowth=false עוצר את ההרחבה מיד; maxSize מרשה להרחיב עד גבול.
    private readonly int maxSize;

    // כמה מופעים קיימים בפועל (מלאי + מושאלים), לצורך בדיקת התקרה.
    private int totalCreated;

    // מחסנית ולא תור: האובייקט ששוחרר אחרון הוא זה שהכי סביר שעדיין
    // נמצא במטמון המעבד, ולכן זול יותר לגעת בו שוב.
    private readonly Stack<T> available = new Stack<T>();

    // מעקב אחרי מה שהושאל, כדי שאפשר יהיה להחזיר הכול בבת אחת בסוף סיבוב.
    private readonly HashSet<T> inUse = new HashSet<T>();

    // החזרות מתוזמנות. רשימה ולא קורוטינה לכל מופע: קורוטינה מקצה
    // IEnumerator בכל שליפה, וזה בדיוק האשפה שהבריכה באה למנוע.
    private struct PendingRelease
    {
        public T instance;
        public float dueTime;
    }

    private readonly List<PendingRelease> pending = new List<PendingRelease>();

    // מי מריץ לנו את הטיקים. שדה ולא bool כדי שהשוואה ל-null תזהה גם
    // מנהל שנהרס במעבר סצנה, ואז נרשמים אצל החדש.
    private PoolManager tickOwner;

    // מודיע לבעל הבריכה על כל החזרה, ידנית או לפי זמן חיים. קיים כדי
    // שהאיפוס (IPooled) יקרה בשני הנתיבים: החזרה מתוזמנת לא עוברת דרך
    // PoolManager.Release, ולכן אי אפשר לתלות את ההודעה שם.
    // System.Action ולא using System — כי using System הופך את Object
    // שבשורה Object.Instantiate לדו־משמעי מול UnityEngine.Object.
    public System.Action<T> onReleased;

    public int AvailableCount => available.Count;
    public int InUseCount => inUse.Count;
    public int TotalCount => totalCreated;

    /// <param name="prefab">הפריפאב להעתקה</param>
    /// <param name="initialSize">כמה ליצור מראש — כאן משלמים את כל המחיר</param>
    /// <param name="parent">אב בהיררכיה, כדי שהסצנה לא תתמלא באובייקטים משוטטים</param>
    /// <param name="allowGrowth">אם המלאי נגמר: להרחיב, או להחזיר null ולתת למתקשר להחליט</param>
    /// <param name="maxSize">תקרה למספר המופעים הכולל. 0 = בלי תקרה</param>
    public SimpleObjectPool(T prefab, int initialSize, Transform parent = null, bool allowGrowth = true, int maxSize = 0)
    {
        this.prefab = prefab;
        this.parent = parent;
        this.allowGrowth = allowGrowth;
        this.maxSize = maxSize;

        // התקרה גוברת גם על הבקשה הראשונית, אחרת maxSize לא באמת תקרה.
        if (maxSize > 0 && initialSize > maxSize)
            initialSize = maxSize;

        Prewarm(initialSize);
    }

    /// <summary>
    /// יצירה מוקדמת של כל המלאי. קוראים לזה בטעינה, לא באמצע משחק.
    /// </summary>
    private void Prewarm(int count)
    {
        for (int i = 0; i < count; i++)
        {
            T instance = CreateInstance();
            instance.gameObject.SetActive(false);
            available.Push(instance);
        }
    }

    private T CreateInstance()
    {
        totalCreated++;
        return Object.Instantiate(prefab, parent);
    }

    /// <summary>
    /// האם המופע עוד קיים באמת.
    ///
    /// מלכודת של Unity עם גנריות: כש-T הוא פרמטר טיפוס, המהדר מתרגם
    /// instance == null להשוואת הפניות, ולא לאופרטור של UnityEngine.Object.
    /// לכן אובייקט שנהרס נראה "לא null" ואז כל גישה ל-gameObject זורקת.
    /// ההמרה המפורשת ל-Object מחזירה את ההתנהגות שמצפים לה.
    /// </summary>
    private static bool IsAlive(T instance)
    {
        return (Object)instance != null;
    }

    /// <summary>
    /// שאילת אובייקט מהבריכה. מחליף את Instantiate.
    /// </summary>
    public T Get(Vector3 position, Quaternion rotation)
    {
        return Get(position, rotation, 0f);
    }

    /// <summary>
    /// שאילת אובייקט שיחזור לבריכה מעצמו אחרי lifetime שניות.
    /// זה התחליף ל-Destroy(obj, delay): המתקשר לא צריך לזכור לשחרר.
    /// שחרור ידני מוקדם מבטל את ההחזרה המתוזמנת.
    /// </summary>
    /// <param name="lifetime">שניות עד החזרה אוטומטית. 0 = החזרה ידנית בלבד</param>
    public T Get(Vector3 position, Quaternion rotation, float lifetime)
    {
        T instance = null;

        // שולפים מהמלאי, ומדלגים על מופעים שנהרסו מבחוץ (טעינת סצנה,
        // Destroy ידני של קוד אחר). בלי הבדיקה הזאת מחזירים הפניה מתה.
        while (!IsAlive(instance) && available.Count > 0)
        {
            instance = available.Pop();
            if (!IsAlive(instance)) totalCreated--;   // נהרס; משחררים לו מקום בתקרה
        }

        if (!IsAlive(instance))
        {
            // בריכה חסומה, או שנגמרה התקרה: אין מה להשאיל.
            // המתקשר מחליט מה לעשות — לכן החתימה מחזירה null ולא זורקת.
            if (!allowGrowth) return null;
            if (maxSize > 0 && totalCreated >= maxSize) return null;

            // המלאי הראשוני היה קטן מדי. מרחיבים פעם אחת, ובפעם הבאה
            // כדאי להעלות את initialSize במקום להסתמך על זה.
            instance = CreateInstance();
        }

        instance.transform.SetPositionAndRotation(position, rotation);
        instance.gameObject.SetActive(true);
        inUse.Add(instance);

        if (lifetime > 0f) ScheduleRelease(instance, lifetime);

        return instance;
    }

    private void ScheduleRelease(T instance, float lifetime)
    {
        // ההרשמה עצמה קורית בשליפה הראשונה עם זמן חיים, ולא בבנאי,
        // כדי שבריכות שלא משתמשות בתכונה לא ישלמו טיק לכל פריים.
        if (tickOwner == null) tickOwner = PoolManager.RegisterTicking(this);

        if (tickOwner == null)
        {
            // אין מנהל להריץ את הטיקים (יציאה מהאפליקציה, בדיקות).
            // עדיף להשאיר את האובייקט דולק מלאבד אותו בשקט.
            Debug.LogWarning("SimpleObjectPool: no PoolManager to time the auto-release of " + prefab.name);
            return;
        }

        pending.Add(new PendingRelease { instance = instance, dueTime = Time.time + lifetime });
    }

    /// <summary>
    /// בדיקת ההחזרות המתוזמנות. PoolManager קורא לזה, לא קוד המשחק.
    /// </summary>
    public void TickLifetimes()
    {
        // מעבר מהסוף להתחלה כדי שהסרה תוך כדי לא תדלג על פריטים.
        for (int i = pending.Count - 1; i >= 0; i--)
        {
            if (Time.time < pending[i].dueTime) continue;

            T instance = pending[i].instance;
            pending.RemoveAt(i);        // קודם מסירים, ואז משחררים
            Release(instance);
        }
    }

    /// <summary>
    /// החזרת אובייקט לבריכה. מחליף את Destroy.
    ///
    /// שים לב: כאן חייבים לאפס מצב. זו התקלה הקלאסית של בריכות —
    /// אובייקט חוזר לשימוש כשהוא עדיין נושא מהירות, חלקיקים או טיימר
    /// מהשימוש הקודם. אחריות האיפוס היא על הרכיב עצמו.
    /// </summary>
    public void Release(T instance)
    {
        if (instance == null) return;

        if (!IsAlive(instance))
        {
            // נהרס מבחוץ. מנקים את העקבות ולא מחזירים אותו למלאי,
            // אחרת הבריכה תשאיל בהמשך הפניה מתה.
            inUse.Remove(instance);
            CancelScheduledRelease(instance);
            totalCreated--;
            return;
        }

        if (!inUse.Remove(instance)) return;   // כבר הוחזר — מונע החזרה כפולה

        CancelScheduledRelease(instance);

        // לפני הכיבוי: אפקט שצריך להיעצר עדיין צריך להיות פעיל.
        if (onReleased != null) onReleased(instance);

        instance.gameObject.SetActive(false);
        instance.transform.SetParent(parent, false);
        available.Push(instance);
    }

    /// <summary>
    /// ביטול החזרה מתוזמנת. קריטי כשמשחררים ידנית לפני שהזמן נגמר:
    /// בלי זה הטיימר הישן יחזיר אובייקט שכבר הושאל מחדש למתקשר אחר.
    /// </summary>
    private void CancelScheduledRelease(T instance)
    {
        for (int i = pending.Count - 1; i >= 0; i--)
        {
            if (pending[i].instance != instance) continue;
            pending.RemoveAt(i);
            return;                            // מופע מופיע פעם אחת לכל היותר
        }
    }

    /// <summary>
    /// החזרת כל מה שהושאל. שימושי בסוף מירוץ או לפני מעבר סצנה.
    /// </summary>
    public void ReleaseAll()
    {
        // העתקה למערך כי משנים את האוסף תוך כדי מעבר עליו
        T[] snapshot = new T[inUse.Count];
        inUse.CopyTo(snapshot);

        foreach (T instance in snapshot)
            Release(instance);
    }
}
