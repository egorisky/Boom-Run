using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using PlayFab;
using PlayFab.ClientModels;
using Photon.Pun;
using Photon.Realtime;

public class SkinSpawn : MonoBehaviourPunCallbacks
{
    public GameObject[] skins; // Assign your skin GameObjects to these slots in the Inspector
    public Transform parentObject;

    private void Awake()
    {
        if (!photonView.IsMine) return;
        FindSelectedSkin();
    }

    public void FindSelectedSkin()
    {
        PlayFabClientAPI.GetUserData(new GetUserDataRequest(), OnDataRecieved, OnError);
    }

    void OnDataRecieved(GetUserDataResult result)
    {
        if (result.Data != null && result.Data.ContainsKey("SelectedSkinID")) 
        {
            string selectedSkinID = result.Data["SelectedSkinID"].Value;
            Debug.Log("SelectedSkinID Is: " + selectedSkinID);

            int selectedSkinIndex;
            if (int.TryParse(selectedSkinID, out selectedSkinIndex))
            {
                photonView.RPC("SetSkinForAll", RpcTarget.All, photonView.ViewID, selectedSkinIndex);
            }
        }
        else
        {
            photonView.RPC("SetSkinForAll", RpcTarget.All, photonView.ViewID, 0);
        }
    }

    void OnError(PlayFabError error)
    {
        Debug.Log("Error: " + error.ErrorMessage);
        photonView.RPC("ShowSkin", RpcTarget.All, 0);
    }
    

    [PunRPC]
    public void SetSkinForAll(int viewID, int selectedSkinIndex)
    {
        PhotonView targetView = PhotonView.Find(viewID);
        if (targetView != null && targetView.IsMine)
        {
            GameObject skin = PhotonNetwork.Instantiate(skins[selectedSkinIndex].name, targetView.transform.position, targetView.transform.rotation);
            photonView.RPC("SetSkinParent", RpcTarget.AllBuffered, skin.GetComponent<PhotonView>().ViewID, viewID);
        }
        StartCoroutine(InitializeComponents());
    }


    [PunRPC]
    public void SetSkinParent(int skinViewID, int parentViewID)
    {
        PhotonView skinView = PhotonView.Find(skinViewID);
        PhotonView parentView = PhotonView.Find(parentViewID);

        if (skinView != null && parentView != null)
        {
            skinView.transform.SetParent(parentView.transform);
            skinView.transform.localScale = new Vector3(0.63f, 0.63f, 0.63f);
        }
    }


    private IEnumerator InitializeComponents()
    {
        yield return null;

        GetComponent<ThirdPersonCharacterMove>().Find3D_Object();
        GetComponent<ThirdPersonCharacterCollisionManager>().Find3D_Object();
    }


}
