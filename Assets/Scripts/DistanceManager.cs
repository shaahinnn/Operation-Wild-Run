
using UnityEngine;
using TMPro;

public class DistanceManager : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private LevelGenerator levelGenerator;
    [SerializeField] private TMP_Text distanceText;
    [SerializeField] private TMP_Text bestDistanceText;
    [SerializeField] private TMP_Text displayedDistanceText;

    [Header("Distance Settings")]
    [SerializeField] private float distanceMultiplier = 1f;

    float currentDistance;
    float displayedDistance;

    float bestDistance;
    bool isRunning = true;

    private void Start()
    {
        bestDistance = PlayerPrefs.GetFloat("BestDistance", 0f);

        UpdateUI();
    }

    private void Update()
    {
        if (!isRunning || levelGenerator == null || levelGenerator.IsRunIntro)
            return;

        levelGenerator.UpdateDifficulty(currentDistance);

        currentDistance += levelGenerator.MoveSpeed
                           * distanceMultiplier
                           * Time.deltaTime;
        displayedDistance = currentDistance;

        if (currentDistance > bestDistance)
        {
            bestDistance = currentDistance;
        }

        UpdateUI();
    }

    private void UpdateUI()
    {
        if (distanceText != null)
            distanceText.text = Mathf.FloorToInt(currentDistance) + " m";

        if (bestDistanceText != null)
            bestDistanceText.text = Mathf.FloorToInt(bestDistance) + " m";

        if (displayedDistanceText != null)
            displayedDistanceText.text = Mathf.FloorToInt(displayedDistance) + " m";
    }

    internal void HideRunDistance()
    {
        if (distanceText != null)
            distanceText.gameObject.SetActive(false);
    }

    public void StopDistance()
    {
        isRunning = false;

        if (currentDistance > PlayerPrefs.GetFloat("BestDistance", 0f))
        {
            PlayerPrefs.SetFloat("BestDistance", currentDistance);
            PlayerPrefs.Save();
        }

        UpdateUI();
    }

    public void ResetDistance()
    {
        currentDistance = 0f;
        displayedDistance = 0f;
        isRunning = true;

        UpdateUI();
    }

    public float GetEncounterDistance(float forwardGap)
    {
        // The track and the distance counter use the same movement speed.
        return currentDistance + Mathf.Max(0f, forwardGap) * distanceMultiplier;
    }

    public float GetCurrentDistance()
    {
        return currentDistance;
    }

    public float GetBestDistance()
    {
        return bestDistance;
    }
}
