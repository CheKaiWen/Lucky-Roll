using System;
using System.Collections.Generic;
using LuckyRoll.ArtAssets;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace LuckyNumber
{
    /// <summary>
    /// All screen UI: hearts, the number track, banners, and the menu and upgrade screens.
    /// English for now, though the bundled font can also show Chinese.
    /// </summary>
    public class Hud : MonoBehaviour
    {
        const float ReferenceWidth = 1280f;
        const float ReferenceHeight = 720f;
        const float CellSize = 36f;
        const float CellSpacing = 3f;
        const float TrackY = -336f;
        const float HeartSize = 33f;
        const int MaxHearts = 12;
        const float FlashFadePerSecond = 2.5f;
        const float TopStripHeight = 56f;
        const float BottomStripHeight = 100f;
        const float RulesLineY = -292f;
        const int CellFontSize = 20;
        const int StatusFontSize = 26;
        const int ButtonFontSize = 26;
        const float MenuBodyY = 150f;
        const float MenuFirstButtonY = 50f;
        const float MenuButtonStep = 64f;
        const float MenuTitleY = 262f;
        static readonly Vector2 MenuButtonSize = new Vector2(400f, 54f);
        static readonly Vector2 MenuBodySize = new Vector2(1050f, 110f);
        const float PageTitleY = 295f;
        const float PageBodyY = -5f;
        const float PageButtonY = -300f;
        static readonly Vector2 PageBodySize = new Vector2(1080f, 480f);
        const int PageFontSize = 22;
        const float PageLineSpacing = 0.85f;
        const int MenuBodyFontSize = 24;

        static readonly Color CellNormal = new Color(0.16f, 0.15f, 0.22f, 0.9f);
        static readonly Color FlashGold = new Color(1f, 0.82f, 0.25f, 0f);
        static readonly Color Shade = new Color(0.05f, 0.04f, 0.09f, 0.82f);
        static readonly Color CardColor = new Color(0.17f, 0.15f, 0.25f);
        static readonly Color UnavailableText = new Color(1f, 1f, 1f, 0.35f);
        static readonly Color TextOutline = new Color(0f, 0f, 0f, 0.8f);
        static readonly Vector2 TextOutlineOffset = new Vector2(1.2f, -1.2f);
        static readonly Color StripColor = new Color(0.05f, 0.04f, 0.09f, 0.65f);

        readonly List<GameObject> trackObjects = new List<GameObject>();
        readonly Image[] hearts = new Image[MaxHearts];

        Transform root;
        LuckMeter meter;
        Image[] cells = new Image[0];
        Image flash;
        Image fade;
        Image bossBarFill;
        GameObject bossBar;
        Text bossName;
        Text rulesText;
        Text roomText;
        Text bannerText;
        GameObject screen;
        Text screenTitle;
        Text screenBody;
        Action<int> onChoice;
        int choiceCount;
        int unavailableChoice = -1;
        bool enterPicksFirst;

        public void Init(LuckMeter meter)
        {
            this.meter = meter;

            var canvasObject = new GameObject("Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasObject.transform.SetParent(transform, false);
            var canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.pixelPerfect = true;

            var scaler = canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(ReferenceWidth, ReferenceHeight);
            scaler.matchWidthOrHeight = 0.5f;

            var eventSystem = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
            eventSystem.transform.SetParent(transform, false);

            root = canvasObject.transform;

            flash = AddFullScreen(root, FlashGold);

            // Keeps the text readable over a busy painted backdrop.
            AddImage(root, new Vector2(0f, (ReferenceHeight - TopStripHeight) / 2f), new Vector2(ReferenceWidth, TopStripHeight), StripColor);
            AddImage(root, new Vector2(0f, (BottomStripHeight - ReferenceHeight) / 2f), new Vector2(ReferenceWidth, BottomStripHeight), StripColor);

            for (int i = 0; i < MaxHearts; i++)
            {
                var position = new Vector2(-610f + i * (HeartSize + 3f), 338f);
                hearts[i] = AddImage(root, position, new Vector2(HeartSize, HeartSize * 10f / 11f), Color.white);
            }

            roomText = AddText(root, new Vector2(320f, 334f), new Vector2(600f, 40f), StatusFontSize);
            roomText.alignment = TextAnchor.MiddleRight;
            rulesText = AddText(root, new Vector2(0f, RulesLineY), new Vector2(1100f, 34f), StatusFontSize);
            bannerText = AddText(root, new Vector2(0f, 120f), new Vector2(1100f, 180f), 40);

            bossBar = new GameObject("Boss Bar", typeof(RectTransform));
            Place((RectTransform)bossBar.transform, root, new Vector2(0f, 300f), new Vector2(600f, 26f));
            AddImage(bossBar.transform, Vector2.zero, new Vector2(600f, 26f), CellNormal);
            bossBarFill = AddImage(bossBar.transform, new Vector2(-300f, 0f), new Vector2(600f, 26f), ArenaGame.Curse);
            bossBarFill.rectTransform.pivot = new Vector2(0f, 0.5f);
            bossName = AddText(bossBar.transform, Vector2.zero, new Vector2(600f, 26f), 20);
            bossBar.SetActive(false);

            fade = AddFullScreen(root, new Color(0f, 0f, 0f, 0f));
        }

        /// <summary>Rebuilds the number track and rule text for the current rules.</summary>
        public void RefreshRules()
        {
            LevelRules rules = meter.Rules;
            rulesText.text = $"LUCKY {string.Join(",", rules.luckyNumbers)}  CURSED {string.Join(",", rules.cursedNumbers)}  BUST > {meter.BustLimit}";

            foreach (var old in trackObjects) Destroy(old);
            trackObjects.Clear();

            cells = new Image[meter.BustLimit];
            float step = CellSize + CellSpacing;
            float startX = -step * (cells.Length - 1) / 2f;

            for (int i = 0; i < cells.Length; i++)
            {
                var position = new Vector2(startX + step * i, TrackY);
                cells[i] = AddImage(root, position, new Vector2(CellSize, CellSize), CellNormal);
                AddText(cells[i].transform, Vector2.zero, new Vector2(CellSize, CellSize), CellFontSize).text = (i + 1).ToString();
                trackObjects.Add(cells[i].gameObject);
            }

            // Screens and fades stay on top of the rebuilt track.
            if (screen != null) screen.transform.SetAsLastSibling();
            fade.transform.SetAsLastSibling();
        }

        public void SetRoomLabel(string label)
        {
            roomText.text = label;
        }

        public void SetHearts(int hp, int maxHp)
        {
            Sprite full = Art.Get("ui/heart_full");
            Sprite empty = Art.Get("ui/heart_empty");
            for (int i = 0; i < MaxHearts; i++)
            {
                hearts[i].enabled = i < maxHp;
                hearts[i].sprite = i < hp ? full : empty;
            }
        }

        public void ShowBanner(string message)
        {
            bannerText.text = message;
        }

        public void ShowBoss(string name)
        {
            bossName.text = name;
            bossBar.SetActive(true);
        }

        public void HideBoss()
        {
            bossBar.SetActive(false);
        }

        public void SetBossHealth(int hp, int maxHp)
        {
            var size = bossBarFill.rectTransform.sizeDelta;
            bossBarFill.rectTransform.sizeDelta = new Vector2(600f * Mathf.Max(0, hp) / maxHp, size.y);
        }

        public void FlashScreen()
        {
            Color color = flash.color;
            color.a = 0.7f;
            flash.color = color;
        }

        public void SetFade(float amount)
        {
            fade.color = new Color(0f, 0f, 0f, amount);
        }

        /// <summary>A full-screen message with one button. Press Enter or click to continue.</summary>
        public void ShowScreen(string title, string body, string buttonLabel, Action onConfirm)
        {
            OpenScreen(title, body);
            onChoice = _ => onConfirm();
            choiceCount = 1;
            enterPicksFirst = true;
            AddChoiceButton(new Vector2(0f, -190f), new Vector2(280f, 64f), buttonLabel, 0);
        }

        /// <summary>A column of numbered buttons. Enter picks the first.</summary>
        /// <param name="unavailable">A button shown greyed out and refused, or -1.</param>
        public void ShowMenu(string title, string body, IReadOnlyList<string> labels, Action<int> onPick, int unavailable = -1)
        {
            OpenScreen(title, body);
            screenTitle.rectTransform.anchoredPosition = new Vector2(0f, MenuTitleY);
            screenBody.rectTransform.anchoredPosition = new Vector2(0f, MenuBodyY);
            screenBody.rectTransform.sizeDelta = MenuBodySize;
            screenBody.fontSize = MenuBodyFontSize;

            onChoice = onPick;
            choiceCount = labels.Count;
            enterPicksFirst = true;
            unavailableChoice = unavailable;

            for (int i = 0; i < labels.Count; i++)
            {
                var position = new Vector2(0f, MenuFirstButtonY - MenuButtonStep * i);
                Text text = AddChoiceButton(position, MenuButtonSize, $"{i + 1}. {labels[i]}", i);
                if (i == unavailable) text.color = UnavailableText;
            }
        }

        /// <summary>A page of reading with a way back.</summary>
        public void ShowPage(string title, string body, Action onClose)
        {
            OpenScreen(title, body);
            screenTitle.rectTransform.anchoredPosition = new Vector2(0f, PageTitleY);
            screenBody.rectTransform.anchoredPosition = new Vector2(0f, PageBodyY);
            screenBody.rectTransform.sizeDelta = PageBodySize;
            screenBody.fontSize = PageFontSize;
            screenBody.alignment = TextAnchor.UpperLeft;
            screenBody.lineSpacing = PageLineSpacing;
            screenBody.fontStyle = FontStyle.Normal;

            onChoice = _ => onClose();
            choiceCount = 1;
            enterPicksFirst = true;
            AddChoiceButton(new Vector2(0f, PageButtonY), MenuButtonSize, "BACK", 0);
        }

        /// <summary>Offers cards to pick with a click or the number keys.</summary>
        public void ShowChoices(string title, IReadOnlyList<Upgrade> upgrades, Action<int> onPick)
        {
            OpenScreen(title, "");
            onChoice = onPick;
            choiceCount = upgrades.Count;

            float spacing = 340f;
            float startX = -spacing * (upgrades.Count - 1) / 2f;
            for (int i = 0; i < upgrades.Count; i++)
            {
                string label = $"{i + 1}. {upgrades[i].Name}\n\n{upgrades[i].Description}";
                AddChoiceButton(new Vector2(startX + spacing * i, -20f), new Vector2(310f, 230f), label, i);
            }
        }

        public void CloseScreen()
        {
            if (screen != null) Destroy(screen);
            screen = null;
            onChoice = null;
            unavailableChoice = -1;
            enterPicksFirst = false;
        }

        void OpenScreen(string title, string body)
        {
            CloseScreen();
            screen = AddFullScreen(root, Shade).gameObject;
            screen.GetComponent<Image>().raycastTarget = true;
            screenTitle = AddText(screen.transform, new Vector2(0f, 215f), new Vector2(1100f, 90f), 54);
            screenTitle.text = title;
            screenBody = AddText(screen.transform, new Vector2(0f, 40f), new Vector2(1000f, 240f), 26);
            screenBody.horizontalOverflow = HorizontalWrapMode.Wrap;
            screenBody.text = body;
            screen.transform.SetAsLastSibling();
        }

        Text AddChoiceButton(Vector2 position, Vector2 size, string label, int index)
        {
            var image = AddImage(screen.transform, position, size, CardColor);
            image.raycastTarget = true;
            var button = image.gameObject.AddComponent<Button>();
            button.onClick.AddListener(() => Choose(index));
            image.gameObject.AddComponent<ArtAudioButtonFeedback>().audioPlayer = GameSound.Player;

            var text = AddText(image.transform, Vector2.zero, size - new Vector2(24f, 12f), ButtonFontSize);
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.text = label;
            return text;
        }

        void Choose(int index)
        {
            if (index == unavailableChoice)
            {
                GameSound.Play(GameSound.UiDeny);
                return;
            }

            var callback = onChoice;
            CloseScreen();
            callback?.Invoke(index);
        }

        void Update()
        {
            for (int i = 0; i < cells.Length; i++)
            {
                int number = i + 1;
                Color color = ArenaGame.FortuneColor(meter.Rules.Judge(number), CellNormal);
                cells[i].color = number == meter.Total ? Color.Lerp(color, Color.white, 0.65f) : color;
            }

            Color flashColor = flash.color;
            flashColor.a = Mathf.Max(0f, flashColor.a - FlashFadePerSecond * Time.unscaledDeltaTime);
            flash.color = flashColor;

            ReadScreenKeys();
        }

        void ReadScreenKeys()
        {
            var keyboard = Keyboard.current;
            if (keyboard == null || onChoice == null) return;

            if (enterPicksFirst && keyboard.enterKey.wasPressedThisFrame) PressKey(0);
            else if (choiceCount >= 1 && keyboard.digit1Key.wasPressedThisFrame) PressKey(0);
            else if (choiceCount >= 2 && keyboard.digit2Key.wasPressedThisFrame) PressKey(1);
            else if (choiceCount >= 3 && keyboard.digit3Key.wasPressedThisFrame) PressKey(2);
            else if (choiceCount >= 4 && keyboard.digit4Key.wasPressedThisFrame) PressKey(3);
            else if (choiceCount >= 5 && keyboard.digit5Key.wasPressedThisFrame) PressKey(4);
        }

        void PressKey(int index)
        {
            GameSound.Play(GameSound.UiClick);
            Choose(index);
        }

        static Image AddFullScreen(Transform parent, Color color)
        {
            var image = AddImage(parent, Vector2.zero, Vector2.zero, color);
            image.rectTransform.anchorMin = Vector2.zero;
            image.rectTransform.anchorMax = Vector2.one;
            return image;
        }

        static Image AddImage(Transform parent, Vector2 position, Vector2 size, Color color)
        {
            var image = new GameObject("Image", typeof(Image)).GetComponent<Image>();
            Place(image.rectTransform, parent, position, size);
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        static Text AddText(Transform parent, Vector2 position, Vector2 size, int fontSize)
        {
            var text = new GameObject("Text", typeof(Text)).GetComponent<Text>();
            Place(text.rectTransform, parent, position, size);
            text.font = Greybox.Font;
            text.fontSize = fontSize;
            text.fontStyle = FontStyle.Bold;
            text.color = Color.white;
            text.alignment = TextAnchor.MiddleCenter;
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            text.raycastTarget = false;

            // Keeps small text readable over bright parts of the painted backdrop.
            var outline = text.gameObject.AddComponent<Outline>();
            outline.effectColor = TextOutline;
            outline.effectDistance = TextOutlineOffset;
            return text;
        }

        static void Place(RectTransform rect, Transform parent, Vector2 position, Vector2 size)
        {
            rect.SetParent(parent, false);
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
        }
    }
}
