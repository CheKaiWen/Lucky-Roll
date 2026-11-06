using UnityEngine;

namespace LuckyNumber
{
    /// <summary>Hit-stop, screen shake and pop-ups: the impact on every hit.</summary>
    public class GameFeel : MonoBehaviour
    {
        const float ShakeDecayPerSecond = 2.5f;
        const float MaxShakeOffset = 0.35f;
        const float PopupSeconds = 0.7f;
        const float PopupRiseSpeed = 1.4f;
        const float WorldTextScale = 0.6f;

        Camera shakenCamera;
        Vector3 cameraRestPosition;
        float trauma;
        float hitStopUntil;

        /// <summary>Stops game time while a pause or upgrade screen is up.</summary>
        public bool Frozen { get; set; }

        public void Init(Camera targetCamera)
        {
            shakenCamera = targetCamera;
            cameraRestPosition = targetCamera.transform.position;
        }

        /// <summary>Freezes the game for a moment. Real time, because timeScale is what stops.</summary>
        public void HitStop(float seconds)
        {
            hitStopUntil = Mathf.Max(hitStopUntil, Time.unscaledTime + seconds);
        }

        /// <summary>Adds shake, from 0 (nothing) to 1 (the strongest).</summary>
        public void Shake(float amount)
        {
            trauma = Mathf.Clamp01(trauma + amount);
        }

        public void Popup(Vector2 position, string message, Color color)
        {
            var text = Greybox.AddWorldText(null, position, WorldTextScale, 100);
            text.text = message;
            text.color = color;
            text.gameObject.AddComponent<PopupMotion>();
            Destroy(text.gameObject, PopupSeconds);
        }

        public void PopupSprite(Vector2 position, Sprite sprite)
        {
            var popup = new GameObject("Die Face");
            popup.transform.position = position;
            Greybox.AddSprite(popup, sprite, Color.white, 99);
            popup.AddComponent<PopupMotion>();
            Destroy(popup, PopupSeconds);
        }

        void Update()
        {
            Time.timeScale = Frozen || Time.unscaledTime < hitStopUntil ? 0f : 1f;

            trauma = Mathf.Max(0f, trauma - ShakeDecayPerSecond * Time.unscaledDeltaTime);
            float offset = trauma * trauma * MaxShakeOffset;
            shakenCamera.transform.position = cameraRestPosition + (Vector3)(Random.insideUnitCircle * offset);
        }

        class PopupMotion : MonoBehaviour
        {
            void Update() => transform.position += Vector3.up * (PopupRiseSpeed * Time.deltaTime);
        }
    }
}
