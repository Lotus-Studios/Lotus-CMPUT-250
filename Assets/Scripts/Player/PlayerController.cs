using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.Events;
using TMPro;

// Controls player movement, jump physics, coyote time, jump buffering, etc.
// Also passes motion and directional data to CharacterAnimator.cs

/*  Videos:
     *  https://www.youtube.com/watch?v=XtQMytORBmM&t=240s - Game Maker's Toolkit - Engine basics, Unity hierarchy, component architecture.
     *  https://www.youtube.com/watch?v=T2T82MWbbew&t=296s - Tvtig - CharacterController setup, Input System decoupling, LateUpdate camera follow.
     *  https://www.youtube.com/watch?v=NsSk58un8E0&t - Beans - video for Advanced Movement Shooter Physics. Mostly used for velocity handling and sliding.
     *  https://www.youtube.com/watch?v=z3dequX5g_E - Semikoder - CharacterController grounding and motion pipeline.
     *  https://www.youtube.com/watch?v=SsckrYYxcuM - Dave / GameDevelopment - Slope sliding vectors and normal projections.
     *  https://www.youtube.com/watch?v=K1xZ-rycYY8&t=3s - Bendux - New Input System callbacks, variable jump height.
     *  https://www.youtube.com/watch?v=fJyi7l2tWKo - LlamAcademy - Raycasts, layermasks etc. 
     *  https://www.youtube.com/watch?v=MOYiVLEnhrw  - Freya Holmer - Math for Game Devs P1 (Her entire video catalogue is especially useful)
     *  https://www.youtube.com/watch?v=XiwEyopOMqg - Freya Holmer - Math for Game Devs P2
     *  https://www.youtube.com/watch?v=1NLekEd770w&t - Freya Holmer -  Math for Game Devs P3
     *  https://www.youtube.com/watch?v=Jc9zmRmktzw - Game Cipher - Player silhouette
     *  
     *  Forum:
     *  https://discussions.unity.com/t/isgrounded-returns-true-when-colliding-with-wall/931376 - Forum for IsGrounded returns true when colliding with wall
     *  
     *  Documentation:
     *  https://docs.unity3d.com/2022.3/Documentation/Manual/index.html - Unity Documentation.
     *  https://docs.unity3d.com/2022.3/Documentation/ScriptReference/index.html - Scripting Documentation.
     *  https://docs.unity3d.com/2022.3/Documentation/ScriptReference/CharacterController.html - Character Controller specific page.
     *  https://docs.unity3d.com/2022.3/Documentation/ScriptReference/Quaternion.html - Quaternion specific page.
     *  https://docs.unity3d.com/2022.3/Documentation/ScriptReference/SpriteRenderer.html - SpriteRenderer specific page.
     *  https://docs.unity3d.com/2022.3/Documentation/ScriptReference/CollisionFlags.html - Collision Flags specific page.
     *  https://docs.unity3d.com/2022.3/Documentation/ScriptReference/Mathf.html - Mathf specific page.
     *  https://docs.unity3d.com/2022.3/Documentation/ScriptReference/Physics.html - Physics specific page.
     *  - https://docs.unity3d.com/2022.3/Documentation/ScriptReference/Physics.Raycast.html - Physics.Raycast specific page.
     *  https://docs.unity3d.com/2022.3/Documentation/ScriptReference/Vector2.html - Vector 2 specific page.
     *  https://docs.unity3d.com/2022.3/Documentation/ScriptReference/Vector3.html - Vector 3 specific page.
     *  - https://docs.unity3d.com/6000.5/Documentation/ScriptReference/Vector3.MoveTowards.html - Vector3.moveTowards specific page.
     *  
     *  prolly go back here to revamp the descriptions but heres the credits and sources for now.
     */
public class PlayerController : MonoBehaviour
{
    private CharacterController characterController;
    [SerializeField] private CharacterAnimator characterAnimator;
    [SerializeField] private Transform cameraTransform;
    [SerializeField] OrbitCamera orbitCamera;
    [SerializeField] private TMP_Text collectibleCountText;

    [Header("Debug Spawn")]
    [SerializeField] private bool useDebugSpawn = false;
    [SerializeField] private Transform debugSpawnPoint;
    private static bool hasUsedDebugSpawn = false;

    [Header("Respawn Point")]
    public Vector3 currentCheckpointPosition;
    public List<Vector3> checkpointHistory = new List<Vector3>();
    public List<RisingWater.LevelSpeed> speedHistory = new List<RisingWater.LevelSpeed>();
    public Vector3 startPosition;
    [SerializeField] private BuoyManager buoyManager;

    [Header("Water Save States")]
    public RisingWater activeWater;
    public float currentWaterLevel;
    public List<float> waterLevelHistory = new List<float>();
    public float startWaterLevel;
    private float pendingWaterLevel;

    [Header("Movement Settings")]
    [SerializeField] private float maxSpeed = 7f;
    [SerializeField] private float gravity = -50f;
    [SerializeField] private float jumpForce = 15f;
    [SerializeField] private float terminalVelocity = -24f;

    [Header("Inertia & Acceleration")]
    [SerializeField] private float groundAcceleration = 35f;
    [SerializeField] private float groundDeceleration = 65f;
    [SerializeField] private float airAcceleration = 22f;
    [SerializeField] private float airDeceleration = 6f;
    [SerializeField] private float groundTurnaroundMultiplier = 2.5f;
    [SerializeField] private float airTurnaroundMultiplier = 1.3f;

    [Header("Chain Jumping")]
    [SerializeField] private float chainWindow = 0.12f;
    [SerializeField] private float chainSpeedBoost = 1f; // per tier
    [SerializeField] private float chainPowerBoost = 0f; // per tier
    [SerializeField] private float chainMax = 2f;

    private float timeGrounded = 0f;
    private float currentChain = 0f;
    private bool wasGrounded = true;



    [Header("Sliding")]
    [SerializeField] private float slideMaxSpeed = 9f;
    [SerializeField] private float slideAcceleration = 5f;
    [SerializeField] private float slideSteerStrength = 0.4f;

    private bool isTriggerSliding;
    private Vector3 currentSlideDirection;

    [Header("Surface Properties")]
    public float surfaceFrictionMultiplier = 1f;

    [Header("Flutter Jump")]
    [SerializeField] private float flutterJumpDuration = 0.8f;
    [SerializeField] private float activationCost = 0.11f;
    [SerializeField] private float flutterMaxSpeed = 2.1f;
    [SerializeField] private float flutterAirAcceleration = 4f;
    [SerializeField] private float flutterPower = 9f;
    [SerializeField] private float flutterDownwardMomentumMult = 0.8f;
    [SerializeField] private float flutterMomentumDecayMult = 0.9f;
    [SerializeField] private float flutterSteerStrength = 3.5f;

    private bool isBoingerBouncing = false;

    private float flutterTimeCounter;
    private bool isFluttering;
    public bool IsFluttering => isFluttering;

    [Header("Movement Tuning")]
    [SerializeField] private float jumpBufferTime = 0.15f;
    [SerializeField] private float jumpBufferRayCast = 2.2f;
    [SerializeField] private LayerMask groundLayer;
    [SerializeField] public float coyoteTime = 0.2f;

    private float coyoteTimeCounter;
    private float jumpBufferCounter;

    [Header("Visual Effects")]
    [SerializeField] private TrailRenderer speedTrail;
    [SerializeField] private ParticleSystem runningParticles;
    [SerializeField] private float minParticleSpeed = 0.5f;

    [SerializeField] private ParticleSystem jumpLandingParticles;
    [SerializeField] private int jumpParticleCount = 12;
    [SerializeField] private int landingParticleCount = 20;


    [Header("Surface Particle Colors")]
    [SerializeField] private Color snowParticleColor = new Color(0.85f, 0.95f, 1f);
    [SerializeField] private Color grassParticleColor = new Color(0.55f, 0.75f, 0.4f);

    private Color sandRunningColor;
    private Color sandJumpLandingColor;
    private bool canEmitSurfaceParticles;


 

    private float verticalVelocity;
    private Vector3 horizontalVelocity;

    public float currentVerticalVelocity => verticalVelocity;
    private Vector3 lastExternalVelocity;
    private bool hasExternalMovement;
    [SerializeField] private int bankedCollectibleCount = 0;

    private float lastGroundedTime;
    // since characterController keeps returning true when hugging a wall. Now player will only be considered grounded if their last grounded time is < 0.05 and isGrounded 
    // => means it recalculates it every time its called
    public bool IsGrounded => characterController.isGrounded && (Time.time - lastGroundedTime < Mathf.Max(0.05f, Time.deltaTime * 2f));

    public bool canMove = false;

    #region Events
    public UnityEvent playerTeleported;
    #endregion

    void Start()
    {
        // Grab the CharacterController component attached to this GameObject
        characterController = GetComponent<CharacterController>();

        // default to main scene camera if none is assigned in the inspector
        if (cameraTransform == null && Camera.main != null)
        {
            cameraTransform = Camera.main.transform;
        }

        // Look for CharacterAnimator on this object or child 
        if (characterAnimator == null)
        {
            characterAnimator = GetComponentInChildren<CharacterAnimator>();
        }

        currentCheckpointPosition = transform.position;
        startPosition = transform.position;

        if (useDebugSpawn && !hasUsedDebugSpawn && debugSpawnPoint != null)
        {
            hasUsedDebugSpawn = true; // couldnt test the drowning ending without doing the entire game otherwise lol
            characterController.enabled = false;
            transform.position = debugSpawnPoint.position;
            characterController.enabled = true;
        }

        activeWater = FindObjectOfType<RisingWater>();
        if (activeWater != null)
        {
            startWaterLevel = activeWater.transform.position.y;
            currentWaterLevel = startWaterLevel;
        }

        if (collectibleCountText != null)
        {
            collectibleCountText.text = bankedCollectibleCount.ToString().Replace('0', 'O');
        }

        if (runningParticles != null)
        {
            sandRunningColor = runningParticles.main.startColor.color;
        }

        if (jumpLandingParticles != null)
        {
            sandJumpLandingColor = jumpLandingParticles.main.startColor.color;
        }
    }

    private void Update()
    {

        // chain jumping
        UpdateChainTimer();
        //Debug.DrawRay(transform.position, Vector3.down * jumpBufferRayCast, Color.red);

        // Checks ground and resets coyote timer otherwise count down the timer
        if (IsGrounded && verticalVelocity <= 0f)
        {
            coyoteTimeCounter = coyoteTime;
        }
        else
        {
            coyoteTimeCounter -= Time.deltaTime;
        }

        // count down jump input buffer timer
        if (jumpBufferCounter > 0f)
        {
            jumpBufferCounter -= Time.deltaTime;
        }

        // Do a jump if coyote time and jump buffer timer is active
        if (canMove && coyoteTimeCounter > 0f && jumpBufferCounter > 0f)
        {
            ExecuteJump(jumpForce);
        }
    }


    // Called by SlideTrigger when entering or exiting a slide volume
    public void SetSliding(bool sliding, Vector3 direction)
    {
        isTriggerSliding = sliding;
        currentSlideDirection = direction;

        if (sliding && isFluttering)
        {
            isFluttering = false;
            if (AudioController.Instance != null)
                AudioController.Instance.StopFlutterLoop();
        }

        if (!sliding)
        {
            horizontalVelocity = Vector3.ClampMagnitude(horizontalVelocity, maxSpeed);

            if (verticalVelocity < -5f)
            {
                verticalVelocity = -2f;
            }
        }
    }


    // Movement calculations, collisions, animation states, etc.
    public void Move(Vector2 input)
    {
        // Prevents movement when in dialogue
        if (!canMove)
        {
            input = Vector2.zero;
        }

        if (IsGrounded)
        {
            if (verticalVelocity <= 0f)
            {
                isBoingerBouncing = false;
            }
            flutterTimeCounter = flutterJumpDuration;

            // incase the rare moment happens where the player is fluttering when touching the ground
            if (isFluttering)
            {
                isFluttering = false;
                if (AudioController.Instance != null) AudioController.Instance.StopFlutterLoop();
            }
        }

        // flatten camera direction to ignore pitch/tilt
        Vector3 camForward = cameraTransform.forward;
        Vector3 camRight = cameraTransform.right;

        camForward.y = 0f;
        camRight.y = 0f;
        camForward.Normalize();
        camRight.Normalize();

        // calculate move direction relative to where the camera is facing
        Vector3 moveDirection = (camForward * input.y + camRight * input.x).normalized;

        if (isTriggerSliding)
        {
            float downFactor = currentSlideDirection.y < -0.05f
                ? currentSlideDirection.y
                : -0.7f;

            verticalVelocity = downFactor *
                Mathf.Max(horizontalVelocity.magnitude, slideMaxSpeed);
        }
        else if (IsGrounded && verticalVelocity < 0)
        {
            verticalVelocity = -6f;
        }

        else // if in air
        {
            // if player is fluttering then decrement the timer and once it hits 0, stops fluttering
            if (isFluttering)
            {
                flutterTimeCounter -= Time.deltaTime;
                if (flutterTimeCounter <= 0)
                {
                    isFluttering = false;
                    flutterTimeCounter = 0;
                    if (AudioController.Instance != null) AudioController.Instance.StopFlutterLoop();
                }
                else
                {

                    // Divides total time by total duration which gives a ratio between 1.0 to 0.0
                    float progress = flutterTimeCounter / flutterJumpDuration;

                    // at 1.0 (the start) the power of the flutterjump is max at 0.5 it is half and at 0.0 it is 0 and the -2f takes over to slowly lower the player
                    float targetArcSpeed = Mathf.Lerp(-2f, flutterPower, progress);

                    // Pull current velocity toward the arc target instead of overwriting it this allows
                    // allowing downward momentum to resist the lift
                    verticalVelocity = Mathf.MoveTowards(verticalVelocity, targetArcSpeed, 45f * Time.deltaTime);
                }
            }
            else
            {
                verticalVelocity += gravity * Time.deltaTime;
                verticalVelocity = Mathf.Max(verticalVelocity, terminalVelocity);
            }

        }

        
        if (isTriggerSliding)
        {
            // Calculate downhill direction and allow limited player steering
            Vector3 slideDir = new Vector3(
                currentSlideDirection.x,
                0f,
                currentSlideDirection.z
            ).normalized;

            Vector3 steerVector = moveDirection * (maxSpeed * slideSteerStrength);

            Vector3 targetSlideVelocity = (slideDir * slideMaxSpeed) + steerVector;

            horizontalVelocity = Vector3.MoveTowards(
                horizontalVelocity,
                targetSlideVelocity,
                slideAcceleration * Time.deltaTime
            );
        }
        else if (isFluttering)
        {
            // gets magnitude (speed) of vector
            float currentHorizontalSpeed = horizontalVelocity.magnitude;


            if (currentHorizontalSpeed > flutterMaxSpeed)
            {
                // linearly move the excess speed to the flutter max speed at the rate of flutterMomentumDecayMult * airDeceleration
                float softCapSpeed = Mathf.MoveTowards(currentHorizontalSpeed, flutterMaxSpeed, airDeceleration * flutterMomentumDecayMult * Time.deltaTime);

                if (input.sqrMagnitude > 0.01f)
                {
                    // If player is turning/moving while fluttering then linearly rotate their movement direction
                    Vector3 SteerDirection = Vector3.RotateTowards(horizontalVelocity.normalized, moveDirection, flutterSteerStrength * Time.deltaTime, 0f);
                    horizontalVelocity = SteerDirection * softCapSpeed;
                }
                else
                {
                    // otherwise normal
                    horizontalVelocity = horizontalVelocity.normalized * softCapSpeed;
                }
            }
            else
            {
                // applies flutterAirAcceleration when fluttering and moves at flutterMaxSpeed
                Vector3 targetVelocity = moveDirection * flutterMaxSpeed;
                float rate = (input.sqrMagnitude > 0.01) ? flutterAirAcceleration : airDeceleration;
                horizontalVelocity = Vector3.MoveTowards(horizontalVelocity, targetVelocity, rate * Time.deltaTime);
            }
        }
        else
        {
            float absoluteMaxSpeed = maxSpeed + (currentChain * chainSpeedBoost);
            Vector3 targetVelocity = moveDirection * absoluteMaxSpeed;

            float rate;
            if (IsGrounded)
            {
                // if Player is moving then player speed increases by effectiveAcceleration otherwise it decreases by effectiveDeceleration, surfaceFrictionMultiplier changes those (materials)
                float effectiveAcceleration = groundAcceleration * surfaceFrictionMultiplier;
                float effectiveDeceleration = groundDeceleration * surfaceFrictionMultiplier;
                if (input.sqrMagnitude > 0.01f)
                {
                    bool isTurningAround = horizontalVelocity.sqrMagnitude > 0.1f && Vector3.Dot(horizontalVelocity.normalized, moveDirection) < 0.5f;
                    rate = isTurningAround ? (effectiveDeceleration * groundTurnaroundMultiplier) : effectiveAcceleration;
                }
                else
                {
                    rate = effectiveDeceleration;
                }
            }
            else
            {
                if (input.sqrMagnitude > 0.01f)
                {
                    bool isTurningAround = horizontalVelocity.sqrMagnitude > 0.1f && Vector3.Dot(horizontalVelocity.normalized, moveDirection) < 0.5f;
                    rate = isTurningAround ? (airAcceleration * airTurnaroundMultiplier) : airAcceleration;
                }
                else
                {
                    rate = airDeceleration;
                }
            }

            horizontalVelocity = Vector3.MoveTowards(horizontalVelocity, targetVelocity, rate * Time.deltaTime);
        }

        // feed data into the CharacterAnimator script
        if (characterAnimator != null)
        {
            // Update facing direction when input is active, 0.01 so player faces last moved direction
            if (input.sqrMagnitude > 0.01f)
            {

                characterAnimator.UpdateFacing(input);
            }

            // Switch between walking and idle while on the ground
            if (IsGrounded)
            {
                characterAnimator.SetMoving(input.sqrMagnitude > 0.01f);
            }
        }

        // Combine horizontal motion and vertical velocity, then apply via CharacterController
        float beforeMoveY = transform.position.y;
        Vector3 motion = horizontalVelocity + (Vector3.up * verticalVelocity);
        characterController.Move(motion * Time.deltaTime);

        if (characterController.isGrounded && !wasGrounded)
        {
            Debug.Log($"Ground contact detected at {Time.time:F3}");
        }

        // Fallback ground check 
        if (characterController.isGrounded && Time.time - lastGroundedTime >= 0.05f)
        {
            float castRadius = characterController.radius * 0.85f;
            Vector3 sphereOrigin = transform.position + characterController.center + Vector3.down * (characterController.height * 0.5f - characterController.radius);
            if (Physics.SphereCast(sphereOrigin, castRadius, Vector3.down, out RaycastHit groundHit, characterController.skinWidth + 0.15f, groundLayer, QueryTriggerInteraction.Ignore))
            {
                if (groundHit.normal.y >= 0.5f)
                {
                    lastGroundedTime = Time.time;
                }
            }
        }

        float actualDeltaY = transform.position.y - beforeMoveY;
        float expectedDeltaY = verticalVelocity * Time.deltaTime;

        // Only clamp downward speed buildup if falling is blocked (actual movement < 10% of expected)
        if (verticalVelocity < -6f && !isTriggerSliding && Mathf.Abs(actualDeltaY) < Mathf.Abs(expectedDeltaY) * 0.1f)
        {
            verticalVelocity = -6f;
        }


        // if we arent getting pushed via pushblock anymore then clear the external momentum
        if (!hasExternalMovement && lastExternalVelocity.magnitude > 0f)
        {
            horizontalVelocity += new Vector3(lastExternalVelocity.x, 0f, lastExternalVelocity.z);
            lastExternalVelocity = Vector3.zero;
        }
        hasExternalMovement = false;
        UpdateParticleColors();
        UpdateRunningParticles();
    }




    private void UpdateRunningParticles()
    {
        if (runningParticles == null) return;

        bool shouldEmit = canMove && IsGrounded && canEmitSurfaceParticles && horizontalVelocity.magnitude > minParticleSpeed;

        if (shouldEmit)
        {
            if (!runningParticles.isEmitting)
            {
                runningParticles.Play();
            }
        }
        else
        {
            if (runningParticles.isEmitting)
            {
                runningParticles.Stop(
                    true,
                    ParticleSystemStopBehavior.StopEmitting
                );
            }
        }
    }



    private bool TryGetSurfaceParticleColor(Color sandColor, out Color particleColor)
    {
        particleColor = sandColor;

        Vector3 rayOrigin = transform.TransformPoint(characterController.center);
        float rayDistance = characterController.height * 0.5f + 0.5f;

        if (Physics.Raycast(rayOrigin, Vector3.down, out RaycastHit hit, rayDistance,Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)){
            int surfaceLayer = hit.collider.gameObject.layer;
            Debug.Log($"Particle surface: {hit.collider.name}, Layer: {LayerMask.LayerToName(surfaceLayer)}");

            if (surfaceLayer == LayerMask.NameToLayer("Sand"))
            {
                return true;
            }

            if (surfaceLayer == LayerMask.NameToLayer("Snow"))
            {
                particleColor = snowParticleColor;
                return true;
            }

            if (surfaceLayer == LayerMask.NameToLayer("Grass"))
            {
                particleColor = grassParticleColor;
                return true;
            }
        }
        Debug.Log("No supported particle surface detected.");
        return false;
    }



    private void UpdateParticleColors()
    {
        canEmitSurfaceParticles = false;

        if (runningParticles != null &&
            TryGetSurfaceParticleColor(sandRunningColor, out Color runningColor))
        {
            var main = runningParticles.main;
            main.startColor = runningColor;
            canEmitSurfaceParticles = true;
        }

        if (jumpLandingParticles != null &&
            TryGetSurfaceParticleColor(sandJumpLandingColor, out Color jumpColor))
        {
            var main = jumpLandingParticles.main;
            main.startColor = jumpColor;
            canEmitSurfaceParticles = true;
        }
    }




    // buffers jump input, called when player presses jump
    public void Jump()
    {
        if (!canMove) return;

        // So if player is close to ground then we buffer jump instead of flutterjump
        bool nearGround = Physics.SphereCast(transform.position, 0.3f, Vector3.down, out _, jumpBufferRayCast, groundLayer, QueryTriggerInteraction.Ignore);

        // if player isn't on the ground and hasn't yet fluttered this jump, execute the flutter
        if (!IsGrounded && flutterTimeCounter > 0 && coyoteTimeCounter <= 0f && !nearGround)
        {
            ExecuteFlutter();
            return;
        }

        jumpBufferCounter = jumpBufferTime;
    }

    // does the jump and triggers jump animation
    public void ExecuteJump(float setJumpForce)
    {
        float finalJumpForce = setJumpForce;

        // only jumping can add to chain
        if (setJumpForce == jumpForce)
        {
            ApplyChainBoost();

            // jump boost for chaining
            finalJumpForce += (currentChain * chainPowerBoost);

            float comboPitch = 1f + (currentChain * 0.15f);
            if (AudioController.Instance != null) AudioController.Instance.PlayJump(comboPitch);

        }
        else
        {
            currentChain = 0f;
        }

        verticalVelocity = Mathf.Max(verticalVelocity, finalJumpForce);
        coyoteTimeCounter = 0;
        jumpBufferCounter = 0;
        if (jumpLandingParticles != null)
        {
            UpdateParticleColors();

            if (canEmitSurfaceParticles)
            {
                jumpLandingParticles.Emit(jumpParticleCount);
            }
        }
    }


    public void ExecuteBounce(float bounceForce)
    {

        isBoingerBouncing = true;
        // Stop fluttering
        isFluttering = false;

        if (AudioController.Instance != null)
        {
            AudioController.Instance.StopFlutterLoop();
        }

        // Apply bounce
        verticalVelocity = Mathf.Max(verticalVelocity, bounceForce);

        // Clear jump buffering
        coyoteTimeCounter = 0f;
        jumpBufferCounter = 0f;

        // Reset chain jumping
        currentChain = 0f;
    }



    // Initiates flutter jump physics, timers, and animations
    public void ExecuteFlutter()
    {
        isFluttering = true;
        currentChain = 0f;
        horizontalVelocity = Vector3.ClampMagnitude(horizontalVelocity, maxSpeed + (chainMax * chainSpeedBoost));

        if (flutterTimeCounter < flutterJumpDuration)
        {
            flutterTimeCounter = Mathf.Max(0f, flutterTimeCounter - activationCost);

            if (flutterTimeCounter <= 0f)
            {
                isFluttering = false;
                return;
            }
        }

        if (AudioController.Instance != null) AudioController.Instance.StartFlutterLoop();

        // Keep a percentage of downwards momentum when fluttering starts
        if (verticalVelocity < 0f)
        {
            verticalVelocity *= flutterDownwardMomentumMult;
        }
    }

    // Variable jump height.
    public void JumpCancelled()
    {
        if (isFluttering)
        {
            isFluttering = false;
            if (AudioController.Instance != null) AudioController.Instance.StopFlutterLoop();
        }

        if (verticalVelocity > 0f && !isBoingerBouncing)
        {
            verticalVelocity *= 0.5f;
        }
    }

    // Sets momentum that goes into the wall.
    private void OnControllerColliderHit(ControllerColliderHit hit)
    {
        if (isTriggerSliding) return;

        if (verticalVelocity > 0f && (!isBoingerBouncing || hit.normal.y < 0f))
        {
            // Combine our current movement into one 3D velocity vector then align it to the plane and apply it to the player. This SHOULD FINALLY FIX HEADHITTERS BY JUST NOT HAVING HEADHITTERS!!!
            Vector3 combinedVelocity = horizontalVelocity + (Vector3.up * verticalVelocity);
            Vector3 slidingVelocity = Vector3.ProjectOnPlane(combinedVelocity, hit.normal);

            horizontalVelocity = new Vector3(slidingVelocity.x, 0f, slidingVelocity.z);
            verticalVelocity = slidingVelocity.y;
        }

        // only trigger headhitting if its a flat-ish wall and if it is on the inner area of the head
        if (verticalVelocity > 0f && hit.normal.y < -0.7f)
        {
            // Find the horizontal distance between the center of the player and exactly where they bumped the object
            Vector2 hitDistance = new Vector2(hit.point.x - transform.position.x, hit.point.z - transform.position.z);


            if (hitDistance.magnitude < characterController.radius * 0.8f)
            {
                verticalVelocity = -2f;
            }
        }

        if (hit.normal.y >= 0.7f)
        {
            lastGroundedTime = Time.time;

            // so we dont need the trigger anymore and can just use the slippersurface.cs as a data box basically.
            if (hit.collider.TryGetComponent<SlipperySurface>(out SlipperySurface surface))
            {
                surfaceFrictionMultiplier = surface.frictionMultiplier;
            }
            else
            {
                surfaceFrictionMultiplier = 1f;
            }
        }

        // Makes it so only steep walls or vertical walls or overhang walls will set perpendicular momentum to 0
        if (hit.normal.y < 0.7f && hit.normal.y > -0.7f /*&& !(isBoingerBouncing && hit.normal.y < -0.1f)*/)
        {
            // Dot product to see if theres momentum going into the wall
            if (Vector3.Dot(horizontalVelocity, hit.normal) < 0f)
            {
                // Remove momentum going into the wall
                horizontalVelocity = Vector3.ProjectOnPlane(horizontalVelocity, hit.normal);
            }

            if (verticalVelocity < 0f)
            {
                horizontalVelocity += hit.normal * (0.2f * Time.deltaTime * 60f);
            }
        }

        if (hit.collider.TryGetComponent<OingyBoingy>(out OingyBoingy boingy))
        {

            boingy.doBounceAnim();
            flutterTimeCounter = flutterJumpDuration;
            ExecuteBounce(boingy.boinginess);
        }

    }

    // keeps track of whether the player successfully chains a jump or can chain a jump
    private void UpdateChainTimer()
    {
        if (characterController.isGrounded)
        {
            // reset timer to 0f if player just touched the ground
            if (!wasGrounded)
            {
                timeGrounded = 0f;
                Debug.Log($"Landing effect triggered at {Time.time:F3}");
                if (AudioController.Instance != null) AudioController.Instance.PlayLanding();
                if (jumpLandingParticles != null)
                {
                    UpdateParticleColors();

                    if (canEmitSurfaceParticles)
                    {
                        jumpLandingParticles.Emit(landingParticleCount);
                    }
                }
            }
            timeGrounded += Time.deltaTime;

            // if time on ground is greater than chain window then reset stacks
            if (timeGrounded > chainWindow)
            {
                currentChain = 0f;
            }
        }
        wasGrounded = IsGrounded;

        // trail only shows up when chain >= 1
        if (speedTrail != null)
        {
            speedTrail.emitting = currentChain > 0f;
        }
    }

    // applies the speed and jumppower boosts of current chain amount.
    private void ApplyChainBoost()
    {
        if (horizontalVelocity.magnitude > (maxSpeed / 2))
        {
            if (timeGrounded <= chainWindow && currentChain < chainMax)
            {
                currentChain++;
            }

            Vector3 moveDirection = horizontalVelocity.normalized;
            horizontalVelocity += moveDirection * (currentChain * chainSpeedBoost);

            float absoluteMaxSpeed = maxSpeed + (chainMax * chainSpeedBoost);
            horizontalVelocity = Vector3.ClampMagnitude(horizontalVelocity, absoluteMaxSpeed);
        }
    }
    public void ApplyExternalMovement(Vector3 movement)
    {
        characterController.Move(movement);

        Vector3 currentExternalVelocity = movement / Time.deltaTime;

        // if the push block stops then transfer momentum to player
        if (currentExternalVelocity.magnitude < lastExternalVelocity.magnitude - 0.5)
        {
            Vector3 inertia = lastExternalVelocity - currentExternalVelocity;
            horizontalVelocity += new Vector3(inertia.x, 0f, inertia.z);
        }

        lastExternalVelocity = currentExternalVelocity;
        hasExternalMovement = true;
    }

    // resets player
    public void teleport(Vector3 position)
    {
        verticalVelocity = -6f;
        horizontalVelocity = Vector3.zero;
        lastExternalVelocity = Vector3.zero;
        hasExternalMovement = false;

        surfaceFrictionMultiplier = 1f;
        isTriggerSliding = false;
        currentSlideDirection = Vector3.zero;
        isFluttering = false;
        isBoingerBouncing = false;
        flutterTimeCounter = flutterJumpDuration;
        coyoteTimeCounter = 0f;
        jumpBufferCounter = 0f;
        currentChain = 0f;
        timeGrounded = 0f;
        lastGroundedTime = Time.time;

        if (AudioController.Instance != null) AudioController.Instance.StopFlutterLoop();
        if (AudioLayering.Instance != null) AudioLayering.Instance.FadeToChill();
        if (activeWater != null) activeWater.RiseToCheckpoint(pendingWaterLevel, 10000f); //10000f for instant snapping (not ideal but it works)
        if (buoyManager != null) buoyManager.ResetBouys();

        characterController.enabled = false;
        transform.position = position;
        Physics.SyncTransforms();
        characterController.enabled = true;

        if (characterAnimator != null)
        {
            characterAnimator.SetMoving(false);
        }

        Collectible.ResetAllCollectibles(); //Static method to reset positions of collected collectibles
        if (orbitCamera != null) orbitCamera.ResetCamera();
        canMove = true;

        playerTeleported.Invoke();
    }

    // reset the player to their current checkpoint

    public void ResetToCurrentCheckpoint()
    {
        canMove = false;
        horizontalVelocity = Vector3.zero;
        verticalVelocity = 0f;
        lastExternalVelocity = Vector3.zero;
        hasExternalMovement = false;

        pendingWaterLevel = currentWaterLevel;
        ScreenFadeToBlack.Instance.FadeAndRespawn(this, currentCheckpointPosition);
    }

    // reset player to their previous checkpoint
    public void ResetToPreviousCheckpoint()
    {
        canMove = false;
        horizontalVelocity = Vector3.zero;
        verticalVelocity = 0f;
        lastExternalVelocity = Vector3.zero;
        hasExternalMovement = false;

        if (checkpointHistory.Count > 0)
        {
            int lastIndex = checkpointHistory.Count - 1;

            currentCheckpointPosition = checkpointHistory[lastIndex];
            currentWaterLevel = waterLevelHistory[lastIndex];
            pendingWaterLevel = currentWaterLevel;

            if (activeWater != null && speedHistory.Count > lastIndex)
            {
                activeWater.SetSpeed(speedHistory[lastIndex]);
                speedHistory.RemoveAt(lastIndex);
            }

            checkpointHistory.RemoveAt(lastIndex);
            waterLevelHistory.RemoveAt(lastIndex);

            ScreenFadeToBlack.Instance.FadeAndRespawn(this, currentCheckpointPosition);
        }
        else
        {
            ResetAll();
        }
    }

    // reset ALL progress, make sure to add confirmation for this and the previous checkpoint one
    
    // reset ALL progress, make sure to add confirmation for this and the previous checkpoint one
    public void ResetAll(bool doFade = true)
    {
        checkpointHistory.Clear();
        waterLevelHistory.Clear();
        speedHistory.Clear();

        horizontalVelocity = Vector3.zero;
        verticalVelocity = 0f;
        lastExternalVelocity = Vector3.zero;
        hasExternalMovement = false;

        currentCheckpointPosition = startPosition;
        currentWaterLevel = startWaterLevel;
        pendingWaterLevel = startWaterLevel;

        if (activeWater != null)
        {
            activeWater.SetLevelSpeed(false, false);
        }

        if (doFade)
        {
            canMove = false;
            ScreenFadeToBlack.Instance.FadeAndRespawn(this, startPosition);
        }

        Collectible.ResetAllForNewRun();

        bankedCollectibleCount = 0;

        if (collectibleCountText != null)
        {
            collectibleCountText.text = bankedCollectibleCount.ToString().Replace('0', 'O');
        }
    }


    public void AddBankedCollectibles(int amount)
    {
        if (amount <= 0)
            return;

        bankedCollectibleCount += amount;

        if (collectibleCountText != null)
        {
            collectibleCountText.text = bankedCollectibleCount.ToString().Replace('0', 'O'); //Replaces 0 with O because our font doesn't have 0 :(
        }

        Debug.Log($"Banked collectibles: {bankedCollectibleCount}");
    }


    [ContextMenu("Test Bank Collectibles")]
    private void TestBankCollectibles()
    {
        Collectible.BankAllCollectibles(this);
    }

    //private void OnDrawGizmosSelected()
    //{ 
    //    float radius = 0.3f;
    //    Vector3 start = transform.position;
    //    Vector3 end = start + (Vector3.down * jumpBufferRayCast);

    //    Gizmos.color = Color.yellow;
    //    Gizmos.DrawWireSphere(start, radius);
    //    Gizmos.DrawWireSphere(end, radius);
    //    Gizmos.DrawLine(start, end);
    //}
}
