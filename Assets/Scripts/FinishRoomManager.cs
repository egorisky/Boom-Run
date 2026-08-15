using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using Photon.Pun;
using Photon.Realtime;
using TMPro;

public class FinishRoomManager : MonoBehaviourPunCallbacks
{
    public GameObject crownObject;

    /// <summary>
    /// אין כאן יותר התחברות ואין הצטרפות לחדר.
    ///
    /// מגיעים לסצנה הזאת דרך PhotonNetwork.LoadLevel("FinishRoom") מתוך
    /// FinishLine — כלומר כבר מחוברים וכבר נמצאים בחדר של המרוץ. הקוד
    /// הקודם קרא ל-ConnectUsingSettings ואז ל-JoinOrCreateRoom עם
    /// MaxPlayers = 3, כלומר ניסה לעזוב חדר תקין לטובת חדר חדש שממילא לא
    /// היה מקבל את שחקנים 4 ו-5. זו הסיבה המרכזית שהחדר נראה ריק.
    /// </summary>
    private void Start()
    {
        ShowCrownForWinner();
    }

    private void ShowCrownForWinner()
    {
        if (crownObject == null) return;

        crownObject.SetActive(PlayerPrefs.GetInt("playerFinishPlace") == 1);
    }
}
