using UnityEngine;
using UnityEngine.InputSystem;

internal enum RunState { Playing, Paused, GameOver, Intro }

[RequireComponent(typeof(PlayerControl))]
public class GameOver : MonoBehaviour
{
    private const float IntroDuration = 3f;
    private const float IntroSweep = 160f;

    private Transform introCamera;
    private Vector3 chasePosition;
    private Quaternion chaseRotation;
    private Vector3 orbitCenter;
    private float timeScaleBeforeIntro;
    private double introStartedAt;
    private int introStartFrame;

    private UIManager uiManager;
    private Animator animator;
    private DistanceManager distanceManager;
    private PlayerControl player;
    internal RunState State { get; private set; }

    private void Awake()
    {
        var mainCamera = Camera.main;
        if (mainCamera == null)
            return;

        introCamera = mainCamera.transform;
        chasePosition = introCamera.position;
        chaseRotation = introCamera.rotation;
        orbitCenter = transform.position + Vector3.up * 1.1f;

        State = RunState.Intro;
        timeScaleBeforeIntro = Time.timeScale;
        // Hold physics, the animator, and the moving track while the camera uses real time.
        Time.timeScale = 0f;
    }

    private void Start()
    {
        uiManager = FindFirstObjectByType<UIManager>();
        animator = GetComponent<Animator>();
        player = GetComponent<PlayerControl>();
        distanceManager = FindFirstObjectByType<DistanceManager>();

        if (State == RunState.Intro)
        {
            introStartFrame = Time.frameCount;
            introStartedAt = Time.unscaledTimeAsDouble;
            FrameIntro(0f);
        }
    }

    private void LateUpdate()
    {
        if (State != RunState.Intro)
            return;

        var keyboard = Keyboard.current;
        // Ignore the key event that may have submitted Play or Restart on scene load.
        bool skip = Time.frameCount != introStartFrame && keyboard != null &&
            (keyboard.spaceKey.wasPressedThisFrame || keyboard.enterKey.wasPressedThisFrame ||
             keyboard.numpadEnterKey.wasPressedThisFrame);
        float progress = (float)((Time.unscaledTimeAsDouble - introStartedAt) / IntroDuration);
        if (skip || progress >= 1f || introCamera == null)
        {
            FinishIntro();
            return;
        }

        FrameIntro(progress);
    }

    private void FrameIntro(float progress)
    {
        float sweep = Mathf.SmoothStep(IntroSweep, 0f, progress);
        Vector3 position = orbitCenter +
            Quaternion.AngleAxis(sweep, Vector3.up) * (chasePosition - orbitCenter);
        Quaternion facingSoldier = Quaternion.LookRotation(orbitCenter - position);
        float chaseBlend = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.55f, 1f, progress));
        introCamera.SetPositionAndRotation(position, Quaternion.Slerp(facingSoldier, chaseRotation, chaseBlend));
    }

    private void FinishIntro()
    {
        if (introCamera != null)
            introCamera.SetPositionAndRotation(chasePosition, chaseRotation);

        Time.timeScale = timeScaleBeforeIntro;
        State = RunState.Playing;
    }

    private void OnDisable()
    {
        if (State == RunState.Intro)
            FinishIntro();
    }

    internal bool TryPause()
    {
        if (State != RunState.Playing)
            return false;
        State = RunState.Paused;
        return true;
    }

    internal void Resume()
    {
        if (State == RunState.Paused)
            State = RunState.Playing;
    }

    private void OnCollisionEnter(Collision collision)
    {
        if (State != RunState.Playing || !collision.gameObject.CompareTag("Fence"))
            return;

        State = RunState.GameOver;
        player.LockAfterDeath();
        animator.SetTrigger("Stumble");
        GetComponent<RunnerAudio>()?.Impact();
        distanceManager.StopDistance();
        uiManager.EnableGameOver();
    }

    public bool GameOverFix() => State == RunState.GameOver;
}
