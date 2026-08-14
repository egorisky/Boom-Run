using UnityEngine;
using UnityEngine.UI;
using TMPro;
using PlayFab;
using PlayFab.ClientModels;
using System.Collections.Generic;
using Newtonsoft.Json;

public class UIFriendRequest : MonoBehaviour
{
    [SerializeField] private TMP_Text friendNameText; // שם השולח
    [SerializeField] private Button acceptButton; // כפתור הסכמה
    [SerializeField] private Button declineButton; // כפתור דחייה
    public FriendRequestManager _FriendRequestManager;

    private string senderId;

    public void SetFriendRequest(string senderPlayFabId)
    {
        senderId = senderPlayFabId;

        // השג את שם השולח לפי ה-PlayFab ID שלו
        GetSenderDisplayName(senderPlayFabId);
    }

    private void GetSenderDisplayName(string playFabId)
    {
        var request = new GetAccountInfoRequest
        {
            PlayFabId = playFabId
        };

        PlayFabClientAPI.GetAccountInfo(request, OnGetAccountInfoSuccess, OnGetAccountInfoFailure);
    }

    private void OnGetAccountInfoSuccess(GetAccountInfoResult result)
    {
        if (result.AccountInfo != null && result.AccountInfo.TitleInfo != null)
        {
            string displayName = result.AccountInfo.TitleInfo.DisplayName;
            friendNameText.text = displayName;
        }
        else
        {
            friendNameText.text = "Unknown Player";
        }
    }

    private void OnGetAccountInfoFailure(PlayFabError error)
    {
        Debug.LogError("Error getting player info: " + error.GenerateErrorReport());
        friendNameText.text = "Unknown Player";
    }



    public void RemoveFromSentFriendRequests()
    {
        var request = new ExecuteCloudScriptRequest
        {
            FunctionName = "RemoveFromSentFriendRequests",
            FunctionParameter = new Dictionary<string, object>
            {
                { "senderId", senderId }, // PlayFabId של השולח
                { "friendId", PlayFabSettings.staticPlayer.PlayFabId } // PlayFabId של מקבל הבקשה (השחקן הנוכחי)
            }
        };

        Debug.Log("Sender ID: " + senderId);
        Debug.Log("Friend ID: " + PlayFabSettings.staticPlayer.PlayFabId);

        PlayFabClientAPI.ExecuteCloudScript(request, OnCloudScriptSuccess, OnCloudScriptFailure);
    }

    public void OnAcceptButtonClicked()
    {
        // הוספת החבר אצל המאשר (כבר יש לך את זה)
        var request = new AddFriendRequest
        {
            FriendPlayFabId = senderId
        };
        _FriendRequestManager.AddFriendToFriendsList(senderId);

        PlayFabClientAPI.AddFriend(request, OnFriendAdded, OnError);

        // קריאה נוספת להוספת המאשר אצל השולח
        AddFriendToSender(senderId);
    }



// פונקציה להוספת החבר לרשימת החברים של השולח
public void AddFriendToSender(string senderId)
{
    // משתמשים ב-Cloud Script כדי להוסיף את המאשר לרשימת החברים של השולח
    var request = new ExecuteCloudScriptRequest
    {
        FunctionName = "AddFriendForSender", // הפונקציה ב-Cloud Script
        FunctionParameter = new Dictionary<string, object>
        {
            { "senderId", senderId },
            { "friendId", PlayFabSettings.staticPlayer.PlayFabId } // ה-PlayFabId של השחקן המאשר
        },
        GeneratePlayStreamEvent = true
    };

    PlayFabClientAPI.ExecuteCloudScript(request, OnCloudScriptSuccess, OnCloudScriptFailure);
}

private void OnFriendAdded(AddFriendResult result)
{
    Debug.Log("Friend added successfully!");

    var request = new GetUserDataRequest
    {
        PlayFabId = PlayFabSettings.staticPlayer.PlayFabId,
        Keys = new List<string> { "FriendRequests" }
    };
    
    PlayFabClientAPI.GetUserData(request, result =>
    {
        if (result.Data != null && result.Data.ContainsKey("FriendRequests"))
        {
            RemoveFromSentFriendRequests();

            // פרק את ה-JSON של בקשות החברות
            string friendRequestsJson = result.Data["FriendRequests"].Value;
            List<string> friendRequests = JsonConvert.DeserializeObject<List<string>>(friendRequestsJson);

            // הסר את ה-ID של השולח מרשימת הבקשות
            if (friendRequests.Contains(senderId))
            {
                friendRequests.Remove(senderId);
                Debug.Log("Friend request from " + senderId + " declined and removed from PlayFab.");

                // עדכן את רשימת הבקשות ב-PlayFab
                UpdateFriendRequestsInPlayFab(friendRequests);
            }
        }
        else
        {
            Debug.LogError("No friend requests found in PlayFab.");
        }
    }, error =>
    {
        Debug.LogError("Error retrieving friend requests: " + error.GenerateErrorReport());
    });

    Destroy(gameObject); // מסיר את ה-Prefab לאחר ההסכמה
}




public void OnDeclineButtonClicked()
{
    // מחיקת בקשת החברות מהרשימה
    DeclineFriendRequest(senderId);
}




private void DeclineFriendRequest(string senderId)
{
    RemoveFromSentFriendRequests();
    // קודם כל, מקבלים את רשימת בקשות החברות הנוכחית מ-PlayFab
    var request = new GetUserDataRequest
    {
        PlayFabId = PlayFabSettings.staticPlayer.PlayFabId,
        Keys = new List<string> { "FriendRequests" }
    };

    PlayFabClientAPI.GetUserData(request, result =>
    {
        if (result.Data != null && result.Data.ContainsKey("FriendRequests"))
        {
            // פרק את ה-JSON של בקשות החברות
            string friendRequestsJson = result.Data["FriendRequests"].Value;
            List<string> friendRequests = JsonConvert.DeserializeObject<List<string>>(friendRequestsJson);
            
            if (friendRequests == null || friendRequests.Count == 1)
            {
                // שימוש ברפרנס הקיים ושם הפונקציה המעודכן
                if (_FriendRequestManager != null)
                {
                    _FriendRequestManager.SpawnNoFriendRequestText(); 
                }
            }

            // הסר את ה-ID של השולח מרשימת הבקשות
            if (friendRequests.Contains(senderId))
            {
                friendRequests.Remove(senderId);
                Debug.Log("Friend request from " + senderId + " declined and removed from PlayFab.");

                // עדכן את רשימת הבקשות ב-PlayFab
                UpdateFriendRequestsInPlayFab(friendRequests);
            }
        }
        else
        {
            Debug.LogError("No friend requests found in PlayFab.");
        }
    }, error =>
    {
        Debug.LogError("Error retrieving friend requests: " + error.GenerateErrorReport());
    });

    // לאחר מחיקת הבקשה, מסיר את ה-Prefab
    Destroy(gameObject); 
}



    private void UpdateFriendRequestsInPlayFab(List<string> updatedFriendRequests)
    {
        // מעדכן את רשימת הבקשות ב-PlayFab לאחר שהסרנו את השולח
        var updateRequest = new UpdateUserDataRequest
        {
            Data = new Dictionary<string, string>
            {
                { "FriendRequests", JsonConvert.SerializeObject(updatedFriendRequests) }
            }
        };

        PlayFabClientAPI.UpdateUserData(updateRequest, result =>
        {
            Debug.Log("Friend requests updated in PlayFab.");
        }, error =>
        {
            Debug.LogError("Error updating friend requests in PlayFab: " + error.GenerateErrorReport());
        });
    }

    private void OnCloudScriptSuccess(ExecuteCloudScriptResult result)
    {
        Debug.Log("Cloud Script executed successfully!");

        // בדיקה של תוצאות הסקריפט
        if (result.FunctionResult != null)
        {
            Debug.Log("Cloud Script Result: " + JsonConvert.SerializeObject(result.FunctionResult));
        }
        else
        {
            Debug.Log("No result from Cloud Script.");
        }
    }

    private void OnCloudScriptFailure(PlayFabError error)
    {
        Debug.LogError("Cloud script failed: " + error.GenerateErrorReport());
    }

    private void OnError(PlayFabError error)
    {
        Debug.LogError("Error: " + error.GenerateErrorReport());
    }

}
