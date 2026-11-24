using UnityEngine;

public class EnemyAttack : MonoBehaviour
{
    public int attackDamage = 10;
    public float attackRange = 3;
    public float attackRate = 0.5f;
    private float nextAttackTime = 0;

    private Transform player;
    private PlayerHealthManager playerHealthRef;
    public Animator enemyAnimator;
    public string attackStateName = "enemyAttack";

    [Header("Debug")]
    public bool debugLogs = true;   // turn off once attacks work
    private float nextDebugTime;

    void Start()
    {
        ThirdPersonController found = FindFirstObjectByType<ThirdPersonController>();

        if (found == null)
        {
            Debug.LogError($"[EnemyAttack] {name}: no ThirdPersonController found in the scene.", this);
            enabled = false;
            return;
        }

        player = found.transform;

        // Look on the player, its children, its parents, then anywhere in the scene
        playerHealthRef = player.GetComponentInChildren<PlayerHealthManager>();
        if (playerHealthRef == null) playerHealthRef = player.GetComponentInParent<PlayerHealthManager>();
        if (playerHealthRef == null) playerHealthRef = FindFirstObjectByType<PlayerHealthManager>();

        if (playerHealthRef == null)
        {
            Debug.LogError($"[EnemyAttack] {name}: no PlayerHealthManager found in the scene.", this);
            enabled = false;
            return;
        }

        // Find the animator automatically if it wasn't assigned
        if (enemyAnimator == null)
        {
            enemyAnimator = GetComponentInChildren<Animator>();
        }

        if (enemyAnimator == null)
        {
            Debug.LogWarning($"[EnemyAttack] {name}: no Animator assigned or found. Damage will work, but no swing animation.", this);
        }
        else if (!enemyAnimator.HasState(0, Animator.StringToHash(attackStateName)))
        {
            Debug.LogWarning($"[EnemyAttack] {name}: Animator has no state named '{attackStateName}' on layer 0. Check the exact state name in the Animator window.", this);
        }

        if (debugLogs)
        {
            Debug.Log($"[EnemyAttack] {name} ready. Player: {player.name}, health script on: {playerHealthRef.name}, damage: {attackDamage}, range: {attackRange}", this);
        }
    }

    void Update()
    {
        // Flat distance (ignores height) so differing pivot heights don't push the player out of range
        Vector3 offset = player.position - transform.position;
        offset.y = 0f;
        float distance = offset.magnitude;

        if (debugLogs && Time.time >= nextDebugTime)
        {
            nextDebugTime = Time.time + 1f;
            Debug.Log($"[EnemyAttack] {name}: distance {distance:F2} / range {attackRange}", this);
        }

        if (distance <= attackRange && Time.time >= nextAttackTime)
        {
            AttackPlayer();
            nextAttackTime = Time.time + attackRate;
        }
    }

    private void AttackPlayer()
    {
        if (debugLogs)
        {
            Debug.Log($"[EnemyAttack] {name} attacking for {attackDamage}", this);
        }

        playerHealthRef.takeDamage(attackDamage);

        if (enemyAnimator != null)
        {
            enemyAnimator.Play(attackStateName, 0, 0f);
        }
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, attackRange);
    }
}