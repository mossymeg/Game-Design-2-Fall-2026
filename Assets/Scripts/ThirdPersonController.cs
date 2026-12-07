using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI; // STAMINA

[RequireComponent(typeof(CharacterController))]
public class ThirdPersonController : MonoBehaviour
{
    [Header("References")]
    public Transform cam;
    public Transform visuals;
    public GameObject divePromptUI;

    [Header("Movement Settings")]
    public float moveSpeed = 10f;
    public float sprintSpeed = 18f;
    public float bodyRotationSpeed = 450f;

    [Header("Jump and Gravity")]
    public float jumpForce = 7f;
    public float gravity = -25f;
    public int maxJumps = 2;
    public float jumpPadMultiplier = 2.24f;

    [Header("Swimming & Diving Settings")]
    public float waterLevelY = 37.4f;
    public float swimSpeed = 7f;
    public float fastSwimSpeed = 13f;
    public float diveSpeed = 5f;
    public float riseSpeed = 5f;
    public float surfaceJumpForce = 8f;

    [Header("Ground Settings")]
    public float groundCheckDistance = 0.3f;
    public float groundStickForce = 5f;
    public LayerMask groundLayers = ~0;

    [Header("Terrain Tilt")]
    public float tiltSpeed = 8f;
    public float tiltRayDistance = 2f;

    [Header("Camera Settings")]
    public float mouseSensitivity = 0.12f;
    public float cameraDistance = 5f;
    public float cameraHeight = 1.6f;

    // STAMINA
    [Header("Stamina")]
    public float maxStamina = 100f;
    public float sprintDrainPerSecond = 20f;       // drain while sprinting on land
    public float fastSwimDrainPerSecond = 15f;     // drain while fast swimming
    public bool jumpsCostStamina = true;
    public float jumpCost = 10f;                   // per jump (double jump costs again)
    public float regenPerSecond = 25f;
    public float regenDelay = 1f;                  // seconds after use before regen starts
    public float exhaustedRecoverThreshold = 25f;  // must reach this before sprinting again

    [Header("Stamina UI (optional)")]
    public Slider staminaBar;
    public Image staminaFill;
    public Color normalColor = Color.green;
    public Color exhaustedColor = Color.red;
    public bool hideBarWhenFull = true;

    [Header("Bark")]
    public AudioClip barkClip;                     // drag your "bark" clip here
    [Range(0f, 1f)] public float barkVolume = 1f;
    public float barkCooldown = 0.3f;              // set to 0 to allow spamming

    [Header("Bark Damage")]
    public float barkRange = 8f;                   // how far the bark reaches
    public int barkDamage = 20;                    // hit points of damage per bark
    public LayerMask barkHitLayers = ~0;           // limit to your enemy layer if you like

    [Header("Underwater Sound")]
    public AudioClip underwaterClip;               // drag your "underwater" clip here
    [Range(0f, 1f)] public float underwaterVolume = 1f;
    public bool loopUnderwaterSound = false;       // true = repeats for as long as you keep diving (always stops when the dive ends)

    public float underwaterFadeOutTime = 1.5f;     // seconds to fade out when the sound ends (0 = instant cut)

    [Header("Ocean Sound (touching water)")]
    public AudioClip oceanClip;                    // drag your "ocean" clip here
    [Range(0f, 1f)] public float oceanVolume = 1f;
    public bool loopOceanWhileTouching = false;    // true = repeats while touching water, stops when you leave it
    public float oceanCooldown = 1f;               // minimum seconds between plays (stops spam when bobbing at the edge)
    public float oceanTriggerRadius = 10f;         // also plays when within this distance of anything tagged "water" (0 = only when touching)

    [Header("Environment Ducking")]
    public AudioSource[] environmentSources;       // drag your ambient/environment AudioSources here
    [Range(0f, 1f)] public float duckedVolumeMultiplier = 0.25f; // 0.25 = environment drops to 25% volume
    public float duckFadeSpeed = 2f;               // higher = faster fade (2 = about half a second)

    [HideInInspector] public bool isOnRaft;

    private CharacterController controller;
    private AudioSource audioSource;
    private float nextBarkTime;
    private AudioSource underwaterSource;
    private bool wasDiving;
    private float[] environmentOriginalVolumes;
    private float duckAmount; // 0 = normal, 1 = fully ducked
    private bool underwaterFadingOut;
    private AudioSource oceanSource;
    private bool wasTouchingWater;
    private float nextOceanTime;

    private float yaw;
    private float pitch;
    private float verticalVelocity;
    private int jumpCount;

    private bool isSprinting;
    private bool isSwimming;
    private bool isDiving;

    // STAMINA
    private float stamina;
    private float regenTimer;
    private bool isExhausted;

    public float Stamina => stamina;
    public float StaminaNormalized => stamina / maxStamina;
    public bool IsExhausted => isExhausted;

    private Quaternion targetTilt = Quaternion.identity;

    private void Awake()
    {
        controller = (CharacterController)GetComponent(typeof(CharacterController));

        Cursor.lockState = CursorLockMode.Locked;

        stamina = maxStamina; // STAMINA

        audioSource = GetComponent<AudioSource>();
        if (audioSource == null)
        {
            audioSource = gameObject.AddComponent<AudioSource>();
        }
        audioSource.playOnAwake = false;

        // Separate source so the underwater sound can loop/stop without cutting off barks
        underwaterSource = gameObject.AddComponent<AudioSource>();
        underwaterSource.playOnAwake = false;

        oceanSource = gameObject.AddComponent<AudioSource>();
        oceanSource.playOnAwake = false;

        // Remember each environment source's normal volume so we can restore it exactly
        if (environmentSources != null)
        {
            environmentOriginalVolumes = new float[environmentSources.Length];

            for (int i = 0; i < environmentSources.Length; i++)
            {
                if (environmentSources[i] != null)
                    environmentOriginalVolumes[i] = environmentSources[i].volume;
            }
        }

        if (divePromptUI != null)
        {
            divePromptUI.SetActive(false);
        }

        if (cam != null)
        {
            Vector3 angles = cam.eulerAngles;

            yaw = angles.y;
            pitch = angles.x;

            if (pitch > 180f)
                pitch -= 360f;
        }

        if (visuals != null)
        {
            targetTilt = visuals.rotation;
        }

        UpdateStaminaUI(); // STAMINA
    }

    // -------------------------
    // BARK
    // -------------------------

    void HandleBark()
    {
        if (Time.time < nextBarkTime)
            return;

        bool barkPressed =
            (Keyboard.current != null && Keyboard.current.bKey.wasPressedThisFrame) ||
            (Gamepad.current != null && Gamepad.current.buttonEast.wasPressedThisFrame);

        if (!barkPressed)
            return;

        if (barkClip != null)
        {
            audioSource.PlayOneShot(barkClip, barkVolume);
        }

        nextBarkTime = Time.time + barkCooldown;

        BarkDamage();
    }

    void BarkDamage()
    {
        Collider[] hits = Physics.OverlapSphere(
            transform.position,
            barkRange,
            barkHitLayers,
            QueryTriggerInteraction.Ignore
        );

        // An enemy can have several colliders, so only damage each enemy once per bark
        HashSet<EnemyHealth> alreadyHit = new HashSet<EnemyHealth>();

        foreach (Collider col in hits)
        {
            EnemyHealth enemy = col.GetComponentInParent<EnemyHealth>();

            if (enemy != null && alreadyHit.Add(enemy))
            {
                enemy.TakeDamage(barkDamage);
            }
        }
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(1f, 0.5f, 0f);
        Gizmos.DrawWireSphere(transform.position, barkRange);

        Gizmos.color = Color.cyan;
        Gizmos.DrawWireSphere(transform.position, oceanTriggerRadius);
    }

    // True if anything tagged "water" is within the given distance of the player
    bool IsWithinWaterRadius(float radius)
    {
        if (radius <= 0f)
            return false;

        Collider[] nearby = Physics.OverlapSphere(
            transform.position,
            radius,
            ~0,
            QueryTriggerInteraction.Collide
        );

        foreach (Collider col in nearby)
        {
            if (col.CompareTag("water"))
                return true;
        }

        return false;
    }

    // Plays the ocean sound when the player first touches water, or comes within
    // oceanTriggerRadius of anything tagged "water"
    void UpdateOceanSound()
    {
        bool touching = IsTouchingWater() || IsWithinWaterRadius(oceanTriggerRadius);

        if (touching && !wasTouchingWater)
        {
            if (oceanClip != null && Time.time >= nextOceanTime)
            {
                oceanSource.clip = oceanClip;
                oceanSource.volume = oceanVolume;
                oceanSource.loop = loopOceanWhileTouching;
                oceanSource.Play();

                nextOceanTime = Time.time + oceanCooldown;
            }
        }
        else if (!touching && wasTouchingWater && loopOceanWhileTouching)
        {
            oceanSource.Stop();
        }

        wasTouchingWater = touching;
    }

    // Fades environment sounds down while the underwater sound is playing, and back up after
    void UpdateEnvironmentDucking()
    {
        if (environmentSources == null || environmentOriginalVolumes == null)
            return;

        bool underwaterActive = underwaterSource != null && underwaterSource.isPlaying && !underwaterFadingOut;
        float target = underwaterActive ? 1f : 0f;
        duckAmount = Mathf.MoveTowards(duckAmount, target, duckFadeSpeed * Time.deltaTime);

        float multiplier = Mathf.Lerp(1f, duckedVolumeMultiplier, duckAmount);

        for (int i = 0; i < environmentSources.Length; i++)
        {
            if (environmentSources[i] != null)
                environmentSources[i].volume = environmentOriginalVolumes[i] * multiplier;
        }
    }

    // Starts the underwater sound when a dive begins. After you press X to stop diving,
    // it keeps playing until you have floated all the way back up to the surface.
    // Leaving the water (land, raft) stops it immediately.
    // (wasDiving here means "the underwater sound is currently active")
    void UpdateUnderwaterSound()
    {
        float surfaceFloatFeetY = waterLevelY - GetHalfBodyHeight();
        bool backAtSurface = GetFeetY() >= surfaceFloatFeetY - 0.1f;

        bool shouldPlay;

        if (!isSwimming)
        {
            shouldPlay = false;                    // on land or on the raft
        }
        else if (isDiving)
        {
            shouldPlay = true;                     // actively diving
        }
        else
        {
            shouldPlay = wasDiving && !backAtSurface; // still rising: keep playing until we reach the surface
        }

        if (shouldPlay && !wasDiving)
        {
            underwaterFadingOut = false;

            if (underwaterClip != null)
            {
                underwaterSource.clip = underwaterClip;
                underwaterSource.volume = underwaterVolume;
                underwaterSource.loop = loopUnderwaterSound;
                underwaterSource.Play();
            }
        }
        else if (!shouldPlay && wasDiving)
        {
            if (underwaterFadeOutTime <= 0f || !underwaterSource.isPlaying)
            {
                underwaterSource.Stop();
            }
            else
            {
                underwaterFadingOut = true; // fade handled below
            }
        }

        wasDiving = shouldPlay;

        // Fade the volume down, then stop the source
        if (underwaterFadingOut)
        {
            float fadeStep = (underwaterVolume / Mathf.Max(0.01f, underwaterFadeOutTime)) * Time.deltaTime;
            underwaterSource.volume = Mathf.MoveTowards(underwaterSource.volume, 0f, fadeStep);

            if (underwaterSource.volume <= 0.001f || !underwaterSource.isPlaying)
            {
                underwaterSource.Stop();
                underwaterFadingOut = false;
            }
        }
    }

    private void Update()
    {
        if (PauseMenu.IsPaused || GameEndManager.IsGameOver)
            return;

        UpdateUnderwaterSound();
        UpdateEnvironmentDucking();
        UpdateOceanSound();

        HandleBark();

        if (isOnRaft)
        {
            isSwimming = false;
            isDiving = false;
            isSprinting = false; // STAMINA
            verticalVelocity = 0f;

            if (divePromptUI != null && divePromptUI.activeSelf)
            {
                divePromptUI.SetActive(false);
            }

            UpdateStamina(); // STAMINA (regen while on raft)

            return;
        }

        CheckWaterState();

        UpdateDivePrompt();

        Look();

        HandleSprintToggleInput();

        if (isSwimming)
        {
            HandleDiveToggleInput();
            SwimMove();
            UpdateSwimTilt();
        }
        else
        {
            Jump();
            CheckJumpPad();
            Move();
            UpdateTerrainTilt();
        }

        UpdateStamina(); // STAMINA

        PositionCamera();
    }

    // -------------------------
    // STAMINA
    // -------------------------

    void UpdateStamina()
    {
        if (isSprinting)
        {
            float drain = isSwimming ? fastSwimDrainPerSecond : sprintDrainPerSecond;
            SpendStamina(drain * Time.deltaTime);

            if (stamina <= 0f)
            {
                stamina = 0f;
                isSprinting = false;
                isExhausted = true;
            }
        }
        else if (regenTimer > 0f)
        {
            regenTimer -= Time.deltaTime;
        }
        else
        {
            stamina = Mathf.Min(maxStamina, stamina + regenPerSecond * Time.deltaTime);
        }

        if (isExhausted && stamina >= exhaustedRecoverThreshold)
        {
            isExhausted = false;
        }

        UpdateStaminaUI();
    }

    void SpendStamina(float amount)
    {
        stamina = Mathf.Max(0f, stamina - amount);
        regenTimer = regenDelay;
    }

    void UpdateStaminaUI()
    {
        if (staminaBar == null)
            return;

        staminaBar.value = stamina / maxStamina;

        if (staminaFill != null)
        {
            staminaFill.color = isExhausted ? exhaustedColor : normalColor;
        }

        if (hideBarWhenFull)
        {
            bool show = stamina < maxStamina - 0.01f;

            if (staminaBar.gameObject.activeSelf != show)
            {
                staminaBar.gameObject.SetActive(show);
            }
        }
    }

    // -------------------------
    // WATER STATE (50% BODY HEIGHT)
    // -------------------------

    float GetFeetY()
    {
        return transform.position.y + controller.center.y - (controller.height * 0.5f);
    }

    float GetHalfBodyHeight()
    {
        return controller.height * 0.5f;
    }

    void CheckWaterState()
    {
        float feetY = GetFeetY();
        float waterDepthFromFeet = waterLevelY - feetY;
        float halfHeight = GetHalfBodyHeight();

        if (!isSwimming)
        {
            if (waterDepthFromFeet >= halfHeight)
            {
                isSwimming = true;
                isDiving = false;
                verticalVelocity = 0f;
                jumpCount = 0;
            }
        }
        else
        {
            // Normal surface exit (only when not diving)
            if (!isDiving && waterDepthFromFeet < halfHeight - 0.1f && IsGrounded())
            {
                isSwimming = false;
            }

            // Auto-cancel swim/dive once the player has left the water entirely
            if (!IsTouchingWater() && feetY >= waterLevelY - 0.05f)
            {
                isDiving = false;
                isSwimming = false;
                verticalVelocity = 0f;
            }
        }
    }

    // True while the player's capsule overlaps a collider tagged "water"
    bool IsTouchingWater()
    {
        Vector3 center = transform.TransformPoint(controller.center);
        float halfHeight = Mathf.Max(0f, (controller.height * 0.5f) - controller.radius);
        Vector3 point1 = center + Vector3.up * halfHeight;
        Vector3 point2 = center - Vector3.up * halfHeight;

        Collider[] overlaps = Physics.OverlapCapsule(
            point1,
            point2,
            controller.radius,
            ~0,
            QueryTriggerInteraction.Collide
        );

        foreach (Collider col in overlaps)
        {
            if (col.CompareTag("water"))
                return true;
        }

        return false;
    }

    void HandleDiveToggleInput()
    {
        bool xPressed = (Keyboard.current != null && Keyboard.current.xKey.wasPressedThisFrame) ||
                        (Gamepad.current != null && Gamepad.current.buttonWest.wasPressedThisFrame);

        if (xPressed)
        {
            isDiving = !isDiving;
        }
    }

    // -------------------------
    // CAMERA LOOK
    // -------------------------

    void Look()
    {
        float lookX = 0f;
        float lookY = 0f;

        if (Mouse.current != null)
        {
            Vector2 mouseDelta =
                Mouse.current.delta.ReadValue();

            lookX += mouseDelta.x * mouseSensitivity;
            lookY += mouseDelta.y * mouseSensitivity;
        }

        if (Gamepad.current != null)
        {
            Vector2 stick =
                Gamepad.current.rightStick.ReadValue();

            lookX += -stick.x * mouseSensitivity *
                     800f * Time.deltaTime;

            lookY += stick.y * mouseSensitivity *
                     800f * Time.deltaTime;
        }

        yaw += lookX;
        pitch -= lookY;

        pitch = Mathf.Clamp(pitch, -40f, 70f);
    }

    // -------------------------
    // MOVEMENT INPUT
    // -------------------------

    Vector3 GetMoveInput()
    {
        float x = 0f;
        float z = 0f;

        if (Keyboard.current != null)
        {
            var kb = Keyboard.current;

            if (kb.wKey.isPressed) z++;
            if (kb.sKey.isPressed) z--;

            if (kb.dKey.isPressed) x++;
            if (kb.aKey.isPressed) x--;
        }

        if (Gamepad.current != null)
        {
            Vector2 stick =
                Gamepad.current.leftStick.ReadValue();

            if (stick.magnitude > 0.1f)
            {
                x = stick.x;
                z = stick.y;
            }
        }

        Vector3 input = new Vector3(x, 0f, z);

        return Vector3.ClampMagnitude(input, 1f);
    }

    // -------------------------
    // SPRINT
    // -------------------------

    void HandleSprintToggleInput()
    {
        bool shift =
            Keyboard.current != null &&
            Keyboard.current.leftShiftKey.wasPressedThisFrame;

        bool stick =
            Gamepad.current != null &&
            Gamepad.current.leftStickButton.wasPressedThisFrame;

        if (shift || stick)
        {
            if (isSprinting)
            {
                isSprinting = false; // always allowed to stop
            }
            else if (!isExhausted && stamina > 0f)
            {
                isSprinting = true; // STAMINA: can't start while exhausted
            }
        }
    }

    // -------------------------
    // GROUND DETECTION
    // -------------------------

    bool IsGrounded()
    {
        Vector3 origin = transform.TransformPoint(
            controller.center
        );

        float radius = controller.radius * 0.9f;

        return Physics.SphereCast(
            origin,
            radius,
            Vector3.down,
            out _,
            controller.height * 0.5f +
            groundCheckDistance,
            groundLayers,
            QueryTriggerInteraction.Ignore
        );
    }

    // -------------------------
    // JUMP AND GRAVITY
    // -------------------------

    void Jump()
    {
        bool space =
            Keyboard.current != null &&
            Keyboard.current.spaceKey.wasPressedThisFrame;

        bool gamepadJump =
            Gamepad.current != null &&
            Gamepad.current.buttonSouth.wasPressedThisFrame;

        bool grounded = IsGrounded();

        if (grounded && verticalVelocity < 0f)
        {
            verticalVelocity = -groundStickForce;
            jumpCount = 0;
        }
        else if (!grounded && jumpCount == 0)
        {
            jumpCount = 1;
        }

        bool canAffordJump = !jumpsCostStamina || stamina >= jumpCost; // STAMINA

        if ((space || gamepadJump) && jumpCount < maxJumps && canAffordJump)
        {
            verticalVelocity = jumpForce;
            jumpCount++;

            if (jumpsCostStamina)
            {
                SpendStamina(jumpCost); // STAMINA
            }
        }

        verticalVelocity += gravity * Time.deltaTime;
    }

    // -------------------------
    // CHARACTER MOVEMENT (LAND)
    // -------------------------

    void Move()
    {
        Vector3 input = GetMoveInput();

        if (input.magnitude < 0.1f)
        {
            isSprinting = false;
        }

        Vector3 camForward = cam.forward;
        Vector3 camRight = cam.right;

        camForward.y = 0f;
        camRight.y = 0f;

        camForward.Normalize();
        camRight.Normalize();

        Vector3 moveDir =
            camForward * input.z +
            camRight * input.x;

        if (moveDir.magnitude > 0.1f)
        {
            Quaternion targetRotation =
                Quaternion.LookRotation(moveDir);

            transform.rotation =
                Quaternion.RotateTowards(
                    transform.rotation,
                    targetRotation,
                    bodyRotationSpeed * Time.deltaTime
                );
        }

        float speed = isSprinting ?
            sprintSpeed : moveSpeed;

        Vector3 velocity = moveDir * speed;

        velocity.y = verticalVelocity;

        controller.Move(velocity * Time.deltaTime);
    }

    // -------------------------
    // SWIMMING & DIVING MOVEMENT
    // -------------------------

    void SwimMove()
    {
        Vector3 input = GetMoveInput();

        if (input.magnitude < 0.1f)
        {
            isSprinting = false;
        }

        Vector3 camForward = cam.forward;
        Vector3 camRight = cam.right;

        if (!isDiving)
        {
            camForward.y = 0f;
        }

        camRight.y = 0f;
        camForward.Normalize();
        camRight.Normalize();

        Vector3 swimDir = camForward * input.z + camRight * input.x;

        Vector3 flatDir = new Vector3(swimDir.x, 0f, swimDir.z);
        if (flatDir.magnitude > 0.1f)
        {
            Quaternion targetRotation = Quaternion.LookRotation(flatDir);
            transform.rotation = Quaternion.RotateTowards(
                transform.rotation,
                targetRotation,
                bodyRotationSpeed * Time.deltaTime
            );
        }

        float speed = isSprinting ? fastSwimSpeed : swimSpeed;
        Vector3 velocity = swimDir * speed;

        float halfHeight = GetHalfBodyHeight();
        float surfaceFloatFeetY = waterLevelY - halfHeight;
        float currentFeetY = GetFeetY();

        if (isDiving)
        {
            velocity.y -= diveSpeed;

            if (currentFeetY >= surfaceFloatFeetY && velocity.y > 0f)
            {
                velocity.y = 0f;
            }
        }
        else
        {
            float heightDifference = surfaceFloatFeetY - currentFeetY;
            if (Mathf.Abs(heightDifference) > 0.02f)
            {
                velocity.y = Mathf.Clamp(heightDifference * 5f, -riseSpeed, riseSpeed);
            }
            else
            {
                velocity.y = 0f;
            }

            bool space = Keyboard.current != null && Keyboard.current.spaceKey.wasPressedThisFrame;
            bool gamepadJump = Gamepad.current != null && Gamepad.current.buttonSouth.wasPressedThisFrame;

            if (space || gamepadJump)
            {
                isSwimming = false;
                verticalVelocity = surfaceJumpForce;
                jumpCount = 1;
                velocity.y = verticalVelocity;
            }
        }

        controller.Move(velocity * Time.deltaTime);
    }

    // -------------------------
    // TERRAIN & SWIM TILT
    // -------------------------

    void UpdateTerrainTilt()
    {
        if (visuals == null)
            return;

        Vector3 origin = transform.position +
                         Vector3.up * 0.5f;

        if (Physics.Raycast(
            origin,
            Vector3.down,
            out RaycastHit hit,
            tiltRayDistance + 0.5f,
            groundLayers,
            QueryTriggerInteraction.Ignore))
        {
            Vector3 forward = Vector3.ProjectOnPlane(
                transform.forward,
                hit.normal
            ).normalized;

            if (forward.sqrMagnitude > 0.001f)
            {
                targetTilt = Quaternion.LookRotation(
                    forward,
                    hit.normal
                );
            }
        }

        visuals.rotation = Quaternion.Slerp(
            visuals.rotation,
            targetTilt,
            tiltSpeed * Time.deltaTime
        );
    }

    void UpdateSwimTilt()
    {
        if (visuals == null)
            return;

        float targetPitch = isDiving ? pitch * 0.5f : 0f;
        Quaternion targetSwimRot = Quaternion.Euler(targetPitch, transform.eulerAngles.y, 0f);

        visuals.rotation = Quaternion.Slerp(
            visuals.rotation,
            targetSwimRot,
            tiltSpeed * Time.deltaTime
        );
    }

    // -------------------------
    // CAMERA POSITION
    // -------------------------

    void PositionCamera()
    {
        if (cam == null)
            return;

        Quaternion camRotation =
            Quaternion.Euler(pitch, yaw, 0f);

        Vector3 focusPoint =
            transform.position +
            Vector3.up * cameraHeight;

        cam.position =
            focusPoint -
            camRotation * Vector3.forward *
            cameraDistance;

        cam.rotation = camRotation;
    }

    // -------------------------
    // WATER VOLUME CHECK FOR DIVE PROMPT
    // -------------------------

    void UpdateDivePrompt()
    {
        if (divePromptUI == null)
            return;

        if (isOnRaft)
        {
            if (divePromptUI.activeSelf)
                divePromptUI.SetActive(false);
            return;
        }

        bool touchingWater = IsTouchingWater();

        if (divePromptUI.activeSelf != touchingWater)
        {
            divePromptUI.SetActive(touchingWater);
        }
    }

    // -------------------------
    // JUMP PAD / TRAMPOLINE
    // -------------------------

    void CheckJumpPad()
    {
        if (verticalVelocity > 0f)
            return;

        Vector3 feetPos = transform.position + controller.center - Vector3.up * (controller.height * 0.5f);
        Collider[] hits = Physics.OverlapSphere(feetPos, controller.radius + 0.1f, ~0, QueryTriggerInteraction.Collide);

        foreach (Collider col in hits)
        {
            if (col.CompareTag("jump"))
            {
                verticalVelocity = jumpForce * jumpPadMultiplier;
                jumpCount = 1;
                break;
            }
        }
    }


}