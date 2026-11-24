using UnityEngine;
using UnityEngine.InputSystem;
using TMPro; // Remove this line if you use legacy UnityEngine.UI.Text

[RequireComponent(typeof(CharacterController))]
public class RaftController : MonoBehaviour
{
    [Header("References")]
    public Transform cam;
    public Transform driverSeat;
    public Transform exitPoint;
    public GameObject promptUI;
    public ParticleSystem wakeParticles;

    [Header("Raft Movement Settings")]
    public float moveSpeed = 12f;
    public float sprintSpeed = 20f;
    public float bodyRotationSpeed = 250f;
    public float waterLevelY = 37.4f;

    [Header("Camera Settings")]
    public float mouseSensitivity = 0.12f;
    public float cameraDistance = 7f;
    public float cameraHeight = 2.2f;

    private CharacterController raftController;
    private ThirdPersonController playerController;
    private CharacterController playerCharController;

    private bool playerInRange;
    private bool isDriving;
    private bool isSprinting;

    private float yaw;
    private float pitch;

    private void Awake()
    {
        raftController = (CharacterController)GetComponent(typeof(CharacterController));

        if (promptUI != null)
            promptUI.SetActive(false);

        if (wakeParticles != null)
            wakeParticles.Stop();
    }

    private void Update()
    {
        bool yPressed = (Keyboard.current != null && Keyboard.current.yKey.wasPressedThisFrame) ||
                        (Gamepad.current != null && Gamepad.current.buttonNorth.wasPressedThisFrame);

        if (isDriving)
        {
            if (yPressed)
            {
                ExitRaft();
                return;
            }

            Look();
            HandleSprintToggleInput();
            MoveRaft();
            PositionCamera();
        }
        else if (playerInRange && yPressed)
        {
            EnterRaft();
        }
    }

    // -------------------------
    // ENTER / EXIT RAFT
    // -------------------------

    private void EnterRaft()
    {
        if (playerController == null) return;

        isDriving = true;
        playerController.isOnRaft = true;

        if (promptUI != null)
            promptUI.SetActive(false);

        if (cam != null)
        {
            Vector3 angles = cam.eulerAngles;
            yaw = angles.y;
            pitch = angles.x;
            if (pitch > 180f) pitch -= 360f;
        }

        if (playerCharController != null)
            playerCharController.enabled = false;

        Transform targetSeat = driverSeat != null ? driverSeat : transform;
        playerController.transform.SetParent(targetSeat);
        playerController.transform.position = targetSeat.position;
        playerController.transform.rotation = targetSeat.rotation;
    }

    private void ExitRaft()
    {
        if (playerController == null) return;

        isDriving = false;
        isSprinting = false;
        playerController.isOnRaft = false;

        if (wakeParticles != null && wakeParticles.isPlaying)
            wakeParticles.Stop();

        playerController.transform.SetParent(null);

        if (exitPoint != null)
            playerController.transform.position = exitPoint.position;
        else
            playerController.transform.position = transform.position + Vector3.up * 1.2f;

        Vector3 flatEuler = playerController.transform.eulerAngles;
        playerController.transform.rotation = Quaternion.Euler(0f, flatEuler.y, 0f);

        if (playerCharController != null)
            playerCharController.enabled = true;

        if (playerInRange && promptUI != null)
            promptUI.SetActive(true);
    }

    // -------------------------
    // CAMERA LOOK
    // -------------------------

    private void Look()
    {
        float lookX = 0f;
        float lookY = 0f;

        if (Mouse.current != null)
        {
            Vector2 mouseDelta = Mouse.current.delta.ReadValue();
            lookX += mouseDelta.x * mouseSensitivity;
            lookY += mouseDelta.y * mouseSensitivity;
        }

        if (Gamepad.current != null)
        {
            Vector2 stick = Gamepad.current.rightStick.ReadValue();
            lookX += -stick.x * mouseSensitivity * 800f * Time.deltaTime;
            lookY += stick.y * mouseSensitivity * 800f * Time.deltaTime;
        }

        yaw += lookX;
        pitch -= lookY;
        pitch = Mathf.Clamp(pitch, -40f, 70f);
    }

    // -------------------------
    // MOVEMENT INPUT
    // -------------------------

    private Vector3 GetMoveInput()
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
            Vector2 stick = Gamepad.current.leftStick.ReadValue();
            if (stick.magnitude > 0.1f)
            {
                x = stick.x;
                z = stick.y;
            }
        }

        Vector3 input = new Vector3(x, 0f, z);
        return Vector3.ClampMagnitude(input, 1f);
    }

    private void HandleSprintToggleInput()
    {
        bool shift = Keyboard.current != null && Keyboard.current.leftShiftKey.wasPressedThisFrame;
        bool stick = Gamepad.current != null && Gamepad.current.leftStickButton.wasPressedThisFrame;

        if (shift || stick)
            isSprinting = !isSprinting;
    }

    // -------------------------
    // RAFT MOVEMENT
    // -------------------------

    private void MoveRaft()
    {
        Vector3 input = GetMoveInput();

        if (input.magnitude < 0.1f)
            isSprinting = false;

        Vector3 camForward = cam.forward;
        Vector3 camRight = cam.right;

        camForward.y = 0f;
        camRight.y = 0f;

        camForward.Normalize();
        camRight.Normalize();

        Vector3 moveDir = camForward * input.z + camRight * input.x;

        if (moveDir.magnitude > 0.1f)
        {
            Quaternion targetRotation = Quaternion.LookRotation(moveDir);
            transform.rotation = Quaternion.RotateTowards(
                transform.rotation,
                targetRotation,
                bodyRotationSpeed * Time.deltaTime
            );
        }

        float speed = isSprinting ? sprintSpeed : moveSpeed;
        Vector3 velocity = moveDir * speed;

        // Prevent driving onto anything tagged "terrain"
        if (moveDir.magnitude > 0.01f)
        {
            Vector3 nextPos = transform.position + velocity * Time.deltaTime;
            Collider[] hits = Physics.OverlapSphere(nextPos, raftController.radius, ~0, QueryTriggerInteraction.Ignore);

            foreach (Collider hit in hits)
            {
                if (hit.CompareTag("terrain"))
                {
                    velocity.x = 0f;
                    velocity.z = 0f;
                    break;
                }
            }
        }

        // Toggle wake particles when actively moving across the water
        if (wakeParticles != null)
        {
            bool isMovingOnWater = new Vector2(velocity.x, velocity.z).sqrMagnitude > 0.01f;

            if (isMovingOnWater && !wakeParticles.isPlaying)
                wakeParticles.Play();
            else if (!isMovingOnWater && wakeParticles.isPlaying)
                wakeParticles.Stop();
        }

        // Move horizontally only so CharacterController never pushes the raft downward
        velocity.y = 0f;
        raftController.Move(velocity * Time.deltaTime);

        // Lock the raft cleanly to waterLevelY
        Vector3 pos = transform.position;
        pos.y = waterLevelY;
        transform.position = pos;
    }

    // -------------------------
    // CAMERA POSITION
    // -------------------------

    private void PositionCamera()
    {
        if (cam == null) return;

        Quaternion camRotation = Quaternion.Euler(pitch, yaw, 0f);
        Vector3 focusPoint = transform.position + Vector3.up * cameraHeight;

        cam.position = focusPoint - camRotation * Vector3.forward * cameraDistance;
        cam.rotation = camRotation;
    }

    // -------------------------
    // TRIGGER DETECTION
    // -------------------------

    private void OnTriggerEnter(Collider other)
    {
        ThirdPersonController tpc = other.GetComponentInParent(typeof(ThirdPersonController)) as ThirdPersonController;
        if (tpc != null)
        {
            playerController = tpc;
            playerCharController = tpc.GetComponent(typeof(CharacterController)) as CharacterController;
            playerInRange = true;

            if (!isDriving && promptUI != null)
                promptUI.SetActive(true);
        }
    }

    private void OnTriggerExit(Collider other)
    {
        ThirdPersonController tpc = other.GetComponentInParent(typeof(ThirdPersonController)) as ThirdPersonController;
        if (tpc != null && tpc == playerController)
        {
            playerInRange = false;

            if (promptUI != null)
                promptUI.SetActive(false);
        }
    }
}
