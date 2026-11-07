using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace LuckyNumber
{
    /// <summary>
    /// A menu button with motion: it slides in on arrival, then on focus it shifts, wipes an ivory
    /// fill across itself, inverts its text and draws a thin line out from its edge. Every value
    /// eases toward its target, so a quick mouse pass reverses smoothly instead of snapping.
    /// </summary>
    public class MenuButton : MonoBehaviour, IPointerEnterHandler, IPointerClickHandler
    {
        const float FocusRate = 16f;
        const float ArrivalRate = 9f;
        const float ArrivalDistance = 90f;
        const float ArrivalStagger = 0.05f;
        const float StrandLength = 150f;
        const float StrandHeight = 2f;
        const float AccentWidth = 5f;
        const float LabelShift = 14f;
        const float SettleGap = 0.002f;
        const float ZoomTextFadeRate = 4f;

        static readonly Color PlateColor = new Color(0.1f, 0.09f, 0.15f, 0.82f);
        static readonly Color FillColor = new Color(1f, 0.945f, 0.804f);
        static readonly Color AccentColor = new Color(1f, 0.78f, 0.2f);
        static readonly Color FocusedText = new Color(0.09f, 0.08f, 0.15f);
        static readonly Color SceneDim = new Color(0.5f, 0.5f, 0.55f);
        static readonly Color ScrimColor = new Color(0.03f, 0.02f, 0.06f, 0.35f);

        RectTransform rect;
        RectTransform fill;
        RectTransform strand;
        RectTransform labelRect;
        Image scene;
        Image scrim;
        Image accent;
        Text label;
        Outline outline;
        CanvasGroup group;
        CanvasGroup zoomingText;
        Color restingText;
        Color restingOutline;
        Vector2 restPosition;
        Vector2 focusShift;
        Vector2 labelRest;
        Vector2 zoomStart;
        float side = 1f;
        float fillWidth;
        float fillHeight;
        float focus;
        float arrival;
        float arrivalDelay;
        float strandLength;
        bool leaving;

        public Vector2 Size => rect.sizeDelta;
        public bool Focused { get; set; }
        public Action Hovered { get; set; }
        public Action Clicked { get; set; }

        /// <param name="focusShift">How far the button moves when focused.</param>
        /// <param name="order">Its place in the menu, which staggers its arrival.</param>
        /// <param name="drawStrand">Whether a line runs out from the edge, which suits a lone column.</param>
        /// <param name="mirrored">Flips the whole button for a language read from right to left.</param>
        /// <param name="backdrop">A picture behind the text, which brightens on focus, or null.</param>
        public void Build(Vector2 position, Vector2 size, Text text, Vector2 focusShift, int order, bool drawStrand, bool mirrored, Sprite backdrop)
        {
            rect = (RectTransform)transform;
            side = mirrored ? -1f : 1f;
            rect.localScale = new Vector3(side, 1f, 1f);
            text.rectTransform.localScale = new Vector3(side, 1f, 1f);
            label = text;
            outline = text.GetComponent<Outline>();
            restingOutline = outline.effectColor;
            strandLength = drawStrand ? StrandLength : 0f;
            labelRect = text.rectTransform;
            labelRest = labelRect.anchoredPosition;
            restingText = text.color;
            restPosition = position;
            this.focusShift = new Vector2(focusShift.x * side, focusShift.y);
            arrivalDelay = order * ArrivalStagger;

            group = gameObject.AddComponent<CanvasGroup>();
            group.alpha = 0f;

            GetComponent<Image>().color = PlateColor;

            // The fill changes width rather than scale. A scale closing in on zero leaves a matrix the
            // pixel-perfect canvas cannot invert, and the bar flashes across the screen as it shrinks.
            fillWidth = backdrop != null ? 0f : size.x;
            fillHeight = size.y;
            fill = AddBar("Fill", FillColor, new Vector2(0f, 0.5f), Vector2.zero, new Vector2(0f, size.y));

            if (backdrop != null)
            {
                scene = AddBar("Scene", SceneDim, new Vector2(0f, 0.5f), Vector2.zero, size).GetComponent<Image>();
                scene.sprite = backdrop;
                scrim = AddBar("Scrim", ScrimColor, new Vector2(0f, 0.5f), Vector2.zero, size).GetComponent<Image>();
            }

            accent = AddBar("Accent", AccentColor, new Vector2(0f, 0.5f), Vector2.zero, new Vector2(AccentWidth, size.y)).GetComponent<Image>();

            strand = AddBar("Strand", AccentColor, new Vector2(0f, 0.5f), new Vector2(size.x, 0f), new Vector2(0f, StrandHeight));

            labelRect.SetAsLastSibling();
            rect.anchoredPosition = position + Vector2.left * (ArrivalDistance * side);
        }

        RectTransform AddBar(string barName, Color color, Vector2 pivot, Vector2 offset, Vector2 size)
        {
            var image = new GameObject(barName, typeof(Image)).GetComponent<Image>();
            image.raycastTarget = false;
            image.color = color;

            RectTransform bar = image.rectTransform;
            bar.SetParent(rect, false);
            bar.anchorMin = bar.anchorMax = new Vector2(0f, 0.5f);
            bar.pivot = pivot;
            bar.anchoredPosition = offset;
            bar.sizeDelta = size;
            return bar;
        }

        public void OnPointerEnter(PointerEventData eventData) => Hovered?.Invoke();
        public void OnPointerClick(PointerEventData eventData) => Clicked?.Invoke();

        /// <summary>Sends the button off the way it came.</summary>
        public void Leave() => leaving = true;

        /// <summary>Carries the card to the middle of the screen, growing until its picture fills it.</summary>
        /// <param name="progress">0 where the card rests, 1 at full size.</param>
        /// <param name="fullSize">The scale at which the card covers the screen.</param>
        public void ZoomIn(float progress, float fullSize)
        {
            if (zoomingText == null)
            {
                zoomStart = rect.anchoredPosition;
                zoomingText = label.gameObject.AddComponent<CanvasGroup>();
            }

            float size = Mathf.Lerp(1f, fullSize, progress);
            rect.localScale = new Vector3(side * size, size, 1f);
            rect.anchoredPosition = Vector2.Lerp(zoomStart, Vector2.zero, progress);
            zoomingText.alpha = 1f - Mathf.Clamp01(progress * ZoomTextFadeRate);

            scene.color = Color.white;
            scrim.color = Color.Lerp(ScrimColor, Color.clear, progress * ZoomTextFadeRate);
        }

        void Update()
        {
            if (zoomingText != null) return;

            float deltaTime = Time.unscaledDeltaTime;

            arrivalDelay -= deltaTime;
            if (leaving) arrival = Ease(arrival, 0f, ArrivalRate, deltaTime);
            else if (arrivalDelay <= 0f) arrival = Ease(arrival, 1f, ArrivalRate, deltaTime);
            float target = Focused ? 1f : 0f;
            focus = Ease(focus, target, FocusRate, deltaTime);
            if (Mathf.Abs(focus - target) < SettleGap) focus = target;

            group.alpha = arrival;
            rect.anchoredPosition = restPosition + focusShift * focus + Vector2.left * (ArrivalDistance * side * (1f - arrival));

            fill.sizeDelta = new Vector2(fillWidth * focus, fillHeight);
            strand.sizeDelta = new Vector2(strandLength * focus, StrandHeight);
            if (scene != null)
            {
                scene.color = Color.Lerp(SceneDim, Color.white, focus);
                labelRect.anchoredPosition = labelRest + Vector2.right * (LabelShift * focus);
                return;
            }

            label.color = Color.Lerp(restingText, FocusedText, focus);

            // A dark outline suits light text on the plate, but only smears dark text on the fill.
            Color edge = restingOutline;
            edge.a *= 1f - focus;
            outline.effectColor = edge;

            labelRect.anchoredPosition = labelRest + Vector2.right * (LabelShift * focus);
        }

        /// <summary>Moves a share of the way to the target each frame, the same at any frame rate.</summary>
        static float Ease(float value, float target, float rate, float deltaTime)
        {
            return Mathf.Lerp(value, target, 1f - Mathf.Exp(-rate * deltaTime));
        }
    }
}
