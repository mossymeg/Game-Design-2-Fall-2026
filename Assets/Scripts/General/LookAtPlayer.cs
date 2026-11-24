using UnityEngine;

public class LookAtPlayer : MonoBehaviour
{
    private Transform playerPos;

    private void Start()
    {

    }

    private void OnEnable()
    {
        playerPos = FindFirstObjectByType<ThirdPersonController>().transform;
    }

    private void Update()
    {
        transform.LookAt(playerPos);
    }
}
