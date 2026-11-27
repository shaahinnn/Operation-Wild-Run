using TMPro;
using UnityEngine;
using UnityEngine.UI;

[DisallowMultipleComponent]
public sealed class RunPauseOverlay : MonoBehaviour
{
    [SerializeField] GameObject menu;
    [SerializeField] GameObject controls;
    [SerializeField] GameObject audioSettings;
    [SerializeField] Button resume;
    [SerializeField] Button showControls;
    [SerializeField] Button showSettings;
    [SerializeField] Button home;
    [SerializeField] Button controlsBack;
    [SerializeField] Button settingsBack;
    [SerializeField] Slider volume;
    [SerializeField] TMP_Text volumeValue;
    [SerializeField] CanvasGroup reveal;

    private UIManager ui;
    private Selectable returnSelection;
    private float progress;
    private bool open;

    internal void Bind(UIManager manager)
    {
        ui = manager;
        resume.onClick.AddListener(ui.ResumeRun);
        showControls.onClick.AddListener(ShowControls);
        showSettings.onClick.AddListener(ShowSettings);
        home.onClick.AddListener(ui.PauseToHome);
        controlsBack.onClick.AddListener(ShowMenu);
        settingsBack.onClick.AddListener(ShowMenu);
        volume.onValueChanged.AddListener(SetVolume);
    }

    internal void Open()
    {
        gameObject.SetActive(true);
        open = true;
        reveal.interactable = reveal.blocksRaycasts = true;
        returnSelection = resume;
        ShowMenu();
    }

    internal void Close()
    {
        open = false;
        reveal.interactable = reveal.blocksRaycasts = false;
    }

    private void Update()
    {
        progress = Mathf.MoveTowards(progress, open ? 1f : 0f, Time.unscaledDeltaTime / .18f);
        reveal.alpha = Mathf.SmoothStep(0f, 1f, progress);
        if (!open && progress <= 0f)
            gameObject.SetActive(false);
    }

    internal void HandleCancel()
    {
        if (controls.activeSelf || audioSettings.activeSelf)
            ShowMenu();
        else
            ui.ResumeRun();
    }

    private void ShowMenu()
    {
        controls.SetActive(false);
        audioSettings.SetActive(false);
        menu.SetActive(true);
        returnSelection.Select();
    }

    private void ShowControls()
    {
        returnSelection = showControls;
        menu.SetActive(false);
        controls.SetActive(true);
        controlsBack.Select();
    }

    private void ShowSettings()
    {
        returnSelection = showSettings;
        menu.SetActive(false);
        audioSettings.SetActive(true);
        volume.SetValueWithoutNotify(AudioListener.volume);
        ShowVolume(volume.value);
        volume.Select();
    }

    private void SetVolume(float value)
    {
        AudioListener.volume = value;
        PlayerPrefs.SetFloat(WildRunHome.VolumeKey, value);
        PlayerPrefs.Save();
        ShowVolume(value);
    }

    private void ShowVolume(float value) => volumeValue.text = Mathf.RoundToInt(value * 100f) + "%";
}
