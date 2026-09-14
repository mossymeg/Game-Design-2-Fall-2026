using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class PlayerHealthManager : MonoBehaviour
{
    public int maxHealth = 100;
    public int currentHealth;

    public Slider healthBar;
    public TMP_Text healthTXT;

    // 1. Add a reference for the full-screen red Image
    public Image redScreenOverlay;

    void Start()
    {
        currentHealth = maxHealth;
        UpdateHealthBar();
    }

    public void takeDamage(int damage)
    {
        currentHealth -= damage;
        UpdateHealthBar();

        if (currentHealth <= 0)
        {
            Die();
        }
    }

    private void Die()
    {
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    void UpdateHealthBar()
    {
        healthBar.value = currentHealth;
        healthTXT.text = "Current Health: " + currentHealth.ToString();

        // 2. Check health and toggle the red overlay
        UpdateScreenOverlay();
    }

    void UpdateScreenOverlay()
    {
        if (redScreenOverlay != null)
        {
            if (currentHealth < 50)
            {
                // Set to red with roughly 30% transparency (0.3f)
                redScreenOverlay.color = new Color(1f, 0f, 0f, 0.3f);
            }
            else
            {
                // Completely transparent when health is 50 or above
                redScreenOverlay.color = new Color(1f, 0f, 0f, 0f);
            }
        }
    }
}
