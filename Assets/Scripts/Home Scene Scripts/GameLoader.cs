using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using PlayFab;
using PlayFab.ClientModels;
using Newtonsoft.Json;

public class GameLoader : MonoBehaviour
{
    public bool MasterClientIsFound, CurrentXPFound;

    private void Start()
    {
        LoadTitleData();
    }

    private void LoadTitleData()
    {
        PlayFabClientAPI.GetTitleData(new GetTitleDataRequest(), OnGetTitleDataSuccess, OnGetTitleDataFailure);
    }

    private void OnGetTitleDataSuccess(GetTitleDataResult result)
    {
        if (result.Data != null)
        {
            if (!result.Data.ContainsKey("CurrentXP"))
            {
                Debug.Log("CurrentXP not found.");
                CreateCurrentXP();
            }
            else
            {
                CurrentXPFound = true;
                CheckIfReady();
            }
        }
    }

    private void CreateCurrentXP()
    {
        var request = new UpdateUserDataRequest
        {
            Data = new Dictionary<string, string>
            {
                { "CurrentXP", "0" }
            }
        };

        PlayFabClientAPI.UpdateUserData(request, OnUpdateUserDataSuccess, OnUpdateUserDataFailure);
    }

    private void OnUpdateUserDataSuccess(UpdateUserDataResult result)
    {
        Debug.Log("Successfully created CurrentXP with value 0.");

        CurrentXPFound = true;
        CheckIfReady();
    }

    public void CheckIfReady()
    {
        if (MasterClientIsFound && CurrentXPFound)
        {
            FinishLoading();
        }
    }

    public void FinishLoading()
    {
        gameObject.SetActive(false);
    }


    private void OnUpdateUserDataFailure(PlayFabError error)
    {
        Debug.LogError("Failed to create CurrentXP: " + error.GenerateErrorReport());
    }

    private void OnGetTitleDataFailure(PlayFabError error)
    {
        Debug.LogError("Failed to load TitleData: " + error.GenerateErrorReport());
    }
}