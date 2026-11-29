
using UnityEngine;

public class BossProjectile : MonoBehaviour
{
    [Header("Projectile Settings")]
    public float lifetime = 6f;
    public float hitRadius = 0.5f;

    [Header("Collision Settings")]
    public LayerMask obstacleLayers = 0;

    private Vector3 direction;
    private float speed;
    private int damage;

    private PlayerHealthManager playerHealth;
    private Transform owner;

    private bool launched;

    public void Launch(
        Vector3 dir,
        float projectileSpeed,
        int projectileDamage,
        PlayerHealthManager health,
        Transform ownerToIgnore)
    {
        direction = dir.normalized;
        speed = projectileSpeed;
        damage = projectileDamage;
        playerHealth = health;
        owner = ownerToIgnore;

        launched = true;

        Destroy(gameObject, lifetime);

        Debug.Log("[BossProjectile] Launched successfully!", this);
    }

    void Update()
    {
        if (!launched)
            return;

        transform.position += direction * speed * Time.deltaTime;

        Collider[] hits = Physics.OverlapSphere(
            transform.position,
            hitRadius,
            ~0,
            QueryTriggerInteraction.Ignore
        );

        foreach (Collider col in hits)
        {
            if (col == null)
                continue;

            // Ignore the projectile's own colliders.
            if (col.transform == transform ||
                col.transform.IsChildOf(transform))
                continue;

            // Ignore the shark.
            if (owner != null &&
                (col.transform == owner ||
                 col.transform.IsChildOf(owner)))
                continue;

            // Damage the player.
            ThirdPersonController player =
                col.GetComponentInParent<ThirdPersonController>();

            if (player != null)
            {
                if (playerHealth != null)
                    playerHealth.takeDamage(damage);

                Debug.Log("[BossProjectile] Player hit!");

                Destroy(gameObject);
                return;
            }

            // Optionally destroy on environmental obstacles.
            if (((1 << col.gameObject.layer) & obstacleLayers.value) != 0)
            {
                Debug.Log("[BossProjectile] Hit an obstacle.");

                Destroy(gameObject);
                return;
            }
        }
    }
}
