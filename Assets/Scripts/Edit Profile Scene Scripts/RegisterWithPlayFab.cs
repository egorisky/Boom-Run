using UnityEngine;
using UnityEngine.UI;
using PlayFab;
using PlayFab.ClientModels;
using UnityEngine.SceneManagement;
using TMPro;
using GooglePlayGames;
using GooglePlayGames.BasicApi;
using System.Collections.Generic;

public class RegisterWithPlayFab : MonoBehaviour
{
    public TMP_Text Debug_Text;
    public TMP_InputField displayName_InputField;
    private HashSet<string> bannedWords = new HashSet<string>();

    private void Start()
    {
        if (string.IsNullOrEmpty(PlayerPrefs.GetString("UserName")))
        {
            displayName_InputField.text = PlayerPrefs.GetString("GooglePlayGamesDisplayNameInPlayFab");
        }
        else
        {
            displayName_InputField.text = PlayerPrefs.GetString("UserName");
        }
    }

    public void ContinueButtonClicked()
    {
        string username = displayName_InputField.text;

        if (!string.IsNullOrEmpty(username))
        {
            // Validate the new display name
            if (!IsValidDisplayName(username))
            {
                Debug.LogError("The new display name is invalid.");
                // Show a message to the user
                return;
            }

            CheckIfUsernameExists(username);
        }
        else
        {
            Debug_Text.text = "Username cannot be empty!";
        }
    }

    // for testers only:
    void RegisterPlayer(string username)
    {
        var request = new RegisterPlayFabUserRequest
        {
            Username = username,
            Password = "TemporaryPassword123!", // You can set a temporary password or use a different method for registration
            RequireBothUsernameAndEmail = false
        };

        PlayFabClientAPI.RegisterPlayFabUser(request, OnRegisterSuccess, OnError);
    }
    void OnRegisterSuccess(RegisterPlayFabUserResult result)
    {
        UpdateTesterDisplayName(displayName_InputField.text);
        CheckAndCreateCurrentXP();

        Debug_Text.text = "Player registered successfully!";
        PlayerPrefs.SetString("RegistrationStageCompleted", "RegistrationStageCompleted");
        PlayerPrefs.SetString("UserName", displayName_InputField.text);
        SceneManager.LoadScene("Home");
    }
    void UpdateTesterDisplayName(string displayName)
    {
        var request = new UpdateUserTitleDisplayNameRequest
        {
            DisplayName = displayName
        };

        PlayFabClientAPI.UpdateUserTitleDisplayName(request, OnDisplayNameUpdatedTester, OnError);
    }

    private void CheckAndCreateCurrentXP()
    {
        var request = new ExecuteCloudScriptRequest
        {
            FunctionName = "checkAndCreateCurrentXP",
            GeneratePlayStreamEvent = true
        };

        PlayFabClientAPI.ExecuteCloudScript(request, 
            result => {
                Debug.Log(result.FunctionResult.ToString());
            }, 
            error => {
                Debug.LogError("Failed to execute Cloud Script: " + error.GenerateErrorReport());
            }
        );
    }

    void OnDisplayNameUpdatedTester(UpdateUserTitleDisplayNameResult result)
    {
        Debug_Text.text = "we are here!";
        PlayerPrefs.SetString("RegistrationStageCompleted", "RegistrationStageCompleted");
        Debug.Log("Updated display name: " + result.DisplayName);
        PlayerPrefs.SetString("UserName", displayName_InputField.text);
        SceneManager.LoadScene("Home");
    }



    void CheckIfUsernameExists(string username)
    {
        var request = new GetAccountInfoRequest
        {
            TitleDisplayName = username
        };

        PlayFabClientAPI.GetAccountInfo(request, OnAccountInfoSuccess, OnError);
    }

    void OnAccountInfoSuccess(GetAccountInfoResult result)
    {
        Debug_Text.text = "Username already exists";
    }

    void UpdateDisplayName(string displayName)
    {
        var request = new UpdateUserTitleDisplayNameRequest
        {
            DisplayName = displayName,
        };
        
        Debug_Text.text = request.DisplayName;

        PlayFabClientAPI.UpdateUserTitleDisplayName(request, OnDisplayNameUpdated, OnError);
    }

    void OnDisplayNameUpdated(UpdateUserTitleDisplayNameResult result)
    {
        PlayerPrefs.SetString("RegistrationStageCompleted", "RegistrationStageCompleted");
        Debug.Log("Updated display name: " + result.DisplayName);
        PlayerPrefs.SetString("UserName", displayName_InputField.text);
        SceneManager.LoadScene("Home");
    }

    void OnError(PlayFabError error)
    {
        Debug_Text.text = "Error occurred: " + error.ErrorMessage;

        if (error.Error == PlayFabErrorCode.AccountNotFound)
        {
            Debug_Text.text = "Username not exists!";
            
            UpdateDisplayName(displayName_InputField.text);
        }
        else
        {
            Debug_Text.text = "Error occurred";
            Debug.LogError("Error occurred: " + error.GenerateErrorReport());
        }
    }







    private void LoadBannedWords()
    {
        TextAsset textAsset = Resources.Load<TextAsset>("banned_words_en");
        if (textAsset != null)
        {
            string[] words = textAsset.text.Split('\n');
            foreach (string word in words)
            {
                bannedWords.Add(word.Trim().ToLower());
            }
            Debug.Log("Banned words loaded successfully. Total words: " + bannedWords.Count);
        }
        else
        {
            Debug.LogError("Banned words file not found!");
        }
    }


    // Function to validate the display name

    public bool IsValidDisplayName(string displayName)
    {
        // Check for null or overly long names
        if (string.IsNullOrEmpty(displayName) || displayName.Length > 20 || displayName.Length < 3)
            return false;

        // Replace underscores, dashes, etc. with spaces
        string cleanedDisplayName = displayName.ToLower().Replace("_", " ").Replace("-", " ");

        // Check if the name contains only valid characters
        foreach (char c in cleanedDisplayName)
        {
            if (!(char.IsLetterOrDigit(c) || c == ' '))
                return false;
        }

        // Check for banned words
        string[] words = cleanedDisplayName.Split(' ');
        foreach (string word in words)
        {
            if (bannedWords.Contains(word))
            {
                Debug.LogWarning($"Display name contains a banned word: {word}");
                return false;
            }
        }

        return true;
    }

}
