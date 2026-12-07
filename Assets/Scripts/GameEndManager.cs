using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;

// Put this in the GAME scene on an object that is always active (an empty "GameEndManager" object),
// NOT on the win/lose panels themselves.
public class GameEndManager : MonoBehaviour
{
    public static GameEndManager Instance { get; private set; }
    public static bool IsGameOver { get; private set; }

    [Header("Screens (this script shows them; they can start active or inactive)")]
    public GameObject winPanel;
    public GameObject losePanel;
    public GameObject winFirstButton;   // optional: highlighted so a controller can navigate right away
    public GameObject loseFirstButton;

    [Header("Boss")]
    public SharkBossAI boss;            // the win screen shows when this boss is defeated

    [Header("Timing")]
    public float winScreenDelay = 3f;   // lets the boss's Die animation play first
    public float loseScreenDelay = 1f;
    public float autoReturnDelay = 0f;  // above 0 = returns to the main menu by itself after this many seconds; 0 = waits for the button

    [Header("Scene")]
    public string mainMenuSceneName = "MainMenu"; // the exact scene name; it must be in File > Build Settings

    private bool gameEnded;

    void Awake()
    {
        Instance = this;
        IsGameOver = false;
    }

    void Start()
    {
        if (winPanel != null) winPanel.SetActive(false);
        if (losePanel != null) losePanel.SetActive(false);

        if (boss != null)
            boss.onBossDefeated.AddListener(ShowWin);
    }

    void OnDestroy()
    {
        if (boss != null)
            boss.onBossDefeated.RemoveListener(ShowWin);

        if (Instance == this)
            Instance = null;

        IsGameOver = false;
        Time.timeScale = 1f;
    }

    // Called when the boss is defeated (wired automatically if the Boss slot is filled)
    public void ShowWin()
    {
        if (gameEnded)
            return;

        gameEnded = true;
        StartCoroutine(ShowScreen(winPanel, winFirstButton, winScreenDelay));
    }

    // Called by PlayerHealthManager when the player dies
    public void ShowLose()
    {
        if (gameEnded)
            return;

        gameEnded = true;
        IsGameOver = true; // player input stops right away
        StartCoroutine(ShowScreen(losePanel, loseFirstButton, loseScreenDelay));
    }

    IEnumerator ShowScreen(GameObject panel, GameObject firstButton, float delay)
    {
        yield return new WaitForSecondsRealtime(delay);

        IsGameOver = true;

        if (panel != null)
            panel.SetActive(true);

        Time.timeScale = 0f;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        // If no first button was assigned, use the first button found on the panel
        if (firstButton == null && panel != null)
        {
            UnityEngine.UI.Button found = panel.GetComponentInChildren<UnityEngine.UI.Button>(true);

            if (found != null)
                firstButton = found.gameObject;
        }

        if (EventSystem.current == null)
        {
            Debug.LogWarning("[GameEndManager] There is no EventSystem in the scene, so controller and keyboard navigation can't work.", this);
        }

        float timer = 0f;

        while (true)
        {
            // Keep a button selected so a controller always has something to navigate from
            // (clicking empty space with the mouse would otherwise leave nothing selected)
            if (firstButton != null && EventSystem.current != null &&
                EventSystem.current.currentSelectedGameObject == null)
            {
                EventSystem.current.SetSelectedGameObject(firstButton);
            }

            if (autoReturnDelay > 0f)
            {
                timer += Time.unscaledDeltaTime;

                if (timer >= autoReturnDelay)
                {
                    ReturnToMainMenu();
                    yield break;
                }
            }

            yield return null;
        }
    }

    // Hook this to the button on both screens
    public void ReturnToMainMenu()
    {
        Time.timeScale = 1f;
        IsGameOver = false;
        SceneManager.LoadScene(mainMenuSceneName);
    }
}