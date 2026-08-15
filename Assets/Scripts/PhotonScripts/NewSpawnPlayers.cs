using Photon.Pun;
using Photon.Realtime;
using UnityEngine;
using System.Collections.Generic;
using System.Linq;
using System.Collections;

[System.Serializable]
public class PlayerInfo
{
    public string playerName;
    public int playerId;
    public bool positionTaken;
}

public class NewSpawnPlayers : MonoBehaviourPunCallbacks
{
    public List<PlayerInfo> playersInRoom = new List<PlayerInfo>();
    private Queue<int> availablePlayerIds = new Queue<int>();
    public override void OnJoinedRoom()
    {
        base.OnJoinedRoom();
        
        if (PhotonNetwork.IsMasterClient)
        {
            Player masterPlayer = PhotonNetwork.MasterClient;
            int assignedPlayerId = 1;
            PlayerPrefs.SetInt("positionID", 1);

            PlayerInfo masterPlayerInfo = new PlayerInfo
            {
                playerName = masterPlayer.NickName,
                playerId = assignedPlayerId,
                positionTaken = true
            };

            photonView.RPC("SyncPlayerList", RpcTarget.All, masterPlayer.NickName, assignedPlayerId);

            Debug.Log($"Master Client {masterPlayer.NickName} with ID {assignedPlayerId} joined the room.");
        }
    }


    public override void OnPlayerEnteredRoom(Player newPlayer)
    {
        base.OnPlayerEnteredRoom(newPlayer);

        int assignedPlayerId;
        if (availablePlayerIds.Count > 0)
        {
            assignedPlayerId = availablePlayerIds.Dequeue(); 
            Debug.Log($"Assigned playerId {assignedPlayerId} from available list.");
        }
        else
        {
            assignedPlayerId = newPlayer.ActorNumber; 
            Debug.Log($"Assigned new playerId {assignedPlayerId}.");
        }

        PlayerInfo newPlayerInfo = new PlayerInfo
        {
            playerName = newPlayer.NickName,
            playerId = assignedPlayerId,
            positionTaken = true
        };

        photonView.RPC("SyncPlayerList", RpcTarget.All, newPlayer.NickName, assignedPlayerId);

        if (PhotonNetwork.CurrentRoom.PlayerCount > 1)
        {
            Debug.Log("new Player entered an existing room");
        }
        else
        {
            Debug.Log("new player joined a new room");
        }
    }

    public override void OnPlayerLeftRoom(Player otherPlayer)
    {
        base.OnPlayerLeftRoom(otherPlayer);

        Debug.Log($"Player {otherPlayer.NickName} left the room.");

        PlayerInfo playerInfo = playersInRoom.FirstOrDefault(player => player.playerName == otherPlayer.NickName);

        if (playerInfo != null)
        {
            int playerId = playerInfo.playerId;

            availablePlayerIds.Enqueue(playerId);

            photonView.RPC("boolChange", RpcTarget.All, playerId);

            Debug.Log($"Player {otherPlayer.NickName} with playerId {playerId} left the room.");
        }
        else
        {
            Debug.LogError($"Player {otherPlayer.NickName} not found in playersInRoom.");
        }
    }

    [PunRPC]
    public void SyncPlayerList(string playerName, int playerId)
    {
        PlayerInfo playerInfo = new PlayerInfo
        {
            playerName = playerName,
            playerId = playerId,
            positionTaken = true
        };

        playersInRoom.Add(playerInfo);

        if (playerInfo == null) return;

        photonView.RPC("RemovePlayerFromList", RpcTarget.All, playerName);
        StartCoroutine(WaitForPlayerObject(playerName, playerId));
    }

    [PunRPC]
    public void boolChange(int playerId)
    {
        foreach (PlayerInfo player in playersInRoom)
        {
            if (player.playerId == playerId)
            {
                player.positionTaken = false;
                Debug.Log($"Position taken set to false for player ID: {playerId}");
                break;
            }
        }
    }

    private IEnumerator WaitForPlayerObject(string playerName, int playerId)
    {
        GameObject playerObject = null;

        while (playerObject == null)
        {
            playerObject = GameObject.Find(playerName);
            yield return null;
        }

        playerObject.GetComponent<NetUI>().myID = playerId;
        GetComponent<SpawnPlayers>().SpawnedPlayerFind(playerName);
        Debug.Log($"Updated Player {playerName} with ID {playerId}");
        playerObject.GetComponent<NetUI>().SaveMyID();

    }

    [PunRPC]
    public void RemovePlayerFromList(string playerName)
    {
        PlayerInfo playerToRemove = playersInRoom.FirstOrDefault(player => player.playerName == playerName && !player.positionTaken);

        if (playerToRemove != null)
        {
            playersInRoom.Remove(playerToRemove);
            Debug.Log($"Player {playerName} with positionTaken = false was removed from the list.");
        }
        else
        {
            Debug.Log($"No player with name {playerName} and positionTaken = false was found.");
        }
    }
}