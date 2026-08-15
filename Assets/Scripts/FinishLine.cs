using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TMPro;
using Photon.Pun;
using Photon.Realtime;
using PlayFab;
using PlayFab.ClientModels;
using System.Linq;


public class FinishLine : MonoBehaviourPunCallbacks
{
    public List<Transform> playerTransforms = new List<Transform>();
    public Dictionary<int, int> finishOrder = new Dictionary<int, int>();
    public Transform closestPlayer;
    public int finishPlayersCount;
    [SerializeField] private float slowTime;

    [Tooltip("שניות של ריצה במהירות מלאה אחרי חציית הקו, לפני שההאטה מתחילה.")]
    [SerializeField] private float runOutTime = 0.45f;

    [Tooltip("כמה מקומות מסיימים את המרוץ. כשהפודיום מתמלא, כולם עוברים לחדר המנצחים.")]
    [SerializeField] private int podiumSize = 3;

    public bool allPlayersFinished;

    public int myCoinsPrize;

    public TextMeshProUGUI finishListText; // Reference to the TMP_Text component

    public GameObject[] players;
    private ThirdPersonCharacterCollisionManager[] playerScripts;
    public ParticleSystem[] confettis;

    private Transform previousClosestPlayer;
    public PositionIndicator _PositionIndicator;

    public List<GameObject> finishedPlayers = new List<GameObject>();


    void Start() 
    {
        StartCoroutine(WaitForPlayersToSpawn());
        StartCoroutine(SelfEndGame());
    }

    private IEnumerator WaitForPlayersToSpawn()
    {
        yield return new WaitUntil(() => GameObject.FindGameObjectsWithTag("Player").Length > 0);
        FindPlayerTransforms();
    }

    public IEnumerator SelfEndGame()
    {
        yield return new WaitForSeconds(150f);
        StartCoroutine(FinishRoom());
    }

    private void Update()
    {       

        if (!WorldManager.startCompetition) return;

        // בדיקת הסיום רצה ראשונה ובכוונה. קודם היא הייתה אחרונה, אחרי
        // לוגיקת הכתר; חריגה שם — קישוט בלבד — הפילה את שאר Update בכל
        // פריים, והמשחק פשוט לא עבר לחדר המנצחים.
        CheckRaceOver();

        UpdatePlayersPlace();
        UpdateClosestPlayer();
    }

    /// <summary>
    /// המרוץ נגמר כשהפודיום התמלא, או כשכולם סיימו.
    /// הזמן הקצוב מטופל בנפרד ב-<see cref="SelfEndGame"/>.
    /// </summary>
    private void CheckRaceOver()
    {
        if (isSceneLoaded || !PhotonNetwork.IsMasterClient) return;

        int racers = playerTransforms.Count;
        if (racers == 0) return;

        // בחדר עם פחות משלושה מתחרים, הפודיום מתמלא כשכולם סיימו.
        bool podiumFull = finishedPlayers.Count >= Mathf.Min(podiumSize, racers);

        if (podiumFull || allPlayersFinished)
        {
            StartCoroutine(FinishRoom());
        }
    }

    private string GetPlacementText(int place)
    {
        switch (place)
        {
            case 1: return place + "st";
            case 2: return place + "nd";
            case 3: return place + "rd";
            default: return place + "th";
        }
    }

    private void UpdatePlayersPlace()
    {
        var activePlayers = players.Where(player => !finishedPlayers.Contains(player)).ToList();

        var playerDistances = activePlayers.Select(player => new
        {
            player,
            distance = Vector3.Distance(player.transform.position, transform.position)
        }).OrderBy(p => p.distance).ToList();

        // 1. Assign places based on the distance to the finish line for players who are still racing
        for (int i = 0; i < playerDistances.Count; i++)
        {
            var script = playerDistances[i].player.GetComponent<ThirdPersonCharacterCollisionManager>();
            if (script != null)
            {
                script.myPlace = i + 1 + finishedPlayers.Count; // Consider the number of finished players
                string placementText = GetPlacementText(script.myPlace);
                _PositionIndicator.myPlacement.text = placementText;
            }
            else
            {
                var npcScript = playerDistances[i].player.GetComponent<NPCMovementManager>();
                if (npcScript != null)
                {
                    npcScript.myPlace = i + 1 + finishedPlayers.Count; // Also for NPCs
                }
            }
        }

        // 2. Assign places for players who have already finished (maintaining order)
        int finishedPlace = 1;
        foreach (var finishedPlayer in finishedPlayers)
        {
            var script = finishedPlayer.GetComponent<ThirdPersonCharacterCollisionManager>();
            if (script != null)
            {
                script.myPlace = finishedPlace++;
            }
            else
            {
                var npcScript = finishedPlayer.GetComponent<NPCMovementManager>();
                if (npcScript != null)
                {
                    npcScript.myPlace = finishedPlace++;
                }
            }
        }
    }


    private void FindPlayerTransforms()
    {
        playerTransforms.Clear();
        players = GameObject.FindGameObjectsWithTag("Player");

        foreach (GameObject player in players)
        {
            var script = player.GetComponent<ThirdPersonCharacterCollisionManager>();
            if (script != null)
            {
                script.FindAllPlayersWithoutMe();
                playerTransforms.Add(player.transform);
            }
            else
            {
                var npcScript = player.GetComponent<NPCMovementManager>();
                if (npcScript != null)
                {
                    playerTransforms.Add(player.transform);
                }
            }
        }
    }

    public override void OnPlayerLeftRoom(Player otherPlayer)
    {
        base.OnPlayerLeftRoom(otherPlayer);
        FindPlayerTransforms();
    }

    private void UpdateClosestPlayer()
    {
        if (playerTransforms.Count == 0) return;

    Transform newClosestPlayer = playerTransforms
        .OrderBy(t => Mathf.Abs(t.position.z - transform.position.z))
        .FirstOrDefault();

        if (newClosestPlayer != closestPlayer)
        {
            if (closestPlayer != null)
            {
                var previousScript = closestPlayer.GetComponent<ThirdPersonCharacterCollisionManager>();
                if (previousScript != null)
                {
                    var playerPhotonView = previousScript.GetComponent<PhotonView>();
                    if (playerPhotonView != null)
                    {
                        playerPhotonView.RPC("CrownDeActivate", RpcTarget.All);
                    }
                }
                else if (PhotonNetwork.IsMasterClient)
                {
                    var previousNpcScript = closestPlayer.GetComponent<NPCMovementManager>();

                    if (previousNpcScript != null)
                    {
                        var NPCPhotonView = previousNpcScript.GetComponent<PhotonView>();
                        if (NPCPhotonView != null)
                        {
                            NPCPhotonView.RPC("CrownDeActivate", RpcTarget.All);
                        }
                    }
                }
            }

            previousClosestPlayer = closestPlayer; 
            closestPlayer = newClosestPlayer;

            if (closestPlayer != null)
            {
                var currentScript = closestPlayer.GetComponent<ThirdPersonCharacterCollisionManager>();
                if (currentScript != null)
                {
                    var playerPhotonView = currentScript.GetComponent<PhotonView>();
                    if (playerPhotonView != null)
                    {
                        playerPhotonView.RPC("CrownActivate", RpcTarget.All);
                    }
                }
                else if (PhotonNetwork.IsMasterClient)
                {
                    var currentNpcScript = closestPlayer.GetComponent<NPCMovementManager>();
                    if (currentNpcScript != null)
                    {
                        var NPCPhotonView = currentNpcScript.GetComponent<PhotonView>();
                        if (NPCPhotonView != null)
                        {
                            NPCPhotonView.RPC("CrownActivate", RpcTarget.All);
                        }
                    }
                }
            }
        }
    }


    
private void OnTriggerEnter(Collider other)
{
    if (!other.CompareTag("Player"))
        return;
                
    ThirdPersonCharacterMove characterMove = other.GetComponent<ThirdPersonCharacterMove>();
    if (characterMove != null)
    {
        if (characterMove.hasFinished)
            return;

        characterMove.hasFinished = true;
        finishedPlayers.Add(other.gameObject);

        PhotonView view = other.GetComponent<PhotonView>();

        // ספירה מקומית בלבד. הקריאה הקודמת שלחה RPC על ה-PhotonView של
        // השחקן, בעוד ש-IncrementFinishPlayerCount יושב על FinishLine —
        // PUN חיפש את המתודה על אובייקט השחקן, לא מצא, ורשם שגיאה. ממילא
        // כל לקוח רואה אצלו את כולם חוצים את הקו, כך שהספירה זהה בכולם.
        IncrementFinishPlayerCount(1);

        UpdateFinishListText(other.gameObject, false);
        characterMove.playerFinished = true;
        StartCoroutine(SlowDownPlayer(characterMove, characterMove.currentSpeed));

        int playerId = view != null ? view.Owner.ActorNumber : -1;
        if (!finishOrder.ContainsKey(playerId))
        {
            int place = finishOrder.Count + 1;
            finishOrder.Add(playerId, place);
            HandlePlayerFinishRewards(view, place);
        }
    }
    else
    {
        NPCMovementManager npcMove = other.GetComponent<NPCMovementManager>();
        if (npcMove != null)
        {
            if (npcMove.hasFinished)
                return;
            finishedPlayers.Add(other.gameObject);

            npcMove.hasFinished = true;

            IncrementFinishPlayerCount(1);
            UpdateFinishListText(npcMove.gameObject, true);

            int npcId = finishOrder.Count + 1; 
            if (!finishOrder.ContainsKey(npcId))
            {
                finishOrder.Add(npcId, npcId);
                HandlePlayerFinishRewards(null, npcId);
            }

        }
    }
}



    private void HandlePlayerFinishRewards(PhotonView view, int place)
    {
        // בוט מגיע לכאן עם view ריק (ראה הקריאה בענף ה-NPC). קודם הייתה
        // כאן גישה ישירה ל-view.IsMine, שזרקה NullReference בדיוק ברגע
        // שבוט חוצה את הקו — ובתוך OnTriggerEnter, כך שגם שאר הטיפול נפל.
        if (view == null || !view.IsMine)
            return;

        // Play confetti effects
        foreach (var confetti in confettis)
        {
            if (confetti != null)
            {
                var particleSystem = confetti.GetComponent<ParticleSystem>();
                if (particleSystem != null)
                {
                    Debug.Log("Playing confetti: " + confetti.name);
                    particleSystem.Play();
                }
                else
                {
                    Debug.LogError("No ParticleSystem found on: " + confetti.name);
                }
            }
            else
            {
                Debug.LogError("Confetti object is null!");
            }
        }

        // Save player finish position
        PlayerPrefs.SetInt("playerFinishPlace", place);

        // Grant rewards based on position
        int rewardAmount = place switch
        {
            1 => 250,
            2 => 200,
            3 => 100,
            _ => 0
        };

        if (rewardAmount > 0)
            GrantVirtualCurrency(rewardAmount, place);
        
        AddXPViaCloudScript(place);
    }

    public void GrantVirtualCurrency(int FunkyCoinsAmount, int place)
    {
        AddCurrency("FC", FunkyCoinsAmount); 

        if (place == 1)
        {
            AddCurrency("GB", 1);
        }
    }

    private void AddCurrency(string currencyCode, int amount)
    {
        var request = new AddUserVirtualCurrencyRequest
        {
            VirtualCurrency = currencyCode,
            Amount = amount
        };

        PlayFabClientAPI.AddUserVirtualCurrency(request, 
            result => Debug.Log($"Successfully added {amount} {currencyCode}"), 
            error => Debug.LogError($"Failed to add {currencyCode}: {error.ErrorMessage}")
        );
    }

    private void AddXPViaCloudScript(int place)
    {
        var functionRequest = new ExecuteCloudScriptRequest
        {
            FunctionName = "GrantXPBasedOnPlace",
            FunctionParameter = new { place = place },
            GeneratePlayStreamEvent = true
        };

        PlayFabClientAPI.ExecuteCloudScript(functionRequest,
            result =>
            {
                Debug.Log("Cloud Script executed successfully.");
                if (result.Error != null)
                {
                    Debug.LogError($"Cloud Script error: {result.Error.Message}");
                }
            },
            error => Debug.LogError($"Failed to execute Cloud Script: {error.ErrorMessage}")
        );
    }


    [PunRPC]
    public void IncrementFinishPlayerCount(int count)
    {
        finishPlayersCount += count;
        CheckAllPlayersFinished();
    }

    public void CheckAllPlayersFinished()
    {
        if (finishPlayersCount == playerTransforms.Count)
        {
            allPlayersFinished = true;
        }
    }

    private IEnumerator SlowDownPlayer(ThirdPersonCharacterMove characterMove, float initialSpeed)
    {
        // ריצה במהירות מלאה אל תוך אזור הסיום לפני שמתחילים להאט. בלי זה
        // ההאטה מתחילה על הקו עצמו והשחקן נעצר כמעט במקום, במקום לחצות
        // את הקו ולהיראות כמי שסיים מרוץ.
        if (runOutTime > 0f)
            yield return new WaitForSeconds(runOutTime);

        while (initialSpeed > 0f)
        {
            initialSpeed = Mathf.MoveTowards(initialSpeed, 0f, (initialSpeed / slowTime) * Time.deltaTime);

            if (characterMove.photonView.IsMine)
            {
                characterMove.currentSpeed = initialSpeed;
            }

            yield return null;
        }

        if (characterMove.photonView.IsMine)
        {
            characterMove.currentSpeed = 0f;
        }
    }

    private void UpdateFinishListText(GameObject finishedPlayer, bool isNPC)
    {
        string racerName;
        int place;

        if (!isNPC)
        {
            // הבדיקה הקודמת השוותה ל-null תוצאה של .name, שלעולם אינה null,
            // ולכן ענף ה"שחקן לא ידוע" לא רץ אף פעם. הבדיקה עברה לרכיבים עצמם.
            PlayerName nameComponent = finishedPlayer.GetComponentInChildren<PlayerName>();
            racerName = (nameComponent != null && nameComponent.mainPlayer != null)
                ? nameComponent.mainPlayer.name
                : "Unknown Player";

            place = finishedPlayer.GetComponent<ThirdPersonCharacterCollisionManager>().myPlace;
        }
        else
        {
            NPCData data = finishedPlayer.GetComponent<NPCData>();
            racerName = (data != null && data.myName_Text != null)
                ? data.myName_Text.text
                : "Unknown Player";

            place = finishPlayersCount;
        }

        finishListText.text += FormatFinishEntry(racerName, place);
    }

    /// <summary>
    /// שורה אחת ברשימת המסיימים.
    ///
    /// קודם הייתה כאן האמוג'י 🏁. TMP לא מרנדר אמוג'י בלי Sprite Asset
    /// מוגדר, ולכן היא הופיעה כריבוע ריק לפני כל שם. כאן משתמשים ב-Rich
    /// Text של TMP בלבד, שנתמך בכל פונט: צבע מדליה לשלושת הראשונים,
    /// מקום מודגש, ואז השם.
    /// </summary>
    private string FormatFinishEntry(string racerName, int place)
    {
        string color = place switch
        {
            1 => "#FFD54A",   // זהב
            2 => "#D8D8D8",   // כסף
            3 => "#E0955A",   // ארד
            _ => "#FFFFFF"
        };

        return $"<color={color}><b>{GetPlacementText(place)}</b>  {racerName}</color>\n";
    }



    /// <summary>
    /// כותב ל-PlayerPrefs את המקום הנוכחי של השחקן המקומי, בין אם חצה את
    /// קו הסיום ובין אם המרוץ נגמר תחתיו. חדר המנצחים קורא מכאן.
    /// </summary>
    private void SaveLocalPlayerPlace()
    {
        if (players == null) return;

        foreach (GameObject racer in players)
        {
            if (racer == null) continue;

            PhotonView racerView = racer.GetComponent<PhotonView>();
            if (racerView == null || !racerView.IsMine) continue;

            var script = racer.GetComponent<ThirdPersonCharacterCollisionManager>();
            if (script == null) continue;

            PlayerPrefs.SetInt("playerFinishPlace", script.myPlace);
            PlayerPrefs.Save();
            return;
        }
    }

    private bool isSceneLoaded = false;

    private IEnumerator FinishRoom()
    {
        if (isSceneLoaded)
            yield break;

        isSceneLoaded = true;

        // המקום של השחקן המקומי נשמר כאן, לפני המעבר.
        //
        // קודם playerFinishPlace נכתב רק ב-HandlePlayerFinishRewards, שרץ אך
        // ורק כשהשחקן באמת חצה את הקו. אבל CheckRaceOver מסיים את המרוץ ברגע
        // שהפודיום התמלא, ולכן מקום 4 ו-5 לא חוצים לעולם — הם נכנסו לחדר
        // המנצחים עם ערך תקוע ממרוץ קודם, ו-TryGetValue בחדר לא מצא עבורם
        // מיקום, אז הם נוצרו ב-Vector3.zero.
        SaveLocalPlayerPlace();

        yield return new WaitForSeconds(2f);

        PhotonNetwork.CurrentRoom.IsOpen = false;
        PhotonNetwork.CurrentRoom.IsVisible = false;

        if (PhotonNetwork.IsMasterClient)
        {
            PhotonNetwork.LoadLevel("FinishRoom");
        }
    }
}
