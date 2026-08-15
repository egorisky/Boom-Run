using UnityEngine;
using PlayFab;
using PlayFab.ClientModels;
using System;
using UnityEngine.SceneManagement;

/// <summary>
/// התחברות אנונימית מול PlayFab עם מזהה מכשיר מוצפן.
/// כל המתודות הציבוריות מקבלות callback אופציונלי: כשהוא מסופק, הקלאס מדווח
/// את שם סצנת היעד במקום לטעון אותה בעצמו. זה מאפשר ל-EntryScene לרכז את
/// כל הניווט ולא להתנגש עם טעינה מקבילה שכבר רצה ברקע.
/// </summary>
public class GuestLogin : MonoBehaviour
{
    private const string CustomGuestIDKey = "CustomGuestID";
    private const string HomeSceneName = "Home";
    private const string EditProfileSceneName = "EditProfile";
    private const string LoginSceneName = "LoginScene";

    /// <summary>
    /// גרסה חסרת פרמטרים עבור הכפתור בסצנת ההתחברות.
    ///
    /// חובה שתהיה כאן ובנפרד: UnityEvent מאתר את המתודה בשיקוף לפי שם ולפי
    /// מספר הארגומנטים (m_Mode: 1 = Void). פרמטר עם ערך ברירת מחדל הוא עדיין
    /// פרמטר ב-IL, ולכן חתימה אחת עם Action אופציונלי לא נראית לכפתור בכלל —
    /// הלחיצה פשוט לא עושה כלום, בלי שגיאה.
    /// </summary>
    public void LoginAsGuest()
    {
        LoginAsGuest(null);
    }

    public void LoginAsGuest(Action<string> onResolved)
    {
        string savedCustomID = SecureStorage.LoadEncrypted(CustomGuestIDKey);

        if (string.IsNullOrEmpty(savedCustomID))
        {
            savedCustomID = "Guest_" + Guid.NewGuid().ToString();
            SecureStorage.SaveEncrypted(CustomGuestIDKey, savedCustomID);
        }

        var request = new LoginWithCustomIDRequest
        {
            CustomId = savedCustomID,
            CreateAccount = true
        };

        PlayFabClientAPI.LoginWithCustomID(request, result =>
        {
            Debug.Log("Logged in as guest: " + result.PlayFabId);
            PlayerPrefs.SetString("guestLogin", "true");

            CheckIfPlayerHasDisplayName(onResolved);
        }, error =>
        {
            Debug.LogError("Guest login failed: " + error.GenerateErrorReport());
            Navigate(LoginSceneName, onResolved);
        });
    }

    public void LogoutGuest()
    {
        PlayerPrefs.Save();
        PlayFabClientAPI.ForgetAllCredentials();
        Debug.Log("Guest account logged out.");
    }

    public void CheckIfPlayerHasDisplayName(Action<string> onResolved = null)
    {
        var request = new GetPlayerProfileRequest
        {
            PlayFabId = PlayFabSettings.staticPlayer.PlayFabId,
            ProfileConstraints = new PlayerProfileViewConstraints
            {
                ShowDisplayName = true
            }
        };

        PlayFabClientAPI.GetPlayerProfile(request,
            result => OnGetPlayerProfileSuccess(result, onResolved),
            error => OnGetPlayerProfileFailure(error, onResolved));
    }

    private void OnGetPlayerProfileSuccess(GetPlayerProfileResult result, Action<string> onResolved)
    {
        if (result.PlayerProfile != null && !string.IsNullOrEmpty(result.PlayerProfile.DisplayName))
        {
            Debug.Log("Player has a DisplayName: " + result.PlayerProfile.DisplayName);
            Navigate(HomeSceneName, onResolved);
            return;
        }

        Debug.Log("Player does not have a DisplayName.");
        Navigate(EditProfileSceneName, onResolved);
    }

    private void OnGetPlayerProfileFailure(PlayFabError error, Action<string> onResolved)
    {
        Debug.LogError("Error fetching player profile: " + error.GenerateErrorReport());
        Navigate(LoginSceneName, onResolved);
    }

    /// <summary>
    /// כשיש callback — מדווחים את היעד ונותנים לקורא לטעון.
    /// כשאין — משמרים את ההתנהגות המקורית וטוענים ישירות (כפתור במסך ההתחברות).
    /// </summary>
    private void Navigate(string sceneName, Action<string> onResolved)
    {
        if (onResolved != null)
        {
            onResolved(sceneName);
            return;
        }

        SceneManager.LoadScene(sceneName);
    }
}
