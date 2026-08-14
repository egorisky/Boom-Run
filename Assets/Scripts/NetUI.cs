using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Photon.Pun;
using UnityEngine.SceneManagement;
using Photon.Realtime;
using System.Linq;
using System.Runtime.CompilerServices;
using PlayFab;
using PlayFab.ClientModels;
using System;
using System.Threading.Tasks;


public class NetUI : MonoBehaviourPunCallbacks, IPunObservable
{
    // Basic UI Elements
    public GameObject[] mineMultiplayer_UIObjects;
    public GameObject playerUI;
    public GameObject RocketDangerousWindow;
    public GameObject readyStatus;
    public GameObject imHere;
    
    // Menus
    public GameObject ShopMenu;
    public GameObject ProfileMenu;
    public GameObject settingsWindow;
    public static bool shopMenuIsActive;
    public GameObject PauseMenu, homeMenu;

    // Animators
    public Animator shopUIAnimation;
    public Animator buyButtonsAnimations;
    public Animator[] hideByShopActivate;

    // Player Related Information
    public GameObject aboutPlayer;
    public int myID;
    public bool isMine;

    // Third Person Character & Movement
    public ThirdPersonCharacterMove _ThirdPersonCharacterMove;

    // Settings & Skin Management
    public GameObject settingsName;
    public SkinManager _SkinManager;

    // Photon View (Networking)
    public PhotonView view;



    // Scene.name goes through a native call and allocates a fresh string every time it is read.
    // Update used to read it once per UI element per frame, on every player object in the room.
    private bool isHomeScene;

    private void Start()
    {
        if (PlayerPrefs.GetInt("positionID") != 0)
        {
            myID = PlayerPrefs.GetInt("positionID");
        }

        isHomeScene = SceneManager.GetActiveScene().name == "Home";
    }

    public void OnPhotonSerializeView(PhotonStream stream, PhotonMessageInfo info)
    {
        if (stream.IsWriting)
        {
            stream.SendNext(myID);
        }
        else if (stream.IsReading)
        {
            myID = (int)stream.ReceiveNext();
        }
    }

    void Update()
    {
        isMine = view.IsMine;
        
        if (PhotonConnector.multiplayerGame && !isMine)
        {
            playerUI.SetActive(false);
        }

        settingsName.SetActive(isMine ? true : false);
        imHere.SetActive(isMine ? true : false);
        
        foreach (var UIObject in mineMultiplayer_UIObjects)
        {
            UIObject.SetActive(isMine ? true : false);

            if (!isHomeScene) return;
            if (PhotonConnector.multiplayerGame)
            {
                readyStatus.SetActive(true);
            }
            else
            {
                readyStatus.SetActive(false);
            }
            if (isMine && _ThirdPersonCharacterMove != null)
            {
                if (_ThirdPersonCharacterMove.playerFinished)
                {
                    UIObject.SetActive(false);
                }   
            }

            if (!isMine) return;

            if (PhotonConnector.multiplayerGame)
            {
                UIObject.SetActive(true);
            }
            else
            {
                UIObject.SetActive(false);
            }
        }

    }

    
    /// <summary>
    /// ניקוי ההזמנות ששלח השחקן. מחזיר האם המצב הסופי תקין.
    /// </summary>
    public async Task<bool> ClearSentInvitesAsync()
    {
        PlayFabResponse<ExecuteCloudScriptResult> response = await PlayFabAsync.ExecuteCloudScriptAsync(
            new ExecuteCloudScriptRequest
            {
                FunctionName = "clearSentInvites",
                GeneratePlayStreamEvent = true
            });

        if (!response.Success)
        {
            Debug.LogError("Error clearing invites: " + response.Error.ErrorMessage);
            Debug.LogError("Details: " + response.Error.GenerateErrorReport());
            return false;
        }

        var resultMessage = response.Result.FunctionResult != null ? response.Result.FunctionResult.ToString() : "No response";
        Debug.Log("Invites cleared: " + resultMessage);

        // The cloud script answers {"success":false,"message":"No sent invites found."} when
        // there was simply nothing to delete. That is a no-op, not a failure, so it must not
        // block the caller. Matching is case-insensitive because the server wording has drifted
        // from the original "No SentInvites found".
        bool cleared = Mentions(resultMessage, "successfully");
        bool nothingToClear = Mentions(resultMessage, "no sent invites")
                           || Mentions(resultMessage, "no sentinvites");

        return cleared || nothingToClear;
    }

    /// <summary>
    /// הגרסה הישנה מבוססת ה-callback, עכשיו מעטפת דקה מעל האסינכרונית,
    /// כדי שהמתקשרים הקיימים ימשיכו לעבוד בלי שינוי.
    /// </summary>
    public void ClearSentInvites(Action<bool> onComplete)
    {
        _ = InvokeClearSentInvites(onComplete);
    }

    private async Task InvokeClearSentInvites(Action<bool> onComplete)
    {
        bool success = await ClearSentInvitesAsync();

        // אחרי ה-await האובייקט הזה כבר יכול להיות הרוס. ה-Task לא שייך
        // ל-MonoBehaviour ולא נעצר יחד איתו, ולכן בודקים לפני שמחזירים
        // שליטה לקוד של המתקשר, שכמעט תמיד נוגע באובייקטים של Unity.
        if (this == null) return;

        onComplete?.Invoke(success);
    }

    private static bool Mentions(string source, string value)
    {
        return source.IndexOf(value, StringComparison.OrdinalIgnoreCase) >= 0;
    }

    public void Play()
    {
        // Clearing stale invites is housekeeping. It used to gate the scene change, so the player
        // stared at an unresponsive Home screen for the length of a PlayFab round trip and then
        // took a blocking LoadScene on top of it. Fire it off and load straight away instead;
        // this object survives the scene change, so the callback still lands.
        ClearSentInvites(success =>
        {
            if (!success)
            {
                Debug.LogWarning("Could not clear sent invites.");
            }
        });

        LoadWaitingRoom();
    }

    private void LoadWaitingRoom()
    {
        if (PhotonNetwork.InRoom && PhotonNetwork.IsMasterClient)
        {
            // AutomaticallySyncScene is on, so the room's scene changes must go through PUN.
            PhotonNetwork.LoadLevel("WaitingRoom");
        }
        else
        {
            SceneManager.LoadSceneAsync("WaitingRoom");
        }
    }


    public void Pause()
    {
        if (isMine) PauseMenu.SetActive(true);
    }
    public void Close()
    {
        if (isMine) PauseMenu.SetActive(false);
    }
    public void RocketDangerousWindowAnimationPlay()
    {
        RocketDangerousWindow.GetComponent<Animator>().Play("RocketDangerousWindow");
    }
    public void RocketDangerousWindowAnimationHidePlay()
    {
        RocketDangerousWindow.GetComponent<Animator>().Play("RocketDangerousWindowHide");
    }

    public void ShopUI()
    {
        if (!isMine) return;

        if (ShopMenu.activeSelf == false)
        {
            shopMenuIsActive = true;
            ShopMenu.SetActive(true);
            ProfileMenu.SetActive(false);
            shopUIAnimation.Play("Shop");
            buyButtonsAnimations.Play("MoveLeft");

            for (int i = 0; i < hideByShopActivate.Length; i++)
            {
                hideByShopActivate[i].Play("MoveRight");
            }
        }
        else
        {
            _SkinManager.FindSelectedSkin();
            for (int i = 0; i < hideByShopActivate.Length; i++)
            {
                hideByShopActivate[i].Play("MoveLeft");
            }

            buyButtonsAnimations.Play("MoveRight");

            shopUIAnimation.Play("ShopClose");
            StartCoroutine(shopHide());
        }
    }

    public IEnumerator shopHide()
    {
        yield return new WaitForSeconds (0.15f);
        shopMenuIsActive = false;
        ShopMenu.SetActive(false);            
        ProfileMenu.SetActive(true);
    }

    public void SettingsWindowActive()
    {
        settingsWindow.SetActive(true);
    }

    public void SettingsWindowDisable()
    {
        settingsWindow.SetActive(false);
    }

    public void SaveMyID()
    {
        if (!isMine) return;
        
        PlayerPrefs.SetInt("positionID", myID);            
    }

    private void OnEnable()
    {
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private void OnDisable()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        isHomeScene = scene.name == "Home";

        if (photonView != null && photonView.IsMine)
        {
            if (scene.name == "SampleScene")
            {
                photonView.RPC("DestroyPlayer", RpcTarget.AllBuffered);
            }
            if (scene.name != "Home")
            {
                homeMenu.SetActive(false);
            }
            else
            {
                homeMenu.SetActive(true);
            }
        }
    }

    [PunRPC]
    public void DestroyPlayer()
    {
        gameObject.SetActive(false);
    }    


    public void LeaveRoomAndLoadMainMenu()
    {
        if (PhotonNetwork.InRoom)
        {
            DestroyDontDestroyObjects();

            PhotonNetwork.LeaveRoom();
            StartCoroutine(WaitForLeaveAndLoad());
        }
        else
        {
            PhotonNetwork.LoadLevel(0);
        }
    }


    private IEnumerator WaitForLeaveAndLoad()
    {
        while (PhotonNetwork.InRoom)
        {
            yield return null;
        }

        PhotonNetwork.LoadLevel(0);
    }
    
    private void DestroyDontDestroyObjects()
    {
        GameObject[] dontDestroyObjects = GameObject.FindGameObjectsWithTag("Player");

        foreach (GameObject obj in dontDestroyObjects)
        {
            Destroy(obj);
        }
    }


}
