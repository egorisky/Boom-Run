using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TMPro;
using PlayFab;
using PlayFab.ClientModels;

public class ShopManager : MonoBehaviour
{
    public static ShopManager instance;

    public TMP_Text coinsAmount_Text;
    public TMP_Text trophysAmount_Text;

    public static int coins;

    private void Awake()
    {
        instance = this;
    }
    
    void Start()
    {
        GetVirtualCurrencies();
    }

    public void GetVirtualCurrencies()
    {
        PlayFabClientAPI.GetUserInventory(new GetUserInventoryRequest(), OnGetUserInventorySuccess, OnError);
    }
    void OnGetUserInventorySuccess(GetUserInventoryResult result)
    {
        coins = result.VirtualCurrency["FC"];
        coinsAmount_Text.text = coins.ToString();

        int Goblets = result.VirtualCurrency["GB"];
        trophysAmount_Text.text = Goblets.ToString();
    }
    void OnError(PlayFabError error)
    {
        Debug.Log("Error: " + error.ErrorMessage);
    }
}
