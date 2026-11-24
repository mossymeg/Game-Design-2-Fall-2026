using TMPro;
using UnityEngine;

public class EnemyHealth : MonoBehaviour
{
    public int maxHealth = 100;
    public int currentHealth;
    public TMP_Text healthTXT;

    private bool isDead;

    void Start()
    {
        currentHealth = maxHealth;
        UpdateHealthText();
    }

    public void TakeDamage(int damage)
    {
        if (isDead)
            return;

        currentHealth -= damage;
        UpdateHealthText();

        if (currentHealth <= 0)
        {
            Die();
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
        Destroy(gameObject);
    }
}