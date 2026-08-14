using UnityEngine;
using UnityEngine.UI;
using PlayFab;
using PlayFab.ClientModels;
using System.Collections.Generic;
using TMPro;
using Newtonsoft.Json;
using System;

public class SkinBuy : MonoBehaviour
{
    public int buttonIndex;
    public int funkyCoinsPrice;
    public TMP_Text skinPrice_Text;

    public bool isBought;

    public GameObject lockImg; // Reference to the lock image
    public GameObject buyButton; // Reference to the buy button

    public GameObject confettiParticlePrefab;




    private void Start()
    {
        CheckIfPurchased();
    }

    public void SetPrice(int price)
    {
        skinPrice_Text.text = price.ToString(); 
    }


public void BuySkin()
{
    if (!HasEnoughFunkyCoins()) return;
    buyButton.GetComponent<Button>().interactable = false;

    var request = new ExecuteCloudScriptRequest
    {
        FunctionName = "BuySkin",
        FunctionParameter = new Dictionary<string, object>
        {
            { "price", funkyCoinsPrice },
            { "skinId", buttonIndex }
        },
        GeneratePlayStreamEvent = true
    };

    PlayFabClientAPI.ExecuteCloudScript(request, OnCloudBuySuccess, OnError);
}

void OnCloudBuySuccess(ExecuteCloudScriptResult result)
{
    // הדפסת התגובה המלאה מהשרת כדי לבדוק מה התקבל
    Debug.Log("Raw server response: " + JsonUtility.ToJson(result));

    if (result.FunctionResult != null)
    {
        // ניסיון להמיר את התשובה לדיקשנרי
        try
        {
            var response = JsonConvert.DeserializeObject<Dictionary<string, object>>(result.FunctionResult.ToString());

            if (response.ContainsKey("error"))
            {
                Debug.LogError("Purchase failed: " + response["error"]);
                return;
            }

            Debug.Log("Skin purchased successfully!");
            isBought = true;
            ShopManager.instance.GetVirtualCurrencies();

            // עדכון ה-UI
            lockImg.SetActive(false);
            gameObject.SetActive(false);
            SpawnPurchaseParticles();
        }
        catch (Exception e)
        {
            Debug.LogError("Purchase failed: Could not parse server response. " + e.Message);
        }
    }
    else
    {
        Debug.LogError("Purchase failed: Invalid response from server.");
    }
}


    bool HasEnoughFunkyCoins()
    {
        // Check if the player has enough Funky Coins for the purchase
        return (ShopManager.coins >= funkyCoinsPrice);
    }

    public void CheckIfPurchased()
    {
        // Check if the skin has already been purchased
        PlayFabClientAPI.GetUserData(new GetUserDataRequest(), OnUserDataReceived, OnError);
    }

    void OnUserDataReceived(GetUserDataResult result)
    {
        // Check if the key for the purchased skin exists in the user data
        string key = "Skin" + buttonIndex + "Purchased";
        if (result.Data != null && result.Data.ContainsKey(key) && result.Data[key].Value == "true")
        {
            isBought = true;
            lockImg.SetActive(false);

            // If the skin has been purchased, hide the purchase button

            gameObject.SetActive(false);
            
        }
    }


    void SimulatePurchase()
    {
        // TODO: Implement your logic for handling the purchase, e.g., deducting virtual currency.
        // For now, let's assume the purchase is successful.

        // After a successful purchase, send information to PlayFab.
        OnPurchaseComplete();
    }

    void OnPurchaseComplete()
    {
        // Send information to PlayFab about the purchased skin.

        var request = new UpdateUserDataRequest 
        {
            Data = new Dictionary<string, string> 
            {
                {"Skin" + buttonIndex + "Purchased", "true"}
            }
        };

        PlayFabClientAPI.UpdateUserData(request, OnDataSend, OnError);
    }

    void OnDataSend(UpdateUserDataResult result)
    {
        Debug.Log("Skin purchase information sent to PlayFab!");

        lockImg.SetActive(false);
        gameObject.SetActive(false);
        SpawnPurchaseParticles();
    }


    void SpawnPurchaseParticles()
    {
        if (confettiParticlePrefab != null)
        {
            Instantiate(confettiParticlePrefab, confettiParticlePrefab.transform.position, Quaternion.identity);
        }
        else
        {
            Debug.LogWarning("Particle Prefab or spawn location is not set.");
        }
    }


    void OnError(PlayFabError error)
    {
        Debug.Log("Error: " + error.ErrorMessage);
    }
}
