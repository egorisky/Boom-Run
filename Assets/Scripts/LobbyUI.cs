using UnityEngine;
using UnityEngine.SceneManagement;
using TMPro;
using Photon.Pun;
using Photon.Realtime;
using System.Text;
using System.Collections.Generic;
using UnityEngine.UI;
using System;

using PlayFab;
using PlayFab.ClientModels; // אנו משתמשים ב-ClientModels כדי לקרוא ל-CloudScript
using Newtonsoft.Json;


public class LobbyUI : MonoBehaviourPunCallbacks
{
    public static bool connectionProblems;

    public GameObject connectionProblemsMessage, FriendFrame, socialButtonWorldSpace;

    public  Toggle toggleFriends;
    public  Toggle toggleInvites;
    public TMP_Text SocialFrameTitle_Text, invitesCount_Text;
    public GameObject friendsSearchInputField, friendsContent, InvitesContent;
    public FriendRequestManager _FriendRequestManager;
    public NewUIDisplayInvites _NewUIDisplayInvites;
    
    void Start()
    {
        string getUserName = PlayerPrefs.GetString("UserName");

        // Set the player's name as a custom property in Photon
        PhotonNetwork.LocalPlayer.NickName = PlayerPrefs.GetString("UserName");
        
        // Add listeners to each toggle to detect changes
        toggleFriends.onValueChanged.AddListener(delegate { OnToggleValueChanged(toggleFriends); });
        toggleInvites.onValueChanged.AddListener(delegate { OnToggleValueChanged(toggleInvites); });
        SocialFrameTitle_Text.text = "Friends";

        if (connectionProblems)
        {
            connectionProblemsMessage.SetActive(true);
        }
        else
        {
            connectionProblemsMessage.SetActive(false);
        }
    }


    private void Update()
    {
        if (PhotonConnector.multiplayerGame)
        {
            socialButtonWorldSpace.SetActive(false);
        }
        else
        {
            socialButtonWorldSpace.SetActive(true);
        }
    }

    public void Disconnect()
    {
        PhotonNetwork.Disconnect();
        SceneManager.LoadScene("Home");
    }

    public override void OnDisconnected(DisconnectCause cause)
    {
        Debug.Log("Disconnected from server: " + cause.ToString());
    }

    // public static void Play()
    // {
    //     SceneManager.LoadScene("WaitingRoom");
    // }

    public static void EditProfile()
    {
        SceneManager.LoadScene("EditProfile");
    }

    public void DisplayNone()
    {
        connectionProblemsMessage.SetActive(false);
    }

    public void socialFrameActivate()
    {
        FriendFrame.SetActive(true);
    }
    public void socialFrameDeActivate()
    {
        FriendFrame.SetActive(false);
        _FriendRequestManager.ClearFriendRequestContainer();
        _NewUIDisplayInvites.ClearInvitesContainer();

    }

    private void OnToggleValueChanged(Toggle toggle)
    {
        if (toggle.isOn)
        {
            toggle.interactable = false;

            if (toggle == toggleFriends && _NewUIDisplayInvites.InviteCount > 0)
            {
                _NewUIDisplayInvites.inviteNotifications.SetActive(true);
            }
            if (toggle == toggleFriends && _NewUIDisplayInvites.InviteCount < 0)
            {
                _NewUIDisplayInvites.inviteNotifications.SetActive(false);
            }
            // If any toggle is turned on, turn off the other toggles
            if (toggle == toggleFriends)
            {
                friendsSearchInputField.SetActive(true);
                SocialFrameTitle_Text.text = "Friends";
                toggleInvites.isOn = false;
                friendsContent.SetActive(true);
                InvitesContent.SetActive(false);
            }
            else if (toggle == toggleInvites)
            {
                SocialFrameTitle_Text.text = "Games";
                toggleFriends.isOn = false;
                friendsContent.SetActive(false);
                _NewUIDisplayInvites.inviteNotifications.SetActive(false);
                InvitesContent.SetActive(true);
            }

            if (toggle != toggleFriends)
            {
                friendsSearchInputField.SetActive(false);
            }
        }
        else
        {
            toggle.interactable = true;
        }
    }


}
