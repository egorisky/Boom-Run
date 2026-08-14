using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using Photon.Pun;
using Photon.Realtime;
using TMPro;

public class FinishRoomManager : MonoBehaviourPunCallbacks
{
    public GameObject crownObject;

    private void Start()
    {
        // Connect to Photon server
        PhotonNetwork.ConnectUsingSettings();
    }

    public override void OnConnectedToMaster()
    {
        // Join or create a room
        PhotonNetwork.JoinOrCreateRoom("FinishRoom", new RoomOptions { MaxPlayers = 3 }, TypedLobby.Default);
    }

    public override void OnJoinedRoom()
    {
        // Check if this player got first place
        if (PhotonNetwork.IsMasterClient)
        {
            int firstPlacePlayerId = DetermineFirstPlacePlayer();
            if (firstPlacePlayerId == PhotonNetwork.LocalPlayer.ActorNumber)
            {
                // Activate the Crown object for the first place player
                crownObject.SetActive(true);
            }
        }
    }

    private int DetermineFirstPlacePlayer()
    {
        // You need to implement your own logic to determine the first place player
        // This can be based on scores, completion time, or any other game-specific criteria

        // Here's a simple example assuming the player finish places are stored in PlayerPrefs
        return PlayerPrefs.GetInt("playerFinishPlace");
    }
}
