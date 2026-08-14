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



    
    public void Find3D_Object()
    {
        if (!view.IsMine) return;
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
        // Handle surprise box interaction
        if (tr.TryGetComponent(out SupriceBoxManager supriceBox))
        {
            HandleSurpriseBoxInteraction(supriceBox, tr);
            return; // Exit early to avoid unnecessary checks
        }

        // Check if the player is controlled by the local user and hasn't finished the game
        if (!view.IsMine || GetComponent<ThirdPersonCharacterMove>().playerFinished) return;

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

        BombExplosion();
        view.RPC("BombExplosion", RpcTarget.All);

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
        // MainButtomSystem();
        view.RPC("MainButtomSystem", RpcTarget.All);
    }

    [PunRPC]
    public void MainButtomSystem()
    {
        if (InvetoryList == null) return;
        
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
            view.RPC("BombSpawn", RpcTarget.All);
        }
        if (_SupriceBoxManager.speedBoost)
        {
            StartCoroutine(SpeedBoostTime());
        }
        if (_SupriceBoxManager.banana)
        {
            BananaSpawn();
            view.RPC("BananaSpawn", RpcTarget.All);
        }
        if (_SupriceBoxManager.rocket)
        {
            RocketSpawn();
        }
        if (_SupriceBoxManager.lightning)
        {
            photonView.RPC("LightningSpawn", RpcTarget.Others);
        }
        
        if (SupriceBoxManager.noLimitHealth)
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

    [PunRPC]
    public void RocketSpawn()
    {
        rocketObject.GetComponent<Missile>()._target = closestPlayer.GetComponent<Target>();
        Vector3 playerPosition = new Vector3(closestPlayer.transform.position.x, closestPlayer.transform.position.y + 50f, closestPlayer.transform.position.z - 50f);
        Instantiate(rocketObject, playerPosition, Quaternion.identity);
    }


    [PunRPC]
    public void LightningSpawn()
    {
        foreach (GameObject player in playersWithoutMe)
        {
            GameObject spawnedLightning = PhotonNetwork.Instantiate(
                lightningObject.name, 
                new Vector3(player.transform.position.x, player.transform.position.y + 6f, player.transform.position.z), 
                lightningObject.transform.rotation
            );

            spawnedLightning.transform.SetParent(player.transform);
        }
    }

    [PunRPC]
    void ActivateShieldForEveryone()
    {
        StartCoroutine(NoLimitHealthActivate());
    }
    public IEnumerator NoLimitHealthActivate()
    {
        shield.SetActive(true);
        yield return new WaitForSeconds(5f);
        shield.SetActive(false);
        SupriceBoxManager.noLimitHealth = false;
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
        if (SupriceBoxManager.noLimitHealth) return;
        player_3D.SetActive(false);
        GetComponent<ThirdPersonCharacterMove>().playerCamera.GetComponent<CameraFollow>().CameraShake();
        supriseButton.GetComponent<Button>().enabled = false;
        ThirdPersonCharacterMove.stop = true;
        Vector3 belongsPlayer_Position = new Vector3(transform.position.x, transform.position.y+1, transform.position.z+1);
        PoolManager.Instance.Spawn(Blood, belongsPlayer_Position, Quaternion.identity, bloodLifetime);
        GetComponent<ThirdPersonCharacterMove>().currentSpeed = 0;
        CameraFollow.target = null;

        if (!view.IsMine) return;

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

    public IEnumerator KillTimer()
    {
        yield return new WaitForSeconds(1f);
        backToLife = false;
        GetComponent<ThirdPersonCharacterMove>().FindPlayerCameraFollow();
        player_3D.SetActive(true);
        view.RPC("PlayerActiveSet", RpcTarget.Others);


        StartCoroutine(backToLifeTimerDown());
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

    public IEnumerator backToLifeTimerDown()
    {
        yield return new WaitForSeconds(1f);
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