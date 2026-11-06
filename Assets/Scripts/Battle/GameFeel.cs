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
        const float WorldTextScale = 1.1f;
        const float CameraCatchUp = 6f;

        Camera shakenCamera;
        Vector3 cameraRestPosition;
        Transform followed;
        float trauma;
        float hitStopUntil;

        /// <summary>Stops game time while a pause or upgrade screen is up.</summary>
        public bool Frozen { get; set; }

        /// <summary>The camera never shows past this.</summary>
        public Rect ViewArea { get; set; }

        public void Init(Camera targetCamera)
        {
            shakenCamera = targetCamera;
            cameraRestPosition = targetCamera.transform.position;
        }

        public void Follow(Transform target)
        {
            followed = target;
        }

        /// <summary>Jumps straight to the target, for entering a room.</summary>
        public void Snap()
        {
            cameraRestPosition = ClampToView(followed.position);
        }

        Vector3 ClampToView(Vector2 target)
        {
            float halfHeight = shakenCamera.orthographicSize;
            float halfWidth = halfHeight * shakenCamera.aspect;
            return new Vector3(
                ClampAxis(target.x, ViewArea.xMin + halfWidth, ViewArea.xMax - halfWidth),
                ClampAxis(target.y, ViewArea.yMin + halfHeight, ViewArea.yMax - halfHeight),
                cameraRestPosition.z);
        }

        /// <summary>When the view is wider than the area, stays centred on it.</summary>
        static float ClampAxis(float value, float min, float max)
        {
            return min > max ? (min + max) / 2f : Mathf.Clamp(value, min, max);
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
            text.text = ScriptText.ForOneLine(message);
            text.color = color;
            Greybox.AddWorldOutline(text);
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
        }

        void LateUpdate()
        {
            float catchUp = 1f - Mathf.Exp(-CameraCatchUp * Time.unscaledDeltaTime);
            cameraRestPosition = Vector3.Lerp(cameraRestPosition, ClampToView(followed.position), catchUp);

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
