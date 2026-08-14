using UnityEngine;
using Photon.Pun;
using Photon.Realtime;
using TMPro;
using UnityEngine.SceneManagement;

public class PlayerListUI : MonoBehaviourPunCallbacks
{
    public TMP_Text playerListText;

    void Start()
    {
        playerListText.text = ""; // Clear the player list text

        // Iterate through all connected players
        foreach (Player player in PhotonNetwork.PlayerList)
        {
            string playerName = player.NickName;
            playerListText.text += playerName + "\n"; // Add player name to the list
        }
    }
}
