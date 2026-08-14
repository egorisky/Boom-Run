using UnityEngine;
using UnityEngine.UI;
using PlayFab;
using PlayFab.ClientModels;
using Photon.Pun;
using Photon.Realtime;
using System.Collections.Generic;
using TMPro;
using Newtonsoft.Json;

public class SkinManager : MonoBehaviourPunCallbacks
{
    public GameObject[] skins, skinBuyButtons; // Assign your skin GameObjects to these slots in the Inspector
    public SkinSelect[] skinButtons; // Assign your SkinSelect scripts to these slots in the Inspector
    private int selectedSkinIndex = 0; // Default selected skin index
    private int previousButtonIndex = 0; // Index of the previously selected button
    public Image[] backgroundImages; // Assign the background Image components of the buttons
    private Dictionary<string, int> skinPrices = new Dictionary<string, int>();


    private void Start()
    {
        LoadSkinPricesFromTitleData();
        if (!photonView.IsMine) return;
        FindSelectedSkin();
    }


    

    private void LoadSkinPricesFromTitleData()
    {
        PlayFabClientAPI.GetTitleData(new GetTitleDataRequest(), OnGetTitleDataSuccess, OnGetTitleDataFailure);
    }

    private void OnGetTitleDataSuccess(GetTitleDataResult result)
    {
        if (result.Data != null && result.Data.ContainsKey("SkinPrices"))
        {
            Dictionary<string, int> skinPrices = JsonConvert.DeserializeObject<Dictionary<string, int>>(result.Data["SkinPrices"]);

            foreach (var skinButton in skinBuyButtons)
            {
                string skinName = skinButton.name; 

                if (skinPrices.ContainsKey(skinName))
                {
                    int price = skinPrices[skinName];
                    skinButton.GetComponent<SkinBuy>().SetPrice(price);
                }
                else
                {
                    Debug.LogWarning($"Price not found for skin: {skinName}");
                }
            }
        }
        else
        {
            Debug.LogWarning("SkinPrices key not found in TitleData.");
        }
    }

    private void OnGetTitleDataFailure(PlayFabError error)
    {
        Debug.LogError("Failed to load TitleData: " + error.GenerateErrorReport());
    }






    

    public void FindSelectedSkin()
    {
        PlayFabClientAPI.GetUserData(new GetUserDataRequest(), OnDataRecieved, OnError);
    }

    void OnDataRecieved(GetUserDataResult result)
    {
        if (result.Data != null && result.Data.ContainsKey("SelectedSkinID") && photonView.IsMine) 
        {
            string selectedSkinID = result.Data["SelectedSkinID"].Value;
            Debug.Log("SelectedSkinID Is: " + selectedSkinID);

            // Convert the string to int before passing it to ShowSkin
            int selectedSkinIndex;
            if (int.TryParse(selectedSkinID, out selectedSkinIndex))
            {
                // ShowSkinRPC(selectedSkinIndex);
                photonView.RPC("ShowSkinRPC", RpcTarget.All, selectedSkinIndex);

                SelectSkin(selectedSkinIndex);
            }
            else
            {
                Debug.LogError("Failed to parse SelectedSkinID as an integer.");
            }
        }
        else
        {
            Debug.LogWarning("SelectedSkinID not found, setting default value to 0.");

            var request = new UpdateUserDataRequest
            {
                Data = new Dictionary<string, string> { { "SelectedSkinID", "0" } }
            };
            PlayFabClientAPI.UpdateUserData(request, OnUserDataUpdated, OnPlayFabError);
        }
    }

    void OnError(PlayFabError error)
    {
        Debug.Log("Error: " + error.ErrorMessage);
    }

    void OnUserDataUpdated(UpdateUserDataResult result)
    {
        Debug.Log("User data updated successfully!");
        FindSelectedSkin();
    }
    void OnPlayFabError(PlayFabError error)
    {
        Debug.LogError("Error updating user data: " + error.GenerateErrorReport());
    }
    
    public void SelectSkin(int buttonIndex)
    {
        // Disable interactable property for the previously selected button
        skinButtons[previousButtonIndex].GetComponent<Button>().interactable = true;

        // Set the selected skin index and update previousButtonIndex
        previousButtonIndex = buttonIndex;
        // Set the selected skin index
        selectedSkinIndex = buttonIndex;

        // Update the background images of all buttons
        for (int i = 0; i < backgroundImages.Length; i++)
        {
            backgroundImages[i].sprite = (i == selectedSkinIndex) ? skinButtons[i].backgroundSelected : skinButtons[i].backgroundUnSelected;
        }

        skinButtons[selectedSkinIndex].GetComponent<Button>().interactable = false;
    }


    void OnDataSend(UpdateUserDataResult result)
    {
        Debug.Log("User selected skin ID Successfully sent to PlayFab!");
    }

    [PunRPC]
    public void ShowSkinRPC(int buttonIndex)
    {
        for (int i = 0; i < skins.Length; i++)
        {
            skins[i].SetActive(i == buttonIndex);
        }

        for (int i = 0; i < skinBuyButtons.Length; i++)
        {
            if (!skinBuyButtons[i].GetComponent<SkinBuy>().isBought)
            {
                for (int j = 0; j < skinBuyButtons[i].transform.childCount; j++)
                {
                    GameObject child = skinBuyButtons[i].transform.GetChild(j).gameObject;
                    child.SetActive(i == buttonIndex);
                    if (skinBuyButtons[0])
                    {
                        skinBuyButtons[0].SetActive(false);
                    }
                }
            }
        }

    }


    // Photon Callback - When a new player enters the room, update them on the skin of other players
    public override void OnPlayerEnteredRoom(Player newPlayer)
    {
        base.OnPlayerEnteredRoom(newPlayer);
        // When a new player enters, you can send them the current selected skin of this player
        photonView.RPC("ShowSkinRPC", newPlayer, selectedSkinIndex);
    }
}