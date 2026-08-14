using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using Photon.Pun;
using TMPro;

public class PositionIndicator : MonoBehaviourPun
{
    [SerializeField] private Transform endPoint; // The target object
    [SerializeField] private List<Slider> playerSliders = new List<Slider>(); // List of sliders for players
    [SerializeField] private Sprite me, notMe;
    [SerializeField] private Transform startPoint; // The target object
    [SerializeField] private SpawnPlayers _SpawnPlayers;
    public Color meColor;
    private float maxDistance; // Maximum distance
    public TMP_Text myPlacement;

    void Start()
    {
        maxDistance = Vector3.Distance(startPoint.transform.position, endPoint.position);   
    }

    void Update()
    {
        UpdateProgress();
    }

    private void UpdateProgress()
    {
        for (int i = 0; i < _SpawnPlayers.playersInGame.Count && i < playerSliders.Count; i++)
        {
            float distance = Vector3.Distance(_SpawnPlayers.playersInGame[i].transform.position, endPoint.position);
            float progress = Mathf.Clamp01(1 - (distance / maxDistance)) * 100;
            playerSliders[i].value = progress;

            // Update handle sprite
            Image handleImage = playerSliders[i].handleRect.GetComponent<Image>();
            PhotonView view = _SpawnPlayers.playersInGame[i].GetComponent<PhotonView>();
            if (view != null && view.IsMine)
            {
                handleImage.sprite = me;
                handleImage.color = meColor;
            }
            else
            {
                handleImage.sprite = notMe;
            }
        }
    }
}
