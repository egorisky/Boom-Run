// using System;
// using System.Collections.Generic;
// using UnityEngine;
// using PlayFab;
// using PlayFab.ClientModels;

// public class UIDisplayRequests : MonoBehaviour
// {
//     [SerializeField] private Transform friendContainer;
//     [SerializeField] private UIFriendRequest uiFriendRequestPrefab;

//     private void Awake()
//     {
//         FriendRequestController.OnFriendRequestReceived += UpdateFriendRequests;

//         // Load friend requests from PlayFab when the game starts
//         PlayFabClientAPI.GetUserData(new GetUserDataRequest()
//         {
//             Keys = new List<string>() { "FriendRequests" }
//         }, result =>
//         {
//             if (result.Data.TryGetValue("FriendRequests", out UserDataRecord record))
//             {
//                 // Parse friend requests data and display them
//                 string friendRequestsString = record.Value;
//                 string[] friendNames = friendRequestsString.Split(',');
//                 if (friendNames.Length > 0)
//                 {
//                     foreach (var friendName in friendNames)
//                     {
//                         Debug.Log("Friend Name: " + friendName);
//                         Debug.Log("Friends Requests Number: " + friendNames.Length);
//                     }
//                     DisplayFriendRequests(friendNames);
//                 }
//                 else
//                 {
//                     Debug.Log("No friend requests found.");
//                 }
//             }
//         }, error => Debug.LogError("Failed to load friend requests from PlayFab: " + error.GenerateErrorReport()));

//         // Send pending friend requests
//         FriendRequestController.Instance.SendPendingFriendRequests();
//     }

//     private void Start()
//     {
//         // Subscribe to the event to update UI when new friend requests are received
//         FriendRequestController.OnFriendRequestReceived += UpdateFriendRequests;

//         // Check for pending friend requests when the game starts
//         if (PlayFabClientAPI.IsClientLoggedIn())
//         {
//             FriendRequestController.Instance.ProcessPendingFriendRequests();
//         }
//     }
//     private void OnDestroy()
//     {
//         // Unsubscribe from the event when the object is destroyed
//         FriendRequestController.OnFriendRequestReceived -= UpdateFriendRequests;
//     }
    
//     private void UpdateFriendRequests(string sender)
//     {
//         // Add the new friend request to the UI
//         // Instantiate and display the new friend request
//         UIFriendRequest friendRequest = Instantiate(uiFriendRequestPrefab, friendContainer);
//         friendRequest.Initialize(sender, ""); // Pass an empty message for now, adjust as needed
//     }

//     public void DisplayFriendRequests(string[] friendNames)
//     {
//         // Instantiate and display friend requests
//         foreach (var friendName in friendNames)
//         {
//             // Instantiate and display friend requests
//             UIFriendRequest friendRequest = Instantiate(uiFriendRequestPrefab, friendContainer);
//             friendRequest.Initialize(friendName, ""); // Pass an empty message for now, adjust as needed
//         }
//     }
// }
