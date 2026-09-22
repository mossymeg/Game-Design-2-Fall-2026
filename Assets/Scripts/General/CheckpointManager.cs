using UnityEngine;

public class CheckpointManager : MonoBehaviour
{
    private void Awake()
    {
        //ClearCheckpoint();
        if(PlayerPrefs.HasKey("PlayerCheckpointX"))
        {
            LoadCheckpoint(new Vector3(PlayerPrefs.GetFloat("PlayerCheckpointX"), PlayerPrefs.GetFloat("PlayerCheckpointY"), PlayerPrefs.GetFloat("PlayerCheckpointZ")));

        }
    }

    private void OnTriggerEnter(Collider other)
    {
        Checkpoint checkpoint = other.GetComponent<Checkpoint>();

        if(checkpoint != null)
        {
            SaveCheckpoint(checkpoint.spawnPosition.position);
        }
    }
    private void SaveCheckpoint(Vector3 checkpoint)
    {
        PlayerPrefs.SetFloat("PlayerCheckpointX", checkpoint.x);
        PlayerPrefs.SetFloat("PlayerCheckpointY", checkpoint.y);
        PlayerPrefs.SetFloat("PlayerCheckpointZ", checkpoint.z);

        PlayerPrefs.Save();
    }


    private void LoadCheckpoint(Vector3 spawnPos)
    {
        CharacterController characterController = gameObject.GetComponent<CharacterController>();

        characterController.enabled = false;
        transform.position = spawnPos;
        characterController.enabled = true;
    }

    private void ClearCheckpoint()
    {
        PlayerPrefs.DeleteKey("PlayerCheckpointX");
        PlayerPrefs.DeleteKey("PlayerCheckpointY");
        PlayerPrefs.DeleteKey("PlayerCheckpointZ");

        PlayerPrefs.Save();
    }
}
