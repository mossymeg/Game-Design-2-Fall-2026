using UnityEngine;

[RequireComponent(typeof(CharacterController))]
public class DogCharacterController : MonoBehaviour
{
    [Header("Movement Settings")]
    public float walkSpeed;
    public float sprintSpeed;

    [Tooltip("Slower values (like 150-250) make the dog turn lazily. Faster values (like 500+) make it turn instantly.")]
    public float bodyRotationSpeed;

    [Header("Physics Settings")]
    public float gravity;
    public float jumpForce;
    public float fallGravityMultiplier;

    private CharacterController characterController;
    private Camera mainCamera;
    private float verticalVelocity = 0f;

    void Awake()
    {
        characterController = GetComponent<CharacterController>();
        mainCamera = Camera.main;
    }

    void Update()
    {
        // 1. Gather Directional Input
        float horizontal = Input.GetAxisRaw("Horizontal");
        float vertical = Input.GetAxisRaw("Vertical");

        Vector3 inputDirection = new Vector3(horizontal, 0f, vertical);

        if (inputDirection.magnitude > 1f)
        {
            inputDirection.Normalize();
        }

        // 2. Calculate Camera-Relative Directions
        Vector3 camForward = mainCamera.transform.forward;
        Vector3 camRight = mainCamera.transform.right;
        camForward.y = 0f;
        camRight.y = 0f;
        camForward.Normalize();
        camRight.Normalize();

        Vector3 moveDirection = (camForward * vertical) + (camRight * horizontal);

        // 3. Handle Turning
        if (moveDirection.magnitude > 0.1f)
        {
            Quaternion targetRotation = Quaternion.LookRotation(moveDirection);
            transform.rotation = Quaternion.RotateTowards(transform.rotation, targetRotation, bodyRotationSpeed * Time.deltaTime);
        }

        // 4. Determine Current Speed (Sprint Detection)
        // If Left Shift is held down, use sprintSpeed. Otherwise, default to walkSpeed.
        float currentSpeed = walkSpeed;
        if (Input.GetKey(KeyCode.LeftShift))
        {
            currentSpeed = sprintSpeed;
        }

        // Calculate Final Movement Velocity using our determined speed
        Vector3 velocity = moveDirection * currentSpeed;

        // 5. Apply Gravity
        if (characterController.isGrounded)
        {
            verticalVelocity = -2f;

            if (Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.JoystickButton0))
            {
                verticalVelocity = jumpForce;
            }
        }
        else
        {
            // If verticalVelocity is LESS than 0, it means the dog has passed the peak of the jump and is falling down
            if (verticalVelocity < 0f)
            {
                // Apply multiplied gravity for a heavy, satisfying landing
                verticalVelocity += gravity * fallGravityMultiplier * Time.deltaTime;
            }
            else
            {
                // Apply normal gravity while the dog is still ascending
                verticalVelocity += gravity * Time.deltaTime;
            }
        }

        velocity.y = verticalVelocity;

        // 6. Move the Character
        characterController.Move(velocity * Time.deltaTime);
    }
}
