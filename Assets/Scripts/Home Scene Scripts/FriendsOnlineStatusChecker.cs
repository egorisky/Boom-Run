using System.Collections.Generic;
using UnityEngine;
using Photon.Realtime;

public class FriendsOnlineStatusChecker : MonoBehaviour, IMatchmakingCallbacks
{
    private LoadBalancingClient loadBalancingClient;

    private void Start()
    {
        // הגדרת הלקוח
        loadBalancingClient = new LoadBalancingClient();
        loadBalancingClient.AddCallbackTarget(this);

        bool connected = loadBalancingClient.ConnectUsingSettings(new AppSettings 
        { 
            AppIdRealtime = "96654b76-72e6-47e3-b9ee-848117cf9c8f", 
        });

        if (!connected)
        {
            Debug.LogError("Failed to connect to Photon server.");
        }
    }

    private void Update()
    {
        // עדכון בזמן אמת
        if (loadBalancingClient != null)
        {
            loadBalancingClient.Service();

            // בדיקת סטטוס רק לאחר שהחיבור פעיל
            if (loadBalancingClient.IsConnected && Input.GetKeyDown(KeyCode.Space)) // לדוגמה
            {
                string[] playerUsernames = { "NPC37", "coolmen", "NPC20" };
                CheckPlayerStatus(playerUsernames);
            }
        }
        else
        {
            Debug.Log("loadBalancingClient is null");
        }
    }

    public void CheckPlayerStatus(string[] playerIds)
    {
        if (loadBalancingClient == null)
        {
            Debug.LogError("LoadBalancingClient is not initialized.");
            return;
        }

        bool requestSent = loadBalancingClient.OpFindFriends(playerIds);
        Debug.Log(requestSent);
        if (!requestSent)
        {
            Debug.LogWarning("Failed to send FindFriends request.");
        }
    }

    public void OnFriendListUpdate(List<FriendInfo> friendList)
    {
        foreach (var friend in friendList)
        {
            Debug.Log($"Friend {friend.UserId} is {(friend.IsOnline ? "Online" : "Offline")}.");
            if (friend.IsInRoom)
            {
                Debug.Log($"{friend.UserId} is in room: {friend.Room}");
            }
        }
    }

    private void OnDestroy()
    {
        if (loadBalancingClient != null)
        {
            loadBalancingClient.RemoveCallbackTarget(this);
            loadBalancingClient.Disconnect();
        }
    }

    // פונקציות ריקות למימוש IMatchmakingCallbacks
    public void OnCreatedRoom() { }
    public void OnCreateRoomFailed(short returnCode, string message) { }
    public void OnJoinedRoom() { }
    public void OnJoinRoomFailed(short returnCode, string message) { }
    public void OnJoinRandomFailed(short returnCode, string message) { }
    public void OnLeftRoom() { }
}
