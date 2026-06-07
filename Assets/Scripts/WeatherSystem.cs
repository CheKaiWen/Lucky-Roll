using UnityEngine;

public class WeatherSystem : MonoBehaviour
{
    public static WeatherSystem Instance { get; private set; }

    public enum WeatherType { Normal, Slow, SpecificKey }
    public WeatherType CurrentWeather { get; private set; }

    public KeyCode RequiredKey { get; private set; } = KeyCode.Space;
    public float PointModifier { get; private set; } = 1.0f;

    private void Awake()
    {
        if (Instance == null) Instance = this;
        else Destroy(gameObject);
    }

    private void Start()
    {
        SetWeather(WeatherType.Normal);
    }

    public void SetWeather(WeatherType newWeather)
    {
        CurrentWeather = newWeather;
        switch (CurrentWeather)
        {
            case WeatherType.Normal:
                RequiredKey = KeyCode.Space;
                PointModifier = 1.0f;
                break;
            case WeatherType.Slow:
                RequiredKey = KeyCode.Space;
                PointModifier = 2.0f; // Reward more points for slow/controlled clicks
                break;
            case WeatherType.SpecificKey:
                RequiredKey = KeyCode.A; // Example: Weather requires pressing A
                PointModifier = 1.5f;
                break;
        }
        
        Debug.Log($"Weather changed to {CurrentWeather}. Required Key: {RequiredKey}, Modifier: {PointModifier}");
    }
}
