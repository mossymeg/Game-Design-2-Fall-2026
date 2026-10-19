using UnityEngine;
using UnityEngine.EventSystems;
using System.Collections;
using UnityEngine.UI; // Required for using the UI Slider

public class PlayerController : MonoBehaviour
{
    private float horizontalInput;
    private float verticalInput;

    private float xRotation;
    private float yRotation;

    private float gravity = 30f;
    private float verticalVelocity;
    private float speed;

    private Vector3 moveDirection;

    private CharacterController controller;
    private new Transform camera;

    //[Header("Audio")]
    public AudioSource footstepsSFX;
    //public AudioSource gunshotSFX;

    [Space]
    [Range(0.1f, 1f)] public float walkStepInterval = 0.5f;
    [Range(0.1f, 1f)] public float sprintStepInterval = 0.3f;
    private float footstepTimer;

    [Header("Movement")]
    [Range(0f, 10f)] public float walkSpeed = 5f;
    [Range(10f, 40f)] public float sprintSpeed = 10f;
    [Range(0f, 100f)] public float sprintAcceleration = 5f;
    [Space]
    [Range(0f, 10f)] public float jumpHeight = 2f;
    [Range(0f, 30f)] public float jumpCooldown = 1f;

    [Space]
    [Range(0f, 100f)] public float lookSensitivity = 10;

    [Header("Climbing Settings")]
    [Range(0f, 10f)] public float climbSpeed = 4f;
    [Range(0.1f, 2f)] public float climbCheckDistance = 0.7f;
    public string climbableTag = "climb";

    [Header("Ledge Mantling")]
    [Tooltip("How high above the player's pivot point to look for a clear space.")]
    public float mantleCheckHeight = 1.2f;
    [Tooltip("How long the vault/step-up animation takes to transition positions.")]
    public float mantleDuration = 0.4f;

    [Header("Key Bindings")]
    public KeyCode jumpKey = KeyCode.Space;
    public KeyCode sprintKey = KeyCode.LeftShift;

    [Header("Stamina System")]
    [Range(10f, 200f)] public float maxStamina = 100f;
    [Range(5f, 50f)] public float sprintDrainRate = 15f;
    [Range(5f, 50f)] public float climbDrainRate = 20f;
    [Range(5f, 50f)] public float staminaRegenRate = 25f;
    [Tooltip("Delay in seconds before stamina starts regenerating after use.")]
    public float regenDelay = 1f;
    [Tooltip("Stamina spent when jumping from the ground.")]
    public float jumpStaminaCost = 15f;
    [Tooltip("Stamina spent when jump-pushing off a wall.")]
    public float wallJumpStaminaCost = 20f;

    [Header("Stamina UI")]
    public Slider staminaSlider;
    [Tooltip("Optional CanvasGroup component attached to your UI to smoothly fade it in/out.")]
    public CanvasGroup staminaCanvasGroup;
    public float uiFadeSpeed = 5f;

    private float currentStamina;
    private float regenTimer;
    private bool isSprintingState;

    private bool canJump = true;
    private bool isClimbing = false;
    private bool isMantling = false;
    private Vector3 wallNormal;

    private void Start()
    {
        controller = GetComponent<CharacterController>();
        camera = GameObject.Find("Camera").GetComponent<Transform>();

        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;

        if (footstepsSFX != null)
        {
            footstepsSFX.playOnAwake = false;
            footstepsSFX.Stop();
        }

        /*if (gunshotSFX != null)
        {
            gunshotSFX.playOnAwake = false;
            gunshotSFX.Stop();
        }*/

        // Initialize stamina system to be completely full
        currentStamina = maxStamina;
        if (staminaSlider != null)
        {
            staminaSlider.maxValue = maxStamina;
            staminaSlider.value = maxStamina;
        }
        if (staminaCanvasGroup != null)
        {
            staminaCanvasGroup.alpha = 0f; // Hidden because stamina starts full
        }
    }

    private void Update()
    {
        // Block manual control modifications while an active mantle animation is running
        if (isMantling) return;

        InputManagement();
        Movement();
        HandleStaminaLogic();
        UpdateStaminaUI();
    }

    private void InputManagement()
    {
        horizontalInput = Input.GetAxisRaw("Horizontal");
        verticalInput = Input.GetAxisRaw("Vertical");
    }

    private void Movement()
    {
        CheckForClimbableWall();

        if (isClimbing)
        {
            ClimbMovement();
        }
        else
        {
            GroundMovement();
        }

        CameraMovement();
    }

    private void CameraMovement()
    {
        float mouseX = Input.GetAxisRaw("Mouse X") * Time.deltaTime * lookSensitivity * 100;
        float mouseY = Input.GetAxisRaw("Mouse Y") * Time.deltaTime * lookSensitivity * 100;

        yRotation += mouseX;
        xRotation -= mouseY;

        xRotation = Mathf.Clamp(xRotation, -90f, 90f);

        camera.rotation = Quaternion.Euler(xRotation, yRotation, 0);
        // Sync player rotation on the Y axis to match the look view orientation
        transform.rotation = Quaternion.Euler(0, yRotation, 0);
    }

    private void CheckForClimbableWall()
    {
        // Block new climb attachments if the player has completely run out of stamina
        if (currentStamina <= 0f)
        {
            isClimbing = false;
            return;
        }

        Vector3 forwardDir = new Vector3(camera.forward.x, 0, camera.forward.z).normalized;
        RaycastHit lowerHit;

        // 1. Lower Check: Are we against a wall?
        if (Physics.Raycast(transform.position, forwardDir, out lowerHit, climbCheckDistance))
        {
            if (lowerHit.collider.CompareTag(climbableTag))
            {
                float wallAngle = Vector3.Angle(lowerHit.normal, Vector3.up);

                if (wallAngle >= 35f && wallAngle < 170f)
                {
                    // 2. Upper Ledge Check: Is the space above our head open?
                    Vector3 upperRayOrigin = transform.position + (Vector3.up * mantleCheckHeight);
                    RaycastHit upperHit;

                    // If lower ray hits a wall, but the upper ray sees air... we found a ledge!
                    if (!Physics.Raycast(upperRayOrigin, forwardDir, out upperHit, climbCheckDistance + 0.2f))
                    {
                        if (isClimbing && verticalInput > 0)
                        {
                            // Trigger the automatic mount up sequence
                            StartCoroutine(MantleLedge(lowerHit.point, forwardDir));
                            return;
                        }
                    }

                    if (verticalInput > 0)
                    {
                        isClimbing = true;
                        wallNormal = lowerHit.normal;
                        return;
                    }
                }
            }
        }

        isClimbing = false;
    }

    private IEnumerator MantleLedge(Vector3 wallHitPoint, Vector3 forwardDir)
    {
        isMantling = true;
        isClimbing = false;

        // Turn off the physics controller collision temporarily so we don't catch on edges
        controller.enabled = false;

        // Calculate exact landing spot: Move to the wall collision point, step up past the wall, and step inward
        Vector3 startPos = transform.position;
        Vector3 endPos = wallHitPoint + (Vector3.up * 1.1f) + (forwardDir * 0.6f);

        float elapsedTime = 0f;

        // Smoothly interpolate the character controller along a curved math arc onto the ground
        while (elapsedTime < mantleDuration)
        {
            elapsedTime += Time.deltaTime;
            float t = elapsedTime / mantleDuration;

            // Simple linear move over the horizontal plane
            Vector3 currentPos = Vector3.Lerp(startPos, endPos, t);

            // Add a parabolic height curve shift so the player visibly leaps 'over' rather than cutting diagonally
            float heightOffset = Mathf.Sin(t * Mathf.PI) * 0.4f;
            currentPos.y += heightOffset;

            transform.position = currentPos;
            yield return null;
        }

        // Finalize location snap point precisely, restore structural variables
        transform.position = endPos;
        verticalVelocity = 0f;

        controller.enabled = true;
        isMantling = false;
    }

    private void ClimbMovement()
    {
        if (footstepsSFX != null && footstepsSFX.isPlaying) footstepsSFX.Stop();

        Vector3 wallRight = Vector3.Cross(Vector3.up, wallNormal).normalized;

        moveDirection = (Vector3.up * verticalInput) + (-wallRight * horizontalInput);
        moveDirection = moveDirection.normalized * climbSpeed;

        verticalVelocity = 0f;

        // Block wall jumps if stamina is completely empty
        if (Input.GetKeyDown(jumpKey) && currentStamina > 0)
        {
            isClimbing = false;
            currentStamina -= wallJumpStaminaCost;
            regenTimer = 0f;

            verticalVelocity = jumpHeight;
            moveDirection += wallNormal * walkSpeed;
        }

        controller.Move(moveDirection * Time.deltaTime);
    }

    private void GroundMovement()
    {
        // Calculate raw input vector based on player orientation
        moveDirection = (transform.forward * verticalInput + transform.right * horizontalInput);

        // Normalize vector to maintain consistent speeds diagonally
        if (moveDirection.magnitude > 0.1f)
        {
            moveDirection = moveDirection.normalized;
        }

        // Evaluate dynamic sprint condition
        bool isMovingInput = horizontalInput != 0 || verticalInput != 0;
        isSprintingState = Input.GetKey(sprintKey) && isMovingInput && currentStamina > 0;

        if (isSprintingState)
        {
            speed = Mathf.Lerp(speed, sprintSpeed, sprintAcceleration * Time.deltaTime);
        }
        else
        {
            speed = Mathf.Lerp(speed, walkSpeed, sprintAcceleration * Time.deltaTime);
        }

        HandleFootsteps(isSprintingState);

        // Multiply horizontal heading direction by movement speeds FIRST
        moveDirection *= speed;
        // Evaluate jump state frameworks and physics gravity separately
        if (controller.isGrounded)
        {
            if (Input.GetKeyDown(jumpKey) && canJump && currentStamina > 0)
            {
                currentStamina -= jumpStaminaCost;
                regenTimer = 0f;
                //changed the following line from 2f to 20f and updated gravity to 30f for this to work.
                verticalVelocity = Mathf.Sqrt(jumpHeight * 20f * gravity);
                StartCoroutine(JumpCooldownRoutine());
            }
        }
        else
        {
            verticalVelocity -= gravity * Time.deltaTime;
        }
        // Apply finalized gravity tracking and run movement engine step
        moveDirection.y = verticalVelocity;
        controller.Move(moveDirection * Time.deltaTime);
    }
    private IEnumerator JumpCooldownRoutine()
    {
        canJump = false;
        yield return new WaitForSeconds(jumpCooldown);
        canJump = true;
    }
    private void HandleStaminaLogic()
    {
        // 1. Handle Draining
        if (isSprintingState)
        {
            currentStamina -= sprintDrainRate * Time.deltaTime;
            regenTimer = 0f;
        }
        else if (isClimbing)
        {
            // Drain stamina continuously while hanging/moving on a wall
            currentStamina -= climbDrainRate * Time.deltaTime;
            regenTimer = 0f;
            // Exhausted: Drop down off the wall immediately
            if (currentStamina <= 0f)
            {
                isClimbing = false;
            }
        }
        // 2. Handle Regeneration
        else if (currentStamina < maxStamina)
        {
            regenTimer += Time.deltaTime;
            if (regenTimer >= regenDelay)
            {
                currentStamina += staminaRegenRate * Time.deltaTime;
            }
        }
        currentStamina = Mathf.Clamp(currentStamina, 0f, maxStamina);
    }
    private void UpdateStaminaUI()
    {
        if (staminaSlider != null)
        {
            staminaSlider.value = currentStamina;
        }
        if (staminaCanvasGroup != null)
        {
            // Show UI bar if stamina is missing, sprinting, or wall climbing
            bool shouldShowUI = currentStamina < maxStamina || isSprintingState || isClimbing;
            float targetAlpha = shouldShowUI ? 1f : 0f;
            staminaCanvasGroup.alpha = Mathf.MoveTowards(staminaCanvasGroup.alpha, targetAlpha, uiFadeSpeed * Time.deltaTime);
        }
    }
    private void HandleFootsteps(bool isSprinting)
    {
        if (footstepsSFX == null) return;
        bool isMovingInput = horizontalInput != 0 || verticalInput != 0;
        if (controller.isGrounded && isMovingInput)
        {
            footstepTimer += Time.deltaTime;
            float currentInterval = isSprinting ? sprintStepInterval : walkStepInterval;
            if (footstepTimer >= currentInterval)
            {
                footstepsSFX.Play();
                footstepTimer = 0f;
            }
        }

        //try this
        else
        {
            footstepsSFX.Stop();
            footstepTimer = 0f;
        }
    }
}