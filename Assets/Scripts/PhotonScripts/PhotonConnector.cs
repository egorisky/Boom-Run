using UnityEngine;
using System;
using Photon.Pun;
using Photon.Realtime;
using UnityEngine.SceneManagement;
using TMPro;

public class PhotonConnector : MonoBehaviourPunCallbacks
{
    [SerializeField] private string nickName;
    public static Action GetPhotonFriends = delegate { };
    public static Action OnLobbyJoined = delegate { };

    public static bool multiplayerGame;
    private bool isPaused = false;
    public string previousRoomName;
    [SerializeField] private TMP_Text roomName_text;
    public NewUIDisplayInvites _NewUIDisplayInvites;

    private void Awake()
    {
        nickName = PlayerPrefs.GetString("UserName");  
        Debug.Log("You have connected to the game as: " + nickName);
    }


    private void Start()
    {
        if (PhotonNetwork.IsConnectedAndReady || PhotonNetwork.IsConnected) return;
        ConnectToPhoton();
    }


    private void ConnectToPhoton()
    {
        Debug.Log($"Connect to Photon as {nickName}");
        PhotonNetwork.AuthValues = new AuthenticationValues(nickName);
        PhotonNetwork.AutomaticallySyncScene = true;
        PhotonNetwork.NickName = nickName;
        PhotonNetwork.ConnectUsingSettings();
    }


    public override void OnConnectedToMaster()
    {
        Debug.Log("You have connected to the Photon Master Server");
        if (!PhotonNetwork.InLobby)
        {
            PhotonNetwork.JoinLobby();
        }
    }


    public override void OnJoinedLobby()
    {
        Debug.Log("You have connected to a Photon Lobby");
        Debug.Log("Invoking get Playfab friends");
        GetPhotonFriends?.Invoke();

        if (PlayerPrefs.GetString("ConnectToMyFriendRoom_new") == "")
        {
            CreatePhotonRoom();
        }
        else 
        {
            PhotonNetwork.JoinRoom(PlayerPrefs.GetString("ConnectToMyFriendRoom_new"));
            PlayerPrefs.SetString("ConnectToMyFriendRoom_new", "");
        }
        OnLobbyJoined?.Invoke();
    }


    private void CreatePhotonRoom()
    {
        RoomOptions roomOptions = new RoomOptions();
        roomOptions.MaxPlayers = 5;
        roomOptions.EmptyRoomTtl = 30000; // Keep the room open for 30 seconds after the last player leaves
        PhotonNetwork.CreateRoom(null, roomOptions, null);
    }


    public override void OnJoinedRoom()
    {
        Debug.Log("My room name: " + PhotonNetwork.CurrentRoom.Name);   
        previousRoomName = PhotonNetwork.CurrentRoom.Name; // Save the room name
        UpdateUI();
    }


    public override void OnPlayerEnteredRoom(Photon.Realtime.Player newPlayer)
    {
        UpdateUI();
    }


    public override void OnPlayerLeftRoom(Photon.Realtime.Player otherPlayer)
    {
        _NewUIDisplayInvites.ClearSentInvites();
        UpdateUI();
    }


    private void UpdateUI()
    {
        int playerCount = PhotonNetwork.PlayerList.Length;

        if (playerCount > 1)
        {
            multiplayerGame = true;
            Debug.Log("Multiplayer Game!");
        }
        else
        {
            multiplayerGame = false;
        }
    }

    public void PhotonDisconnect()
    {
        PlayerPrefs.SetInt("positionID", 0);
        _NewUIDisplayInvites.ClearSentInvites();
        PhotonNetwork.Disconnect();
    }


    public override void OnDisconnected(DisconnectCause cause)
    {
        Debug.Log("Disconnected from Photon: " + cause);
        // Transition to Loading scene when the connection is lost
        SceneManager.LoadScene("Loading");
    }
}