using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using Photon.Pun;
using Photon.Realtime;
using TMPro;

public class SpawnPlayerFinishRoom : MonoBehaviourPunCallbacks
{
    public GameObject playerPRE;
    
    private Dictionary<int, Vector3> spawnPositions = new Dictionary<int, Vector3>()
    {
        {1, new Vector3(0, 1f, 2.5f)},
        {2, new Vector3(-1f, 0.75f, 2.5f)},
        {3, new Vector3(1f, 0.5f, 2.5f)},
    };

    [Tooltip("היכן נעמדים מי שלא נכנסו לשלושת הראשונים.")]
    [SerializeField] private Vector3 audienceOrigin = new Vector3(0f, 0f, -3.5f);
    [SerializeField] private float audienceSpacing = 1.4f;

    void Start()
    {
        // ההגנה הזאת חסרה לגמרי קודם. אם משום מה איננו בחדר — למשל אחרי
        // ניתוק ברגע המעבר — PhotonNetwork.Instantiate נכשל בשקט והסצנה
        // נשארת בלי אף דמות.
        if (!PhotonNetwork.InRoom)
        {
            Debug.LogWarning("SpawnPlayerFinishRoom: not in a room, nothing spawned.");
            return;
        }

        int place = PlayerPrefs.GetInt("playerFinishPlace");

        // מקומות 1..3 עולים לפודיום. כל השאר נעמדים מולו במקום להיערם
        // ב-Vector3.zero, שזה מה שקרה עד עכשיו לכל מי שלא סיים בשלישייה.
        if (!spawnPositions.TryGetValue(place, out Vector3 spawnPosition))
        {
            int offset = Mathf.Max(0, place - 4);
            spawnPosition = audienceOrigin + Vector3.right * (offset * audienceSpacing);
        }

        PhotonNetwork.Instantiate(playerPRE.name, spawnPosition, Quaternion.Euler(0, 160f, 0));
    }
    
}
