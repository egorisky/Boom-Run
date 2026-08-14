using System.Threading.Tasks;
using PlayFab;
using PlayFab.ClientModels;

/// <summary>
/// תשובה מ-PlayFab: הצלחה עם תוצאה, או כישלון עם שגיאה.
///
/// למה לא פשוט לזרוק חריגה על שגיאה: כישלון רשת מול PlayFab הוא אירוע
/// שגרתי, לא מקרה חריג. אם העטיפה הייתה זורקת, Task.WhenAll היה נכשל
/// בקריאה הראשונה שנפלה ומדלג על כל השאר — בדיוק אותה תקלה שבגללה
/// שחקנים נתקעו בלובי. כך המתקשר חייב להסתכל על Success ולהחליט.
/// </summary>
public readonly struct PlayFabResponse<T>
{
    public readonly bool Success;
    public readonly T Result;
    public readonly PlayFabError Error;

    private PlayFabResponse(bool success, T result, PlayFabError error)
    {
        Success = success;
        Result = result;
        Error = error;
    }

    public static PlayFabResponse<T> Ok(T result) => new PlayFabResponse<T>(true, result, null);
    public static PlayFabResponse<T> Fail(PlayFabError error) => new PlayFabResponse<T>(false, default, error);
}

/// <summary>
/// עטיפות async ל-PlayFab SDK, שבנוי על callbacks.
///
/// כל העטיפות יושבות כאן בכוונה. TaskCompletionSource מפוזר על פני
/// הקוד הוא בדיוק סוג הכפילות שקשה לתחזק — קריאה אחת נעטפת נכון,
/// השנייה שוכחת לטפל בשגיאה, ואף אחד לא שם לב.
///
/// הערה על התזמון: PlayFab מפעיל את ה-callbacks על ה-thread הראשי של
/// Unity, ולכן ההמשך אחרי await חוזר לשם דרך ה-SynchronizationContext
/// של Unity. מותר לגעת ב-API של Unity אחרי await — אבל רק אחרי שבדקו
/// שהאובייקט עוד קיים.
/// </summary>
public static class PlayFabAsync
{
    /// <summary>
    /// ExecuteCloudScript כ-Task. לעולם לא זורק: כישלון חוזר כ-Success=false.
    /// </summary>
    public static Task<PlayFabResponse<ExecuteCloudScriptResult>> ExecuteCloudScriptAsync(ExecuteCloudScriptRequest request)
    {
        // RunContinuationsAsynchronously: בלי זה ההמשך של ה-await רץ בתוך
        // המחסנית של ה-callback של PlayFab עצמו. זה עובד, אבל מכניס את קוד
        // המשחק לתוך קריאה חוזרת של ה-SDK, וזה מקום גרוע להתחיל בו טעינת סצנה.
        var completion = new TaskCompletionSource<PlayFabResponse<ExecuteCloudScriptResult>>(
            TaskCreationOptions.RunContinuationsAsynchronously);

        PlayFabClientAPI.ExecuteCloudScript(
            request,
            result => completion.TrySetResult(PlayFabResponse<ExecuteCloudScriptResult>.Ok(result)),
            error => completion.TrySetResult(PlayFabResponse<ExecuteCloudScriptResult>.Fail(error)));

        return completion.Task;
    }
}
