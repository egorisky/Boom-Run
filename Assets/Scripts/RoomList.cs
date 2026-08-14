using System.Collections.Generic;
using UnityEngine;
using Photon.Pun;
using Photon.Realtime;

public class RoomList : MonoBehaviourPunCallbacks
{
    private List<RoomInfo> rooms = new List<RoomInfo>();

    // private void Start()
    // {
    //     PhotonNetwork.ConnectUsingSettings(); // connect to Photon server using the settings in the PhotonServerSettings asset
    // }

    // public override void OnConnectedToMaster()
    // {
    //     PhotonNetwork.JoinLobby(); // join the default lobby on the Photon server
    // }

    public override void OnRoomListUpdate(List<RoomInfo> roomList)
    {
        foreach (RoomInfo room in roomList)
        {
            if (room.IsOpen && room.IsVisible) // check if the room is open and visible to other players
            {
                if (!rooms.Contains(room))
                {
                    rooms.Add(room); // add the room to the list if it's not already in it
                }
                else if (room.RemovedFromList)
                {
                    rooms.Remove(room); // remove the room from the list if it's no longer available
                }
            }
        }

        foreach (RoomInfo room in rooms)
        {
            Debug.Log(room.Name + " (" + room.PlayerCount + "/" + room.MaxPlayers + ")"); // display the name and number of players in each active room
        }
    }
}
