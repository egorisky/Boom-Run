using UnityEngine;
using TMPro;
using GooglePlayGames;
using GooglePlayGames.BasicApi;
using PlayFab;
using PlayFab.ClientModels;
using UnityEngine.SceneManagement;

public class GuestToGooglePlayUpgrade : MonoBehaviour
{
    public TMP_Text debugText; // משתנה עבור טקסט UI

    private void Start()
    {
        if (debugText != null)
            debugText.text = "Waiting for action...";
    }

    private void Log(string message)
    {
        Debug.Log(message);
        if (debugText != null)
        {
            debugText.text += "\n" + message; // מוסיף שורה חדשה
        }
    }

    public void UpgradeToGooglePlayAccount()
    {
        Log("Starting Google Play Games authentication...");
        PlayGamesPlatform.Instance.ManuallyAuthenticate((SignInStatus status) =>
        {
            if (status == SignInStatus.Success)
            {
                Log("Google Play Games authentication successful.");
                PlayGamesPlatform.Instance.RequestServerSideAccess(false, OnServerAuthCodeReceived);
            }
            else
            {
                Log("Google Play Games authentication failed with status: " + status);
            }
        });
    }

private void OnServerAuthCodeReceived(string serverAuthCode)
{
    if (!string.IsNullOrEmpty(serverAuthCode))
    {
        Debug.Log("Server Auth Code received: " + serverAuthCode);

        // שולחים את קוד האימות ל-PlayFab כדי לקשר את חשבון Google Play
        var linkRequest = new LinkGoogleAccountRequest
        {
            ServerAuthCode = serverAuthCode
        };

        PlayFabClientAPI.LinkGoogleAccount(linkRequest, OnLinkGoogleAccountSuccess, OnLinkGoogleAccountFailure);
    }
    else
    {
        Debug.LogError("Failed to receive Server Auth Code.");
    }
}

    private void OnLinkGoogleAccountSuccess(LinkGoogleAccountResult result)
    {
        Log("Successfully linked Google Play account.");
        LoginWithGooglePlay();
    }

    private void OnLinkGoogleAccountFailure(PlayFabError error)
    {
        Log("Failed to link Google Play account: " + error.GenerateErrorReport());
    }

    private void LoginWithGooglePlay()
    {
        Log("Attempting to log in with Google Play account...");
        PlayGamesPlatform.Instance.RequestServerSideAccess(false, (serverAuthCode) =>
        {
            if (!string.IsNullOrEmpty(serverAuthCode))
            {
                Log("Server Auth Code for login received.");
                var request = new LoginWithGoogleAccountRequest
                {
                    ServerAuthCode = serverAuthCode,
                    CreateAccount = false
                };
                PlayFabClientAPI.LoginWithGoogleAccount(request, OnLoginSuccess, OnLoginFailure);
            }
            else
            {
                Log("Failed to get Server Auth Code for login.");
            }
        });
    }

    private void OnLoginSuccess(LoginResult result)
    {
        Log("Successfully logged in with Google Play account.");
        SceneManager.LoadScene("Home");
    }

    private void OnLoginFailure(PlayFabError error)
    {
        Log("Failed to login with Google Play account: " + error.GenerateErrorReport());
    }
}
