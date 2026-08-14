using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;
using Photon.Pun;
using Photon.Realtime;

public class CreateAndJoinRooms : MonoBehaviourPunCallbacks
{
    public TMP_InputField joinInput;
    public TMP_InputField createInput;

    public GameObject nameError;

    /// <summary>
    /// Start is called on the frame when a script is enabled just before
    /// any of the Update methods is called the first time.
    /// </summary>
    private void Start()
    {
        joinInput.onValueChanged.AddListener(delegate { RemoveSpaces(); });
        createInput.onValueChanged.AddListener(delegate { RemoveSpaces(); });

        if (joinInput == null || createInput == null)
        {
            PlayerPrefs.SetString("UserName", "");
        }   
    }
    void RemoveSpaces()
    {
        joinInput.text = joinInput.text.Replace(" ", "");
        createInput.text = createInput.text.Replace(" ", "");
    }

    public void CreateRoom()
    {
        if (createInput.text != "")
        {
            nameError.SetActive(false); 
            PhotonNetwork.CreateRoom(createInput.text);
        }
        else
        {
            nameError.SetActive(true);
        }
    }

    public void JoinRoom()
    {
        if (joinInput.text != "")
        {
            nameError.SetActive(false); 
            PhotonNetwork.JoinRoom(joinInput.text);           
        }
        else
        {
            nameError.SetActive(true);
        }
    }
    public override void OnJoinedRoom()
    {
        PhotonNetwork.LoadLevel("WaitingRoom");                        
    }
}
