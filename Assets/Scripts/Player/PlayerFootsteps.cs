using UnityEngine;

[RequireComponent(typeof(CharacterController))]
public class PlayerFootsteps : MonoBehaviour
{
    [Header("Audio Components")]
    // This creates a drop slot in the inspector for your specific AudioSource
    [SerializeField] public AudioSource footstepAudioSource;

    [Header("Footstep Settings")]
    [SerializeField] private AudioClip[] footstepClips;
    [SerializeField] private float stepInterval = 0.5f;
    [SerializeField] private float minimumSpeed = 0.1f;

    [Header("Audio Customization")]
    [SerializeField] private float minPitch = 0.9f;
    [SerializeField] private float maxPitch = 1.1f;

    private CharacterController characterController;
    private float footstepTimer;

    void Start()
    {
        characterController = GetComponent<CharacterController>();

        // Fallback protection if you forget to drag it in
        if (footstepAudioSource == null)
        {
            Debug.LogError("PlayerFootsteps Script: Please drag and drop your 'footsteps' AudioSource into the slot in the Inspector!");
        }
        else
        {
            footstepAudioSource.playOnAwake = false;
        }
    }

    void Update()
    {
        if (footstepAudioSource == null) return;

        Vector3 horizontalVelocity = new Vector3(characterController.velocity.x, 0, characterController.velocity.z);
        float currentSpeed = horizontalVelocity.magnitude;

        if (characterController.isGrounded && currentSpeed > minimumSpeed)
        {
            footstepTimer += Time.deltaTime;

            if (footstepTimer >= stepInterval)
            {
                PlayFootstepSound();
                footstepTimer = 0f;
            }
        }
        else
        {
            footstepTimer = stepInterval;
        }
    }

    private void PlayFootstepSound()
    {
        if (footstepClips.Length == 0) return;

        int randomIndex = Random.Range(0, footstepClips.Length);
        AudioClip clip = footstepClips[randomIndex];

        footstepAudioSource.pitch = Random.Range(minPitch, maxPitch);
        footstepAudioSource.PlayOneShot(clip);
    }
}
