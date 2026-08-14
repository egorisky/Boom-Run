using System.Collections.Generic; // חובה בשביל List
using UnityEngine;
using TMPro;
using PlayFab;
using PlayFab.ClientModels;
using Newtonsoft.Json;
using System.Linq;

public class UIDisplayFriendsRequests : MonoBehaviour
{
    [SerializeField] private Transform friendRequestContainer; // ה-Transform שבתוכו יופיעו הבקשות
    [SerializeField] private GameObject friendRequestPrefab; // ה-Prefab של בקשת החברות

    public void LoadFriendRequests()
    {
        var request = new GetUserDataRequest
        {
            PlayFabId = PlayFabSettings.staticPlayer.PlayFabId, // השחקן הנוכחי
            Keys = new List<string> { "FriendRequests" } // מפתח הבקשות
        };

        PlayFabClientAPI.GetUserData(request, OnGetFriendRequestsSuccess, OnGetFriendRequestsFailure);
    }

    private void OnGetFriendRequestsSuccess(GetUserDataResult result)
    {
        if (result.Data != null && result.Data.ContainsKey("FriendRequests"))
        {
            string friendRequestsJson = result.Data["FriendRequests"].Value;
            List<string> friendRequests = JsonConvert.DeserializeObject<List<string>>(friendRequestsJson);

            Debug.Log("Found friend requests: " + string.Join(", ", friendRequests));

            // יצירת פריט בפורמט ה-Prefab עבור כל בקשת חברות
            foreach (string senderId in friendRequests)
            {
                GameObject newRequest = Instantiate(friendRequestPrefab, friendRequestContainer);
                UIFriendRequest uiFriendRequest = newRequest.GetComponent<UIFriendRequest>();
                uiFriendRequest.SetFriendRequest(senderId);
            }
        }
        else
        {
            Debug.Log("No friend requests found.");
        }
    }

    private void OnGetFriendRequestsFailure(PlayFabError error)
    {
        Debug.LogError("Error getting friend requests: " + error.GenerateErrorReport());
    }
}
