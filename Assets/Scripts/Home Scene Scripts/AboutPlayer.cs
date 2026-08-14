using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TMPro;
using PlayFab;
using PlayFab.ClientModels;
using Photon.Pun;
using UnityEngine.EventSystems; 
using Photon.Realtime;
using UnityEngine.UI;

public class AboutPlayer : MonoBehaviourPunCallbacks
{
    public TMP_Text coinsAmount_Text;
    public TMP_Text trophysAmount_Text;
    public TMP_Text name_Text;
    public TMP_Text playerLevel_Text;
    public TMP_Text accountIdText; 

    private string masterPlayerAccountID;


    public GameObject aboutPlayerPanel;
    public GameObject statusZone;
    public GameObject friendsPrefab, addFriendPrefab;
    public PlayerName playerName;
    public Camera mainCamera;


    public Image levelImage; // Reference to the Image component to display the level sprite.
    // XP thresholds for each level
    private int[] xpThresholds = { 100, 300, 1000, 2100, 4500, 6500, 10000, 15000, 20000, 30000 };
    // Array of sprites for each level
    public Sprite[] levelSprites;

    private List<string> friendAccountIds = new List<string>(); 
    

    void Start()
    {
        GetVirtualCurrencies();
        GetFriendsList();

        if (mainCamera == null)
        {
            mainCamera = Camera.main;
        }

        if (photonView.IsMine)
        {
            string accountId = PlayFab.PlayFabSettings.staticPlayer.PlayFabId;
            PhotonNetwork.LocalPlayer.SetCustomProperties(new ExitGames.Client.Photon.Hashtable
            {
                { "AccountID", accountId }
            });
        }
        else
        {
            RequestExistingPlayersData();
        }
    }


    void Update()
    {
        if (Input.GetMouseButtonDown(0) || (Input.touchCount > 0 && Input.GetTouch(0).phase == TouchPhase.Began))
        {
            Ray ray = mainCamera.ScreenPointToRay(Input.mousePosition);
            RaycastHit hit;

            if (Physics.Raycast(ray, out hit) && !photonView.IsMine)
            {
                if (hit.transform == this.transform)
                {
                    ShowPlayerAccountID();
                    photonView.RPC("GetPlayerName", RpcTarget.AllBuffered);
                    GetMasterPlayerCurrentXP();
                    CheckIfPlayerIsFriend(masterPlayerAccountID);
                }
            }
        }
    }

    private void ShowPlayerAccountID()
    {
        if (photonView.Owner.CustomProperties.TryGetValue("AccountID", out object accountId))
        {
            aboutPlayerPanel.SetActive(true);
            accountIdText.text = accountId.ToString();
            masterPlayerAccountID = accountId.ToString();
        }
        else
        {
            Debug.LogWarning("Account ID not found for this player.");
        }
    }



    private void GetFriendsList()
    {
        PlayFabClientAPI.GetFriendsList(new GetFriendsListRequest
        {
            ProfileConstraints = new PlayerProfileViewConstraints
            {
                ShowDisplayName = true
            }
        }, 
        result =>
        {
            friendAccountIds.Clear();
            foreach (var friend in result.Friends)
            {
                friendAccountIds.Add(friend.FriendPlayFabId);
                Debug.Log($"Friend: {friend.TitleDisplayName} - {friend.FriendPlayFabId}");
            }
        }, 
        OnError);
    }

    public void CheckIfPlayerIsFriend(string playerAccountId)
    {
        ClearStatusZone(); 
        if (friendAccountIds.Contains(masterPlayerAccountID))
        {
            Instantiate(friendsPrefab, statusZone.transform);
            friendsPrefab.GetComponent<NewUIFriend>().friendId = masterPlayerAccountID;
        }
        else
        {
            Instantiate(addFriendPrefab, statusZone.transform);
            addFriendPrefab.GetComponent<UIAddFriend>().masterPlayerAccountID = masterPlayerAccountID;
        }
    }

    private void ClearStatusZone()
    {
        foreach (Transform child in statusZone.transform)
        {
            Destroy(child.gameObject);
        }
    }


    private void RequestExistingPlayersData()
    {
        foreach (Player player in PhotonNetwork.PlayerList)
        {
            if (player.CustomProperties.TryGetValue("AccountID", out object accountId))
            {
                Debug.Log($"Player {player.NickName} has Account ID: {accountId}");
            }
        }
    }


    public override void OnPlayerPropertiesUpdate(Player targetPlayer, ExitGames.Client.Photon.Hashtable changedProps)
    {
        if (changedProps.ContainsKey("AccountID"))
        {
            Debug.Log($"Player {targetPlayer.NickName} updated Account ID: {changedProps["AccountID"]}");
        }
    }

    public void GetVirtualCurrencies()
    {
        PlayFabClientAPI.GetUserInventory(new GetUserInventoryRequest(), OnGetUserInventorySuccess, OnError);
    }

    void OnGetUserInventorySuccess(GetUserInventoryResult result)
    {
        int coins = result.VirtualCurrency["FC"];
        coinsAmount_Text.text = coins.ToString();

        int Goblets = result.VirtualCurrency["GB"];
        trophysAmount_Text.text = Goblets.ToString();
        photonView.RPC("UpdatePlayerData", RpcTarget.AllBuffered, coins, Goblets);
    }

    void OnError(PlayFabError error)
    {
        Debug.Log("Error: " + error.ErrorMessage);
    }


    [PunRPC]
    void UpdatePlayerData(int coins, int trophies)
    {
        name_Text.text = playerName.myName_Text.text;

        coinsAmount_Text.text = coins.ToString();

        trophysAmount_Text.text = trophies.ToString();

        Debug.Log($"Player Data Updated - Coins: {coins}, Trophies: {trophies}");
    }

    [PunRPC]
    void GetPlayerName()
    {
        name_Text.text = playerName.myName_Text.text;
    }


    void GetMasterPlayerCurrentXP()
    {
        var request = new GetUserDataRequest
        {
            PlayFabId = masterPlayerAccountID,
            Keys = new List<string> { "CurrentXP" }
        };

        PlayFabClientAPI.GetUserData(request, 
        (result) =>
        {
            if (result.Data != null && result.Data.ContainsKey("CurrentXP"))
            {
                string currentXP = result.Data["CurrentXP"].Value;
                GetPlayerLevel(int.Parse(currentXP));
            }
            else
            {
                Debug.Log("CurrentXP not found for the master player.");
            }
        }, 
        OnError);
    }


    // Function to get the level of the player based on XP
    private int GetPlayerLevel(int xp)
    {
        int level = 0;
        foreach (int threshold in xpThresholds)
        {
            if (xp < threshold) break;
            level++;
        }

        level = Mathf.Max(1, level);

        playerLevel_Text.text = level.ToString();
        UpdateLevelSprite(level - 1);
        return level;
    }


    private void UpdateLevelSprite(int level)
    {
        // If the level is within the bounds of the levelSprites array, update the sprite
        if (level >= 0 && level < levelSprites.Length)
        {
            levelImage.sprite = levelSprites[level];
        }
        else
        {
            Debug.LogError("Invalid level for sprite update");
        }
    }


    public void CloseAboutPlayerPanel()
    {
        ClearStatusZone();
        aboutPlayerPanel.SetActive(false);
    }

}
