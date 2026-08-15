using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using Photon.Pun;
using UnityEngine.UIElements;

public class NPCMovementManager : MonoBehaviourPun
{
    public NavMeshAgent agent;
    public Transform finishPoint;
    // Start is called before the first frame update
    public bool stop;
    private ThirdPersonAnimationsController _ThirdPersonAnimationsController;
    public Animator m_Animator;
    public bool isGrounded;
    public float distance;  // distance from object to ground
    public LayerMask groundLayer;  // layer mask for the ground

    public int myPlace;

    public SupriceBoxManager[] supriceBoxManager;
    public SupriceBoxManager closestBox = null;
    float closestDistance = Mathf.Infinity;

    public bool hasFinished = false;

    [Header("Bot feel")]
    [Tooltip("How far ahead the bot will look for a pickup worth detouring to.")]
    [SerializeField] private float boxLookAhead = 25f;
    [Tooltip("How far sideways the bot will leave its lane for a pickup.")]
    [SerializeField] private float boxLookSideways = 12f;
    [Tooltip("Per-bot speed spread, as a fraction of the agent's authored speed.")]
    [SerializeField] private float speedVariation = 0.12f;
    [Tooltip("Seconds between destination updates. Every frame is wasted pathfinding.")]
    [SerializeField] private float repathInterval = 0.25f;

    private bool wasRacing;
    private Vector3 raceGoal;
    private bool raceGoalFound;
    private float nextRepathTime;
    private float appetiteForPickups;

    [Header("Death")]
    [Tooltip("שניות שהבוט שוכב מת לפני שהוא חוזר לנקודת ההחייאה.")]
    [SerializeField] private float respawnFreezeSeconds = 3f;

    [Header("Clumsiness")]
    [Tooltip("כל כמה שניות נבדק אם הבוט עושה טעות ונופל למים.")]
    [SerializeField] private float diveCheckInterval = 7f;
    [Tooltip("הסיכוי, בכל בדיקה, שהבוט יסטה מהמסלול אל המים וימות.")]
    [Range(0f, 1f)][SerializeField] private float diveChance = 0.15f;
    [Tooltip("מהירות ההליכה אל המים בזמן סטייה.")]
    [SerializeField] private float diveSpeed = 6f;
    [Tooltip("תקרת זמן לסטייה, כדי שבוט לא ייתקע בהליכה לנצח.")]
    [SerializeField] private float diveTimeout = 4f;

    private bool isDead;
    private bool isDiving;
    private Vector3 diveTarget;
    private float diveEndsAt;
    private float nextDiveCheck;
    private GameObject[] respawnObjects;

    public void Find3D_Object()
    {
        _ThirdPersonAnimationsController = GetComponentInChildren<ThirdPersonAnimationsController>();

        if (_ThirdPersonAnimationsController == null)
        {
            Debug.LogError("ThirdPersonAnimationsController is null");
        }
    }

    

    void Start()
    {
        agent = GetComponent<NavMeshAgent>();
        m_Animator = m_Animator.gameObject.GetComponent<Animator>();

        // Constant for the whole life of the NPC; no reason to reassign it every frame.
        m_Animator.applyRootMotion = false;

        ResolveRaceGoal();
        TuneAgent();

        respawnObjects = GameObject.FindGameObjectsWithTag("Respawn");

        // פיזור ראשוני של בדיקת הסטייה, אחרת כל הבוטים בודקים באותו פריים
        // וכולם נופלים למים יחד.
        nextDiveCheck = Time.time + diveCheckInterval * Mathf.Repeat(appetiteForPickups + 0.37f, 1f);

        wasRacing = false;
        SetAgentStopped(true);
    }

    /// <summary>
    /// The one fixed point every bot is running towards. This used to be <see cref="finishPoint"/>,
    /// which is a *child* of the bot sitting 163 units along its local Z - so the destination swung
    /// around every time the agent turned, and the bot chased a carrot it could never reach. That
    /// feedback loop is what made them weave instead of run.
    /// </summary>
    private void ResolveRaceGoal()
    {
        FinishLine finish = FindObjectOfType<FinishLine>();

        if (finish != null)
        {
            raceGoal = finish.transform.position;
            raceGoalFound = true;
            return;
        }

        // No finish line in this scene (the waiting room, for instance). Fall back to straight
        // down the track in world space, which is still stable, unlike the child transform.
        raceGoal = transform.position + Vector3.forward * 500f;
        raceGoalFound = false;
    }

    private void TuneAgent()
    {
        if (agent == null) return;

        // Deterministic per-bot variation. Every client simulates the NPCs locally - nothing about
        // them is network-synced - so seeding from the ViewID keeps all clients in agreement where
        // Random.Range would quietly drift them apart.
        int seed = photonView != null ? photonView.ViewID : GetEntityId().GetHashCode();
        float spread = Mathf.Repeat(seed * 0.6180339887f, 1f) * 2f - 1f;   // -1..1, evenly scattered

        agent.speed *= 1f + spread * speedVariation;
        appetiteForPickups = Mathf.Repeat(seed * 0.3819660112f, 1f);       // 0..1

        // A racer does not ease to a halt near every waypoint. Auto-braking on top of a close
        // destination was a large part of the hesitant, stop-start movement.
        agent.autoBraking = false;
        agent.acceleration = Mathf.Max(agent.acceleration, agent.speed * 2f);
        agent.angularSpeed = Mathf.Max(agent.angularSpeed, 360f);
        agent.stoppingDistance = 0f;
    }

    // Update is called once per frame
    void Update()
    {
        // The skin - and with it the animation controller - is instantiated one frame after the
        // NPC itself, so this is still null on the first frame.
        if (_ThirdPersonAnimationsController == null) return;

        // בוט מת אינו רץ, אינו מחפש תיבות ואינו סוטה. ההחייאה מטופלת
        // בקורוטינה של NpcKill.
        if (isDead) return;

        if (isDiving)
        {
            AdvanceDive();
            return;
        }

        bool racing = WorldManager.startCompetition && !hasFinished;

        if (racing != wasRacing)
        {
            wasRacing = racing;
            SetAgentStopped(!racing);
        }

        if (racing) MaybeStartDive();

        if (!racing)
        {
            // FindSupriceBox is what hands the agent a destination, so keeping it out of this
            // branch is what actually holds the NPCs on the start line.
            _ThirdPersonAnimationsController.IdleAnimation();
            return;
        }

        FindSupriceBox();

        _ThirdPersonAnimationsController.RunAnimation();

        if(!isGrounded)
        {
            _ThirdPersonAnimationsController.FallingAnimation();
        }
    }

    private void SetAgentStopped(bool stopped)
    {
        stop = stopped;

        // איפוס המהירות הזוויתית של הגוף הפיזיקלי.
        //
        // ה-Rigidbody של הבוט אינו קינמטי, וה-constraints שלו נעלו רק את
        // סיבוב X ו-Z. סיבוב Y נשאר חופשי ו-angularDrag הוא 0, ולכן כל
        // התנגשות בקו הסיום — ושם כולם נערמים — מכניסה סחרור סביב Y
        // שדבר אינו מדכא. כל עוד הסוכן רץ הוא כותב סיבוב ומסתיר את זה;
        // ברגע שהוא נעצר, הסחרור נשאר לבדו וזה מה שנראה על המסך.
        if (stopped)
        {
            Rigidbody body = GetComponent<Rigidbody>();
            if (body != null)
            {
                body.angularVelocity = Vector3.zero;
                body.linearVelocity = Vector3.zero;
            }
        }

        // There is no baked NavMesh in the waiting room, and touching an agent that is not on
        // one logs an error every frame.
        if (agent == null || !agent.isActiveAndEnabled || !agent.isOnNavMesh) return;

        if (stopped)
        {
            agent.ResetPath();
            agent.velocity = Vector3.zero;
        }

        agent.isStopped = stopped;
    }


    void FixedUpdate()
    {
        // Calculate the position to cast the ray from
        Vector3 rayOrigin = transform.position + (Vector3.up * 0.5f);

        RaycastHit hit;
        if (Physics.Raycast(rayOrigin, Vector3.down, out hit, distance, groundLayer))
        {
            isGrounded = true;
        }
        else
        {
            isGrounded = false;
        }
    }

public void FindSupriceBox()
{
    if (agent == null || !agent.isActiveAndEnabled) return;

    if (!EnsureOnNavMesh()) return;

    // Pathfinding every frame for a destination hundreds of units away is pure waste, and it is
    // also what made the steering jittery - the agent never got to commit to a corner.
    if (Time.time < nextRepathTime) return;
    nextRepathTime = Time.time + repathInterval;

    // The goal is resolved once, but the finish line only exists after the race scene has built
    // itself, so keep trying until we have it.
    if (!raceGoalFound) ResolveRaceGoal();

    int boxIndex = FindBoxAhead();

    if (boxIndex >= 0)
    {
        SupriceBoxManager box = supriceBoxManager[boxIndex];

        agent.SetDestination(box.transform.position);

        if (Vector3.Distance(transform.position, box.transform.position) < 1.5f)
        {
            // Null the slot instead of rebuilding the array - same effect, no allocation.
            supriceBoxManager[boxIndex] = null;
            closestBox = null;
        }
        else
        {
            closestBox = box;
        }

        return;
    }

    closestBox = null;

    // The critical part: there is ALWAYS a destination. The old code returned early when no box
    // was in range, so a bot with an empty box list - which is every bot until SupriceBoxManager
    // registers itself, and every bot on a map with no boxes left - simply stood on the start
    // line playing the run animation.
    agent.SetDestination(raceGoal);
}

/// <summary>
/// Index into <see cref="supriceBoxManager"/> of the nearest pickup that is actually worth a
/// detour, or -1. Only boxes *ahead* count: the old version compared Mathf.Abs of the Z delta, so
/// a box the bot had already run past was just as attractive as one in front, and the bots kept
/// turning around to go back for it.
/// </summary>
private int FindBoxAhead()
{
    if (supriceBoxManager == null) return -1;

    // Low-appetite bots ignore pickups and just race, which is what spreads them out naturally.
    float lookAhead = boxLookAhead * appetiteForPickups;
    if (lookAhead < 1f) return -1;

    Vector3 position = transform.position;

    int best = -1;
    float bestForward = float.MaxValue;

    for (int i = 0; i < supriceBoxManager.Length; i++)
    {
        SupriceBoxManager box = supriceBoxManager[i];
        if (box == null) continue;

        Vector3 delta = box.transform.position - position;

        // The track is built along +Z (MapBuilder lays the parts out at z = 0, 300, ...), so
        // "ahead" is simply a positive Z delta.
        if (delta.z <= 0f || delta.z > lookAhead) continue;
        if (Mathf.Abs(delta.x) > boxLookSideways) continue;

        if (delta.z < bestForward)
        {
            bestForward = delta.z;
            best = i;
        }
    }

    return best;
}

/// <summary>
/// Returns false while the bot has no NavMesh under it. Recovers by snapping to the nearest
/// walkable point when one is close enough.
/// </summary>
private bool EnsureOnNavMesh()
{
    if (agent.isOnNavMesh) return true;

    if (NavMesh.SamplePosition(transform.position, out NavMeshHit hit, 5f, NavMesh.AllAreas))
    {
        agent.Warp(hit.position);
        return agent.isOnNavMesh;
    }

    return false;
}

public void FindClosestSupriceBox()
{
    int index = FindBoxAhead();
    closestBox = index >= 0 ? supriceBoxManager[index] : null;
}





    // ---------------------------------------------------------------------
    // מוות
    //
    // עד כאן לבוטים לא הייתה בכלל דרך למות: אין ב-NPCMovementManager שום
    // OnTriggerEnter, OnCollisionEnter או Kill, ולכן פצצות, ברקים ואזורי
    // הריגה פשוט לא נגעו בהם. וגם אם היו — ה-NavMeshAgent מצמיד אותם
    // לרשת הניווט, שנאפית רק על קרקע הליכה, כך שהם לעולם לא נכנסים למים
    // מעצמם. מכאן שתי התוספות: טיפול נזק אמיתי, וסטייה מכוונת ואקראית
    // אל המים.
    // ---------------------------------------------------------------------

    private void OnCollisionEnter(Collision col)
    {
        if (isDead) return;

        if (col.gameObject.CompareTag("KillZone")) RequestKill();
    }

    private void OnTriggerEnter(Collider tr)
    {
        if (isDead) return;

        switch (tr.gameObject.tag)
        {
            case "KillZone":
                RequestKill();
                break;

            case "Bomb":
                // פצצה של בוט אחר או של שחקן — הבעלים אינו נפגע מהפצצה שלו.
                BombWorkSystem bomb = tr.GetComponent<BombWorkSystem>();
                if (bomb != null && bomb.belongsPlayer == gameObject) return;
                RequestKill();
                break;
        }
    }

    /// <summary>
    /// ההחלטה על מוות נעשית אצל ה-master ומשודרת, כדי שהבוט לא ימות
    /// אצל לקוח אחד ויוסיף לרוץ אצל אחר.
    /// </summary>
    private void RequestKill()
    {
        if (!PhotonNetwork.IsMasterClient) return;
        if (photonView == null) return;

        photonView.RPC(nameof(NpcKill), RpcTarget.All);
    }

    [PunRPC]
    public void NpcKill()
    {
        if (isDead) return;

        isDead = true;
        isDiving = false;

        SetAgentStopped(true);

        if (_ThirdPersonAnimationsController != null)
            _ThirdPersonAnimationsController.gameObject.SetActive(false);

        StartCoroutine(NpcRespawn());
    }

    private IEnumerator NpcRespawn()
    {
        yield return new WaitForSeconds(respawnFreezeSeconds);

        Transform closest = FindClosestRespawn();
        if (closest != null)
        {
            if (agent != null && agent.isActiveAndEnabled && agent.isOnNavMesh)
                agent.Warp(closest.position);
            else
                transform.position = closest.position;
        }

        if (_ThirdPersonAnimationsController != null)
            _ThirdPersonAnimationsController.gameObject.SetActive(true);

        isDead = false;

        // חוזרים לרוץ רק אם המרוץ עדיין פעיל.
        if (WorldManager.startCompetition && !hasFinished) SetAgentStopped(false);

        nextDiveCheck = Time.time + diveCheckInterval;
    }

    private Transform FindClosestRespawn()
    {
        if (respawnObjects == null || respawnObjects.Length == 0)
            respawnObjects = GameObject.FindGameObjectsWithTag("Respawn");

        Transform closest = null;
        float minDistance = Mathf.Infinity;

        foreach (GameObject obj in respawnObjects)
        {
            if (obj == null) continue;

            float d = Vector3.Distance(transform.position, obj.transform.position);
            if (d < minDistance)
            {
                minDistance = d;
                closest = obj.transform;
            }
        }

        return closest;
    }

    // ---------------------------------------------------------------------
    // סטייה אקראית אל המים
    // ---------------------------------------------------------------------

    private void MaybeStartDive()
    {
        if (!PhotonNetwork.IsMasterClient) return;
        if (Time.time < nextDiveCheck) return;

        nextDiveCheck = Time.time + diveCheckInterval;

        if (Random.value > diveChance) return;

        GameObject water = FindNearestKillZone();
        if (water == null) return;

        photonView.RPC(nameof(StartDive), RpcTarget.All, water.transform.position);
    }

    /// <summary>
    /// הסטייה עצמה רצה אצל כל הלקוחות כדי שכולם יראו את אותה טעות.
    /// ה-NavMeshAgent מכובה למשך הסטייה — זו כל הנקודה: כל עוד הוא דולק
    /// הבוט מרותק לרשת הניווט ולא יכול לצאת ממנה אל המים.
    /// </summary>
    [PunRPC]
    public void StartDive(Vector3 waterPosition)
    {
        if (isDead || isDiving) return;

        isDiving = true;
        diveTarget = waterPosition;
        diveEndsAt = Time.time + diveTimeout;

        if (agent != null && agent.isActiveAndEnabled && agent.isOnNavMesh)
        {
            agent.ResetPath();
            agent.isStopped = true;
        }
    }

    private void AdvanceDive()
    {
        if (_ThirdPersonAnimationsController != null)
            _ThirdPersonAnimationsController.RunAnimation();

        Vector3 flatTarget = new Vector3(diveTarget.x, transform.position.y, diveTarget.z);
        Vector3 toWater = flatTarget - transform.position;

        if (toWater.sqrMagnitude > 0.01f)
        {
            Vector3 direction = toWater.normalized;
            transform.rotation = Quaternion.LookRotation(direction);
            transform.Translate(direction * diveSpeed * Time.deltaTime, Space.World);
        }

        // אם ה-KillZone לא תפס אותו — למשל כי אין שם קוליידר מוצק — הזמן
        // הקצוב סוגר את הסטייה ומוודא שהוא באמת מת במים.
        if (Time.time >= diveEndsAt)
        {
            isDiving = false;
            RequestKill();
        }
    }

    private GameObject FindNearestKillZone()
    {
        GameObject[] zones = GameObject.FindGameObjectsWithTag("KillZone");

        GameObject closest = null;
        float minDistance = Mathf.Infinity;

        foreach (GameObject zone in zones)
        {
            if (zone == null) continue;

            float d = Vector3.Distance(transform.position, zone.transform.position);
            if (d < minDistance)
            {
                minDistance = d;
                closest = zone;
            }
        }

        return closest;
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
