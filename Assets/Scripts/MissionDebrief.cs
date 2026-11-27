using System.Globalization;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public sealed class MissionDebrief : MonoBehaviour
{
    [SerializeField] CanvasGroup reveal;
    [SerializeField] TMP_Text distance;
    [SerializeField] TMP_Text best;
    [SerializeField] TMP_Text comparison;
    [SerializeField] Button restart;
    [SerializeField] Button home;

    private float elapsed;
    private Camera presentationCamera;
    private Quaternion originalFraming;

    internal void Bind(UIManager manager)
    {
        restart.onClick.AddListener(manager.RestartGame);
        home.onClick.AddListener(manager.DebriefToHome);
    }

    internal void Open(float achieved, float previousBest)
    {
        int result = Mathf.FloorToInt(achieved);
        int previous = Mathf.FloorToInt(previousBest);
        distance.text = Format(result) + " <size=39%><color=#C0AE82>m</color></size>";
        best.text = Format(Mathf.Max(result, previous)) + " m";
        comparison.text = result > previous
            ? (previous > 0 ? "NEW BEST   /   +" + Format(result - previous) + " m" : "NEW BEST")
            : (result < previous ? Format(previous - result) + " m TO PERSONAL BEST" : "PERSONAL BEST MATCHED");
        presentationCamera = Camera.main;
        if (presentationCamera != null)
            originalFraming = presentationCamera.transform.localRotation;

        elapsed = 0f;
        reveal.alpha = 0f;
        reveal.interactable = false;
        gameObject.SetActive(true);
    }

    private void Update()
    {
        elapsed += Time.unscaledDeltaTime;
        float progress = Mathf.Clamp01((elapsed - .68f) / .44f);
        reveal.alpha = Mathf.SmoothStep(0f, 1f, progress);
        if (presentationCamera != null)
        {
            float reframe = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((elapsed - .38f) / .92f));
            presentationCamera.transform.localRotation = originalFraming * Quaternion.Euler(8.5f * reframe, 0f, 0f);
        }
        if (progress >= 1f && !reveal.interactable)
        {
            reveal.interactable = true;
            restart.Select();
        }
    }

    private void OnDisable()
    {
        if (presentationCamera != null)
            presentationCamera.transform.localRotation = originalFraming;
        presentationCamera = null;
    }

    private static string Format(int distance) => distance.ToString("N0", CultureInfo.InvariantCulture);
}
