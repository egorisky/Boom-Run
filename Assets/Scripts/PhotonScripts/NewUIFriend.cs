using UnityEngine;
using TMPro;
using PlayFab;
using PlayFab.ClientModels;
using UnityEngine.UI;
using System.Collections.Generic;
using System.Collections;
using Photon.Chat;
using Photon.Pun;
using System.Linq;
using System;

public class NewUIFriend : MonoBehaviour
{
    [SerializeField] private TMP_Text friendNameText; 
    [SerializeField] private Button inviteButton; 
    public string friendId;
    private void Awake()
    {
        // When creating the UI, check if it's possible to send an invitation to this friend
        CheckIfInviteCanBeSent();
        RemoveExpiredFreezeSentInvites();
    }
    public void SetFriend(string playFabId)
    {
        friendId = playFabId;

        friendNameText.text = "";

        GetFriendDisplayName(playFabId);
    }

    private void GetFriendDisplayName(string playFabId)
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
            friendNameText.text = "Unknown Friend";
        }
    }

    private void OnGetAccountInfoFailure(PlayFabError error)
    {
        Debug.LogError("Error getting friend info: " + error.GenerateErrorReport());
        friendNameText.text = "Unknown Friend";
    }




    public void InvitationSending()
    {
        var request = new GetAccountInfoRequest();

        PlayFabClientAPI.GetAccountInfo(request, OnGetAccountInfoSuccessMy, OnGetAccountInfoFailure);
    }

    private void OnGetAccountInfoSuccessMy(GetAccountInfoResult result)
    {
        if (result.AccountInfo != null && result.AccountInfo.TitleInfo != null)
        {
            string senderName = result.AccountInfo.TitleInfo.DisplayName; 
            CheckIfThisPlayerSentInvite(result.AccountInfo.PlayFabId, friendId, senderName);
        }
        else
        {
            Debug.LogError("Failed to get account info: TitleInfo is null");
        }
    }



    public void ButtonFalseInteractable()
    {
        inviteButton.interactable = false;
    }



private void CheckIfInviteCanBeSent()
{
    var request = new GetAccountInfoRequest();

    PlayFabClientAPI.GetAccountInfo(request, (result) =>
    {
        if (result.AccountInfo != null && result.AccountInfo.PlayFabId != null)
        {
            var getDataRequest = new GetUserDataRequest
            {
                PlayFabId = result.AccountInfo.PlayFabId,
                Keys = new List<string> { "SentInvites" }
            };

            PlayFabClientAPI.GetUserData(getDataRequest, (getDataResult) =>
            {
                if (getDataResult.Data != null && getDataResult.Data.ContainsKey("SentInvites"))
                {
                    string existingInvites = getDataResult.Data["SentInvites"].Value;
                    List<string> sentInvites = new List<string>(existingInvites.Split(',')); // Split using commas

                    long currentTime = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(); // Get current time in milliseconds
                    long expirationTime = 5 * 60 * 1000; // 5 minutes in milliseconds

                    bool hasSentInvite = sentInvites.Any(invite => invite.StartsWith(friendId));
                    bool isFrozen = sentInvites.Any(invite => 
                    {
                        if (invite.StartsWith(friendId) && invite.Contains("-freeze-"))
                        {
                            string[] parts = invite.Split('-');
                            if (parts.Length >= 3 && long.TryParse(parts[2], out long freezeTimestamp))
                            {
                                return (currentTime - freezeTimestamp) < expirationTime; // Check if still within 5 minutes
                            }
                        }
                        return false;
                    });

                    if (isFrozen)
                    {
                        Debug.Log("The player is not interested in playing with you.");
                        inviteButton.interactable = false;
                        return; // Do not send the invitation if it is frozen
                    }

                    if (hasSentInvite)
                    {
                        // If an invite exists (whether declined or not), disable the button
                        Debug.Log("An invite has already been sent to this player, disabling invite button.");
                        inviteButton.interactable = false;
                    }
                    else
                    {
                        // If no invite exists, enable the button
                        Debug.Log("No invite has been sent to this player yet, enabling invite button.");
                        inviteButton.interactable = true;
                    }
                }
                else
                {
                    // If no SentInvites data was found, an invitation can be sent, and the button will be enabled
                    inviteButton.interactable = true;
                    Debug.Log("No previous invites found, enabling invite button.");
                }

            }, (error) =>
            {
                Debug.LogError("Failed to get sent invites: " + error.GenerateErrorReport());
            });
        }
    }, OnGetAccountInfoFailure);
}


    private void RemoveExpiredFreezeSentInvites()
    {
        var requestParams = new Dictionary<string, object>
        {
            { "PlayFabId", PlayFabSettings.staticPlayer.PlayFabId } 
        };

        var cloudScriptRequest = new ExecuteCloudScriptRequest
        {
            FunctionName = "RemoveExpiredFreezeSentInvites",
            FunctionParameter = requestParams,
            GeneratePlayStreamEvent = false 
        };

        PlayFabClientAPI.ExecuteCloudScript(cloudScriptRequest, (cloudScriptResult) =>
        {
            Debug.Log("Cleanup success: " + cloudScriptResult.FunctionResult);
        }, (error) =>
        {
            Debug.LogError("Error cleaning up freeze invites: " + error.GenerateErrorReport());
        });
    }







    private void CheckIfThisPlayerSentInvite(string senderId, string friendId, string senderName)
    {
        var getDataRequest = new GetUserDataRequest
        {
            PlayFabId = senderId,
            Keys = new List<string> { "InviteToRoom" }
        };

        PlayFabClientAPI.GetUserData(getDataRequest, (getDataResult) =>
        {
            if (getDataResult.Data != null && getDataResult.Data.ContainsKey("InviteToRoom"))
            {
                string existingInvites = getDataResult.Data["InviteToRoom"].Value;
                var invitesList = JsonUtility.FromJson<InviteList>(existingInvites); 

                bool hasReceivedInvite = invitesList.Invites.Any(invite => invite.SenderId == friendId); 
                var existingInvite = invitesList.Invites.FirstOrDefault(invite => invite.SenderId == friendId); 

                if (hasReceivedInvite)
                {
                    Debug.Log($"The player {senderName} has already sent an invite to {friendId}. Automatically accepting the invite.");
                    Debug.Log($"The RoomId for the existing invite is: {existingInvite.RoomId}"); // Displays the RoomId of the invitation
                    PlayerPrefs.SetString("ConnectToMyFriendRoom_new", existingInvite.RoomId.ToString()); 
                    StartCoroutine(SwitchToFriendRoom(existingInvite.RoomId.ToString()));
                }
                else
                {
                    CheckSentInvites(senderId, friendId, senderName);
                }
            }
            else
            {
                SendInvitation(senderId, friendId);
                Debug.Log("No existing invite in InviteToRoom.");
            }
        }, (error) =>
        {
            Debug.LogError("Failed to get invite data: " + error.GenerateErrorReport());
        });
    }



    [System.Serializable]
    public class InviteList
    {
        public List<InviteData> Invites;
    }

    [System.Serializable]
    public class InviteData
    {
        public string RoomId;
        public string SenderId;
        public long Timestamp;
    }




    IEnumerator SwitchToFriendRoom(string playerRoomID)
    {
        PhotonNetwork.LeaveRoom();
        PhotonNetwork.DestroyAll(); 

        while (PhotonNetwork.InRoom)
            yield return null;

        JoinFriendRoom(playerRoomID);
    }

    private void JoinFriendRoom(string playerRoomID)
    {
        PhotonNetwork.JoinRoom(playerRoomID);
    }




    private void CheckSentInvites(string senderId, string friendId, string senderName)
    {
        var getDataRequest = new GetUserDataRequest
        {
            PlayFabId = senderId,
            Keys = new List<string> { "SentInvites" }
        };

        PlayFabClientAPI.GetUserData(getDataRequest, (getDataResult) =>
        {
            if (getDataResult.Data != null && getDataResult.Data.ContainsKey("SentInvites"))
            {
                string existingInvites = getDataResult.Data["SentInvites"].Value;
                List<string> sentInvites = new List<string>(existingInvites.Split(',')); 


                bool hasSentInvite = sentInvites.Any(invite => invite.StartsWith(friendId));
                if (hasSentInvite)
                {
                    inviteButton.interactable = false;
                }
                bool isFrozen = sentInvites.Any(invite => invite.StartsWith(friendId) && invite.EndsWith("-freeze"));
                if (isFrozen)
                {
                    Debug.Log("The player is not interested in playing with you.");
                    return;
                }
            }

            SendInvitation(senderId, friendId);
        }, (error) =>
        {
            Debug.LogError("Failed to get sent invites: " + error.GenerateErrorReport());
        });
    }


    private void SendInvitation(string senderId, string friendId)
    {
        // Parameters for the invitation to be sent to Cloud Script
        var requestParams = new Dictionary<string, object>
        {
            { "ReceiverId", friendId }, // PlayFabId of the player receiving the invitation
            { "RoomId", PhotonNetwork.CurrentRoom.Name }, // Photon room identifier
            { "SenderId", senderId } // Sender player ID
        };

        var cloudScriptRequest = new ExecuteCloudScriptRequest
        {
            FunctionName = "SaveGameInvite", // Name of the function in Cloud Script
            FunctionParameter = requestParams, // Parameters for the function
            GeneratePlayStreamEvent = true // Create a PlayStream event
        };

        PlayFabClientAPI.ExecuteCloudScript(cloudScriptRequest, (cloudScriptResult) =>
        {
            OnCloudScriptSuccess(cloudScriptResult);
            
            // After sending the invitation, save the invited friend's ID in the sender's Player Data
            AddFriendToSentInvites(PlayFabSettings.staticPlayer.PlayFabId, friendId); // Save the invited friend in Player Data
        }, OnCloudScriptFailure);
    }


    private void AddFriendToSentInvites(string senderId, string friendId)
    {
        // First, retrieve the list of friends who have already received an invitation
        var getDataRequest = new GetUserDataRequest
        {
            PlayFabId = senderId,
            Keys = new List<string> { "SentInvites" } // Data key where the invitation list is stored
        };

        PlayFabClientAPI.GetUserData(getDataRequest, (getDataResult) =>
        {
            List<string> sentInvites = new List<string>();

            if (getDataResult.Data != null && getDataResult.Data.ContainsKey("SentInvites"))
            {
                // If there is an existing invitation list, restore it from the string format
                string existingInvites = getDataResult.Data["SentInvites"].Value;
                sentInvites = new List<string>(existingInvites.Split(',')); // Split the list using commas
            }

            // Normalize friendId to check if it already exists in the list, without the suffix
            string normalizedFriendId = friendId.EndsWith("-1") ? friendId.Substring(0, friendId.Length - 2) : friendId;

            // Add the new friend to the list if they're not already there
            bool alreadyExists = sentInvites.Any(invite => invite.StartsWith(normalizedFriendId)); // בדיקה עם התחלה של ה-ID
            if (!alreadyExists)
            {
                sentInvites.Add(friendId); // Add the original ID
            }

            // Convert the list to a new string with commas as separators
            string updatedInvites = string.Join(",", sentInvites);

            // Save the updated list in the sender's Player Data
            var updateDataRequest = new UpdateUserDataRequest
            {
                Data = new Dictionary<string, string>
                {
                    { "SentInvites", updatedInvites } // Update the invitation list
                }
            };

            PlayFabClientAPI.UpdateUserData(updateDataRequest, (updateDataResult) =>
            {
                Debug.Log("Sent invites updated successfully.");
            }, (error) =>
            {
                Debug.LogError("Failed to update sent invites: " + error.GenerateErrorReport());
            });
        }, (error) =>
        {
            Debug.LogError("Failed to get sent invites: " + error.GenerateErrorReport());
        });
    }


    private void OnCloudScriptSuccess(ExecuteCloudScriptResult result)
    {
        Debug.Log("Invitation sent successfully!");
    }

    private void OnCloudScriptFailure(PlayFabError error)
    {
        Debug.LogError("Error sending invitation: " + error.GenerateErrorReport());
    }


    public void RemoveFriend()
    {
        Debug.Log("Starting friend removal process...");
        
        PlayFabClientAPI.ExecuteCloudScript(new ExecuteCloudScriptRequest
        {
            FunctionName = "clearSentInvites",
            GeneratePlayStreamEvent = true
        },
        result =>
        {
            var resultMessage = result.FunctionResult != null ? result.FunctionResult.ToString() : "No response";
            Debug.Log("Invites cleared: " + resultMessage);

            if (string.IsNullOrEmpty(friendId))
            {
                Debug.LogError("Friend ID is null or empty, cannot proceed with removal.");
                return;
            }

            Debug.Log("Removing friend with ID: " + friendId);

            PlayFabClientAPI.RemoveFriend(new RemoveFriendRequest
            {
                FriendPlayFabId = friendId
            }, 
            OnRemoveFriendSuccess, 
            OnRemoveFriendFailure);
        },
        error =>
        {
            Debug.LogError("Error clearing invites: " + error.ErrorMessage);
            Debug.LogError("Details: " + error.GenerateErrorReport());
        });
    }


    private void OnRemoveFriendSuccess(RemoveFriendResult result)
    {
        AboutPlayer aboutPlayer = FindObjectOfType<AboutPlayer>();

        if (aboutPlayer != null)
        {
            aboutPlayer.CheckIfPlayerIsFriend(friendId);
            StartCoroutine(DestroyAfterFrame());
        }
        else
        {
            Destroy(gameObject);
        }
    }

    private IEnumerator DestroyAfterFrame()
    {
        yield return new WaitForEndOfFrame(); 
        Destroy(gameObject);
    }


    private void OnRemoveFriendFailure(PlayFabError error)
    {
        Debug.LogError("Error removing friend: " + error.GenerateErrorReport());
    }
}
