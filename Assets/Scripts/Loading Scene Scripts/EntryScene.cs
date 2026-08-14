using System;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using GooglePlayGames;
using GooglePlayGames.BasicApi;
using PlayFab;
using PlayFab.ClientModels;

/// <summary>
/// נקודת הכניסה של המשחק. אחראית על שלושה דברים:
/// 1. קביעת הגדרות זמן ריצה גלובליות (קצב פריימים) פעם אחת בהפעלה.
/// 2. אימות מול Google Play ואז PlayFab, עם timeout ומסלול נפילה.
/// 3. טעינה מקבילה של סצנת היעד בזמן שהאימות רץ, כדי לקצר את זמן ההמתנה.
/// </summary>
public class EntryScene : MonoBehaviour
{
    #region Inspector

    [Header("Startup")]
    [Tooltip("קצב הפריימים המבוקש. באנדרואיד ברירת המחדל היא 30 כשלא קובעים ערך במפורש.")]
    [SerializeField] private int targetFrameRate = 60;

    [Header("Authentication")]
    [Tooltip("כמה שניות להמתין לאימות לפני נפילה למסלול החלופי (אורח או מסך התחברות).")]
    [SerializeField] private float authTimeoutSeconds = 8f;

    [Tooltip("טעינה מקבילה של סצנת הבית בזמן האימות. מקצר את זמן ההמתנה הנתפס.")]
    [SerializeField] private bool preloadHomeScene = true;

    #endregion

    #region Constants

    private const string LoadingSceneName = "Loading";
    private const string HomeSceneName = "Home";
    private const string EditProfileSceneName = "EditProfile";
    private const string LoginSceneName = "LoginScene";
    private const string UserNameKey = "UserName";
    private const string GuestLoginKey = "guestLogin";

    #endregion

    #region State

    private AsyncOperation preloadOperation;
    private string preloadedSceneName;
    private Coroutine timeoutRoutine;
    private bool flowCompleted;

    #endregion

    #region Unity

    private void Awake()
    {
        // רץ פעם אחת בהפעלת המשחק. בלי זה אנדרואיד מגביל ל-30 פריימים לשנייה.
        QualitySettings.vSyncCount = 0;
        Application.targetFrameRate = targetFrameRate;
    }

    private void Start()
    {
        // הרכיב יושב גם בסצנת ההתחברות, שם הוא מופעל מכפתורים בלבד.
        if (SceneManager.GetActiveScene().name != LoadingSceneName) return;

        BeginPreload();
        timeoutRoutine = StartCoroutine(AuthTimeout(OnAuthenticationTimedOut));
        AuthenticateUser();
    }

    #endregion

    #region Authentication

    public void AuthenticateUser()
    {
        Debug.Log("Attempting Google Play authentication...");
        PlayGamesPlatform.Instance.Authenticate(OnGooglePlayAuthResult);
    }

    /// <summary>מופעל מכפתור במסך ההתחברות לניסיון חוזר ידני.</summary>
    public void RetryAuthentication()
    {
        if (flowCompleted) return;
        Debug.Log("Retrying manual Google Play authentication...");
        PlayGamesPlatform.Instance.Authenticate(OnGooglePlayAuthResult);
    }

    private void OnGooglePlayAuthResult(SignInStatus status)
    {
        if (flowCompleted) return;

        if (status == SignInStatus.Success)
        {
            Debug.Log("Google Play Games authentication successful.");
            PlayGamesPlatform.Instance.RequestServerSideAccess(false, ProcessServerAuthCode);
            return;
        }

        Debug.Log("Google Play Games authentication failed: " + status);
        FallBackFromGooglePlay();
    }

    private void ProcessServerAuthCode(string serverAuthCode)
    {
        if (flowCompleted) return;

        if (string.IsNullOrEmpty(serverAuthCode))
        {
            Debug.LogWarning("Google Play returned an empty server auth code.");
            FallBackFromGooglePlay();
            return;
        }

        var request = new LoginWithGooglePlayGamesServicesRequest
        {
            ServerAuthCode = serverAuthCode,
            CreateAccount = true,
            TitleId = PlayFabSettings.TitleId
        };

        PlayFabClientAPI.LoginWithGooglePlayGamesServices(request, OnPlayFabLoginSuccess, OnPlayFabLoginFailure);
    }

    private void OnPlayFabLoginSuccess(LoginResult result)
    {
        if (flowCompleted) return;

        Debug.Log("Successfully logged into PlayFab!");
        GoToScene(HasUserName() ? HomeSceneName : EditProfileSceneName);
    }

    private void OnPlayFabLoginFailure(PlayFabError error)
    {
        if (flowCompleted) return;

        Debug.LogError("PlayFab login failed: " + error.GenerateErrorReport());
        FallBackFromGooglePlay();
    }

    private void FallBackFromGooglePlay()
    {
        if (flowCompleted) return;

        if (PlayerPrefs.GetString(GuestLoginKey) == "true")
        {
            Debug.Log("Guest login found, attempting guest authentication...");

            // ה-timeout מתחדש כי גם התחברות האורח היא קריאת רשת שעלולה להיתקע.
            RestartTimeout(() => GoToScene(LoginSceneName));
            ResolveGuestLogin().LoginAsGuest(GoToScene);
            return;
        }

        Debug.Log("No guest login found, redirecting to LoginScene.");
        GoToScene(LoginSceneName);
    }

    private void OnAuthenticationTimedOut()
    {
        Debug.LogWarning($"Authentication timed out after {authTimeoutSeconds}s. Falling back.");
        FallBackFromGooglePlay();
    }

    /// <summary>
    /// הקלאס GuestLogin הוא MonoBehaviour, ולכן אסור ליצור אותו עם new.
    /// כאן מאתרים מופע קיים על אותו אובייקט, או מוסיפים אחד.
    /// </summary>
    private GuestLogin ResolveGuestLogin()
    {
        var guestLogin = GetComponent<GuestLogin>();
        if (guestLogin == null) guestLogin = gameObject.AddComponent<GuestLogin>();
        return guestLogin;
    }

    #endregion

    #region Timeout

    private IEnumerator AuthTimeout(Action onTimeout)
    {
        yield return new WaitForSecondsRealtime(authTimeoutSeconds);
        timeoutRoutine = null;

        if (flowCompleted) yield break;
        onTimeout?.Invoke();
    }

    private void RestartTimeout(Action onTimeout)
    {
        StopTimeout();
        timeoutRoutine = StartCoroutine(AuthTimeout(onTimeout));
    }

    private void StopTimeout()
    {
        if (timeoutRoutine == null) return;
        StopCoroutine(timeoutRoutine);
        timeoutRoutine = null;
    }

    #endregion

    #region Scene loading

    /// <summary>
    /// מתחיל לטעון את סצנת הבית ברקע במקביל לאימות, ומחזיק אותה ב-90% עד שיודעים לאן ללכת.
    /// מתבצע רק כששם המשתמש כבר קיים, כלומר כשסצנת הבית היא היעד הסביר.
    /// </summary>
    private void BeginPreload()
    {
        if (!preloadHomeScene || !HasUserName()) return;

        preloadedSceneName = HomeSceneName;
        preloadOperation = SceneManager.LoadSceneAsync(HomeSceneName);
        preloadOperation.allowSceneActivation = false;
    }

    private void GoToScene(string sceneName)
    {
        if (flowCompleted) return;
        flowCompleted = true;
        StopTimeout();

        if (preloadOperation == null)
        {
            SceneManager.LoadScene(sceneName);
            return;
        }

        if (preloadedSceneName == sceneName)
        {
            preloadOperation.allowSceneActivation = true;
            return;
        }

        // אי-התאמה נדירה: כבר טענו מראש סצנה אחרת. אי אפשר לבטל טעינה אסינכרונית
        // ב-Unity, ולכן משחררים אותה ורק אז טוענים את היעד האמיתי.
        StartCoroutine(ActivatePreloadThenLoad(sceneName));
    }

    private IEnumerator ActivatePreloadThenLoad(string sceneName)
    {
        Debug.LogWarning($"Preloaded '{preloadedSceneName}' but need '{sceneName}'. Releasing the preload first.");

        DontDestroyOnLoad(gameObject);
        preloadOperation.allowSceneActivation = true;

        while (!preloadOperation.isDone) yield return null;
        preloadOperation = null;

        SceneManager.LoadScene(sceneName);
        Destroy(gameObject);
    }

    private static bool HasUserName()
    {
        return !string.IsNullOrEmpty(PlayerPrefs.GetString(UserNameKey, string.Empty));
    }

    #endregion
}
