using System;
using PlayFab;
using PlayFab.ClientModels;
using UnityEngine;
using UnityEngine.SceneManagement;
using System.Collections.Generic;


    public class PlayfabLogin : MonoBehaviour
    {
        public string TitleId;



        public void LoginWithPlayFab()
        {
            PlayFabClientAPI.LoginWithFacebook(new PlayFab.ClientModels.LoginWithFacebookRequest
            {
                TitleId = TitleId,
                CreateAccount = true
                
            }, PlayFabLoginSuccess, PlayFabLoginFailed);
        }

        public void PlayFabLoginSuccess(PlayFab.ClientModels.LoginResult result)
        {
            Debug.Log("Login Sucessfull!");

            // Extract Facebook user's name

        }
        public void UpdateDisplayName(string displayName)
        {
            // var request = new UpdateUserTitleDisplayNameRequest { DisplayName = PlayerPrefs.GetString("UserName") };
            // PlayFabClientAPI.UpdateUserTitleDisplayName(request, OnDisplayNameUpdated, OnUpdateDisplayNameFailed);

            PlayFabClientAPI.UpdateUserTitleDisplayName(new UpdateUserTitleDisplayNameRequest() {
                DisplayName = PlayerPrefs.GetString("UserName")
            }, response => {
                Debug.Log("Display name updated successfully!");
            }, error => {
                Debug.LogError("Failed to update display name: " + error.GenerateErrorReport());
            });
        }

        // private void OnDisplayNameUpdated(UpdateUserTitleDisplayNameResult result)
        // {
        //     Debug.Log("Display name updated successfully!");
        //     SceneManager.LoadScene("Home");
        // }
        // private void OnUpdateDisplayNameFailed(PlayFabError error)
        // {
        //     Debug.LogError("Failed to update display name: " + error.GenerateErrorReport());
        //     SceneManager.LoadScene("Home"); // You may want to handle this differently based on your requirements
        // }


        public void PlayFabLoginFailed(PlayFabError error)
        {
            Debug.Log("Login Failed!");
        }

    }
