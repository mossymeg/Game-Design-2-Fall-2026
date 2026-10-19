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

    void Start()
    {
        player = GameObject.FindFirstObjectByType<PlayerController>().transform;
        playerHealthRef = player.GetComponent<PlayerHealthManager>();
    }

    void Update()
    {
        float distance = Vector3.Distance(transform.position, player.position);
        if (distance <= attackRange && Time.time >= nextAttackTime)
        {
            AttackPlayer();
            nextAttackTime = Time.time + attackRate;
        }
    }

    private void AttackPlayer()
    {
        playerHealthRef.takeDamage(attackDamage);
        enemyAnimator.Play("enemyAttack");
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, attackRange);
    }
}
