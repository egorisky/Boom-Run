using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using PlayFab;
using PlayFab.ClientModels;
using Newtonsoft.Json;
using UnityEngine.UI;
using TMPro;
using UnityEngine.SceneManagement;
using Photon.Pun;
using System;



public class NewUIDisplayInvites : MonoBehaviour
{

    [SerializeField] private Transform InvitesContainer;
    [SerializeField] private GameObject InvitePrefab;
    public int InviteCount;
    [SerializeField] private TMP_Text inviteCount_text;
    [SerializeField] public GameObject inviteNotifications;


    [System.Serializable]
    public class Invite
    {
        public string RoomId, SenderId;
        public string SenderName;
        public long Timestamp;
    }

    [System.Serializable]
    public class InvitesList
    {
        public List<Invite> Invites;
    }

    

    void Start()
    {
        InvokeRepeating("UpdateInvitesCount", 0f, 3f);
    }

    public void UpdateInvitesCount()
    {
        var request = new GetUserDataRequest
        {
            PlayFabId = PlayFabSettings.staticPlayer.PlayFabId, 
            Keys = new List<string> { "InviteToRoom" }
        };

        PlayFabClientAPI.GetUserData(request, OnGetInviteToRoomCountSuccess, OnGetInviteToRoomCountFailure);
    }

    public void LoadInvites()
    {
        CheckSentInvitesValidity();
        var request = new GetUserDataRequest
        {
            PlayFabId = PlayFabSettings.staticPlayer.PlayFabId,
            Keys = new List<string> { "InviteToRoom" }
        };

        PlayFabClientAPI.GetUserData(request, OnGetInvitesSuccess, OnGetInvitesFailure);
    }

private void OnGetInvitesSuccess(GetUserDataResult result)
{
    if (result.Data != null && result.Data.ContainsKey("InviteToRoom"))
    {
        string invitesData = result.Data["InviteToRoom"].Value;
        if (!string.IsNullOrEmpty(invitesData))
        {
            InvitesList invitesList = JsonUtility.FromJson<InvitesList>(invitesData);

            List<Invite> validInvites = new List<Invite>();
            foreach (Invite invite in invitesList.Invites)
            {
                if (IsInviteValid(invite.Timestamp))
                {
                    validInvites.Add(invite);
                }
                else
                {
                    Debug.Log("Expired invite removed, SenderId: " + invite.SenderId);
                    ClearMasterIDFromSentInvites(invite.SenderId);
                }
            }

            string updatedInvitesData = JsonUtility.ToJson(new InvitesList { Invites = validInvites });

            var updateDataRequest = new UpdateUserDataRequest
            {
                Data = new Dictionary<string, string>
                {
                    { "InviteToRoom", updatedInvitesData }
                }
            };

            PlayFabClientAPI.UpdateUserData(updateDataRequest, (updateResult) =>
            {
                Debug.Log("Successfully updated invites!");
            }, (error) =>
            {
                Debug.LogError("Failed to update invites: " + error.GenerateErrorReport());
            });

            foreach (Invite invite in validInvites)
            {
                GameObject inviteObj = Instantiate(InvitePrefab, InvitesContainer);
                NewUIInvite inviteComponent = inviteObj.GetComponent<NewUIInvite>();

                GetUserProfileById(invite.SenderId, (userName) =>
                {
                    inviteComponent.inviterDisplayname.text = userName;
                    inviteComponent.senderName = userName;
                    inviteComponent.roomId = invite.RoomId;
                    inviteComponent.senderId = invite.SenderId;
                    inviteComponent.timestamp = invite.Timestamp;
                });
            }
        }
        else
        {
            Debug.Log("InviteToRoom value is empty.");
        }
    }
    else
    {
        Debug.Log("No invitations found.");
    }
}


    public bool IsInviteValid(long timestamp)
    {
        long currentTimestamp = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        long diff = currentTimestamp - timestamp;
        long fiveMinutesInMilliseconds = 5 * 60 * 1000; 

        return diff <= fiveMinutesInMilliseconds;
    }

    public void ClearMasterIDFromSentInvites(string SenderId)
    {
        string MasterID = PlayFabSettings.staticPlayer.PlayFabId;

        PlayFabClientAPI.ExecuteCloudScript(new ExecuteCloudScriptRequest
        {
            FunctionName = "RemoveExpiredInvite",
            FunctionParameter = new { SenderId = SenderId, ReceiverId = MasterID },
            GeneratePlayStreamEvent = true
        }, result =>
        {
            Debug.Log("Expired invite successfully removed from SentInvites");
        }, error =>
        {
            Debug.LogError("Error removing expired invite: " + error.GenerateErrorReport());
        });
    }


    private void OnGetInviteToRoomCountSuccess(GetUserDataResult result)
    {
        if (result.Data != null && result.Data.ContainsKey("InviteToRoom"))
        {
            string invitesData = result.Data["InviteToRoom"].Value;

            if (!string.IsNullOrEmpty(invitesData))
            {
                string inviteToRoomJson = result.Data["InviteToRoom"].Value;
                InvitesList invitesList = JsonUtility.FromJson<InvitesList>(inviteToRoomJson);
                if (invitesList == null) return;
                InviteCount = invitesList.Invites.Count;
                inviteCount_text.text = InviteCount.ToString();
            }
            else 
            {
                InviteCount = 0;
            }
        }
        else 
        {
            InviteCount = 0;
        }


        if (InviteCount == 0)
        {
            inviteNotifications.SetActive(false);
        } else if (InviteCount > 0)
        {
            inviteNotifications.SetActive(true);
        }

        GetComponent<FriendRequestManager>().UpdateSocialNotificationsCount();
    }

    private void OnGetInviteToRoomCountFailure(PlayFabError error)
    {
        InviteCount = 0;
        Debug.LogError("Error getting Ivnites count: " + error.GenerateErrorReport());
    }


    private void GetUserProfileById(string userId, System.Action<string> callback)
    {
        var request = new GetPlayerProfileRequest
        {
            PlayFabId = userId
        };

        PlayFabClientAPI.GetPlayerProfile(request, (result) =>
        {
            if (result.PlayerProfile != null && !string.IsNullOrEmpty(result.PlayerProfile.DisplayName))
            {
                callback(result.PlayerProfile.DisplayName);
            }
            else
            {
                Debug.LogWarning($"No DisplayName found in profile for User ID: {userId}");
                callback("Unknown User");
            }
        }, (error) =>
        {
            Debug.LogError("Failed to get user profile: " + error.GenerateErrorReport());
            callback("Error");
        });
    }

    private void OnGetInvitesFailure(PlayFabError error)
    {
        Debug.LogError("Failed to get invites: " + error.GenerateErrorReport());
    }

    public void ClearInvitesContainer()
    {
        foreach (Transform child in InvitesContainer)
        {
            Destroy(child.gameObject); 
        }
    }














    public void CheckSentInvitesValidity()
    {
        var request = new ExecuteCloudScriptRequest
        {
            FunctionName = "CheckSentInvitesValidity",
            FunctionParameter = new { SenderId = PlayFabSettings.staticPlayer.PlayFabId },
            GeneratePlayStreamEvent = true
        };

        PlayFabClientAPI.ExecuteCloudScript(request, (result) =>
        {
            Debug.Log("Invite validity check successful: " + result.FunctionResult.ToString());
            CheckAndCleanIDsInSentInvites();
        }, (error) =>
        {
            Debug.LogError("Error checking invite validity: " + error.GenerateErrorReport());
        });
    }

    public void CheckAndCleanIDsInSentInvites()
    {
        var request = new ExecuteCloudScriptRequest
        {
            FunctionName = "CheckAndCleanExpiredInvites",
            FunctionParameter = new { SenderId = PlayFabSettings.staticPlayer.PlayFabId },
            GeneratePlayStreamEvent = true
        };

        PlayFabClientAPI.ExecuteCloudScript(request, (result) =>
        {
            Debug.Log("Invite expiration check completed: " + result.FunctionResult.ToString());
        
        }, (error) =>
        {
            Debug.LogError("Error checking invite expiration: " + error.GenerateErrorReport());
        });
    }




















    public void ClearSentInvites()
    {
        var getDataRequest = new GetUserDataRequest
        {
            PlayFabId = PlayFabSettings.staticPlayer.PlayFabId,
            Keys = new List<string> { "SentInvites" }
        };

        PlayFabClientAPI.GetUserData(getDataRequest, (getDataResult) =>
        {
            if (getDataResult.Data != null && getDataResult.Data.ContainsKey("SentInvites"))
            {
                string existingInvites = getDataResult.Data["SentInvites"].Value;
                List<string> sentInviteIds = new List<string>(existingInvites.Split(','));

                ClearInvitesFromReceivers(sentInviteIds);
            }
            else
            {
                UpdateSentInvites(string.Empty);
            }
        }, (error) =>
        {
            Debug.LogError("Failed to get sent invites: " + error.GenerateErrorReport());
        });
    }

    private void ClearInvitesFromReceivers(List<string> receiverIds)
    {
        var requestParams = new Dictionary<string, object>
        {
            { "ReceiverIds", receiverIds },
            { "RoomId", PhotonNetwork.CurrentRoom.Name },
            { "SenderName", PlayerPrefs.GetString("UserName") }
        };

        var cloudScriptRequest = new ExecuteCloudScriptRequest
        {
            FunctionName = "ClearInvites",
            FunctionParameter = requestParams,
            GeneratePlayStreamEvent = true
        };

        PlayFabClientAPI.ExecuteCloudScript(cloudScriptRequest, (cloudScriptResult) =>
        {
            Debug.Log("Successfully cleared invites from receivers.");
            UpdateSentInvites(string.Empty);
        }, (error) =>
        {
            Debug.LogError("Failed to clear invites from receivers: " + error.GenerateErrorReport());
        });
    }

    private void UpdateSentInvites(string newSentInvites)
    {
        var updateDataRequest = new UpdateUserDataRequest
        {
            Data = new Dictionary<string, string>
            {
                { "SentInvites", newSentInvites }
            }
        };

        PlayFabClientAPI.UpdateUserData(updateDataRequest, (result) =>
        {
            Debug.Log("Sent invites cleared successfully.");
        }, (error) =>
        {
            Debug.LogError("Failed to clear sent invites: " + error.GenerateErrorReport());
        });
    }

}
