using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.Audio;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using TMPro;

// Put this on an object that is ALWAYS active (an empty "MenuManager" object or the Canvas root),
// NOT on the main menu panel or the settings panel, since those get switched off.
public class MenuManager : MonoBehaviour
{
    [Header("Controller Navigation")]
    public GameObject firstSelectedButton;  // main menu: the button highlighted when the menu opens (e.g. Play)

    [Header("Panels (if the main menu and the settings are panels in the SAME scene)")]
    public GameObject mainMenuPanel;
    public GameObject settingsPanel;
    public GameObject settingsFirstButton;  // highlighted when settings opens (e.g. the Master volume slider)
    public GameObject settingsOpenButton;   // the main menu's Settings button, highlighted again when you come back

    [Header("Resolution")]

    public List<ResItem> resolutions = new List<ResItem>();
    private int selectedRes;
    public TMP_Text resolutionLabel;

    public Toggle fullscreenTog;

    [Header("Audio")]

    public AudioMixer mainMixer;

    public static float masterVolume;
    public static float musicVolume;
    public static float SFXVolume;

    public Slider masterSlider;
    public Slider musicSlider;
    public Slider SFXSlider;

    [Header("Debug")]
    public bool debugSelection = false;     // logs which control gets selected, to help track down controller problems

    private GameObject currentFirstButton;  // the button to fall back to if the selection is lost


    void Start()
    {
        // If we arrived here from the pause menu, make sure time is running again
        Time.timeScale = 1f;

        // Start on the main menu panel
        if (mainMenuPanel != null) mainMenuPanel.SetActive(true);
        if (settingsPanel != null) settingsPanel.SetActive(false);

        SelectButton(firstSelectedButton);

        // FIX: GetInt returns an int, so "== null" was never true and this never ran.
        if (!PlayerPrefs.HasKey("FirstTimeOpening"))
        {
            ResetVolumePrefs();
            UpdateMixerVolume();
            PlayerPrefs.SetInt("FirstTimeOpening", 1);
        }

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        masterVolume = PlayerPrefs.GetFloat("MasterSliderValue");
        musicVolume = PlayerPrefs.GetFloat("MusicSliderValue");
        SFXVolume = PlayerPrefs.GetFloat("SFXSliderValue");

        masterSlider.value = PlayerPrefs.GetFloat("MasterSliderValue");
        musicSlider.value = PlayerPrefs.GetFloat("MusicSliderValue");
        SFXSlider.value = PlayerPrefs.GetFloat("SFXSliderValue");

        // Make sure the mixer matches the saved values in every scene
        UpdateMixerVolume();

        fullscreenTog.isOn = Screen.fullScreen;

        bool foundRes = false;
        for (int i = 0; i < resolutions.Count; i++)
        {
            if (Screen.width == resolutions[i].horizontal && Screen.height == resolutions[i].vertical)
            {
                foundRes = true;
                selectedRes = i;
                UpdateResLabel();
            }
        }

        if (!foundRes)
        {
            ResItem newRes = new ResItem();
            newRes.horizontal = Screen.width;
            newRes.vertical = Screen.height;

            resolutions.Add(newRes);
            selectedRes = resolutions.Count - 1;
            UpdateResLabel();
        }
    }

    void Update()
    {
        // B on a controller (or Escape) backs out of the settings
        if (settingsPanel != null && settingsPanel.activeInHierarchy && CancelPressed())
        {
            ShowMainMenu();
        }

        KeepSomethingSelected();
    }

    // -------------------------
    // PANELS
    // -------------------------

    // Hook to the main menu's Settings button
    public void ShowSettings()
    {
        if (mainMenuPanel != null) mainMenuPanel.SetActive(false);
        if (settingsPanel != null) settingsPanel.SetActive(true);

        SelectButton(settingsFirstButton);
    }

    // Hook to the settings' Back button
    public void ShowMainMenu()
    {
        if (settingsPanel != null) settingsPanel.SetActive(false);
        if (mainMenuPanel != null) mainMenuPanel.SetActive(true);

        SelectButton(settingsOpenButton != null ? settingsOpenButton : firstSelectedButton);
    }

    // Hook to any button that should load a scene (type the scene name in the OnClick box)
    public void LoadScene(string sceneName)
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(sceneName);
    }

    // -------------------------
    // CONTROLLER SELECTION
    // -------------------------

    void SelectButton(GameObject target)
    {
        currentFirstButton = target;
        StartCoroutine(SelectNextFrame(target));
    }

    // Waits one frame so a just-activated panel and the EventSystem are ready, then highlights the button
    IEnumerator SelectNextFrame(GameObject target)
    {
        yield return null;

        if (EventSystem.current == null)
        {
            Debug.LogWarning("[MenuManager] There is no EventSystem in this scene, so controller navigation can't work.", this);
            yield break;
        }

        // Nothing assigned (or it's switched off)? Pick the top-most control that's on screen instead
        if (target == null || !target.activeInHierarchy)
            target = FindBestSelectable();

        if (target != null)
        {
            if (debugSelection) Debug.Log($"[MenuManager] Selecting '{target.name}'.", this);

            currentFirstButton = target;
            EventSystem.current.SetSelectedGameObject(null);
            EventSystem.current.SetSelectedGameObject(target);
        }
        else if (debugSelection)
        {
            Debug.LogWarning("[MenuManager] No active, interactable button/slider/toggle was found to select.", this);
        }
    }

    // If the selected object was switched off (like the button on a hidden panel) or the mouse
    // clicked empty space, the controller has nothing to move from. Restore the selection as soon
    // as the player touches the stick, D-pad or A.
    void KeepSomethingSelected()
    {
        EventSystem es = EventSystem.current;

        if (es == null)
            return;

        GameObject selected = es.currentSelectedGameObject;
        bool lost = selected == null || !selected.activeInHierarchy;

        if (!lost || !NavigationInputPressed())
            return;

        // Prefer the assigned button for this panel; otherwise find the top-most control on screen
        GameObject fallback = (currentFirstButton != null && currentFirstButton.activeInHierarchy)
            ? currentFirstButton
            : FindBestSelectable();

        if (fallback != null)
        {
            if (debugSelection) Debug.Log($"[MenuManager] Selection was lost, restoring '{fallback.name}'.", this);

            currentFirstButton = fallback;
            es.SetSelectedGameObject(fallback);
        }
    }

    // Finds the top-most (then left-most) active, interactable control that supports navigation
    GameObject FindBestSelectable()
    {
        Selectable best = null;
        float bestScore = float.NegativeInfinity;

        foreach (Selectable s in Selectable.allSelectablesArray)
        {
            if (s == null || !s.isActiveAndEnabled || !s.interactable)
                continue;

            if (s.navigation.mode == Navigation.Mode.None)
                continue;

            Vector3 pos = s.transform.position;
            float score = pos.y * 1000f - pos.x;

            if (score > bestScore)
            {
                bestScore = score;
                best = s;
            }
        }

        return best != null ? best.gameObject : null;
    }

    bool CancelPressed()
    {
        return (Gamepad.current != null && Gamepad.current.buttonEast.wasPressedThisFrame) ||
               (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame);
    }

    bool NavigationInputPressed()
    {
        Gamepad pad = Gamepad.current;
        if (pad != null)
        {
            if (pad.dpad.up.wasPressedThisFrame || pad.dpad.down.wasPressedThisFrame ||
                pad.dpad.left.wasPressedThisFrame || pad.dpad.right.wasPressedThisFrame ||
                pad.buttonSouth.wasPressedThisFrame ||
                pad.leftStick.ReadValue().magnitude > 0.5f)
            {
                return true;
            }
        }

        Keyboard kb = Keyboard.current;
        if (kb != null)
        {
            if (kb.upArrowKey.wasPressedThisFrame || kb.downArrowKey.wasPressedThisFrame ||
                kb.leftArrowKey.wasPressedThisFrame || kb.rightArrowKey.wasPressedThisFrame)
            {
                return true;
            }
        }

        return false;
    }

    // -------------------------
    // BUTTONS AND SETTINGS (unchanged)
    // -------------------------

    public void PlayPressed()
    {
        SceneManager.LoadScene("Level1");

        PlayerPrefs.SetFloat("MasterSliderValue", masterVolume);
        PlayerPrefs.SetFloat("MusicSliderValue", musicVolume);
        PlayerPrefs.SetFloat("SFXSliderValue", SFXVolume);

        PlayerPrefs.Save();
    }

    public void QuitPressed()
    {
        PlayerPrefs.SetFloat("MasterSliderValue", masterVolume);
        PlayerPrefs.SetFloat("MusicSliderValue", musicVolume);
        PlayerPrefs.SetFloat("SFXSliderValue", SFXVolume);

        PlayerPrefs.Save();
        Application.Quit();
    }

    public void MasterVolumeChange(float value)
    {
        masterVolume = value;
        UpdateMixerVolume();
    }

    public void MusicVolumeChange(float value)
    {
        musicVolume = value;
        UpdateMixerVolume();
    }

    public void SFXVolumeChange(float value)
    {
        SFXVolume = value;
        UpdateMixerVolume();
    }

    public void UpdateMixerVolume()
    {
        mainMixer.SetFloat("MasterVolume", Mathf.Log10(Mathf.Clamp(masterVolume, 0.0001f, 1f)) * 20f);
        mainMixer.SetFloat("SFXVolume", Mathf.Log10(Mathf.Clamp(SFXVolume, 0.0001f, 1f)) * 20f);
        mainMixer.SetFloat("MusicVolume", Mathf.Log10(Mathf.Clamp(musicVolume, 0.0001f, 1f)) * 20f);

        PlayerPrefs.SetFloat("MasterSliderValue", masterVolume);
        PlayerPrefs.SetFloat("MusicSliderValue", musicVolume);
        PlayerPrefs.SetFloat("SFXSliderValue", SFXVolume);

        PlayerPrefs.Save();
    }

    void ResetVolumePrefs()
    {
        PlayerPrefs.SetFloat("MasterSliderValue", 1);
        PlayerPrefs.SetFloat("MusicSliderValue", 1);
        PlayerPrefs.SetFloat("SFXSliderValue", 1);

        masterVolume = PlayerPrefs.GetFloat("MasterSliderValue");
        musicVolume = PlayerPrefs.GetFloat("MusicSliderValue");
        SFXVolume = PlayerPrefs.GetFloat("SFXSliderValue");

        PlayerPrefs.Save();
    }

    public void ResLeft()
    {
        selectedRes--;

        if (selectedRes < 0)
        {
            selectedRes = 0;
        }

        UpdateResLabel();
    }

    public void ResRight()
    {
        selectedRes++;

        if (selectedRes > resolutions.Count - 1)
        {
            selectedRes = resolutions.Count - 1;
        }

        UpdateResLabel();
    }

    public void UpdateResLabel()
    {
        resolutionLabel.text = resolutions[selectedRes].horizontal.ToString() + " x " + resolutions[selectedRes].vertical.ToString();
    }

    public void ApplyGraphics()
    {
        Screen.SetResolution(resolutions[selectedRes].horizontal, resolutions[selectedRes].vertical, fullscreenTog.isOn);
    }


}

[System.Serializable]
public class ResItem
{
    public int horizontal, vertical;
}