using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.SceneManagement;
using Photon.Pun;
using Photon.Realtime;
using TMPro;


public class WaitingRoomManager : MonoBehaviourPunCallbacks
{
    public GameObject[] multiPlayerList;
    public bool allReady;
    public TMP_Text playersCount_Text;

    [Tooltip("Seconds between ready-state checks.")]
    [SerializeField] private float pollInterval = 0.2f;

    private readonly List<ReadyButton> readyButtons = new List<ReadyButton>();
    private float nextPollTime;
    private bool isSceneLoaded;

    private void Start()
    {
        PhotonNetwork.AutomaticallySyncScene = true;

        // PhotonConnector owns the connection. Calling ConnectUsingSettings again while a
        // connection is already up or in flight makes PUN tear it down and reconnect.
        if (!PhotonNetwork.IsConnected)
        {
            PhotonNetwork.ConnectUsingSettings();
        }
    }

    private void Update()
    {
        if (isSceneLoaded) return;
        if (!PhotonConnector.multiplayerGame) return;

        // FindGameObjectsWithTag allocates an array on every call; a few times a second is more
        // than responsive enough for a button press.
        if (Time.unscaledTime < nextPollTime) return;
        nextPollTime = Time.unscaledTime + pollInterval;

        FindAllReadyPlayers();
    }


    public void FindAllReadyPlayers()
    {
        multiPlayerList = GameObject.FindGameObjectsWithTag("Player");

        readyButtons.Clear();

        for (int i = 0; i < multiPlayerList.Length; i++)
        {
            // NPCs carry the Player tag too. They have no NetUI, and before this check a single
            // leftover NPC pinned allReady to false for the rest of the session.
            if (multiPlayerList[i].GetComponent<NetUI>() == null) continue;

            ReadyButton readyButton = multiPlayerList[i].GetComponent<ReadyButton>();

            if (readyButton == null)
            {
                Debug.LogWarning("Player object without a ReadyButton: " + multiPlayerList[i].name);
                allReady = false;
                return;
            }

            readyButtons.Add(readyButton);
        }

        if (readyButtons.Count == 0)
        {
            allReady = false;
            return;
        }

        for (int i = 0; i < readyButtons.Count; i++)
        {
            if (!readyButtons[i].imReady)
            {
                allReady = false;
                return;
            }
        }

        allReady = true;

        if (!PhotonNetwork.IsMasterClient) return;

        isSceneLoaded = true;

        if (SceneManager.GetActiveScene().name == "Home")
        {
            ClearAllSentInvitesAndLoadScene();
        }
        else
        {
            PhotonNetwork.LoadLevel("SampleScene");
        }
    }


    void ClearAllSentInvitesAndLoadScene()
    {
        _ = ClearAllSentInvitesAndLoadSceneAsync();
    }

    /// <summary>
    /// מנקה את ההזמנות של כל השחקנים במקביל ואז טוענת את הסצנה הבאה.
    ///
    /// הגרסה הקודמת ספרה תשובות ידנית עם completedRequests, ובנוסח מוקדם
    /// יותר שלה היה דגל hasError שמנע קריאה ל-LoadNextScene אם ולו בקשה
    /// אחת נכשלה — שחקנים נתקעים בלובי לצמיתות בלי שום משוב. Task.WhenAll
    /// מחליף את הספירה הידנית, וכישלון בבקשה בודדת (PlayFabResponse עם
    /// Success=false) לא זורק ולא עוצר את השאר — הוא רק מדווח.
    /// </summary>
    private async Task ClearAllSentInvitesAndLoadSceneAsync()
    {
        var clearTasks = new List<Task<bool>>();

        foreach (GameObject player in multiPlayerList)
        {
            NetUI netUI = player.GetComponent<NetUI>();
            if (netUI != null)
            {
                clearTasks.Add(ClearWithPlayerName(netUI, player.name));
            }
        }

        if (clearTasks.Count > 0)
        {
            await Task.WhenAll(clearTasks);
        }

        // האובייקט הזה נחיה על ה-Master Client שהפעיל את המעבר, אבל ה-Task
        // לא קשור למחזור החיים שלו. אם השחקן עזב את החדר או שהסצנה כבר
        // מוחלפת ע"י לקוח אחר בזמן ה-await, אסור לגעת ב-PhotonNetwork
        // דרך רכיב הרוס.
        if (this == null) return;

        // ניקוי ההזמנות הוא house-keeping ולא תנאי להמשך: גם אם חלק
        // נכשלו, כולם כבר קיבלו תשובה עד כאן, ולכן טוענים את הסצנה
        // הבאה בלי תלות בתוצאה — בדיוק ההתנהגות שהבאג הישן מנע.
        LoadNextScene();
    }

    private async Task<bool> ClearWithPlayerName(NetUI netUI, string playerName)
    {
        bool success = await netUI.ClearSentInvitesAsync();

        if (!success)
        {
            Debug.LogWarning("Failed to clear invites for player: " + playerName);
        }

        return success;
    }

    void LoadNextScene()
    {
        PhotonNetwork.LoadLevel("WaitingRoom");
    }
}
