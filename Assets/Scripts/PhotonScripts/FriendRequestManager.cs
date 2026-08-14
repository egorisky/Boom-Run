using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using PlayFab;
using PlayFab.ClientModels;
using Newtonsoft.Json;
using TMPro;

public class FriendRequestManager : MonoBehaviour
{
    [Header("UI Containers & Prefabs")]
    [SerializeField] private Transform friendRequestContainer;
    [SerializeField] private GameObject friendRequestPrefab;
    [SerializeField] private GameObject friendRequestTextPrefab;
    [SerializeField] private GameObject friendTextPrefab;
    [SerializeField] private GameObject noFriendRequestTextPrefab;
    [SerializeField] private GameObject friendPrefab;

    [Header("UI References")]
    [SerializeField] private TMP_Text socialNotificationsCount_Text;

    [Header("Settings")]
    [Tooltip("Interval in seconds to pull request count from PlayFab.")]
    [SerializeField] private float pollInterval = 30f; 

    public int SocialNotificationsCount { get; private set; }
    public int FriendRequestCount { get; private set; }

    private NewUIDisplayInvites displayInvites;

    private void Awake()
    {
        // שמירת רפרנס לרכיב מראש למניעת GetComponent מיותר בלולאות
        displayInvites = GetComponent<NewUIDisplayInvites>();
    }

    private void Start()
    {
        // הגדלת מרווח הזמן מ-3 שניות ל-30 שניות כדי למנוע Rate Limiting מול PlayFab
        InvokeRepeating(nameof(UpdateFriendRequestCount), 0f, pollInterval);
    }

    public void UpdateFriendRequestCount()
    {
        if (!PlayFabClientAPI.IsClientLoggedIn()) return;

        var request = new GetUserDataRequest
        {
            PlayFabId = PlayFabSettings.staticPlayer.PlayFabId,
            Keys = new List<string> { "FriendRequests" }
        };

        PlayFabClientAPI.GetUserData(request, OnGetFriendRequestCountSuccess, OnGetFriendRequestCountFailure);
    }

    private void OnGetFriendRequestCountSuccess(GetUserDataResult result)
    {
        if (this == null) return; // הגנה מנפילה אם האובייקט הושמד בזמן הקריאה

        FriendRequestCount = 0;

        if (result.Data != null && result.Data.TryGetValue("FriendRequests", out var record))
        {
            var friendRequests = JsonConvert.DeserializeObject<List<string>>(record.Value);
            if (friendRequests != null)
            {
                FriendRequestCount = friendRequests.Count;
            }
        }

        UpdateSocialNotificationsCount();
    }

    private void OnGetFriendRequestCountFailure(PlayFabError error)
    {
        Debug.LogError($"Error getting friend request count: {error.GenerateErrorReport()}");
        FriendRequestCount = 0;
        UpdateSocialNotificationsCount();
    }

    public void UpdateSocialNotificationsCount()
    {
        int inviteCount = displayInvites != null ? displayInvites.InviteCount : 0;
        SocialNotificationsCount = FriendRequestCount + inviteCount;

        if (socialNotificationsCount_Text != null)
        {
            socialNotificationsCount_Text.text = SocialNotificationsCount.ToString();
        }
        else
        {
            Debug.LogWarning("socialNotificationsCount_Text is not assigned in the Inspector!");
        }
    }

    public void LoadFriendRequestsAndFriends()
    {
        ClearFriendRequestContainer();
        LoadFriendRequests();
    }

    public void LoadFriendRequests()
    {
        if (friendRequestTextPrefab != null)
        {
            Instantiate(friendRequestTextPrefab, friendRequestContainer);
        }

        var request = new GetUserDataRequest
        {
            PlayFabId = PlayFabSettings.staticPlayer.PlayFabId,
            Keys = new List<string> { "FriendRequests" }
        };

        PlayFabClientAPI.GetUserData(request, OnGetFriendRequestsSuccess, OnGetFriendRequestsFailure);
    }

    private void OnGetFriendRequestsSuccess(GetUserDataResult result)
    {
        if (this == null) return;

        List<string> friendRequests = null;

        if (result.Data != null && result.Data.TryGetValue("FriendRequests", out var record))
        {
            friendRequests = JsonConvert.DeserializeObject<List<string>>(record.Value);
        }

        if (friendRequests == null || friendRequests.Count == 0)
        {
            SpawnNoFriendRequestText();
            Debug.Log("No friend requests found.");
        }
        else
        {
            Debug.Log($"Found friend requests: {string.Join(", ", friendRequests)}");

            foreach (string senderId in friendRequests)
            {
                GameObject newRequest = Instantiate(friendRequestPrefab, friendRequestContainer);
                
                // שימוש ב-TryGetComponent היעיל יותר
                if (newRequest.TryGetComponent<UIFriendRequest>(out var uiFriendRequest))
                {
                    uiFriendRequest._FriendRequestManager = this;
                    uiFriendRequest.SetFriendRequest(senderId);
                }
            }
        }

        LoadFriendsList();
    }

    private void OnGetFriendRequestsFailure(PlayFabError error)
    {
        Debug.LogError($"Error getting friend requests: {error.GenerateErrorReport()}");
        LoadFriendsList(); // ניסיון טעינת רשימת החברים גם אם נכשלה טעינת הבקשות
    }

    public void SpawnNoFriendRequestText()
    {
        if (noFriendRequestTextPrefab != null)
        {
            Instantiate(noFriendRequestTextPrefab, friendRequestContainer);
        }
    }

    public void LoadFriendsList()
    {
        if (friendTextPrefab != null)
        {
            Instantiate(friendTextPrefab, friendRequestContainer);
        }

        var request = new GetFriendsListRequest
        {
            ProfileConstraints = null
        };

        PlayFabClientAPI.GetFriendsList(request, OnGetFriendsListSuccess, OnGetFriendsListFailure);
    }

    private void OnGetFriendsListSuccess(GetFriendsListResult result)
    {
        if (this == null) return;

        if (result.Friends != null && result.Friends.Count > 0)
        {
            foreach (var friend in result.Friends)
            {
                Debug.Log($"Found friend: {friend.FriendPlayFabId}");
                AddFriendToFriendsList(friend.FriendPlayFabId);
            }
        }
        else
        {
            Debug.Log("No friends found.");
        }
    }

    private void OnGetFriendsListFailure(PlayFabError error)
    {
        Debug.LogError($"Error getting friends list: {error.GenerateErrorReport()}");
    }

    public void AddFriendToFriendsList(string playFabId)
    {
        GameObject newFriend = Instantiate(friendPrefab, friendRequestContainer);
        if (newFriend.TryGetComponent<NewUIFriend>(out var uiFriend))
        {
            uiFriend.SetFriend(playFabId);
        }
    }

    public void ClearFriendRequestContainer()
    {
        foreach (Transform child in friendRequestContainer)
        {
            Destroy(child.gameObject);
        }
    }
}