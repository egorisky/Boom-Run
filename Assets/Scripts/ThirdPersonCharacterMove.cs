using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using Photon.Pun;
using UnityEngine.VFX;
using UnityEngine.SceneManagement;

// [RequireComponent(typeof(Rigidbody), typeof (BoxCollider))]
public class ThirdPersonCharacterMove : MonoBehaviourPun
{
    // Variables related to player movement
    public float jumpForce = 10f;
    public float fallMultiplier = 2.5f;
    public float lowJumpMultiplier = 2f;
    public bool isJumping = false;
    private Rigidbody rb;

    public float m_Speed, r_Speed;
    public ThirdPersonAnimationsController _ThirdPersonAnimationsController;
    public ThirdPersonCharacterCollisionManager _ThirdPersonCharacterCollisionManager;
    // public BoxCollider m_Collider;

    // Variables related to player state and actions
    public static bool stop = true;
    public bool playerFinished;
    public PhotonView view;

    // Variables related to visual effects
    public VisualEffect smokePoofVFX;

    // The amount of time in seconds before a player is considered inactive
    public float inactivityThreshold = 60.0f;

    // The time of the player's last touch input
    private float lastTouchTime;

    [HideInInspector] public Touch touch;


    public GameObject cameraWindPrefab;
    // public GameObject windInstance;
    private Quaternion windDefaultRotation = Quaternion.Euler(-45f, 90f, 0f);
    private Vector3 windOffset = new Vector3(0.0f, 0.0f, 23f);
    private bool subscriptionStarted = false;

    private float lastActiveTime;

    private SoundEffects soundEffects;


    [SerializeField] private FloatingJoystick joystick;
    private Vector3 moveVector;

    private float xDir;
    private float zDir;
    public float minSpeedMultiplier = 0.5f;
    public float maxAngleForSpeedAdjustment = 45f;
    private Vector3 previousMoveDir = Vector3.forward; // Initialize with a default value

    public float jumpHeight = 20f; // Adjust this value for the desired jump height
    public float timeToJump = 1.0f; // Adjust this value for the desired jump duration
    public float currentSpeed; // Current speed of the player
    private float maxSpeed = 17f; // Maximum speed limit
    public float speedIncreaseFactor = 0.05f; // Adjust this value for a slower speed increase rate
    public GameObject playerCollider;
    public GameObject playerCamera;

    public bool isWallRunning = false, isWallExit = false;
    private Vector3 wallNormal;
    public float wallRunUpwardForce = 10f; // Adjust this value as needed
    public Transform wall;

    public Collider[] runColliders, idleColliders;
    public bool hasFinished = false;



    public void Find3D_Object()
    {
        _ThirdPersonAnimationsController = GetComponentInChildren<ThirdPersonAnimationsController>();

        if (_ThirdPersonAnimationsController == null)
        {
            Debug.LogError("ThirdPersonAnimationsController is null");
        }
    }

    private void Start()
    {
        rb = GetComponent<Rigidbody>();
        // m_Collider = GetComponent<BoxCollider>();
        view = GetComponent<PhotonView>();
        // crown.SetActive(false);

        soundEffects = FindObjectOfType<SoundEffects>();

        if (view.IsMine)
        {
            FindPlayerCameraFollow();
            lastActiveTime = Time.time;

            PlayerPrefs.SetFloat("StartSpeed", m_Speed);

            Debug.Log("My Name Is: " + PhotonNetwork.LocalPlayer.NickName);

            cameraWindPrefab = GameObject.FindWithTag("cameraWind");
            cameraWindPrefab.GetComponent<ParticleSystem>().Pause();

            currentSpeed = m_Speed;
        }
    }

    public void FindPlayerCameraFollow()
    {
        if (view.IsMine && !playerFinished) 
        {
            CameraFollow.target = gameObject.transform;
            playerCamera = GameObject.FindGameObjectWithTag("MainCamera");
        }

        // for Cinemachine Camera:
        // if (view.IsMine && !playerFinished) PlayerCameraFollow.Instance.FollowPlayer(transform);
    }

    void LateUpdate()
    {
        if (photonView.IsMine)
        {
            if (!subscriptionStarted && WorldManager.startCompetition)
            {
                // Spawn the wind object as a prefab
                subscriptionStarted = true;
            }

            // // Move the wind along with the player, but with smoothing and delay
            // if (subscriptionStarted)
            // {
            //     Vector3 targetPosition = windInstance.transform.position;
            //     targetPosition.z = transform.position.z + windOffset.z;
            //     targetPosition.y = transform.position.y + windOffset.y;
                
            //     windInstance.transform.position = Vector3.Lerp(windInstance.transform.position, targetPosition, Time.deltaTime);

            //     // Check the stop bool and control the wind ParticleSystem accordingly
            //     var windParticleSystem = windInstance.GetComponent<ParticleSystem>();
            //     var emissionModule = windParticleSystem.emission;

            //     if (stop)
            //     {
            //         emissionModule.enabled = false; // Stop the wind ParticleSystem
            //     }
            //     else
            //     {
            //         emissionModule.enabled = true; // Play the wind ParticleSystem
            //     }
            // }
        }
    }

    
    void Update()
    {      
        if (_ThirdPersonAnimationsController == null)
        {
            return;
        }

        if (Input.GetKey(KeyCode.S))
        {
            Time.timeScale = 0f;
        }
        if (Input.GetKeyUp(KeyCode.W))
        {
            Jump();
        }
        if (!view.IsMine) return;
        if (SceneManager.GetActiveScene().name == "FinishRoom") return;
        if (!ThirdPersonCharacterCollisionManager.backToLife) return;

        // Debug.Log(_ThirdPersonCharacterCollisionManager.isGrounded);

        if (stop)
        {     
            // If not, idle animation should be played
            _ThirdPersonAnimationsController.IdleAnimation();
        }   

        // Move the player
        Move();


        _ThirdPersonAnimationsController.GetComponent<Animator>().applyRootMotion = false;
        
        if(!_ThirdPersonCharacterCollisionManager.isGrounded)
        {
            _ThirdPersonAnimationsController.FallingAnimation();
        }     


        if (ZipLine.zipping)
        {
            CameraWindEnable();
        }    
        else
        {
            CameraWindDisable();
        }

    }

    void Move()
    {
        xDir = joystick.Horizontal;
        zDir = joystick.Vertical;

        Vector3 moveDir = new Vector3(xDir, 0.0f, zDir);

        // If the player is not wall-running, continue with regular movement
        if (!isWallRunning)
        {
            // Regular movement handling
            HandleMovement(moveDir);
        }
        else if (isWallRunning)
        {
            // Wall-running movement
            HandleWallRun(moveDir);
        }
    }

    void HandleMovement(Vector3 moveDir)
    {
        // Calculate the angle, rotation, and speed multiplier like in your original code
        float angleChange = Vector3.Angle(previousMoveDir, moveDir);
        float speedMultiplier = Mathf.Lerp(1f, minSpeedMultiplier, angleChange / maxAngleForSpeedAdjustment);
        previousMoveDir = moveDir;
        float adjustedSpeed = currentSpeed * speedMultiplier;

        if (moveDir != Vector3.zero && WorldManager.startCompetition && !ZipLine.zipping)
        {
            for (int i = 0; i < runColliders.Length; i++)
            {
                runColliders[i].enabled = true;
                idleColliders[i].enabled = false;
            }
            

            if (!isJumping)
            {
                transform.rotation = Quaternion.LookRotation(moveDir);
                moveDir.Normalize();
                transform.Translate(moveDir * adjustedSpeed * Time.deltaTime, Space.World);   
            }

            stop = false;
            if (_ThirdPersonCharacterCollisionManager.isGrounded)
            {
                _ThirdPersonAnimationsController.RunAnimation();
            }

            if (currentSpeed < maxSpeed && !playerFinished)
            {
                currentSpeed += speedIncreaseFactor * m_Speed * Time.deltaTime;
                currentSpeed = Mathf.Min(currentSpeed, maxSpeed);
            }
        }
        else
        {
            for (int i = 0; i < runColliders.Length; i++)
            {
                runColliders[i].enabled = false;
                idleColliders[i].enabled = true;
            }
            
            stop = true;

            if (currentSpeed > m_Speed)
            {
                currentSpeed = m_Speed;
            }
        }
    }

private Vector3 wallFixedPosition;
void HandleWallRun(Vector3 moveDir)
{
    if (isWallRunning)
    {
        // Reset the player's rotation around the Y axis to 0 when starting a wall run
        Quaternion targetRotation = Quaternion.Euler(transform.rotation.eulerAngles.x, 0, transform.rotation.eulerAngles.z);
        transform.rotation = targetRotation;

        // אם מתחילים ריצה על הקיר, קבע את המיקום הקבוע בצירים X ו-Y
        if (wallFixedPosition == Vector3.zero)
        {
            wallFixedPosition = new Vector3(transform.position.x, transform.position.y, 0); // שמור X ו-Y
        }

        _ThirdPersonAnimationsController.LeftWallRunAnimation();
    }

    // The direction to run along the wall based on the wall's normal
    Vector3 wallDirection = Vector3.Cross(wallNormal, Vector3.up).normalized;

    // Ensure the wall direction aligns with the player's movement direction
    if (Vector3.Dot(wallDirection, moveDir) < 0)
    {
        wallDirection = -wallDirection;
    }

    // Calculate the direction the player should move while wall-running
    Vector3 wallRunDir = wallDirection * moveDir.magnitude;

    // עדכן את הפוזיציה של השחקן עם Z בלבד
    transform.position = new Vector3(wallFixedPosition.x, wallFixedPosition.y, transform.position.z + (wallRunDir.z * currentSpeed * Time.deltaTime));

    // Prevent the player from falling during wall-running
    if (isWallRunning)
    {
        // Apply upward force to keep the player on the wall
        rb.linearVelocity = new Vector3(0, wallRunUpwardForce, 0);
    }
    else
    {
        isWallRunning = false; // Ensure wall-running is stopped if the condition is not met
        wallFixedPosition = Vector3.zero; // אפס את המיקום הקבוע
    }
}




    void OnCollisionEnter(Collision other)
    {
        if (other.gameObject.CompareTag("Wall"))
        {
            wall = other.transform;
            isWallRunning = true;
            wallNormal = other.contacts[0].normal;
            rb.useGravity = false;
        }
    }

    void OnTriggerEnter(Collider trigger)
    {
        if (trigger.gameObject.CompareTag("WallExit"))
        {
            WallExit();
        }
    }
    public void WallExit()
    {
        isWallRunning = false;
        rb.useGravity = true;
        _ThirdPersonAnimationsController.LeftWallRunExitAnimation();
    }



    public void Jump()
    {
        if (!view.IsMine || !WorldManager.startCompetition || !_ThirdPersonCharacterCollisionManager.isGrounded || playerFinished) return;

        _ThirdPersonCharacterCollisionManager.isGrounded = false;

        isWallRunning = false;

        _ThirdPersonAnimationsController.JumpAnimation();
        // activate the VFX effect on the local player
        ActivateVFX();
        // synchronize the activation of the VFX effect across the network
        photonView.RPC("ActivateVFX", RpcTarget.Others);

        // Sound:
        soundEffects.PlayJumpSound();

        StartCoroutine(JumpCoroutine());
    }
    IEnumerator JumpCoroutine()
    {
        rb.linearVelocity = new Vector3(rb.linearVelocity.x, jumpForce, rb.linearVelocity.z);
        rb.linearVelocity = new Vector3(rb.linearVelocity.x, jumpForce, rb.linearVelocity.z);
            
        yield return null;
    }



    public void JumpToPosition(Vector3 targetPosition)
    {
        StartCoroutine(JumpCoroutine(targetPosition));
    }

    private IEnumerator JumpCoroutine(Vector3 targetPosition)
    {
        Vector3 startingPosition = transform.position;
        float elapsedTime = 0f;

        _ThirdPersonAnimationsController.FrontTwistAnimation();
        ActivateVFX();
        photonView.RPC("ActivateVFX", RpcTarget.Others);
        soundEffects.PlayJumpSound();
        isJumping = true;

        while (elapsedTime < timeToJump)
        {
            float jumpProgress = elapsedTime / timeToJump;

            // Calculate the jump height using a quadratic curve for a more natural jump
            float yOffset = Mathf.Sin(jumpProgress * Mathf.PI) * jumpHeight;

            // Set the position based on the interpolation and jump height
            Vector3 newPosition = Vector3.Lerp(startingPosition, targetPosition, jumpProgress) + new Vector3(0, yOffset, 0);

            // Calculate the rotation angle only around the Y-axis
            Vector3 direction = new Vector3(targetPosition.x, transform.position.y, targetPosition.z) - transform.position;
            Quaternion targetRotation = Quaternion.LookRotation(direction, Vector3.up);

            // Smoothly rotate the player towards the target position
            transform.rotation = Quaternion.Slerp(transform.rotation, targetRotation, r_Speed * Time.deltaTime);

            // Set the position
            transform.position = newPosition;

            elapsedTime += Time.deltaTime;

            CameraWindEnable();
            yield return null;
        }

        // Ensure the final position is exactly the target position
        transform.position = targetPosition;

        // Optional: Add any additional logic or events after the jump is completed
        isJumping = false;
        yield return null;

        CameraWindDisable();
    }

    public void CameraWindEnable()
    {
        cameraWindPrefab.GetComponent<ParticleSystem>().Play();
    }
    public void CameraWindDisable()
    {
        cameraWindPrefab.GetComponent<ParticleSystem>().Pause();
    }

    private void FixedUpdate()
    {
        if (rb.linearVelocity.y < 0)
        {
            rb.linearVelocity += Vector3.up * Physics.gravity.y * (fallMultiplier - 1) * Time.deltaTime;
        }
        else if (rb.linearVelocity.y > 0 && Input.touchCount == 0)
        {
            rb.linearVelocity += Vector3.up * Physics.gravity.y * (lowJumpMultiplier - 1) * Time.deltaTime;
        }
    }

    public void Slide()
    {
        if (!view.IsMine || !WorldManager.startCompetition || playerFinished) return;

        if (_ThirdPersonCharacterCollisionManager.isGrounded)
        {
            _ThirdPersonAnimationsController.SlideAnimation();
            // m_Collider.size = new Vector3(1, 0.5f, 1);
            // m_Collider.center = new Vector3(0, 0.25f, 0);
            StartCoroutine(ResetColliderAfterDelay());   

            soundEffects.PlayJumpSound();  
        }
        else
        {
            SpeedLost();
        }
    }

    public void SpeedLost()
    {
        GetComponent<Rigidbody>().linearVelocity = new Vector3(GetComponent<Rigidbody>().linearVelocity.x, -10f, GetComponent<Rigidbody>().linearVelocity.z);
    }

    [PunRPC]
    void ActivateVFX()
    {
        smokePoofVFX.Play();
    }
    public void OnPhotonSerializeView(PhotonStream stream, PhotonMessageInfo info)
    {
        if (stream.IsWriting)
        {
            // send the state of the VFX effect over the network
            stream.SendNext(smokePoofVFX.gameObject.activeSelf);
        }
        else
        {
            // receive the state of the VFX effect and activate/deactivate as necessary
            bool isActive = (bool)stream.ReceiveNext();
            smokePoofVFX.gameObject.SetActive(isActive);
        }
    }

    public IEnumerator ResetColliderAfterDelay()
    {
        yield return new WaitForSeconds(1f);
        // m_Collider.size = new Vector3(1, 1.9f, 1);
        // m_Collider.center = new Vector3(0, 1f, 0);
    }

    public IEnumerator Boost()
    {
        currentSpeed *= 2f;
        CameraWindEnable();
        yield return new WaitForSeconds(1f);
        currentSpeed = PlayerPrefs.GetFloat("StartSpeed");
        CameraWindDisable();
    }
}