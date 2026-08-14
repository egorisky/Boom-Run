using System;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using PlayFab;
using PlayFab.ClientModels;
using Newtonsoft.Json;
using System.Collections.Generic;
using TMPro;


public class UIAddFriend : MonoBehaviour
{
    [SerializeField] private TMP_InputField displayNameInput;
    [SerializeField] private string displayName;
    public UIUnconfirmedFriendsManager _UIUnconfirmedFriendsManager;
    public static Action<string> OnAddFriend = delegate { };
    public string masterPlayerAccountID;
    public Button AddFriendButton;

    public void SetAddFriendName(string name)
    {
        displayName = name;
    }


    public void AddFriendByID()
    {
        if (masterPlayerAccountID == null) return;
        SendFriendRequest(masterPlayerAccountID);
    }


    public void AddFriend()
    {
        AddFriendButton.interactable = false;
        string displayName = displayNameInput.text;
        Debug.Log($"UI Add Friend Clicked: {displayName}");
        if (string.IsNullOrEmpty(displayName) || PlayerPrefs.GetString("UserName") == displayName)
        {
            Debug.LogWarning("Display name is empty or its you.");
            AddFriendButton.interactable = true;
            return;
        }

        if (!PlayFabClientAPI.IsClientLoggedIn())
        {
            Debug.LogWarning("Player is not logged in.");
            AddFriendButton.interactable = true;
            return;
        }

        // OnAddFriend?.Invoke(displayName);

        GetPlayerIdByDisplayName(displayName);
    }

    public void GetPlayerIdByDisplayName(string recipientDisplayName)
    {
        var request = new GetAccountInfoRequest
        {
            TitleDisplayName = recipientDisplayName 
        };

        PlayFabClientAPI.GetAccountInfo(request, OnGetAccountInfoSuccess, OnGetAccountInfoFailure);
    }
    private void OnGetAccountInfoSuccess(GetAccountInfoResult result)
    {
        if (result.AccountInfo != null && result.AccountInfo.PlayFabId != null)
        {
            string targetPlayerId = result.AccountInfo.PlayFabId;
            Debug.Log("Player ID found: " + targetPlayerId);

            SendFriendRequest(targetPlayerId);
        }
        else
        {
            AddFriendButton.interactable = true;
            Debug.LogWarning("Player not found.");
        }
    }
    private void OnGetAccountInfoFailure(PlayFabError error)
    {
        AddFriendButton.interactable = true;
        Debug.LogError("Error getting player info: " + error.GenerateErrorReport());
    }

    public void SendFriendRequest(string targetPlayerId)
    {
        Debug.Log("Sending friend request without adding to PlayFab.");
        
        UpdateSentFriendRequests(targetPlayerId);
    }





    [System.Serializable]
    public class FriendRequestData
    {
        public List<string> SentFriendRequests = new List<string>(); 
    }

public void UpdateSentFriendRequests(string targetPlayerId)
{
    var getDataRequest = new GetUserDataRequest
    {
        PlayFabId = PlayFabSettings.staticPlayer.PlayFabId, 
        Keys = new List<string> { "SentFriendRequests" }
    };

    PlayFabClientAPI.GetUserData(getDataRequest, (getDataResult) =>
    {
        List<string> sentFriendRequests = new List<string>();

        if (getDataResult.Data != null && getDataResult.Data.ContainsKey("SentFriendRequests"))
        {
            string dataValue = getDataResult.Data["SentFriendRequests"].Value;
            if (!string.IsNullOrEmpty(dataValue))
            {
                sentFriendRequests = new List<string>(dataValue.Split(','));
            }
            else
            {
                AddFriendButton.interactable = true;
                Debug.LogWarning("SentFriendRequests data is empty.");
            }
        }
        else
        {
            AddFriendButton.interactable = true;
        }

        if (!sentFriendRequests.Contains(targetPlayerId))
        {
            sentFriendRequests.Add(targetPlayerId); 
            Debug.Log($"Friend request sent to {targetPlayerId}");

            string updatedDataValue = string.Join(",", sentFriendRequests);

            var updateDataRequest = new UpdateUserDataRequest
            {
                Data = new Dictionary<string, string>
                {
                    { "SentFriendRequests", updatedDataValue } 
                }
            };

            PlayFabClientAPI.UpdateUserData(updateDataRequest, result =>
            {
                Debug.Log("SentFriendRequests updated successfully.");
                SaveFriendRequest(targetPlayerId);
            }, error =>
            {
                AddFriendButton.interactable = true;
                Debug.LogError("Failed to update SentFriendRequests: " + error.GenerateErrorReport());
            });
        }
        else
        {
            AddFriendButton.interactable = true;
            Debug.LogWarning("Friend request already sent to this player.");
            return;
        }

    }, error =>
    {
        AddFriendButton.interactable = true;
        Debug.LogError("Failed to get SentFriendRequests: " + error.GenerateErrorReport());
    });
}







    public void SaveFriendRequest(string targetPlayerId)
    {
        var request = new ExecuteCloudScriptRequest
        {
            FunctionName = "SaveFriendRequest",
            FunctionParameter = new Dictionary<string, object>
            {
                { "targetPlayerId", targetPlayerId }
            },
            GeneratePlayStreamEvent = true
        };

        PlayFabClientAPI.ExecuteCloudScript(request, OnCloudScriptSuccess, OnCloudScriptFailure);
    }

    private void OnCloudScriptSuccess(ExecuteCloudScriptResult result)
    {
        _UIUnconfirmedFriendsManager.LoadSentFriendRequests();
        AddFriendButton.interactable = true;
        Debug.Log("Cloud script executed successfully!");
    }


    private void OnFriendAdded(AddFriendResult result)
    {
        Debug.Log("Friend request sent successfully!");
    }
    private void OnCloudScriptFailure(PlayFabError error)
    {
        AddFriendButton.interactable = true;
        Debug.LogError("Cloud script failed: " + error.GenerateErrorReport());
    }
}