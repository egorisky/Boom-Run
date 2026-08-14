using Photon.Pun;
using Photon.Realtime;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using PlayFab;
using PlayFab.ClientModels;

public class SkinSelect : MonoBehaviourPunCallbacks
{
    public int buttonIndex;
    public SkinManager skinManager;
    public Sprite backgroundUnSelected, backgroundSelected;
    public GameObject lockImg;




    private void Start()
    {
        GetComponent<Button>().onClick.AddListener(OnButtonClick);

        // Automatically select the default skin when the game starts
        // if (buttonIndex == 0)
        // {
        //     OnSelectDefaultSkin();
        // }
        PlayFabClientAPI.GetUserData(new GetUserDataRequest(), OnUserDataReceived, OnError);
    }

    private void OnButtonClick()
    {
        photonView.RPC("ShowSkinRPC", RpcTarget.AllBuffered, buttonIndex);
        // skinManager.ShowSkin(buttonIndex);
        OnSelectSkin();

        skinManager.SelectSkin(buttonIndex);
    }

    private void OnSelectDefaultSkin()
    {
        // Update user data for the default skin without checking if it has been purchased
        var request = new UpdateUserDataRequest
        {
            Data = new Dictionary<string, string>
            {
                {"SelectedSkinID", buttonIndex.ToString()}
            }
        };

        PlayFabClientAPI.UpdateUserData(request, OnDataSend, OnError);
    }

    private void OnSelectSkin()
    {
        // If it's the default skin (buttonIndex == 0), set it as the selected skin without checking if it has been purchased
        if (buttonIndex == 0)
        {
            OnSelectDefaultSkin();
        }
        else
        {
            // Check if the skin has been purchased before updating the user data
            PlayFabClientAPI.GetUserData(new GetUserDataRequest(), OnUserDataReceived, OnError);
        }
    }

    void OnUserDataReceived(GetUserDataResult result)
    {
        // Check if the key for the purchased skin exists in the user data
        string key = "Skin" + buttonIndex + "Purchased";
        if (result.Data != null && result.Data.ContainsKey(key) && result.Data[key].Value == "true")
        {
            // The skin has been purchased, update user data
            var request = new UpdateUserDataRequest
            {
                Data = new Dictionary<string, string>
                {
                    {"SelectedSkinID", buttonIndex.ToString()}
                }
            };

            PlayFabClientAPI.UpdateUserData(request, OnDataSend, OnError);


            // Disable the lock image
            if(lockImg != null)
                lockImg.SetActive(false);
        }
        else
        {
            // The skin has not been purchased, handle accordingly (e.g., show a message to the player)
            Debug.Log("Cannot select unpurchased skin.");
            
            // Disable the lock image
            if(lockImg != null)
                lockImg.SetActive(true);
        }
    }


    void OnDataSend(UpdateUserDataResult result)
    {
        Debug.Log("User selected skin ID Successfully sent to PlayFab!");
    }

    void OnError(PlayFabError error)
    {
        Debug.Log("Error: " + error.ErrorMessage);
    }

}