using UnityEngine;
using UnityEngine.AI;

public class NavAIBrain : MonoBehaviour
{
    private Transform target;
    private NavMeshAgent agent;
    private Vector3 wanderTarget;
    private float targetDistance;
    private bool wasChasing = false;

    private Renderer meshRenderer;
    private Color originalColor;
    public Color flashColor = Color.yellow; // Swapped default to Yellow
    public float flashSpeed = 5f;

    private static readonly int BaseColorProp = Shader.PropertyToID("_BaseColor");

    public float agroRange = 10f;
    public float flashRadius = 25f; // Flashing zone
    public float wanderRadius = 15f;
    public float wanderInterval = 5f;
    private float wanderTimer;

    void Start()
    {
        agent = GetComponent<NavMeshAgent>();

        // Safety Fallback Check for the Player
        PlayerController player = FindFirstObjectByType<PlayerController>();
        if (player != null)
        {
            target = player.transform;
        }
        else
        {
            Debug.LogError($"[NavAIBrain] on {gameObject.name} cannot find a 'PlayerController' in the scene! Ensure your player has this script attached.", gameObject);
        }

        // Safety Fallback Check for the Renderer
        meshRenderer = GetComponentInChildren<Renderer>();
        if (meshRenderer != null)
        {
            originalColor = meshRenderer.material.GetColor(BaseColorProp);
        }
        else
        {
            Debug.LogError($"[NavAIBrain] on {gameObject.name} cannot find a MeshRenderer on itself or its children!", gameObject);
        }

        wanderTimer = wanderInterval;
    }

    void Update()
    {
        if (target == null) return; // Stop executing if player wasn't found

        CheckDistance();
        HandleFlashingLogic(); // Independent evaluation of your custom flashing radius
    }

    void CheckDistance()
    {
        targetDistance = Vector3.Distance(transform.position, target.position);

        if (targetDistance <= agroRange)
        {
            wasChasing = true;
            ChasePlayer();
        }
        else
        {
            if (wasChasing)
            {
                wasChasing = false;
                PickNewWanderTarget();
            }
            Wander();
        }
    }

    void HandleFlashingLogic()
    {
        // If the player is within the yellow radius, activate the pulsing effect
        if (targetDistance <= flashRadius)
        {
            FlashYellow();
        }
        else
        {
            // Reset to default look if they exit the yellow radius entirely
            if (meshRenderer != null)
            {
                meshRenderer.material.SetColor(BaseColorProp, originalColor);
            }
        }
    }

    void PickNewWanderTarget()
    {
        Vector3 randomDirection = Random.insideUnitSphere * wanderRadius;
        randomDirection += transform.position;
        NavMeshHit hit;
        if (NavMesh.SamplePosition(randomDirection, out hit, wanderRadius, NavMesh.AllAreas))
        {
            wanderTarget = hit.position;
            agent.SetDestination(wanderTarget);
        }
        wanderTimer = wanderInterval;
    }

    void ChasePlayer()
    {
        agent.SetDestination(target.position);
    }

    void Wander()
    {
        wanderTimer -= Time.deltaTime;
        if (wanderTimer <= 0f || agent.remainingDistance < 0.5f)
        {
            PickNewWanderTarget();
        }
    }

    void FlashYellow()
    {
        if (meshRenderer != null)
        {
            float lerp = Mathf.PingPong(Time.time * flashSpeed, 1f);
            Color currentFlash = Color.Lerp(originalColor, flashColor, lerp);
            meshRenderer.material.SetColor(BaseColorProp, currentFlash);
        }
    }

    void OnDrawGizmos()
    {
        // Red Aggro Range
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, agroRange);

        // Yellow Flash/Warning Range
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, flashRadius);

        // Green Wander Radius
        Gizmos.color = Color.green;
        Gizmos.DrawWireSphere(transform.position, wanderRadius);
    }
}
