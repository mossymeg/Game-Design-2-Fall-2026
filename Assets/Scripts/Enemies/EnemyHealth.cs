using System;
using TMPro;
using UnityEngine;

public class EnemyHealth : MonoBehaviour
{
    public int maxHealth = 100;
    public int currentHealth;
    public TMP_Text healthTXT;

    [Header("Behaviour")]
    public bool destroyOnDeath = true;   // bosses turn this off so they can play a death animation
    public bool invulnerable;            // while true, damage is ignored

    // Other scripts (like the shark boss) can listen to these
    public event Action<int> OnDamaged;  // not raised for the killing blow
    public event Action OnDied;

    private bool isDead;
    public bool IsDead => isDead;

    void Start()
    {
        currentHealth = maxHealth;
        UpdateHealthText();
    }

    public void TakeDamage(int damage)
    {
        if (isDead || invulnerable)
            return;

        currentHealth -= damage;
        UpdateHealthText();

        if (currentHealth <= 0)
        {
            Die();
        }
        else
        {
            OnDamaged?.Invoke(damage);
        }
    }

    // Damage as a fraction of MAX health (0.2 = 20%)
    public void TakeDamagePercent(float fraction)
    {
        int damage = Mathf.CeilToInt(maxHealth * fraction);
        TakeDamage(damage);
    }

    void UpdateHealthText()
    {
        if (healthTXT != null)
        {
            healthTXT.text = Mathf.Max(0, currentHealth).ToString();
        }
    }

    void Die()
    {
        isDead = true;
        OnDied?.Invoke();

        if (destroyOnDeath)
        {
            Destroy(gameObject);
        }
    }
}