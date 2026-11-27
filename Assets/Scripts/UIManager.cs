using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

public class UIManager : MonoBehaviour
{
    [SerializeField] GameObject gameOverPanel;

    private GameOver run;
    private RunPauseOverlay pauseOverlay;
    private MissionDebrief debrief;
    private DistanceManager distance;
    private float previousBest;
    private GameObject previouslySelected;
    private float priorTimeScale;
    private bool priorAudioPause;
    private bool ownsPause;
    private bool loadingScene;

    private void Start()
    {
        gameOverPanel.SetActive(false);
        distance = FindFirstObjectByType<DistanceManager>();
        previousBest = PlayerPrefs.GetFloat("BestDistance", 0f);
        run = FindFirstObjectByType<GameOver>();
        var canvas = gameOverPanel.GetComponentInParent<Canvas>(true);
        var prefab = Resources.Load<RunPauseOverlay>("RunPauseOverlay");
        if (canvas == null)
            return;
        var results = Resources.Load<MissionDebrief>("MissionDebrief");
        if (results != null)
        {
            debrief = Instantiate(results, canvas.transform);
            debrief.Bind(this);
            debrief.gameObject.SetActive(false);
        }
        if (prefab == null)
            return;
        pauseOverlay = Instantiate(prefab, canvas.transform);
        pauseOverlay.Bind(this);
        pauseOverlay.gameObject.SetActive(false);
    }

    private void Update()
    {
        if (pauseOverlay == null || run == null || loadingScene)
            return;
        bool pressed = (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame) ||
            (Gamepad.current != null && Gamepad.current.startButton.wasPressedThisFrame);
        if (!pressed)
            return;

        if (run.State == RunState.Paused)
            pauseOverlay.HandleCancel();
        else if (run.State == RunState.Playing)
            PauseRun();
    }

    private void PauseRun()
    {
        if (!run.TryPause())
            return;

        priorTimeScale = Time.timeScale;
        priorAudioPause = AudioListener.pause;
        ownsPause = true;
        if (EventSystem.current != null)
            previouslySelected = EventSystem.current.currentSelectedGameObject;

        Time.timeScale = 0f;
        AudioListener.pause = true;
        pauseOverlay.Open();
    }

    public void ResumeRun()
    {
        if (!ownsPause || loadingScene)
            return;

        pauseOverlay.Close();
        ReleasePause();
        if (EventSystem.current != null)
            EventSystem.current.SetSelectedGameObject(previouslySelected != null && previouslySelected.activeInHierarchy
                ? previouslySelected : null);
        previouslySelected = null;
    }

    public void PauseToHome()
    {
        if (!ownsPause || loadingScene)
            return;

        loadingScene = true;
        // Clear the global pause values when this scene unloads.
        SceneManager.LoadScene("Home");
    }

    public void EnableGameOver()
    {
        if (debrief != null && distance != null)
        {
            distance.HideRunDistance();
            debrief.Open(distance.GetCurrentDistance(), previousBest);
        }
        else
            gameOverPanel.SetActive(true);
        FindFirstObjectByType<RunnerAudio>()?.MissionFailed();
    }

    internal void DebriefToHome()
    {
        if (loadingScene)
            return;
        loadingScene = true;
        SceneManager.LoadScene("Home");
    }

    public void RestartGame()
    {
        if (loadingScene || ownsPause)
            return;
        loadingScene = true;
        FindFirstObjectByType<RunnerAudio>()?.QueueRestart();
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    private void ReleasePause()
    {
        if (!ownsPause)
            return;

        ownsPause = false;
        Time.timeScale = priorTimeScale;
        AudioListener.pause = priorAudioPause;
        if (run != null)
            run.Resume();
    }

    private void OnDisable() => ReleasePause();
}
