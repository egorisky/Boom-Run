using System.Collections.Generic;
using UnityEngine;
using PlayFab;
using PlayFab.ClientModels;
using System.Linq;
public class UIUnconfirmedFriendsManager : MonoBehaviour
{
    [SerializeField] private Transform UnconfirmedFriendsRequestContainer; 
    [SerializeField] private GameObject unconfirmedFriendPrefab; 

    private List<string> sentFriendRequests = new List<string>();

    public void LoadSentFriendRequests()
    {
        var request = new GetUserDataRequest
        {
            Keys = new List<string> { "SentFriendRequests" }
        };

        PlayFabClientAPI.GetUserData(request, OnGetUserDataSuccess, OnGetUserDataError);
    }

    private void OnGetUserDataSuccess(GetUserDataResult result)
    {
        if (result.Data != null && result.Data.ContainsKey("SentFriendRequests"))
        {
            string sentRequestsString = result.Data["SentFriendRequests"].Value;
            Debug.Log("Raw string data: " + sentRequestsString); 

            if (!string.IsNullOrEmpty(sentRequestsString))
            {
                sentFriendRequests = sentRequestsString.Split(',')
                                    .Where(id => !string.IsNullOrEmpty(id)) 
                                    .ToList();

                if (sentFriendRequests.Count > 0)
                {
                    foreach (string friendId in sentFriendRequests)
                    {
                        CreateUnconfirmedFriendUI(friendId);
                        Debug.Log("Friend ID: " + friendId);
                    }
                }
                else
                {
                    Debug.LogError("No friend requests found.");
                }
            }
            else
            {
                Debug.LogError("SentFriendRequests is empty.");
            }
        }
        else
        {
            Debug.LogError("SentFriendRequests key not found.");
        }
    }

    private void OnGetUserDataError(PlayFabError error)
    {
        Debug.LogError("Failed to get SentFriendRequests: " + error.GenerateErrorReport());
    }

    private void CreateUnconfirmedFriendUI(string friendId)
    {
        var request = new GetAccountInfoRequest { PlayFabId = friendId };

        PlayFabClientAPI.GetAccountInfo(request, result =>
        {
            string friendName = result.AccountInfo.TitleInfo.DisplayName;

            GameObject friendUI = Instantiate(unconfirmedFriendPrefab, UnconfirmedFriendsRequestContainer);
            UIUnconfirmedFriend friendScript = friendUI.GetComponent<UIUnconfirmedFriend>();
            friendScript.SetFriendInfo(friendId, friendName);
        }, error =>
        {
            Debug.LogError("Failed to get friend info: " + error.GenerateErrorReport());
        });
    }

    public void CancelFriendRequest(string friendId)
    {
        sentFriendRequests.Remove(friendId);

        UpdateSentFriendRequestsData();
    }

    private void UpdateSentFriendRequestsData()
    {
        var request = new UpdateUserDataRequest
        {
            Data = new Dictionary<string, string>
            {
                { "SentFriendRequests", string.Join(",", sentFriendRequests) }
            }
        };

        PlayFabClientAPI.UpdateUserData(request, result =>
        {
            Debug.Log("Friend request canceled and data updated successfully.");
        }, error =>
        {
            Debug.LogError("Failed to update SentFriendRequests: " + error.GenerateErrorReport());
        });
    }
}
