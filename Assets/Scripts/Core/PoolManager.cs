using System.Collections.Generic;
using DilmerGames.Core.Singletons;
using UnityEngine;

/// <summary>
/// מרשם בריכות ברמת הסצנה, ממופתח לפי פריפאב.
///
/// למה זה קיים: בלי מרשם, כל סקריפט בונה SimpleObjectPool משלו, ואז חמישה
/// שחקנים עם אותו פריפאב פיצוץ מחזיקים חמש בריכות נפרדות. כאן הבריכה
/// משותפת לכל מי שמבקש את אותו פריפאב.
///
/// המנהל נהרס עם הסצנה בכוונה — כל מה שהושאל שייך למירוץ הנוכחי, ואין
/// טעם לגרור מופעים של SampleScene אל FinishRoom. לכן אין כאן
/// DontDestroyOnLoad.
///
/// שימוש טיפוסי: להגדיר גודל פעם אחת ב-Start, ואחר כך רק לשלוף.
///   PoolManager.Instance.GetPool(explosionPrefab, prewarm: 4);
///   PoolManager.Instance.Spawn(explosionPrefab, pos, Quaternion.identity, lifetime: 2f);
/// </summary>
public class PoolManager : Singleton<PoolManager>
{
    /// <summary>
    /// הגדרת בריכה מתוך האינספקטור, למי שמעדיף להכין מראש בלי קוד.
    /// </summary>
    [System.Serializable]
    public class PoolSettings
    {
        public GameObject prefab;
        public int prewarm = 4;
        public int maxSize = 0;              // 0 = בלי תקרה
        public bool allowGrowth = true;
    }

    [Tooltip("בריכות שייווצרו בטעינת הסצנה. אופציונלי — בריכה נוצרת גם בשליפה ראשונה.")]
    [SerializeField] private List<PoolSettings> prewarmOnLoad = new List<PoolSettings>();

    // כל הבריכות מטיפוס Transform: לכל GameObject יש Transform, וכך
    // אותה בריכה גנרית משרתת פריפאבים בלי רכיב משותף (פיצוץ, דם, צליל).
    private readonly Dictionary<GameObject, SimpleObjectPool<Transform>> poolsByPrefab =
        new Dictionary<GameObject, SimpleObjectPool<Transform>>();

    // מיפוי מופע → פריפאב, כדי ש-Release יקבל רק את האובייקט.
    // אין צורך לנקות אותו: מופע שייך לאותו פריפאב לכל אורך חייו,
    // ומספר המופעים חסום בגודל הבריכות.
    private readonly Dictionary<GameObject, GameObject> prefabByInstance =
        new Dictionary<GameObject, GameObject>();

    // רק בריכות שבאמת השתמשו בזמן חיים נכנסות לכאן.
    private readonly List<ITickablePool> tickingPools = new List<ITickablePool>();

    // מטמון של רכיב האיפוס לכל מופע. מפתח קיים עם ערך null פירושו
    // "חיפשנו ואין" — כך לא סורקים את ההיררכיה בכל שליפה ושליפה.
    private readonly Dictionary<GameObject, IPooled> hookByInstance =
        new Dictionary<GameObject, IPooled>();

    private void Awake()
    {
        foreach (PoolSettings settings in prewarmOnLoad)
        {
            if (settings == null || settings.prefab == null) continue;
            GetPool(settings.prefab, settings.prewarm, settings.allowGrowth, settings.maxSize);
        }
    }

    private void Update()
    {
        for (int i = 0; i < tickingPools.Count; i++)
            tickingPools[i].TickLifetimes();
    }

    /// <summary>
    /// הבריכה של הפריפאב, ואם אין — יוצר אותה.
    /// ההגדרות נתפסות ביצירה הראשונה; קריאה שנייה מקבלת את הבריכה הקיימת
    /// כמו שהיא. לכן מי שרוצה גודל מסוים צריך לקרוא ראשון, ב-Start.
    /// </summary>
    public SimpleObjectPool<Transform> GetPool(GameObject prefab, int prewarm = 4, bool allowGrowth = true, int maxSize = 0)
    {
        if (prefab == null) return null;

        if (poolsByPrefab.TryGetValue(prefab, out SimpleObjectPool<Transform> existing))
            return existing;

        // מכולה נפרדת לכל פריפאב, כדי שההיררכיה תישאר קריאה בזמן ריצה.
        Transform container = new GameObject("Pool_" + prefab.name).transform;
        container.SetParent(transform, false);

        SimpleObjectPool<Transform> pool =
            new SimpleObjectPool<Transform>(prefab.transform, prewarm, container, allowGrowth, maxSize);

        // דרך הבריכה ולא דרך Release כאן, כי החזרה לפי זמן חיים לא עוברת
        // ב-PoolManager.Release בכלל.
        pool.onReleased = instance => NotifyReturned(instance);

        poolsByPrefab.Add(prefab, pool);
        return pool;
    }

    /// <summary>
    /// מוצא את רכיב האיפוס של המופע, אם יש. GetComponentInChildren מוצא
    /// את הראשון בלבד — פריפאב עם כמה רכיבי IPooled יקבל הודעה רק לאחד.
    /// </summary>
    private IPooled ResolveHook(GameObject instance)
    {
        if (hookByInstance.TryGetValue(instance, out IPooled cached))
            return cached;

        IPooled hook = instance.GetComponentInChildren<IPooled>(true);
        hookByInstance.Add(instance, hook);
        return hook;
    }

    private void NotifySpawned(GameObject instance)
    {
        IPooled hook = ResolveHook(instance);
        if (hook != null) hook.OnSpawnedFromPool();
    }

    private void NotifyReturned(Transform instance)
    {
        IPooled hook = ResolveHook(instance.gameObject);
        if (hook != null) hook.OnReturnedToPool();
    }

    /// <summary>
    /// מחליף Instantiate. מחזיר null אם הבריכה חסומה והמלאי נגמר —
    /// המתקשר צריך לבדוק, בדיוק כמו ב-SimpleObjectPool.Get.
    /// </summary>
    /// <param name="lifetime">שניות עד החזרה אוטומטית. 0 = החזרה ידנית</param>
    public GameObject Spawn(GameObject prefab, Vector3 position, Quaternion rotation, float lifetime = 0f)
    {
        SimpleObjectPool<Transform> pool = GetPool(prefab);
        if (pool == null) return null;

        Transform instance = pool.Get(position, rotation, lifetime);
        if (instance == null) return null;

        prefabByInstance[instance.gameObject] = prefab;

        // אחרי המקום והסיבוב, ולפני שהמתקשר מקבל את האובייקט: כך המתקשר
        // יכול לדרוס מה שהאיפוס קבע (עוצמה, בעלות) והדריסה תשרוד.
        NotifySpawned(instance.gameObject);

        return instance.gameObject;
    }

    /// <summary>
    /// מחליף Destroy. אובייקט שלא הגיע מבריכה מדווח כאזהרה ולא נהרס,
    /// כדי שטעות כזאת תיראה בלוג במקום להיעלם.
    /// </summary>
    public void Release(GameObject instance)
    {
        if (instance == null) return;

        if (!prefabByInstance.TryGetValue(instance, out GameObject prefab))
        {
            Debug.LogWarning("PoolManager: " + instance.name + " was not spawned from a pool.", instance);
            return;
        }

        poolsByPrefab[prefab].Release(instance.transform);
    }

    /// <summary>
    /// החזרת כל מה שהושאל מכל הבריכות. לסוף מירוץ או לפני מעבר סצנה.
    /// </summary>
    public void ReleaseAll()
    {
        foreach (SimpleObjectPool<Transform> pool in poolsByPrefab.Values)
            pool.ReleaseAll();
    }

    /// <summary>
    /// בריכה נרשמת כאן בפעם הראשונה שמבקשים ממנה זמן חיים.
    /// מחזיר את המנהל, ו-null אם אין מנהל (יציאה מהאפליקציה).
    /// </summary>
    public static PoolManager RegisterTicking(ITickablePool pool)
    {
        PoolManager manager = Instance;
        if (manager == null) return null;

        if (!manager.tickingPools.Contains(pool))
            manager.tickingPools.Add(pool);

        return manager;
    }
}
