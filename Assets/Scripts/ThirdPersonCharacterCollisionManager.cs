using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using UnityEngine.EventSystems;
using Photon.Pun;
using UnityEngine.VFX;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using System.Linq;

public class ThirdPersonCharacterCollisionManager : MonoBehaviourPun
{
    public static bool backToLife, boost;
    // public float backToLifeTimer;
    public TMP_Text coins_Text, inventoryListCount_Text;
    public int coins;
    public List<GameObject> InvetoryList;
    public Image supriceButtonIcon;
    public PhotonView view;
    public GameObject BombObj, BananaObject, supriseButton, rocketObject, lightningObject;
    public GameObject Explosion, Blood;
    private GameObject player_3D;
    public int playerFinishPlace, pushForce;

    public BombWorkSystem bomb;
    public VisualEffect magicPoofVFX, blueSmokePoofVFX;
    public Vector3 lastSpawnPoint;

    public bool isGrounded = true;
    public float distance;  // distance from object to ground
    public LayerMask groundLayer;  // layer mask for the ground

    public SoundEffects soundEffects;

    public GameObject closestPlayer;
    public GameObject decalExplosionPrefab;
    public static bool noPlayers;
    public GameObject lastStructureCollide, shield;

    /// <summary>
    /// המגן של השחקן הזה בלבד.
    ///
    /// קודם המגן נשען על SupriceBoxManager.noLimitHealth שהיה static: דגל
    /// אחד לכל השחקנים ולכל התיבות. RandomizeSupriceID מאפס אותו בכל איסוף
    /// תיבה, כך שדי היה בכך ששחקן כלשהו — גם מרוחק, כי ענף התיבה ב-
    /// OnTriggerEnter רץ לפני בדיקת IsMine — ייגע בתיבה כדי לכבות את המגן
    /// שלך באמצע. הנגיעה הבאה במים הרגה. השדה הזה נכתב רק דרך ה-RPC של
    /// הפעלת המגן ומתאפס רק בסוף הטיימר שלו.
    /// </summary>
    public bool shieldActive;

    [Tooltip("שניות שהשחקן מרותק אחרי מוות, לפני שהוא ממשיך לרוץ.")]
    [SerializeField] private float respawnFreezeSeconds = 3f;

    [Tooltip("כמה זמן המגן מחזיק, בשניות.")]
    [SerializeField] private float shieldSeconds = 5f;
    public CameraFollow _CameraFollow;
    [SerializeField] private float fallForce;
    public GameObject ringPrefab;

    // זמני חיים בבריכה. נגזרו מ-(duration + startLifetime מקסימלי) חלקי
    // simulationSpeed, בתוספת חצי שנייה מרווח: זמן קצר מהאפקט חותך אותו
    // באמצע הנגינה. מסודרים כשדות כדי שאפשר יהיה לכייל באינספקטור.
    [Header("Pool lifetimes (seconds)")]
    [SerializeField] private float explosionLifetime = 10.5f;   // 8 מערכות, הגרועה: 5 + 5
    [SerializeField] private float decalExplosionLifetime = 10.5f;   // אין חלקיקים לגזור מהם
    [SerializeField] private float bloodLifetime = 6.5f;        // 1 + 5
    [SerializeField] private float ringLifetime = 3.4f;         // (5 + 0.75) / 2
    [SerializeField] private float bombLifetime = 30f;          // מלכודת לשחקן שמאחור
    [SerializeField] private float bananaLifetime = 30f;

    public Volume postProcessingVolume;
    public Vignette vignette;

    public GameObject[] respawnObjects;

    public GameObject inventoryCount;

    private  int itemCount;

    
    public int myPlace;

    public GameObject[] playersWithoutMe;



    
    /// <summary>
    /// נפתר אצל *כל* הלקוחות, לא רק אצל הבעלים.
    ///
    /// Kill הוא PunRPC ורץ אצל כולם, והשורה הראשונה בו מסתירה את player_3D.
    /// כל עוד השדה התמלא רק כש-view.IsMine, מותו של שחקן מרוחק זרק
    /// NullReference אצל כל שאר הלקוחות — ולכן גם דם, גם הסתרת הדמות וגם
    /// כל המשך ה-RPC פשוט לא קרו עבורו.
    /// </summary>
    public void Find3D_Object()
    {
        player_3D = GetComponentInChildren<ThirdPersonAnimationsController>()?.gameObject;
    }

    public void FindAllPlayersWithoutMe()
    {
        FinishLine FinishLinePlayers = FindObjectOfType<FinishLine>();
        if (FinishLinePlayers == null || FinishLinePlayers.players == null) return;
        playersWithoutMe = FinishLinePlayers.players.Where(player => player != gameObject).ToArray();
    }


    private void Start()
    {
        if (!view.IsMine) return;

        respawnObjects = GameObject.FindGameObjectsWithTag("Respawn");
        backToLife = true;
        view = GetComponent<PhotonView>(); 

        myRacePlace();
        PrewarmPools();
    }

    /// <summary>
    /// יצירת המלאי בטעינה ולא בפיצוץ הראשון באמצע מירוץ.
    ///
    /// רק אצל השחקן המקומי: הבריכות משותפות לפי פריפאב ב-PoolManager, ולכן
    /// חימום אחד משרת גם את הפיצוצים של השחקנים המרוחקים על המסך הזה.
    /// </summary>
    private void PrewarmPools()
    {
        PoolManager pools = PoolManager.Instance;

        pools.GetPool(Explosion, 2);
        pools.GetPool(decalExplosionPrefab, 2);
        pools.GetPool(Blood, 2);
        pools.GetPool(ringPrefab, 1);
        pools.GetPool(BombObj, 2);
        pools.GetPool(BananaObject, 2);
    }

    public void myRacePlace()
    {
        playerFinishPlace = PlayerPrefs.GetInt("playerFinishPlace");
    }

    private void OnCollisionEnter(Collision col)
    {
        if (view.IsMine) 
        {
            if (col.gameObject.CompareTag("KillZone"))
            {
                // lastSpawnPoint = col.gameObject.GetComponent<KillerSpawnPoint>().mySpawnPoint.transform.position;
                soundEffects.PlayPlayerKilledSound();
                Kill();
            }
            if (col.gameObject.CompareTag("StandZone"))
            {
                PoolManager.Instance.Spawn(ringPrefab, new Vector3(player_3D.transform.position.x, player_3D.transform.position.y + 0.1f, player_3D.transform.position.z), Quaternion.identity, ringLifetime);
            }

            // if (col.gameObject.CompareTag("Player"))
            // {
            //     Vector3 pushDirection = (col.transform.position - transform.position).normalized;
                
            //     // Calculate push direction for both characters
            //     Vector3 selfPushDirection = -pushDirection;
            //     Vector3 otherPushDirection = pushDirection;

            //     // Add force to both characters
            //     GetComponent<Rigidbody>().AddForce(selfPushDirection * pushForce, ForceMode.Impulse);
            //     col.gameObject.GetComponent<Rigidbody>().AddForce(otherPushDirection * pushForce, ForceMode.Impulse);
            // }

            if (col.gameObject.layer == 8)
            {
                lastStructureCollide = col.gameObject;
                Vector3 lastPos = lastStructureCollide.transform.position;
                PlayerPrefs.SetFloat("playerLastPos_x", lastPos.x);
                PlayerPrefs.SetFloat("playerLastPos_y", lastPos.y);
                PlayerPrefs.SetFloat("playerLastPos_z", lastPos.z);
            }
        }
    }




    public void OnTriggerEnter(Collider tr)
    {
        // ענף התיבה נמצא עכשיו *אחרי* בדיקת הבעלות. קודם הוא רץ לפניה, ולכן
        // מעבר של שחקן מרוחק בתיבה הריץ RandomizeSupriceID גם על הלקוח שלך
        // ודרס את מצב הפריט והמגן שלך.
        if (!view.IsMine || GetComponent<ThirdPersonCharacterMove>().playerFinished) return;

        // Handle surprise box interaction
        if (tr.TryGetComponent(out SupriceBoxManager supriceBox))
        {
            HandleSurpriseBoxInteraction(supriceBox, tr);
            return; // Exit early to avoid unnecessary checks
        }

        HandleTriggerEvents(tr);
    }

    // Method for handling surprise box interaction
    private void HandleSurpriseBoxInteraction(SupriceBoxManager supriceBox, Collider tr)
    {
        supriceBox.playerPosition = myPlace;
        supriceBox.RandomizeSupriceID();
        supriceButtonIcon.sprite = supriceBox.supriceButtonIcon;
        InvetoryList.Add(tr.gameObject);
        
        itemCount = InvetoryList.Count;
        inventoryListCount_Text.text = itemCount.ToString();
        if (itemCount > 1 && !inventoryCount.activeInHierarchy)
        {
            inventoryCount.SetActive(true);
        }


        if (view.IsMine)
        {
            tr.gameObject.SetActive(false);
        }

        supriseButton.GetComponent<Animator>().Play("SupriseboxButton");
        soundEffects.PlaySurpriseBoxBreakSound();
        ActivateBluePoofVFX();
        photonView.RPC("ActivateBluePoofVFX", RpcTarget.Others);
    }

    // Method for handling various trigger events
    private void HandleTriggerEvents(Collider tr)
    {
        ThirdPersonCharacterMove characterMove = GetComponent<ThirdPersonCharacterMove>();

        switch (tr.gameObject.tag)
        {
            case "JumpZone":
                if (isGrounded) characterMove.Jump();
                break;

            case "Boost":
                StartCoroutine(characterMove.Boost());
                break;

            case "Coin":
                HandleCoinCollection(tr);
                break;

            case "Bomb":
                HandleBombCollision(tr);
                break;
            
            case "Hole":
                HoleFall(tr);
                break;

            case "Banana":
                HandleBananaCollision(tr);
                break;
        }
    }

    // Coin collection logic
    private void HandleCoinCollection(Collider tr)
    {
        tr.gameObject.SetActive(false);
        coins++;
        coins_Text.text = coins.ToString();
    }

    // Handle bomb collision
    private void HandleBombCollision(Collider tr)
    {
        BombWorkSystem bomb = tr.GetComponent<BombWorkSystem>();
        if (bomb.belongsPlayer == gameObject) return;

        // Others ולא All: המתודה כבר נקראה מקומית בשורה שמעליה, ו-All היה
        // מפוצץ פעמיים אצל הלקוח הזה.
        BombExplosion();
        view.RPC("BombExplosion", RpcTarget.Others);

        Kill();
        view.RPC("Kill", RpcTarget.Others);
    }

    private void HoleFall(Collider tr)
    {
        if (isGrounded || GetComponent<ThirdPersonCharacterMove>().isJumping) return;
        Debug.Log("Fall");
        // Time.timeScale = 0;

        GetComponent<Rigidbody>().AddForce(Vector3.down * fallForce, ForceMode.Acceleration);
    }

    // Handle banana collision
    private void HandleBananaCollision(Collider tr)
    {
        BombWorkSystem bomb = tr.GetComponent<BombWorkSystem>();
        if (bomb.belongsPlayer == gameObject) return;

        player_3D.GetComponent<ThirdPersonAnimationsController>().BananaFallingAnimation();
        StartCoroutine(BananaFell());
        ThirdPersonCharacterMove.stop = true;
    }


    // public void OnTriggerEnter(Collider tr)
    // {
    //     if (tr.TryGetComponent(out SupriceBoxManager supriceBox))
    //     {
    //         supriceBox.RandomizeSupriceID();
    //         supriceButtonIcon.sprite = supriceBox.supriceButtonIcon;
    //         InvetoryList.Add(tr.gameObject);
    //         if (view.IsMine)
    //         {
    //             tr.gameObject.SetActive(false);
    //         }

    //         supriseButton.GetComponent<Animator>().Play("SupriseboxButton");

    //         soundEffects.PlaySurpriseBoxBreakSound();
    //         ActivateBluePoofVFX();
    //         photonView.RPC("ActivateBluePoofVFX", RpcTarget.Others);
    //     }

    //     if (!view.IsMine || GetComponent<ThirdPersonCharacterMove>().playerFinished) return;


    //     if (tr.gameObject.CompareTag("JumpZone") && isGrounded)
    //     {
    //         // Call a method to handle the logic when the player enters the jump zone if needed.
    //         GetComponent<ThirdPersonCharacterMove>().Jump();
    //     }

    //     if (tr.gameObject.CompareTag("Hole"))
    //     {
    //         GetComponent<ThirdPersonCharacterMove>().currentSpeed =  GetComponent<ThirdPersonCharacterMove>().m_Speed;
    //     }

    //     switch (tr.gameObject.tag)
    //     {
    //         case "Boost":
    //             StartCoroutine(GetComponent<ThirdPersonCharacterMove>().Boost());
    //             break;
    //         case "Coin":
    //             tr.gameObject.SetActive(false);
    //             coins++;
    //             coins_Text.text = coins.ToString();
    //             break;
    //         case "Bomb":
    //             bomb = tr.GetComponent<BombWorkSystem>();
    //             if (bomb.belongsPlayer != this.gameObject)
    //             {
    //                 BombExplosion();
    //                 view.RPC("BombExplosion", RpcTarget.All);
    //                 Kill();

    //                 view.RPC("Kill", RpcTarget.Others);
    //             }
    //             break;
    //         case "Banana":
    //             bomb = tr.GetComponent<BombWorkSystem>();
    //             if (bomb.belongsPlayer != this.gameObject)
    //             {
    //                 _ThirdPersonAnimationsController.BananaFallingAnimation();
    //                 StartCoroutine(BananaFell());
    //                 ThirdPersonCharacterMove.stop = true;
    //             }
    //             break;
    //     }
    // }

    [PunRPC]
    public void ActivateBluePoofVFX()
    {
        blueSmokePoofVFX.Play();
    }

    public IEnumerator BananaFell()
    {
        yield return new WaitForSeconds (2.8f);
        ThirdPersonCharacterMove.stop = false;
    }
    
    public void MainButtom()
    {
        if (!view.IsMine) return;

        // רץ מקומית בלבד. קודם זה היה RPC אל RpcTarget.All, כלומר
        // MainButtomSystem רץ אצל כל לקוח, וכל לקוח שלח בתורו RPC נוסף אל
        // All — פצצה אחת הפכה ל-N+N² פצצות. חמור מזה: אצל לקוח מרוחק
        // InvetoryList ריק, ולכן Count-1 היה 1- והשורה הבאה זרקה
        // ArgumentOutOfRange בכל לחיצה. השידור נעשה עכשיו פר-אפקט בלבד.
        MainButtomSystem();
    }

    [PunRPC]
    public void MainButtomSystem()
    {
        if (InvetoryList == null || InvetoryList.Count == 0) return;

        var itemCount = InvetoryList.Count - 1;
        inventoryListCount_Text.text = itemCount.ToString();

        if (itemCount < 2)
        {
            inventoryCount.SetActive(false);
        }

        var _SupriceBoxManager = InvetoryList[itemCount].GetComponent<SupriceBoxManager>();
        if (_SupriceBoxManager.bomb)
        {
            BombSpawn();
            view.RPC("BombSpawn", RpcTarget.Others);
        }
        if (_SupriceBoxManager.speedBoost)
        {
            StartCoroutine(SpeedBoostTime());
        }
        if (_SupriceBoxManager.banana)
        {
            BananaSpawn();
            view.RPC("BananaSpawn", RpcTarget.Others);
        }
        if (_SupriceBoxManager.rocket)
        {
            RocketSpawn();
        }
        if (_SupriceBoxManager.lightning)
        {
            LightningSpawn();
        }

        // נבדק הדגל של הפריט שנעשה בו שימוש, לא הדגל ה-static הגלובלי.
        if (_SupriceBoxManager.noLimitHealth)
        {
            photonView.RPC("ActivateShieldForEveryone", RpcTarget.All);
        }

        InvetoryList.RemoveAt(itemCount);
    }


    [PunRPC]
    public void BombSpawn()
    {
        Vector3 playerPosition = new Vector3(player_3D.transform.position.x, player_3D.transform.position.y + 2f, player_3D.transform.position.z);
        magicPoofVFX.Play();
        soundEffects.SupriseDropSound();

        GameObject bomb = PoolManager.Instance.Spawn(BombObj, playerPosition, Quaternion.identity, bombLifetime);
        if (bomb == null) return;

        // הבעלות נכתבת על המופע, לא על הפריפאב. הקוד המקורי כתב אל הפריפאב
        // וסמך על כך שההעתקה קורית בשורה הבאה. מופע שחומם מראש נוצר לפני
        // הכתיבה הזאת, ולכן היה יוצא עם בעלות של הפעם הקודמת.
        bomb.GetComponent<BombWorkSystem>().belongsPlayer = gameObject;
    }

    
    [PunRPC]
    public void BananaSpawn()
    {
        Vector3 playerPosition = new Vector3(transform.position.x, transform.position.y + 0.5f, transform.position.z);
        magicPoofVFX.Play();
        soundEffects.SupriseDropSound();

        GameObject banana = PoolManager.Instance.Spawn(BananaObject, playerPosition, Quaternion.identity, bananaLifetime);
        if (banana == null) return;

        // אותו תיקון בעלות כמו ב-BombSpawn.
        banana.GetComponent<BombWorkSystem>().belongsPlayer = gameObject;
    }
    
    [PunRPC]
    public void BombExplosion()
    {
        Vector3 belongsPlayer_Position = new Vector3(transform.position.x, transform.position.y+1, transform.position.z+1);
        PoolManager.Instance.Spawn(Explosion, belongsPlayer_Position, Quaternion.identity, explosionLifetime);

        Vector3 decalExplosionPrefab_Position = new Vector3(transform.position.x, decalExplosionPrefab.transform.position.y, transform.position.z);
        PoolManager.Instance.Spawn(decalExplosionPrefab, decalExplosionPrefab_Position, Quaternion.Euler(new Vector3(90, 180, 0)), decalExplosionLifetime);
    }

    public IEnumerator SpeedBoostTime()
    {
        boost = true;
        GetComponent<ThirdPersonCharacterMove>().m_Speed *= 1.8f;
        view.RPC("TrailRendererActive", RpcTarget.All, true);

        yield return new WaitForSeconds (2f);

        boost = false;
        GetComponent<ThirdPersonCharacterMove>().m_Speed = PlayerPrefs.GetFloat("StartSpeed");
        view.RPC("TrailRendererActive", RpcTarget.All, false);
    }

    /// <summary>
    /// המתחרה הקרוב ביותר שנמצא *לפני* — שחקן אמיתי או בוט, שניהם נושאים
    /// את התג "Player". מחזיר null אם אני בראש המרוץ.
    /// </summary>
    private GameObject FindTargetAhead()
    {
        GameObject[] racers = GameObject.FindGameObjectsWithTag("Player");

        GameObject best = null;
        float bestDistance = Mathf.Infinity;

        foreach (GameObject racer in racers)
        {
            if (racer == null || racer == gameObject) continue;
            if (!IsPlayerAhead(racer)) continue;

            float d = Vector3.Distance(transform.position, racer.transform.position);
            if (d < bestDistance)
            {
                bestDistance = d;
                best = racer;
            }
        }

        return best;
    }

    /// <summary>
    /// הריגה של מתחרה כלשהו, בלי אכפת אם הוא שחקן או בוט.
    /// נקראת רק אצל הבעלים של המטרה.
    /// </summary>
    private void KillRacer(GameObject racer)
    {
        PhotonView racerView = racer.GetComponent<PhotonView>();
        if (racerView == null) return;

        if (racer.GetComponent<ThirdPersonCharacterCollisionManager>() != null)
        {
            racerView.RPC("Kill", RpcTarget.All);
            return;
        }

        if (racer.GetComponent<NPCMovementManager>() != null)
        {
            racerView.RPC("NpcKill", RpcTarget.All);
        }
    }

    public void RocketSpawn()
    {
        GameObject target = FindTargetAhead();
        if (target == null) return;

        PhotonView targetView = target.GetComponent<PhotonView>();
        if (targetView == null) return;

        photonView.RPC(nameof(RocketLaunch), RpcTarget.All, targetView.ViewID);
    }

    /// <summary>
    /// הטיל נורה אצל כל לקוח בנפרד.
    ///
    /// קודם הקוד כתב את ‎_target‎ אל ה*פריפאב* ורק אחר כך עשה Instantiate,
    /// והשתמש ב-Instantiate מקומי בלי רשת — כלומר אף אחד חוץ מהיורה לא ראה
    /// את הטיל, וכל שיגור דרס את המטרה של הפריפאב לפעם הבאה.
    /// </summary>
    [PunRPC]
    public void RocketLaunch(int targetViewID)
    {
        PhotonView targetView = PhotonView.Find(targetViewID);
        if (targetView == null) return;

        GameObject target = targetView.gameObject;

        Target targetComponent = target.GetComponent<Target>();
        if (targetComponent == null) return;

        Vector3 launchPosition = new Vector3(
            target.transform.position.x,
            target.transform.position.y + 50f,
            target.transform.position.z - 50f);

        GameObject rocket = Instantiate(rocketObject, launchPosition, Quaternion.identity);

        // הכתיבה היא אל המופע שנוצר, לא אל הפריפאב.
        Missile missile = rocket.GetComponent<Missile>();
        if (missile != null) missile._target = targetComponent;
    }

    public void LightningSpawn()
    {
        GameObject target = FindTargetAhead();
        if (target == null) return;

        PhotonView targetView = target.GetComponent<PhotonView>();
        if (targetView == null) return;

        photonView.RPC(nameof(LightningStrike), RpcTarget.All, targetView.ViewID);
    }

    /// <summary>
    /// ענן וברק מעל מתחרה אחד — הקרוב ביותר שלפני היורה.
    ///
    /// קודם זה נשלח אל RpcTarget.Others בלבד (כך שהיורה עצמו לא הריץ כלום),
    /// ורץ בלולאה על playersWithoutMe — כלומר ניסה להכות את *כל* השחקנים,
    /// מרשימה שכל לקוח בנה לעצמו ושהייתה null אם FinishLine לא הספיק למלא
    /// אותה. זו הייתה ה-NullReference ששתקה את הברק לגמרי.
    /// </summary>
    [PunRPC]
    public void LightningStrike(int targetViewID)
    {
        PhotonView targetView = PhotonView.Find(targetViewID);
        if (targetView == null) return;

        GameObject target = targetView.gameObject;

        GameObject bolt = Instantiate(
            lightningObject,
            new Vector3(target.transform.position.x, target.transform.position.y + 6f, target.transform.position.z),
            lightningObject.transform.rotation);

        bolt.transform.SetParent(target.transform);

        // רק הבעלים של המטרה הורג, אחרת חמישה לקוחות היו מריצים חמש הריגות
        // במקביל על אותו מתחרה.
        if (targetView.IsMine) StartCoroutine(LightningKill(target));
    }

    /// <summary>
    /// LightningSystem מדליק את killCollider אחרי 1.2 שניות (1 + 0.2).
    /// ההריגה מתוזמנת לאותו רגע כדי שייראה שהברק הוא שהרג.
    /// </summary>
    private IEnumerator LightningKill(GameObject target)
    {
        yield return new WaitForSeconds(1.2f);

        if (target == null) yield break;
        KillRacer(target);
    }

    [PunRPC]
    void ActivateShieldForEveryone()
    {
        StartCoroutine(NoLimitHealthActivate());
    }
    public IEnumerator NoLimitHealthActivate()
    {
        // הדגל נדלק וכבה יחד עם הוויזואל, על השחקן הזה בלבד. שום איסוף תיבה
        // של אף אחד לא נוגע בו יותר.
        shieldActive = true;
        shield.SetActive(true);

        yield return new WaitForSeconds(shieldSeconds);

        shield.SetActive(false);
        shieldActive = false;
    }

    private void Update()
    {
        if (!view.IsMine) return;

        if (InvetoryList.Count != 0)
        {
            var itemCount = InvetoryList.Count - 1;
            supriceButtonIcon.gameObject.SetActive(true);
            supriceButtonIcon.sprite = InvetoryList[itemCount].GetComponent<SupriceBoxManager>().supriceButtonIcon;
        }
        else
        {
            supriceButtonIcon.gameObject.SetActive(false);
        }

        // Search for the player closest to me:
        // 'closestPlayer' will hold the reference to the player closest to you based on the specified conditions.
        // You can perform any necessary operations with 'closestPlayer'.
        GameObject[] players = GameObject.FindGameObjectsWithTag("Player");
        float closestDistance = Mathf.Infinity;
        bool foundPlayerAhead = false;

        foreach (GameObject player in players)
        {
            if (player == gameObject)
                continue;

            float distance = Vector3.Distance(transform.position, player.transform.position);

            if (distance < closestDistance && IsPlayerAhead(player))
            {
                closestDistance = distance;
                closestPlayer = player;
                foundPlayerAhead = true;
            }
        }
        // If no player ahead was found, look for the closest player behind.
        if (!foundPlayerAhead)
        {
            closestDistance = Mathf.Infinity;
            foreach (GameObject player in players)
            {
                if (player == gameObject)
                    continue;

                float distance = Vector3.Distance(transform.position, player.transform.position);

                if (distance < closestDistance)
                {
                    closestDistance = distance;
                    closestPlayer = player;
                }
            }
        }

        if (closestPlayer == null) 
        {
            noPlayers = true;
            return;
        }
    }


    private bool IsPlayerAhead(GameObject player)
    {
        return player.transform.position.z > transform.position.z;
    }
    

    void FixedUpdate()
    {
        // Calculate the position to cast the ray from
        Vector3 rayOrigin = transform.position + (Vector3.up * 0.5f);

        RaycastHit hit;
        if (Physics.Raycast(rayOrigin, Vector3.down, out hit, distance, groundLayer) || GetComponent<ThirdPersonCharacterMove>().isWallRunning)
        {
            isGrounded = true;
        }
        else
        {
            isGrounded = false;
        }
    }


    [PunRPC]
    public void Kill()
    {
        // המגן של השחקן הזה, לא הדגל הגלובלי. זה מה שמונע את המוות במים
        // בזמן שהמגן דולק.
        if (shieldActive) return;

        // --- החלק המשותף: נראה אצל כל הלקוחות ---
        if (player_3D != null) player_3D.SetActive(false);

        Vector3 belongsPlayer_Position = new Vector3(transform.position.x, transform.position.y+1, transform.position.z+1);
        PoolManager.Instance.Spawn(Blood, belongsPlayer_Position, Quaternion.identity, bloodLifetime);

        if (!view.IsMine) return;

        // --- מכאן והלאה: רק אצל הבעלים ---
        //
        // כל מה שלמטה נגע במצב גלובלי או במצלמה. כשזה רץ בענף המשותף,
        // מוות של שחקן מרוחק כיבה את CameraFollow.target ואת ה-Button של
        // השחקן המקומי, ושלח CameraShake למצלמה שלא קיימת אצלו.
        ThirdPersonCharacterMove characterMove = GetComponent<ThirdPersonCharacterMove>();

        if (characterMove != null && characterMove.playerCamera != null)
        {
            CameraFollow follow = characterMove.playerCamera.GetComponent<CameraFollow>();
            if (follow != null) follow.CameraShake();
        }

        if (supriseButton != null) supriseButton.GetComponent<Button>().enabled = false;

        ThirdPersonCharacterMove.stop = true;
        if (characterMove != null) characterMove.currentSpeed = 0;
        CameraFollow.target = null;

        // ההקפאה מתחילה כאן, לא בעוד שנייה.
        //
        // קודם backToLife ירד רק בתוך KillTimer אחרי WaitForSeconds(1) —
        // ומכיוון ש-ThirdPersonCharacterMove.Update חוסם תנועה על
        // ‎!backToLife‎, בשנייה הראשונה שאחרי המוות השחקן היה בלתי נראה אבל
        // המשיך לרוץ. השורה יושבת אחרי בדיקת IsMine בכוונה: backToLife הוא
        // static, ולהוריד אותו בענף המשותף היה מקפיא את השחקן המקומי בכל
        // פעם ששחקן מרוחק מת.
        backToLife = false;

        StartCoroutine(KillTimer());
        GameObject closestRespawn = FindClosestRespawn();
        if (closestRespawn != null)
        {
            transform.position = closestRespawn.transform.position;
        }
        else
        {
            Debug.LogError("No Respawn points found!");
        }
    }

    /// <summary>
    /// שנייה של "מת" — הדמות מוסתרת והדם מתנגן — ואז הדמות חוזרת להיראות
    /// אבל עדיין מוקפאת עד תום respawnFreezeSeconds.
    /// </summary>
    public IEnumerator KillTimer()
    {
        const float deathVisualSeconds = 1f;

        yield return new WaitForSeconds(deathVisualSeconds);

        GetComponent<ThirdPersonCharacterMove>().FindPlayerCameraFollow();
        player_3D.SetActive(true);
        view.RPC("PlayerActiveSet", RpcTarget.Others);

        StartCoroutine(backToLifeTimerDown(Mathf.Max(0f, respawnFreezeSeconds - deathVisualSeconds)));
    }

    private GameObject FindClosestRespawn()
    {
        GameObject closest = null;
        float minDistance = Mathf.Infinity;

        foreach (GameObject obj in respawnObjects)
        {
            float distance = Vector3.Distance(transform.position, obj.transform.position);
            if (distance < minDistance)
            {
                minDistance = distance;
                closest = obj;
            }
        }
        return closest;
    }

    [PunRPC]
    public void PlayerActiveSet()
    {
        player_3D.SetActive(true);
    }

    public IEnumerator backToLifeTimerDown(float freezeSeconds = 1f)
    {
        yield return new WaitForSeconds(freezeSeconds);
        backToLife = true;
        GetComponent<ThirdPersonCharacterMove>().currentSpeed = GetComponent<ThirdPersonCharacterMove>().m_Speed;
        supriseButton.SetActive(true);
        supriseButton.GetComponent<Button>().enabled = true;
    }











    [PunRPC]
    public void CrownActivate()
    {
        var crownPositionScript = GetComponentInChildren<CrownPosition>();
        if (crownPositionScript != null)
        {
            crownPositionScript.CrownActivate();
        }
    }

    [PunRPC]
    public void CrownDeActivate()
    {
        var crownPositionScript = GetComponentInChildren<CrownPosition>();
        if (crownPositionScript != null)
        {
            crownPositionScript.CrownDeActivate();
        }
    }

}