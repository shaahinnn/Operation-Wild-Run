using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public sealed class WildRunHome : MonoBehaviour
{
    internal const string VolumeKey = "WildRunMasterVolume";
    [SerializeField] Button play;
    [SerializeField] Button controls;
    [SerializeField] Button settings;
    [SerializeField] Button quit;
    [SerializeField] Button back;
    [SerializeField] CanvasGroup composition;
    [SerializeField] CanvasGroup main;
    [SerializeField] CanvasGroup detail;
    [SerializeField] TMP_Text detailTitle;
    [SerializeField] GameObject manualContent;
    [SerializeField] GameObject settingsContent;
    [SerializeField] TMP_Text best;
    [SerializeField] TMP_Text volumeValue;
    [SerializeField] Slider volume;

    private Selectable returnSelection;
    private bool showingDetails;
    private float reveal;
    private float detailBlend;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Initialize()
    {
        AudioListener.volume = Mathf.Clamp01(PlayerPrefs.GetFloat(VolumeKey, 1f));
        SceneManager.sceneLoaded -= BindMissionFailedHome;
        SceneManager.sceneLoaded += BindMissionFailedHome;
    }

    private static void BindMissionFailedHome(Scene scene, LoadSceneMode mode)
    {
        if (scene.name != "SampleScene")
            return;

        foreach (var root in scene.GetRootGameObjects())
            foreach (var button in root.GetComponentsInChildren<Button>(true))
                if (button.gameObject.name == "Home Button")
                    button.onClick.AddListener(OpenHome);
    }

    private static void OpenHome() => SceneManager.LoadScene("Home");

    private void Start()
    {
        best.text = Mathf.Max(0, Mathf.FloorToInt(PlayerPrefs.GetFloat("BestDistance", 0f))).ToString("N0", System.Globalization.CultureInfo.InvariantCulture) + " <size=47%><color=#C0AE82>m</color></size>";
        play.onClick.AddListener(() => SceneManager.LoadScene("SampleScene"));
        controls.onClick.AddListener(() => ShowDetails(false));
        settings.onClick.AddListener(() => ShowDetails(true));
        quit.onClick.AddListener(Exit);
        back.onClick.AddListener(ReturnToMenu);
        volume.SetValueWithoutNotify(AudioListener.volume);
        volumeValue.text = Mathf.RoundToInt(volume.value * 100f) + "%";
        volume.onValueChanged.AddListener(SetVolume);
        composition.alpha = 0f;
        ReturnToMenu();
        DrawViews();
    }

    private void Update()
    {
        float delta = Time.unscaledDeltaTime;
        reveal = Mathf.MoveTowards(reveal, 1f, delta / .42f);
        detailBlend = Mathf.MoveTowards(detailBlend, showingDetails ? 1f : 0f, delta / .2f);
        composition.alpha = Mathf.SmoothStep(0f, 1f, reveal);
        DrawViews();
    }

    private void DrawViews()
    {
        float blend = Mathf.SmoothStep(0f, 1f, detailBlend);
        main.alpha = 1f - Mathf.Clamp01(blend * 2f);
        detail.alpha = Mathf.Clamp01(blend * 2f - 1f);
        main.gameObject.SetActive(main.alpha > 0f || !showingDetails);
        detail.gameObject.SetActive(detail.alpha > 0f || showingDetails);
    }

    private void ShowDetails(bool audio)
    {
        showingDetails = true;
        returnSelection = audio ? settings : controls;
        detailTitle.text = audio ? "SETTINGS" : "FIELD MANUAL";
        manualContent.SetActive(!audio);
        settingsContent.SetActive(audio);
        SetViewInput(main, false);
        SetViewInput(detail, true);
        if (audio) volume.Select();
        else back.Select();
    }

    private void ReturnToMenu()
    {
        showingDetails = false;
        SetViewInput(detail, false);
        SetViewInput(main, true);
        (returnSelection == null ? play : returnSelection).Select();
    }

    private static void SetViewInput(CanvasGroup view, bool active)
    {
        if (active)
            view.gameObject.SetActive(true);
        view.blocksRaycasts = active;
        view.interactable = active;
    }

    private void SetVolume(float value)
    {
        AudioListener.volume = value;
        volumeValue.text = Mathf.RoundToInt(value * 100f) + "%";
        PlayerPrefs.SetFloat(VolumeKey, value);
        PlayerPrefs.Save();
    }

    private void Exit()
    {
        if (!main.interactable)
            return;

        main.interactable = false;
        StartCoroutine(ExitAfterClick());
    }

    private static System.Collections.IEnumerator ExitAfterClick()
    {
        yield return new WaitForSecondsRealtime(.14f);
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}
