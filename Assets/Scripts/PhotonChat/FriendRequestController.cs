// using System;
// using System.Collections.Generic;
// using UnityEngine;
// using PlayFab;
// using PlayFab.ClientModels;
// using System.Linq; // Import LINQ for easier list manipulation

// public class FriendRequestController : MonoBehaviour
// {
//     public static Action<List<string>> OnFriendRequestsUpdated = delegate { };
//     public static Action<string, string> OnFriendInviteReceived = delegate { };
//     public static Action<string> OnFriendRequestReceived = delegate { };

//     [SerializeField] private List<string> friendRequests; // Change type to store sender's name
//     private List<string> pendingRequests; // Store pending friend requests
//     public static FriendRequestController Instance { get; private set; }

//     private void Awake()
//     {
//         if (Instance == null)
//         {
//             Instance = this;
//         }
//         else
//         {
//             Destroy(gameObject);
//         }

//         friendRequests = new List<string>();
//         pendingRequests = new List<string>(); // Initialize pending requests

//         // Load friend requests from PlayFab when the game starts
//         PlayFabClientAPI.LoginWithCustomID(new LoginWithCustomIDRequest { CustomId = SystemInfo.deviceUniqueIdentifier, CreateAccount = false },
//             result => {
//                 LoadFriendRequestsFromPlayFab(result.PlayFabId);
//             },
//             error => {
//                 Debug.LogError("Failed to log in to PlayFab: " + error.GenerateErrorReport());
//             }
//         );
//     }

//     private void LoadFriendRequestsFromPlayFab(string playFabId)
//     {
//         // Request friend requests data from PlayFab
//         PlayFabClientAPI.GetUserData(new GetUserDataRequest()
//         {
//             // Use PlayFabId obtained from the login result
//             PlayFabId = playFabId,
//             Keys = new List<string>() { "FriendRequests" }
//         }, result =>
//         {
//             if (result.Data.TryGetValue("FriendRequests", out UserDataRecord record))
//             {
//                 // Parse friend requests data and update the list
//                 friendRequests = new List<string>(record.Value.Split(',')); // Split the string into list
//                 OnFriendRequestsUpdated?.Invoke(friendRequests);

//                 // Send pending friend requests if any
//                 SendPendingFriendRequests();
//             }
//         }, error => Debug.LogError("Failed to load friend requests from PlayFab: " + error.GenerateErrorReport()));
//     }

//     public void AddFriendRequest(string sender)
//     {
//         // Check if the sender is already in the friend requests list
//         if (!friendRequests.Contains(sender) && !pendingRequests.Contains(sender))
//         {
//             // Add the sender to the pending requests list
//             pendingRequests.Add(sender);
//             UpdateFriendRequestsInPlayFab(); // Update friend requests in PlayFab
//             OnFriendRequestsUpdated?.Invoke(friendRequests);

//             // Invoke the event to notify UI about the new friend request
//             OnFriendRequestReceived?.Invoke(sender);
//         }
//         else
//         {
//             Debug.Log($"Friend request from {sender} already exists.");
//         }
//     }

//     private void UpdateFriendRequestsInPlayFab()
//     {
//         // Convert list to string to store in PlayFab
//         string friendRequestsString = string.Join(",", friendRequests.ToArray());

//         // Update friend requests data in PlayFab
//         PlayFabClientAPI.UpdateUserData(new UpdateUserDataRequest()
//         {
//             Data = new Dictionary<string, string>()
//             {
//                 {"FriendRequests", friendRequestsString }
//             }
//         },
//         result => Debug.Log("Friend requests updated in PlayFab"),
//         error => Debug.LogError("Failed to update friend requests in PlayFab: " + error.GenerateErrorReport()));
//     }


//     public void SendFriendRequest(string recipient)
//     {
//         if (recipient == PlayerPrefs.GetString("UserName"))
//         {
//             Debug.Log("Cannot send friend request to yourself.");
//             return;
//         }

//         // Check if the recipient is logged in
//         if (PlayFabClientAPI.IsClientLoggedIn())
//         {
//             // Send the friend request directly to PlayFab
//             SendFriendRequestToPlayFab(recipient);
//         }
//         else
//         {
//             // Add the friend request to pending requests and update UI
//             pendingRequests.Add(recipient);
//             UpdateFriendRequestsInPlayFab();
//             // Notify UI about the new friend request
//             OnFriendRequestReceived?.Invoke(recipient);
//         }
//     }

//     // Add a method to process pending friend requests when the player logs in
//     public void ProcessPendingFriendRequests()
//     {
//         foreach (string recipient in pendingRequests.ToList())
//         {
//             if (PlayFabClientAPI.IsClientLoggedIn())
//             {
//                 SendFriendRequestToPlayFab(recipient);
//                 pendingRequests.Remove(recipient);
//             }
//         }
//         UpdateFriendRequestsInPlayFab();
//     }

//     public void SendPendingFriendRequests()
//     {
//         foreach (string recipient in pendingRequests)
//         {
//             SendFriendRequestToPlayFab(recipient);
//         }
//         // Clear the pending requests list
//         pendingRequests.Clear();
//         // Update the friend requests in PlayFab
//         UpdateFriendRequestsInPlayFab();
//     }

//     private void SendFriendRequestToPlayFab(string recipient)
//     {
//         // Invoke Cloud Script function to handle friend request
//         var request = new ExecuteCloudScriptRequest
//         {
//             FunctionName = "SendFriendRequest", // Name of your Cloud Script function
//             FunctionParameter = new
//             {
//                 sender = PlayerPrefs.GetString("UserName"),
//                 recipient = recipient
//             }
//         };

//         PlayFabClientAPI.ExecuteCloudScript(request, result =>
//         {
//             // Cloud Script executed successfully
//             Debug.Log("Friend request sent successfully");
//         }, error =>
//         {
//             // Error occurred while executing Cloud Script
//             Debug.LogError("Failed to send friend request: " + error.GenerateErrorReport());
//         });
//     }

//     public void CancelFriendRequest(string sender)
//     {
//         if (pendingRequests.Contains(sender))
//         {
//             pendingRequests.Remove(sender);
//             UpdateFriendRequestsInPlayFab(); // Update friend requests in PlayFab
//             OnFriendRequestsUpdated?.Invoke(friendRequests);
//         }
//     }

//     // Add a method to remove the canceled friend request from the PlayFab database
//     public void RemoveFriendRequestFromPlayFab(string sender)
//     {
//         // Get the current friend requests from PlayFab
//         PlayFabClientAPI.GetUserData(new GetUserDataRequest()
//         {
//             Keys = new List<string>() { "FriendRequests" }
//         }, result =>
//         {
//             if (result.Data.TryGetValue("FriendRequests", out UserDataRecord record))
//             {
//                 // Parse the friend requests string
//                 List<string> currentFriendRequests = new List<string>(record.Value.Split(','));
//                 // Remove the sender from the friend requests list
//                 currentFriendRequests.Remove(sender);
//                 // Convert the updated list back to string
//                 string updatedFriendRequestsString = string.Join(",", currentFriendRequests.ToArray());

//                 UpdateFriendRequestsInPlayFab();
//                 // Update the friend requests data in PlayFab
//                 PlayFabClientAPI.UpdateUserData(new UpdateUserDataRequest()
//                 {
//                     Data = new Dictionary<string, string>()
//                     {
//                         {"FriendRequests", updatedFriendRequestsString }
//                     }
//                 },
//                 updateResult => Debug.Log("Friend requests updated in PlayFab after canceling request"),
//                 updateError => Debug.LogError("Failed to update friend requests in PlayFab after canceling request: " + updateError.GenerateErrorReport()));
//             }
//         }, error => Debug.LogError("Failed to get friend requests data from PlayFab for canceling request: " + error.GenerateErrorReport()));
//     }
// }


// using System;
// using System.Collections.Generic;
// using UnityEngine;

// public class FriendRequestController : MonoBehaviour
// {
//     public static Action<string> OnSendFriendRequest = delegate { };
//     public static Action<string, bool> OnRespondToFriendRequest = delegate { };

//     public static void SendFriendRequest(string recipientId)
//     {
//         OnSendFriendRequest?.Invoke(recipientId);
//     }

//     public static void RespondToFriendRequest(string requesterId, bool accept)
//     {
//         OnRespondToFriendRequest?.Invoke(requesterId, accept);
//     }
// }
