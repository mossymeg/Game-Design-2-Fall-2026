using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.Audio;
using UnityEngine.EventSystems;
using TMPro;

public class MenuManager : MonoBehaviour
{
    [Header("Controller Navigation")]
    public GameObject firstSelectedButton; // optional: button highlighted when the scene loads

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


    void Start()
    {
        // If we arrived here from the pause menu, make sure time is running again
        Time.timeScale = 1f;

        StartCoroutine(SelectFirstButton());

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


    // Waits one frame so the EventSystem is ready, then highlights the chosen button
    IEnumerator SelectFirstButton()
    {
        yield return null;

        if (firstSelectedButton != null && EventSystem.current != null)
        {
            EventSystem.current.SetSelectedGameObject(null);
            EventSystem.current.SetSelectedGameObject(firstSelectedButton);
        }
    }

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