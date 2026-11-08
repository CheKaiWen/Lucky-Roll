using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.UI;

namespace LuckyNumber
{
    /// <summary>
    /// On-screen controls for phones. The left half of the screen is a stick that appears under the
    /// thumb. On the right, a tap on the field throws there, the big button throws at the nearest
    /// enemy, the blast button sets off the total (drag it to aim), and the small one dashes. The
    /// dice in hand and the signature badge can be tapped, and a button at the top pauses.
    /// </summary>
    public partial class Hud
    {
        const float StickRadius = 70f;
        const float StickKnobSize = 60f;
        const float StickRestX = -470f;
        const float StickRestY = -170f;
        const float StickTopLimit = 250f;
        const float ThrowButtonSize = 128f;
        const float BlastButtonSize = 100f;
        const float DashButtonSize = 76f;
        const float PauseButtonSize = 52f;
        const float TouchSlack = 1.2f;
        const float HandTouchSize = 60f;
        const float DragToAim = 30f;
        const float ButtonIconShare = 0.55f;
        const int PauseFontSize = 26;

        static readonly Vector2 ThrowButtonAt = new Vector2(505f, -150f);
        static readonly Vector2 BlastButtonAt = new Vector2(365f, -185f);
        static readonly Vector2 DashButtonAt = new Vector2(400f, -60f);
        static readonly Vector2 PauseButtonAt = new Vector2(-150f, 338f);
        static readonly Color ButtonFill = new Color(0.08f, 0.07f, 0.12f, 0.55f);
        static readonly Color ButtonEdge = new Color(1f, 0.78f, 0.2f, 0.85f);
        static readonly Color StickFill = new Color(1f, 1f, 1f, 0.12f);
        static readonly Color StickKnob = new Color(1f, 1f, 1f, 0.45f);

        enum Finger { None, Stick, Field, Throw, Blast }

        readonly Finger[] fingers = new Finger[10];
        readonly Vector2[] fingerStarts = new Vector2[10];
        GameObject touchLayer;
        RectTransform stickBase;
        RectTransform stickKnob;

        public TouchPad Touch { get; } = new TouchPad();

        /// <summary>A point in the interface's own 1280 by 720 layout, on the screen. Used by tests.</summary>
        public Vector2 ScreenPointOf(Vector2 layoutPoint)
        {
            return RectTransformUtility.WorldToScreenPoint(null, battleHud.TransformPoint(layoutPoint));
        }

        void BuildTouch()
        {
            touchLayer = new GameObject("Touch Controls", typeof(RectTransform));
            Place((RectTransform)touchLayer.transform, battleHud, Vector2.zero, Vector2.zero);
            Transform layer = touchLayer.transform;

            stickBase = AddRound(layer, new Vector2(StickRestX, StickRestY), StickRadius * 2f, StickFill).rectTransform;
            stickKnob = AddRound(layer, new Vector2(StickRestX, StickRestY), StickKnobSize, StickKnob).rectTransform;

            AddTouchButton(layer, ThrowButtonAt, ThrowButtonSize, Art.Get("ui/die_5"));
            AddTouchButton(layer, BlastButtonAt, BlastButtonSize, Art.Get("ui/blast_die_lucky"));
            Image dashIcon = AddTouchButton(layer, DashButtonAt, DashButtonSize, Greybox.Triangle);
            dashIcon.rectTransform.localEulerAngles = new Vector3(0f, 0f, -90f);

            AddRound(layer, PauseButtonAt, PauseButtonSize, ButtonFill);
            Text pauseText = AddText(layer, PauseButtonAt, Vector2.one * PauseButtonSize, PauseFontSize);
            pauseText.text = "II";

            touchLayer.SetActive(false);
        }

        static Image AddRound(Transform parent, Vector2 position, float size, Color color)
        {
            Image image = AddImage(parent, position, Vector2.one * size, color);
            image.sprite = Greybox.Circle;
            return image;
        }

        static Image AddTouchButton(Transform parent, Vector2 position, float size, Sprite icon)
        {
            AddRound(parent, position, size, ButtonEdge);
            AddRound(parent, position, size - 8f, ButtonFill);
            Image picture = AddImage(parent, position, Vector2.one * (size * ButtonIconShare), Color.white);
            picture.sprite = icon;
            picture.preserveAspect = true;
            return picture;
        }

        void UpdateTouch()
        {
            Keyboard keyboard = Keyboard.current;
            if (keyboard != null && keyboard.anyKey.wasPressedThisFrame) Touch.Active = false;

            Touchscreen touchscreen = Touchscreen.current;
            bool fighting = battleHud.gameObject.activeSelf && screen == null;

            if (touchscreen == null)
            {
                touchLayer.SetActive(false);
                return;
            }

            var touches = touchscreen.touches;
            Vector2 move = Vector2.zero;
            bool stickHeld = false;

            for (int i = 0; i < touches.Count && i < fingers.Length; i++)
            {
                TouchControl touch = touches[i];
                Vector2 point = LayoutPoint(touch.position.ReadValue());

                if (touch.press.wasPressedThisFrame)
                {
                    Touch.Active = true;
                    fingers[i] = fighting ? Press(point) : Finger.None;
                    fingerStarts[i] = point;
                }

                if (!touch.press.isPressed)
                {
                    if (fingers[i] != Finger.None && touch.press.wasReleasedThisFrame) Release(fingers[i], fingerStarts[i], point, touch);
                    fingers[i] = Finger.None;
                    continue;
                }

                if (fingers[i] == Finger.Stick)
                {
                    Vector2 offset = Vector2.ClampMagnitude(point - fingerStarts[i], StickRadius);
                    move = offset / StickRadius;
                    stickHeld = true;
                    stickBase.anchoredPosition = fingerStarts[i];
                    stickKnob.anchoredPosition = fingerStarts[i] + offset;
                }
            }

            if (!stickHeld)
            {
                stickBase.anchoredPosition = new Vector2(StickRestX, StickRestY);
                stickKnob.anchoredPosition = stickBase.anchoredPosition;
            }

            Touch.Move = fighting ? move : Vector2.zero;
            touchLayer.SetActive(Touch.Active && fighting);
        }

        /// <summary>Decides what a new finger is for, from where it came down.</summary>
        Finger Press(Vector2 point)
        {
            if (Near(point, PauseButtonAt, PauseButtonSize))
            {
                Touch.AskPause();
                return Finger.None;
            }
            if (Near(point, new Vector2(BadgeX, BadgeY), BadgeSize))
            {
                Touch.AskSignature();
                return Finger.None;
            }
            for (int i = 0; i < handDice.Length; i++)
            {
                if (Near(point, handDice[i].rectTransform.anchoredPosition, HandTouchSize))
                {
                    meter.Select(i);
                    GameSound.Play(GameSound.UiHover);
                    return Finger.None;
                }
            }
            if (Near(point, DashButtonAt, DashButtonSize))
            {
                Touch.AskDash();
                return Finger.None;
            }
            if (Near(point, ThrowButtonAt, ThrowButtonSize)) return Finger.Throw;
            if (Near(point, BlastButtonAt, BlastButtonSize)) return Finger.Blast;
            if (point.x < 0f && point.y < StickTopLimit) return Finger.Stick;
            return Finger.Field;
        }

        /// <summary>Throws and blasts go off when the finger lifts, so a drag can aim them first.</summary>
        void Release(Finger finger, Vector2 start, Vector2 end, TouchControl touch)
        {
            Vector2 drag = end - start;
            bool aimed = drag.magnitude >= DragToAim;
            switch (finger)
            {
                case Finger.Field:
                    Touch.AskThrow(TouchAim.Point, touch.position.ReadValue());
                    break;
                case Finger.Throw:
                    Touch.AskThrow(aimed ? TouchAim.Direction : TouchAim.Nearest, drag);
                    break;
                case Finger.Blast:
                    Touch.AskBlast(aimed ? TouchAim.Direction : TouchAim.Nearest, drag);
                    break;
            }
        }

        static bool Near(Vector2 point, Vector2 center, float size)
        {
            return Vector2.Distance(point, center) <= size / 2f * TouchSlack;
        }

        Vector2 LayoutPoint(Vector2 screenPoint)
        {
            RectTransformUtility.ScreenPointToLocalPointInRectangle((RectTransform)battleHud, screenPoint, null, out Vector2 local);
            return local;
        }

        /// <summary>A finger dragged up or down a page scrolls it, in the interface's own units.</summary>
        float TouchScroll()
        {
            Touchscreen touchscreen = Touchscreen.current;
            if (touchscreen == null) return 0f;

            TouchControl touch = touchscreen.primaryTouch;
            if (!touch.press.isPressed) return 0f;

            float scale = battleHud.lossyScale.y;
            return scale > 0f ? touch.delta.ReadValue().y / scale : 0f;
        }
    }
}
