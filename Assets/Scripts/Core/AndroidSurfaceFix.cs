using System.Collections;
using UnityEngine;

/// <summary>
/// עוקף באג משטח באנדרואיד: המשחק נפתח כשרק חלק מהמסך מצויר והשאר שחור.
///
/// מה קורה: הפעילות נוצרת כשהחלון עדיין בגודל פורטרייט (1080 רוחב), ואז
/// המניפסט נועל אותה ל-landscape. מכיוון ש-configChanges כולל
/// orientation|screenSize, אנדרואיד לא יוצר את הפעילות מחדש, ומשטח התצוגה
/// של יוניטי נשאר ברוחב פורטרייט בתוך חלון רחב.
///
/// התוצאה: המצלמה מציירת פריים מלא (נמדד: pixelRect 2340x1080) אבל רק
/// 1080 העמודות השמאליות מגיעות למסך.
///
/// אומת על Galaxy A56: הוצאת המשחק לרקע והחזרתו בונה את המשטח מחדש ומתקנת.
/// לכן כאן מכריחים בנייה מחדש בהפעלה, במקום לחכות שהמשתמש יעשה את זה.
///
/// זהו עקיפה ולא תיקון שורש. השורש הוא בטיפול של יוניטי במשטח כשהאוריינטציה
/// נעולה במניפסט. אם גרסת יוניטי עתידית תתקן את זה, אפשר להסיר את הקובץ.
/// </summary>
public class AndroidSurfaceFix : MonoBehaviour
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Install()
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        // מתקין את עצמו, כדי שאף סצנה לא תצטרך להשתנות ואף הפניה לא תישבר.
        GameObject host = new GameObject("~AndroidSurfaceFix");
        DontDestroyOnLoad(host);
        host.AddComponent<AndroidSurfaceFix>();
#endif
    }

    private IEnumerator Start()
    {
        // ממתינים שהחלון יתייצב אחרי נעילת האוריינטציה. פריים אחד לא מספיק:
        // ההחלה של landscape קורית אחרי שהסצנה הראשונה כבר התחילה לרוץ.
        yield return null;
        yield return null;
        yield return new WaitForEndOfFrame();

        int width = Display.main.systemWidth;
        int height = Display.main.systemHeight;

        // שני שלבים, וזה קריטי.
        //
        // יוניטי כבר מדווחת Screen=2340x1080 גם כשהמשטח בפועל צר יותר.
        // לכן קריאה שקובעת בדיוק את הערך הקיים היא no-op — אין שינוי, אין
        // בנייה מחדש, והבאג נשאר. הניסיון הראשון כאן נכשל בדיוק מהסיבה הזאת.
        //
        // הפתרון: לשנות לערך אחר, לתת לזה פריימים להיקלט, ורק אז לחזור לערך
        // הנכון. השינוי הראשון הוא שמאלץ את המשטח להיבנות מחדש.
        Screen.SetResolution(width - 1, height, true);
        Debug.Log($"[SURFACEFIX] Step 1 — nudged to {width - 1}x{height}");

        for (int i = 0; i < 5; i++) yield return null;
        yield return new WaitForEndOfFrame();

        Screen.SetResolution(width, height, true);
        Debug.Log($"[SURFACEFIX] Step 2 — restored to {width}x{height}");

        for (int i = 0; i < 5; i++) yield return null;
        Debug.Log($"[SURFACEFIX] Settled: Screen={Screen.width}x{Screen.height}");

        // עבודה חד־פעמית. אין סיבה להישאר בזיכרון.
        Destroy(gameObject);
    }
}
