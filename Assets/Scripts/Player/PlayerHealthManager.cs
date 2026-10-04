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

    [Header("Regeneration Settings")]
    [Tooltip("How many seconds to wait before giving health back.")]
    public float regenInterval = 15f;
    [Tooltip("How much health to give back every tick.")]
    public int regenAmount = 5;

    private float regenTimer;

    void Start()
    {
        currentHealth = maxHealth;
        UpdateHealthBar();

        // Initialize the timer
        regenTimer = 0f;
    }

    void Update()
    {
        HandleHealthRegen();
    }

    public void takeDamage(int damage)
    {
        currentHealth -= damage;

        // Optional/Recommended: Reset the timer when taking damage so the player 
        // has to wait a full 15 seconds after being hit before healing starts.
        regenTimer = 0f;

        UpdateHealthBar();

        if (currentHealth <= 0)
        {
            Die();
        }
    }

    private void HandleHealthRegen()
    {
        // Only run the timer if the player actually needs healing
        if (currentHealth < maxHealth && currentHealth > 0)
        {
            regenTimer += Time.deltaTime;

            if (regenTimer >= regenInterval)
            {
                // Heal the player
                currentHealth += regenAmount;

                // Make sure we don't accidentally exceed max health limits
                if (currentHealth > maxHealth)
                {
                    currentHealth = maxHealth;
                }

                UpdateHealthBar();

                // Reset the timer for the next 15-second cycle
                regenTimer = 0f;
            }
        }
        else
        {
            // If at max health, keep the timer at 0 so it's ready when they eventually take damage
            regenTimer = 0f;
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
