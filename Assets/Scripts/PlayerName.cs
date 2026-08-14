using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TMPro;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Photon.Pun;
using Photon.Realtime;

public class PlayerName : MonoBehaviourPunCallbacks
{
    public TMP_Text myName_Text;
    public GameObject mainPlayer;

    void Start()
    {
        GetUserName();
    }
    public void GetUserName()
    {
        if (photonView.IsMine)
        {
            // Set the local player's name
            string playerName = PlayerPrefs.GetString("UserName");

            if (string.IsNullOrWhiteSpace(playerName))
            {
                playerName = "User" + Random.Range(100000, 999999).ToString();
                PlayerPrefs.SetString("UserName", playerName);
            }
            

            photonView.Owner.SetCustomProperties(new ExitGames.Client.Photon.Hashtable() { { "PlayerName", playerName } });

            mainPlayer.name = playerName;
            myName_Text.text = PlayerPrefs.GetString("UserName");  
        }
        else
        {
            // Display the remote player's name
            object remotePlayerNameObj;
            if (photonView.Owner.CustomProperties.TryGetValue("PlayerName", out remotePlayerNameObj))
            {
                string remotePlayerName = (string)remotePlayerNameObj;
                myName_Text.text = remotePlayerName;
                mainPlayer.name = remotePlayerName;
            }
        }   
    }
}