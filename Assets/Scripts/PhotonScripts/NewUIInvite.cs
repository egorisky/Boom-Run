using UnityEngine;
using TMPro;
using PlayFab;
using PlayFab.ClientModels;
using UnityEngine.UI;
using System.Collections.Generic;
using System.Collections;
using Photon.Pun;

public class NewUIInvite : MonoBehaviour
{
    public TMP_Text inviterDisplayname;
    [SerializeField] public string roomId, senderName, senderId; 
    public long timestamp;


    public void OnInviteAccept()
    {
        if (!FindObjectOfType<NewUIDisplayInvites>().IsInviteValid(timestamp))
        {
            Debug.Log("The invitation has expired, you cannot join the room.");
            OnInviteDecline();
            return;
        }

        PlayerPrefs.SetString("ConnectToMyFriendRoom_new", roomId); 
        StartCoroutine(SwitchToFriendRoom());
    }

    IEnumerator SwitchToFriendRoom()
    {
        PhotonNetwork.LeaveRoom();
        PhotonNetwork.DestroyAll(); 

        while (PhotonNetwork.InRoom)
            yield return null;

        JoinFriendRoom();
    }

    private void JoinFriendRoom()
    {
        PhotonNetwork.JoinRoom(roomId);
        GetPlayerIdByDisplayName();
    }

    private void OnJoinedRoom()
    {
        Debug.Log("Joined friend's room: " + roomId);
    }

    private void OnJoinRoomFailed(short returnCode, string message)
    {
        Debug.LogError("Failed to join room: " + message);
    }

    private void Awake()
    {
        senderName = inviterDisplayname.text;    
        PhotonNetwork.AddCallbackTarget(this);
    }

    private void OnDestroy()
    {
        PhotonNetwork.RemoveCallbackTarget(this);
    }

    public void OnInviteDecline()
    {
        GetPlayerIdByDisplayName();
    }

    public void GetPlayerIdByDisplayName()
    {
        var request = new GetAccountInfoRequest
        {
            TitleDisplayName = senderName 
        };

        PlayFabClientAPI.GetAccountInfo(request, OnGetAccountInfoSuccess, OnGetAccountInfoFailure);
    }

    public void OnGetAccountInfoSuccess(GetAccountInfoResult result)
    {
        var requestParams = new Dictionary<string, object>
        {
            { "RoomId", roomId }, 
            { "SenderId", result.AccountInfo.PlayFabId }, 
            { "ReceiverId", PlayFabSettings.staticPlayer.PlayFabId } 
        };

        var cloudScriptRequest = new ExecuteCloudScriptRequest
        {
            FunctionName = "DeclineGameInvite", 
            FunctionParameter = requestParams,
            GeneratePlayStreamEvent = true
        };

        PlayFabClientAPI.ExecuteCloudScript(cloudScriptRequest, OnCloudScriptSuccess, OnCloudScriptFailure);

        Destroy(gameObject);
    }

    private void OnGetAccountInfoFailure(PlayFabError error)
    {
        Debug.LogError("Error getting player info: " + error.GenerateErrorReport());
    }

    private void OnCloudScriptSuccess(ExecuteCloudScriptResult result)
    {
        Debug.Log("Invite successfully declined and removed from sender's data.");
    }

    private void OnCloudScriptFailure(PlayFabError error)
    {
        Debug.LogError("Failed to decline invite: " + error.GenerateErrorReport());
    }


}
