using UnityEngine;
using TMPro;
using UnityEngine.SceneManagement;
using PlayFab.ClientModels;
using PlayFab;
using ExitGames.Client.Photon.StructWrapping;
using System.Collections.Generic;

public class Settings : MonoBehaviour
{
    public bool sound, gameInvites, friendsRequests, joystickToRight;

    public GameObject soundOn, soundOff;
    public GameObject gameInvitesOn, gameInvitesOff;
    public GameObject friendsRequestsOn, friendsRequestsOff;
    public GameObject joystickToRightOn, joystickToRightOff;
    
    public GameObject nameChangeButtons, nameChangeStartButton;

    public TMP_InputField textName;
    public PlayerName _PlayerName;
    private HashSet<string> bannedWords = new HashSet<string>();

    private void Start()
    {
        // Load settings from player preferences
        sound = PlayerPrefs.GetInt("soundStatus", 1) == 1; // Default to true if not set
        gameInvites = PlayerPrefs.GetInt("gameInvitesStatus", 1) == 1; // Default to true if not set
        friendsRequests = PlayerPrefs.GetInt("friendsRequestsStatus", 1) == 1; // Default to true if not set
        joystickToRight = PlayerPrefs.GetInt("joystickToRightStatus", 1) == 1; // Default to true if not set

        // Update UI based on settings
        SetSoundState(sound);
        SetGameInvitesState(gameInvites);
        SetFriendsRequestsState(friendsRequests);
        SetjoystickToRightState(joystickToRight);

        LoadBannedWords();

        textName.text = PlayerPrefs.GetString("UserName");
    }

    public void SoundSwitch()
    {
        sound = !sound;
        PlayerPrefs.SetInt("soundStatus", sound ? 1 : 0);
        SetSoundState(sound);
    }

    public void GameInvitesSwitch()
    {
        gameInvites = !gameInvites;
        PlayerPrefs.SetInt("gameInvitesStatus", gameInvites ? 1 : 0);
        SetGameInvitesState(gameInvites);
    }

    public void FriendsRequestsSwitch()
    {
        friendsRequests = !friendsRequests;
        PlayerPrefs.SetInt("friendsRequestsStatus", friendsRequests ? 1 : 0);
        SetFriendsRequestsState(friendsRequests);
    }
    public void joystickSwitch()
    {
        joystickToRight = !joystickToRight;
        PlayerPrefs.SetInt("joystickToRightStatus", joystickToRight ? 1 : 0);
        SetjoystickToRightState(joystickToRight);
    }

    private void SetSoundState(bool isSoundOn)
    {
        soundOn.SetActive(isSoundOn);
        soundOff.SetActive(!isSoundOn);
    }

    private void SetGameInvitesState(bool areGameInvitesOn)
    {
        gameInvitesOn.SetActive(areGameInvitesOn);
        gameInvitesOff.SetActive(!areGameInvitesOn);
    }

    private void SetFriendsRequestsState(bool areFriendsRequestsOn)
    {
        friendsRequestsOn.SetActive(areFriendsRequestsOn);
        friendsRequestsOff.SetActive(!areFriendsRequestsOn);
    }

    private void SetjoystickToRightState(bool arejoystickToRightOn)
    {
        joystickToRightOn.SetActive(arejoystickToRightOn);
        joystickToRightOff.SetActive(!arejoystickToRightOn);
    }
    

    public void nameInputField()
    {
        textName.GetComponent<TMP_InputField>().interactable = true;
        nameChangeStartButton.SetActive(false);
        nameChangeButtons.SetActive(true);
    }
    public void nameChangeCancel()
    {
        textName.GetComponent<TMP_InputField>().interactable = false;

        nameChangeStartButton.SetActive(true);
        nameChangeButtons.SetActive(false);
        textName.text = PlayerPrefs.GetString("UserName");
    }
    public void NameChangeApprove()
    {
        textName.GetComponent<TMP_InputField>().interactable = false;

        string newDisplayName = textName.text;

        // Check if the new name is the same as the current name
        if (newDisplayName == PlayerPrefs.GetString("UserName"))
        {
            Debug.Log("The new display name is the same as the current name.");
            return;
        }

        // Validate the new display name
        if (!IsValidDisplayName(newDisplayName))
        {
            Debug.LogError("The new display name is invalid.");
            // Show a message to the user
            return;
        }

        PlayerPrefs.SetString("UserName", newDisplayName);

        // Update the display name in PlayFab
        UpdatePlayFabDisplayName(newDisplayName);

        nameChangeStartButton.SetActive(true);
        nameChangeButtons.SetActive(false);
    }


    private void UpdatePlayFabDisplayName(string newDisplayName)
    {
        Debug.Log("Updating display name in PlayFab...");
        var request = new UpdateUserTitleDisplayNameRequest
        {
            DisplayName = newDisplayName
        };

        PlayFabClientAPI.UpdateUserTitleDisplayName(request,
            result => {
                Debug.Log("Display name updated successfully in PlayFab: " + newDisplayName);
                _PlayerName.GetUserName();
            },
            error => {
                Debug.LogError("Failed to update display name in PlayFab: " + error.ErrorMessage);
                // Display a message to the user in case of failure
            }
        );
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
        if (string.IsNullOrEmpty(displayName) || displayName.Length > 25)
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




    public void SingOut()
    {
        SceneManager.LoadScene("EditProfile");
        PlayerPrefs.SetString("UserName", "");
    }
}
