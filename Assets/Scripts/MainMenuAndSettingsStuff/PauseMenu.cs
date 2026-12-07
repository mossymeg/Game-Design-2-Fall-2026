using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

// Put this in the GAME scene, on an object that is always active
// (an empty "PauseMenu" object or the Canvas root), NOT on the pause panel itself.
public class PauseMenu : MonoBehaviour
{
    public static bool IsPaused { get; private set; }

    [Header("References")]
    public GameObject pausePanel;           // the panel that shows/hides
    public GameObject firstSelectedButton;  // optional: highlighted button for controller navigation

    void Start()
    {
        SetPaused(false);
    }

    void Update()
    {
        if (GameEndManager.IsGameOver)
            return;

        // Safety net: if the panel got closed some other way (a button that only hides it),
        // make sure the game is actually unpaused so the player isn't left frozen.
        if (IsPaused && pausePanel != null && !pausePanel.activeSelf)
        {
            Debug.LogWarning("[PauseMenu] Panel was hidden without calling Resume. Unpausing. " +
                             "Hook your Resume button to PauseMenu.Resume instead of SetActive.", this);
            SetPaused(false);
        }

        bool pausePressed =
            (Keyboard.current != null && Keyboard.current.tabKey.wasPressedThisFrame) ||
            AnyGamepadStartPressed();

        if (pausePressed)
        {
            SetPaused(!IsPaused);
        }
    }

    bool AnyGamepadStartPressed()
    {
        foreach (Gamepad pad in Gamepad.all)
        {
            if (pad.startButton.wasPressedThisFrame)
                return true;
        }

        return false;
    }

    public void SetPaused(bool paused)
    {
        IsPaused = paused;

        if (pausePanel != null)
            pausePanel.SetActive(paused);

        Time.timeScale = paused ? 0f : 1f;

        Cursor.lockState = paused ? CursorLockMode.None : CursorLockMode.Locked;
        Cursor.visible = paused;

        if (paused && firstSelectedButton != null && EventSystem.current != null)
        {
            EventSystem.current.SetSelectedGameObject(null);
            EventSystem.current.SetSelectedGameObject(firstSelectedButton);
        }
    }

    // ---- Button hooks ----

    // Resume button
    public void Resume()
    {
        SetPaused(false);
    }

    // Settings / main menu buttons: type the scene name into the OnClick string box
    public void LoadScene(string sceneName)
    {
        Time.timeScale = 1f;
        IsPaused = false;
        SceneManager.LoadScene(sceneName);
    }

    // Quit button
    public void QuitGame()
    {
        Application.Quit();
    }

    void OnDestroy()
    {
        // Never leave the game frozen or flagged as paused after leaving the scene
        Time.timeScale = 1f;
        IsPaused = false;
    }
}