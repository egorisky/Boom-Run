using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using Photon.Pun;
using Photon.Realtime;
using TMPro;

public class SpawnPlayerFinishRoom : MonoBehaviourPunCallbacks
{
    public GameObject playerPRE;
    
    private Dictionary<int, Vector3> spawnPositions = new Dictionary<int, Vector3>()
    {
        {1, new Vector3(0, 1f, 2.5f)},
        {2, new Vector3(-1f, 0.75f, 2.5f)},
        {3, new Vector3(1f, 0.5f, 2.5f)},
    };

    void Start()
    {
        int actorNumber = PlayerPrefs.GetInt("playerFinishPlace");
        Vector3 spawnPosition = Vector3.zero;

        spawnPositions.TryGetValue(actorNumber, out spawnPosition);
        spawnPosition = new Vector3(spawnPosition.x, spawnPosition.y, spawnPosition.z);
        PhotonNetwork.Instantiate(playerPRE.name, spawnPosition, Quaternion.Euler(0, 160f, 0));
    }
    
}
