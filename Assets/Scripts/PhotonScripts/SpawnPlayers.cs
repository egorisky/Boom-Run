using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Photon.Pun;
using UnityEngine.SceneManagement;
using Photon.Realtime;

public class SpawnPlayers : MonoBehaviourPunCallbacks 
{
    public GameObject playerPRE;
    public NPCSpawn _NPCSpawn;
    [SerializeField] PositionIndicator _PositionIndicator;
    [SerializeField] public List<GameObject> playersInGame = new List<GameObject>();

    
    void Start() 
    {
        if (SceneManager.GetActiveScene().name != "Home")
        {
            IfGetpositionID();
        }
    }

    private Dictionary<int, Vector3> waitingRoomSpawnPositions = new Dictionary<int, Vector3>()
    {
        {1, new Vector3(0, 0, 0)},             
        {2, new Vector3(1.56f, 0, 1.5f)},       
        {3, new Vector3(-1.56f, 0, 1.5f)},        
        {4, new Vector3(-3.12f, 0, 3.0f)},       
        {5, new Vector3(3.12f, 0, 3.0f)}
    };

    private Dictionary<int, Vector3> scenePositions = new Dictionary<int, Vector3>()
    {
        {1, new Vector3(0, 0.5f, 0)},              
        {2, new Vector3(2.5f, 0.5f, 2.75f)},       
        {3, new Vector3(-2.5f, 0.5f, 2.75f)},        
        {4, new Vector3(-4.5f, 0.5f, 5f)},       
        {5, new Vector3(4.5f, 0.5f, 5f)},
    };


    [PunRPC]
    public void PlayerSpawn(int playerID, GameObject foundedPlayer)
    {
        int playerPositionID = playerID;

        Vector3 spawnPosition = Vector3.zero;

        if (SceneManager.GetActiveScene().name == "Home")
        {
            waitingRoomSpawnPositions.TryGetValue(playerPositionID, out spawnPosition);
            spawnPosition = new Vector3(spawnPosition.x, spawnPosition.y, spawnPosition.z);
        }

        if (foundedPlayer != null)
        {
            foundedPlayer.transform.position = spawnPosition;
            Debug.Log($"Player position updated to {spawnPosition}");
            playerPRE.SetActive(true);
        }
        else
        {
            Debug.LogWarning("No player object found to update position.");
        }
    }

    public override void OnJoinedRoom()
    {
        InitialPosition();
    }


    public void InitialPosition()
    {
        if (SceneManager.GetActiveScene().name != "Home") return;

        GameObject playerObject = PhotonNetwork.Instantiate(playerPRE.name, new Vector3(0, -10f, 0), Quaternion.Euler(0, 160f, 0));
        int viewID = playerObject.GetComponent<PhotonView>().ViewID;
        photonView.RPC("SetDontDestroyOnLoadForAllPlayers", RpcTarget.AllBuffered, viewID);

        if(!PhotonNetwork.IsMasterClient) return;
        HandleMasterClientSetup();
    }

    public void HandleMasterClientSetup()
    {
        GameLoader gameLoader = FindObjectOfType<GameLoader>();
        gameLoader.MasterClientIsFound = true;
        gameLoader.CheckIfReady();
    }

    [PunRPC]
    public void SetDontDestroyOnLoadForAllPlayers(int viewID)
    {
        GameObject obj = PhotonView.Find(viewID).gameObject;
        DontDestroyOnLoad(obj);
    }

    public void IfGetpositionID()
    {
        Vector3 spawnPosition = Vector3.zero;

        if (SceneManager.GetActiveScene().name == "SampleScene")
        {
            scenePositions.TryGetValue(PlayerPrefs.GetInt("positionID"), out spawnPosition);
            spawnPosition = new Vector3(spawnPosition.x, spawnPosition.y, spawnPosition.z);
            GameObject newPlayer = PhotonNetwork.Instantiate(playerPRE.name, spawnPosition, Quaternion.Euler(0, 0, 0));
            photonView.RPC("AddPlayerToList", RpcTarget.All, newPlayer.GetComponent<PhotonView>().ViewID);
        }
    }
    public void SpawnedPlayerFind(string playerName)
    {
        GameObject foundPlayer = GameObject.Find(playerName);
        int findPlayerID = foundPlayer.GetComponent<NetUI>().myID;
        PlayerSpawn(findPlayerID, foundPlayer);
    }

    [PunRPC]
    void AddPlayerToList(int viewID)
    {
        GameObject newPlayer = PhotonView.Find(viewID).gameObject;
        if (!playersInGame.Contains(newPlayer))
        {
            playersInGame.Add(newPlayer);
        }
    }

    public override void OnPlayerLeftRoom(Player otherPlayer)
    {
        photonView.RPC("RemovePlayerFromList", RpcTarget.All, otherPlayer.ActorNumber);
    }

    [PunRPC]
    void RemovePlayerFromList(int actorNumber)
    {
        GameObject playerToRemove = playersInGame.Find(p => p.GetComponent<PhotonView>().Owner.ActorNumber == actorNumber);
        if (playerToRemove != null)
        {
            playersInGame.Remove(playerToRemove);
        }
    }
}
