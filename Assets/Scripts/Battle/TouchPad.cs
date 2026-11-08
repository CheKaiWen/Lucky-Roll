using UnityEngine;

namespace LuckyNumber
{
    /// <summary>How a touch request wants to be aimed.</summary>
    public enum TouchAim { Nearest, Point, Direction }

    /// <summary>One press of a touch button, waiting for the player to act on it.</summary>
    public struct TouchRequest
    {
        public bool Asked;
        public TouchAim Aim;

        /// <summary>A screen point for Point, or a direction on screen for Direction.</summary>
        public Vector2 Value;

        public float AskedAt;
    }

    /// <summary>
    /// What the on-screen controls ask for this frame. The Hud fills it in from the touchscreen, and
    /// the player and the game read it in place of the keyboard and mouse while it is active.
    /// </summary>
    public class TouchPad
    {
        /// <summary>A press that cannot be acted on at once, such as a throw while a die is still out, waits this long.</summary>
        const float WaitSeconds = 0.3f;

        /// <summary>True once the player has touched the screen, until they use the keyboard.</summary>
        public bool Active { get; set; } = Application.isMobilePlatform;

        public Vector2 Move { get; set; }

        TouchRequest throwRequest;
        TouchRequest blastRequest;
        bool dash;
        bool signature;
        bool pause;

        public void AskThrow(TouchAim aim, Vector2 value) => throwRequest = Ask(aim, value);
        public void AskBlast(TouchAim aim, Vector2 value) => blastRequest = Ask(aim, value);
        public void AskDash() => dash = true;
        public void AskSignature() => signature = true;
        public void AskPause() => pause = true;

        static TouchRequest Ask(TouchAim aim, Vector2 value)
        {
            return new TouchRequest { Asked = true, Aim = aim, Value = value, AskedAt = Time.time };
        }

        /// <summary>The waiting throw, if any. It stays until taken or until it is too old to mean anything.</summary>
        public bool PeekThrow(out TouchRequest request) => Peek(ref throwRequest, out request);
        public void TakeThrow() => throwRequest.Asked = false;

        public bool TakeBlast(out TouchRequest request)
        {
            bool asked = Peek(ref blastRequest, out request);
            blastRequest.Asked = false;
            return asked;
        }

        public bool TakeDash() => Take(ref dash);
        public bool TakeSignature() => Take(ref signature);
        public bool TakePause() => Take(ref pause);

        /// <summary>Drops anything waiting, for when the controls stop being used.</summary>
        public void Clear()
        {
            Move = Vector2.zero;
            throwRequest.Asked = false;
            blastRequest.Asked = false;
            dash = signature = pause = false;
        }

        static bool Peek(ref TouchRequest stored, out TouchRequest request)
        {
            if (stored.Asked && Time.time - stored.AskedAt > WaitSeconds) stored.Asked = false;
            request = stored;
            return stored.Asked;
        }

        static bool Take(ref bool flag)
        {
            bool value = flag;
            flag = false;
            return value;
        }
    }
}
