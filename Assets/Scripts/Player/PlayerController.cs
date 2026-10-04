using UnityEngine;
using UnityEngine.EventSystems;
using System.Collections;

public class PlayerController : MonoBehaviour
{
    private float horizontalInput;
    private float verticalInput;

    private float xRotation;
    private float yRotation;

    private float gravity = 9.8f;
    private float verticalVelocity;
    private float speed;

    private Vector3 moveDirection;

    private CharacterController controller;
    private new Transform camera;

    [Header("Audio")]
    [Tooltip("Drag your 'footsteps' AudioSource here.")]
    public AudioSource footstepsSFX;
    [Tooltip("Drag your 'gunshot' AudioSource here.")]
    public AudioSource gunshotSFX;

    [Space]
    [Range(0.1f, 1f), Tooltip("How frequent the steps are while walking (lower = faster).")]
    public float walkStepInterval = 0.5f;
    [Range(0.1f, 1f), Tooltip("How frequent the steps are while sprinting.")]
    public float sprintStepInterval = 0.3f;
    private float footstepTimer;

    [Header("Movement")]
    [Range(0f, 10f), Tooltip("The target walk speed of the player.")]
    public float walkSpeed = 5f;

    [Range(10f, 40f), Tooltip("The target sprint speed of the player.")]
    public float sprintSpeed = 10f;

    [Range(0f, 100f), Tooltip("The speed at which the player goes from walking to sprinting.")]
    public float sprintAcceleration = 5f;

    [Space]

    [Range(0f, 10f), Tooltip("The target height the player will jump.")]
    public float jumpHeight = 2f;

    [Range(0f, 30f), Tooltip("The time the player must wait to jump again.")]
    public float jumpCooldown = 1f;

    [Space]

    [Range(0f, 100f), Tooltip("Controls the player's look sensitivity.")]
    public float lookSensitivity = 10;

    [Header("Key Bindings")]
    public KeyCode jumpKey = KeyCode.Space;
    public KeyCode sprintKey = KeyCode.LeftShift;

    private bool canJump = true;

    private void Start()
    {
        controller = GetComponent<CharacterController>();
        camera = GameObject.Find("Camera").GetComponent<Transform>();

        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;

        // Ensure footsteps don't play automatically
        if (footstepsSFX != null)
        {
            footstepsSFX.playOnAwake = false;
            footstepsSFX.Stop();
        }

        // Ensure gunshots don't play automatically
        if (gunshotSFX != null)
        {
            gunshotSFX.playOnAwake = false;
            gunshotSFX.Stop();
        }
    }

    private void Update()
    {
        InputManagement();
        Movement();
    }

    private void Movement()
    {
        GroundMovement();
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
    }

    private void GroundMovement()
    {
        moveDirection = (camera.forward * verticalInput + camera.right * horizontalInput).normalized;

        bool isSprinting = Input.GetKey(sprintKey);

        if (isSprinting)
        {
            speed = Mathf.Lerp(speed, sprintSpeed, sprintAcceleration * Time.deltaTime);
        }
        else
        {
            speed = Mathf.Lerp(speed, walkSpeed, sprintAcceleration * Time.deltaTime);
        }

        HandleFootsteps(isSprinting);

        moveDirection.y = Gravity();
        moveDirection *= speed;

        controller.Move(moveDirection * Time.deltaTime);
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
        else
        {
            if (footstepsSFX.isPlaying)
            {
                footstepsSFX.Stop();
            }

            footstepTimer = walkStepInterval;
        }
    }

    private void HandleShooting()
    {
        if (gunshotSFX == null) return;

        // 0 targets the Left Mouse Button
        if (Input.GetMouseButtonDown(0))
        {
            // PlayOneShot is great here because if you click faster than the sound file lasts, 
            // the sounds will overlap naturally instead of cutting each other off abruptly.
            gunshotSFX.PlayOneShot(gunshotSFX.clip);
        }
    }

    private float Gravity()
    {
        if (controller.isGrounded)
        {
            verticalVelocity = -1f;

            if (Input.GetKey(jumpKey) && canJump)
            {
                verticalVelocity = Mathf.Sqrt(jumpHeight * gravity * 2);
                canJump = false;

                StartCoroutine(JumpDelay());
            }
        }
        else
        {
            verticalVelocity -= gravity * Time.deltaTime;
        }
        return verticalVelocity;
    }

    private void InputManagement()
    {
        horizontalInput = Input.GetAxisRaw("Horizontal");
        verticalInput = Input.GetAxisRaw("Vertical");

        // Listen for gun input every frame alongside movement data
        HandleShooting();
    }

    IEnumerator JumpDelay(){
        yield return new WaitForSeconds(jumpCooldown);

    canJump = true;
    }
}
