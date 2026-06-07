using UnityEngine;
using System;

public class ScoreManager : MonoBehaviour
{
    public static ScoreManager Instance { get; private set; }

    public float CurrentPoints { get; private set; }
    public int CurrentLevel { get; private set; }
    public int TotalClicks { get; private set; }

    public event Action<int> OnLevelUp;
    public event Action<float> OnPointsChanged;

    private void Awake()
    {
        if (Instance == null) Instance = this;
        else Destroy(gameObject);
    }

    public void AddPoints(float amount)
    {
        CurrentPoints += amount;
        OnPointsChanged?.Invoke(CurrentPoints);
    }

    public void AddClick()
    {
        TotalClicks++;
        
        float modifier = WeatherSystem.Instance != null ? WeatherSystem.Instance.PointModifier : 1.0f;
        CurrentPoints += 1 * modifier;
        
        OnPointsChanged?.Invoke(CurrentPoints);
        CheckLevelUp();
    }

    private void CheckLevelUp()
    {
        // Formula for total clicks required to reach level L: 10 * (L * (L + 1)) / 2
        // Example: Level 0 -> 1 = 10 clicks (Total 10)
        //          Level 1 -> 2 = 20 clicks (Total 30)
        //          Level 2 -> 3 = 30 clicks (Total 60)
        
        int nextLevel = CurrentLevel + 1;
        int clicksForNextLevel = 10 * (nextLevel * (nextLevel + 1)) / 2;
        
        if (TotalClicks >= clicksForNextLevel)
        {
            CurrentLevel++;
            OnLevelUp?.Invoke(CurrentLevel);
            Debug.Log($"Level Up! Current Level: {CurrentLevel} | Total Clicks: {TotalClicks}");
        }
    }
}
