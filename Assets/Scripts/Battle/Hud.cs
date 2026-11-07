using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace LuckyNumber
{
    /// <summary>All screen UI: hearts, the number track, banners, and the menu and upgrade screens.</summary>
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
        const float StatusLineY = -242f;
        const float StatusPadding = 40f;
        const float StatusHeight = 34f;
        const float ScoreX = -500f;
        const float ScoreWidth = 240f;
        const int CardFontSize = 16;
        const float BadgeX = 575f;
        const float BadgeY = -268f;
        const float BadgeSize = 92f;
        const float BadgeRing = 8f;
        const float BadgeIconSize = 60f;
        const float BadgePulseSpeed = 7f;
        const float BadgePulse = 0.07f;
        const int BadgeKeyFontSize = 20;
        const float LessonY = 236f;
        const float TrackWidth = 1200f;
        const int CellFontSize = 20;
        const int StatusFontSize = 26;
        const int ButtonFontSize = 26;

        const float MenuLeft = -600f;
        const float MenuTitleY = 268f;
        const float MenuBodyY = 196f;
        const float MenuFirstButtonY = 130f;
        const float MenuButtonStep = 60f;
        const float CompactFirstButtonY = 136f;
        const float CompactButtonStep = 48f;
        const int CompactFontSize = 20;
        const float MenuButtonX = -395f;
        const int MenuTitleSize = 64;
        const int MenuBodyFontSize = 24;
        static readonly Vector2 MenuButtonSize = new Vector2(410f, 52f);
        static readonly Vector2 CompactButtonSize = new Vector2(860f, 42f);
        static readonly Vector2 MenuBodySize = new Vector2(1100f, 60f);
        static readonly Vector2 ListFocusShift = new Vector2(26f, 0f);

        const float PageTitleY = 295f;
        const float PageBodyY = -5f;
        const float PageButtonX = -335f;
        const float PageButtonY = -300f;
        const int PageFontSize = 20;
        const float PageLineSpacing = 0.85f;
        static readonly Vector2 PageBodySize = new Vector2(1080f, 480f);

        const float CardSpacing = 306f;
        const float GridTopY = 118f;
        const float GridBackY = -318f;
        const float TreeTopY = 128f;
        const float TreeHeadY = 212f;
        const float TreeBodyY = 250f;
        const float TreeLineWidth = 4f;
        const int TreeHeadFontSize = 22;
        const int ManyExtras = 4;
        const int ManyExtrasFontSize = 20;
        const float ExtrasWidth = 1220f;
        static readonly Vector2 CardFocusShift = new Vector2(0f, 16f);
        const float OfferCardWidth = 292f;
        const float OfferCardHeight = 290f;
        const float OfferCardSpacing = 304f;
        const float OfferCardY = 30f;
        const float OfferExtraY = -212f;
        const float OfferExtraSpacing = 440f;
        const float OfferTitleY = 296f;
        const float OfferBodyY = 226f;
        static readonly Vector2 OfferExtraSize = new Vector2(420f, 50f);
        static readonly Vector2 SummaryPosition = new Vector2(290f, -65f);
        static readonly Vector2 SummarySize = new Vector2(600f, 430f);
        const int SummaryFontSize = 20;

        const float IntroTextY = 36f;
        const float IntroButtonY = -320f;
        const float IntroLineSpacing = 0.85f;
        const float IntroFadeRate = 1.5f;
        const int IntroFontSize = 21;
        const int IntroSoloFontSize = 26;
        const string IntroSecondSize = "18";
        const string Paragraph = "\n\n";
        const string IntroSecondColor = "#ffffffb8";
        static readonly Vector2 IntroTextSize = new Vector2(1160f, 600f);

        static bool Mirrored => GameSettings.Language == Language.Arabic;

        /// <summary>A horizontal position, swapped to the other side for right-to-left reading.</summary>
        static float Side(float x) => Mirrored ? -x : x;

        static readonly Color CellNormal = new Color(0.16f, 0.15f, 0.22f, 0.9f);
        static readonly Color FlashGold = new Color(1f, 0.82f, 0.25f, 0f);
        static readonly Color Shade = new Color(0.05f, 0.04f, 0.09f, 0.86f);
        static readonly Color UnavailableText = new Color(1f, 1f, 1f, 0.35f);
        static readonly Color TextOutline = new Color(0f, 0f, 0f, 0.8f);
        static readonly Vector2 TextOutlineOffset = new Vector2(1.2f, -1.2f);
        static readonly Color StripColor = new Color(0.05f, 0.04f, 0.09f, 0.65f);
        static readonly Color TargetCell = new Color(0.25f, 0.85f, 0.95f);
        static readonly Color StripSolid = new Color(0.08f, 0.07f, 0.13f);
        static readonly Color BadgeWaiting = new Color(0.6f, 0.6f, 0.66f);
        static readonly Color LineLearned = new Color(1f, 0.78f, 0.2f, 0.9f);
        static readonly Color LineDark = new Color(1f, 1f, 1f, 0.15f);

        readonly List<GameObject> trackObjects = new List<GameObject>();
        readonly List<MenuButton> buttons = new List<MenuButton>();
        readonly Image[] hearts = new Image[MaxHearts];

        Transform root;
        Transform battleHud;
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
        Text coinText;
        Text statusText;
        Text lessonText;
        Text scoreText;
        Image badgeRing;
        Image badgeIcon;
        Transform badge;
        Image statusBack;
        Image scoreBack;
        GameObject screen;
        Text screenTitle;
        Text screenBody;
        CanvasGroup introText;
        Action<int> onChoice;
        HashSet<int> unavailableChoices;
        int focusedChoice;
        int gridColumns;
        int targetNumber;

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

            battleHud = new GameObject("Battle HUD", typeof(RectTransform)).transform;
            Place((RectTransform)battleHud, root, Vector2.zero, Vector2.zero);

            // Keeps the text readable over a busy painted backdrop.
            AddImage(battleHud, new Vector2(0f, (ReferenceHeight - TopStripHeight) / 2f), new Vector2(ReferenceWidth, TopStripHeight), StripColor);
            AddImage(battleHud, new Vector2(0f, (BottomStripHeight - ReferenceHeight) / 2f), new Vector2(ReferenceWidth, BottomStripHeight), StripColor);

            for (int i = 0; i < MaxHearts; i++)
            {
                var position = new Vector2(-610f + i * (HeartSize + 3f), 338f);
                hearts[i] = AddImage(battleHud, position, new Vector2(HeartSize, HeartSize * 10f / 11f), Color.white);
            }

            roomText = AddText(battleHud, new Vector2(320f, 334f), new Vector2(600f, 40f), StatusFontSize);
            roomText.alignment = TextAnchor.MiddleRight;
            rulesText = AddText(battleHud, new Vector2(0f, RulesLineY), new Vector2(1100f, 34f), StatusFontSize);
            bannerText = AddText(battleHud, new Vector2(0f, 120f), new Vector2(1100f, 180f), 40);
            coinText = AddText(battleHud, new Vector2(-500f, RulesLineY), new Vector2(240f, 34f), StatusFontSize);
            coinText.alignment = TextAnchor.MiddleLeft;
            statusBack = AddImage(battleHud, new Vector2(0f, StatusLineY), new Vector2(0f, StatusHeight), Shade);
            statusText = AddText(battleHud, new Vector2(0f, StatusLineY), new Vector2(1100f, StatusHeight), StatusFontSize);
            lessonText = AddText(battleHud, new Vector2(0f, LessonY), new Vector2(1100f, 40f), StatusFontSize);
            lessonText.color = ArenaGame.Gold;
            BuildBadge();
            scoreBack = AddImage(battleHud, new Vector2(ScoreX, StatusLineY), new Vector2(ScoreWidth, StatusHeight), Shade);
            scoreBack.enabled = false;
            scoreText = AddText(battleHud, new Vector2(ScoreX, StatusLineY), new Vector2(ScoreWidth, StatusHeight), StatusFontSize);
            scoreText.alignment = TextAnchor.MiddleLeft;

            bossBar = new GameObject("Boss Bar", typeof(RectTransform));
            Place((RectTransform)bossBar.transform, battleHud, new Vector2(0f, 300f), new Vector2(600f, 26f));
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
            rulesText.text = Loc.F("hud.rules", rules.LuckyText, rules.CursedText, meter.BustLimit);

            foreach (var old in trackObjects) Destroy(old);
            trackObjects.Clear();

            cells = new Image[meter.BustLimit];
            float step = Mathf.Min(CellSize + CellSpacing, TrackWidth / cells.Length);
            float size = step - CellSpacing;
            int fontSize = Mathf.RoundToInt(CellFontSize * size / CellSize);
            float startX = -step * (cells.Length - 1) / 2f;

            for (int i = 0; i < cells.Length; i++)
            {
                var position = new Vector2(startX + step * i, TrackY);
                cells[i] = AddImage(battleHud, position, new Vector2(size, size), CellNormal);
                AddText(cells[i].transform, Vector2.zero, new Vector2(size, size), fontSize).text = (i + 1).ToString();
                trackObjects.Add(cells[i].gameObject);
            }
        }

        /// <summary>The signature move: a big picture in a ring that fills as it charges.</summary>
        void BuildBadge()
        {
            var holder = new GameObject("Signature Badge", typeof(RectTransform));
            badge = holder.transform;
            Place((RectTransform)badge, battleHud, new Vector2(BadgeX, BadgeY), Vector2.zero);

            AddImage(badge, Vector2.zero, Vector2.one * BadgeSize, CellNormal).sprite = Greybox.Circle;

            badgeRing = AddImage(badge, Vector2.zero, Vector2.one * BadgeSize, ArenaGame.Gold);
            badgeRing.sprite = Greybox.Circle;
            badgeRing.type = Image.Type.Filled;
            badgeRing.fillMethod = Image.FillMethod.Radial360;
            badgeRing.fillOrigin = (int)Image.Origin360.Top;

            AddImage(badge, Vector2.zero, Vector2.one * (BadgeSize - BadgeRing * 2f), StripSolid).sprite = Greybox.Circle;
            badgeIcon = AddImage(badge, Vector2.zero, Vector2.one * BadgeIconSize, Color.white);
            AddText(badge, new Vector2(0f, -BadgeSize / 2f + 2f), new Vector2(40f, 24f), BadgeKeyFontSize).text = "Q";
        }

        public void SetSignature(Sprite icon, float charge)
        {
            bool ready = charge >= 1f;
            badgeIcon.sprite = icon;
            badgeIcon.color = ready ? Color.white : BadgeWaiting;
            badgeRing.fillAmount = charge;
            float pulse = ready ? 1f + BadgePulse * Mathf.Sin(Time.unscaledTime * BadgePulseSpeed) : 1f;
            badge.localScale = Vector3.one * pulse;
        }

        /// <summary>One line about an enemy the player has not met yet.</summary>
        public void ShowLesson(string message)
        {
            lessonText.text = message;
        }

        /// <summary>Hides the fight's interface while the menus are up.</summary>
        public void SetBattleHud(bool visible)
        {
            battleHud.gameObject.SetActive(visible);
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

        /// <summary>Shows the run's coins, or hides them with a negative number.</summary>
        public void SetCoins(int coins)
        {
            coinText.text = coins < 0 ? "" : Loc.F("hud.coins", coins);
        }

        /// <summary>A line about the level's rule, above the track.</summary>
        public void SetStatus(string message)
        {
            if (statusText.text == message) return;

            statusText.text = message;
            statusBack.enabled = message.Length > 0;
            statusBack.rectTransform.sizeDelta = new Vector2(statusText.preferredWidth + StatusPadding, StatusHeight);
        }

        public void SetScore(string message)
        {
            scoreText.text = message;
            scoreBack.enabled = message.Length > 0;
        }

        /// <summary>Picks a number out on the track, or none with 0.</summary>
        public void SetTarget(int number)
        {
            targetNumber = number;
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
            AddListButton(new Vector2(0f, -190f), new Vector2(280f, 64f), buttonLabel, 0);
            FocusChoice(0, false);
        }

        /// <summary>The left-hand column of sliding buttons. Enter picks the focused one.</summary>
        /// <param name="unavailable">Buttons shown greyed out and refused, or null.</param>
        /// <param name="startFocus">The button that starts focused.</param>
        /// <param name="compact">Wide, short rows for a long list of long labels.</param>
        public void ShowMenu(string title, string body, IReadOnlyList<string> labels, Action<int> onPick,
            HashSet<int> unavailable = null, int startFocus = 0, bool compact = false)
        {
            OpenScreen(title, body);
            screenTitle.alignment = TextAnchor.MiddleLeft;
            screenTitle.fontSize = MenuTitleSize;
            screenTitle.rectTransform.anchoredPosition = new Vector2(Side(MenuLeft + screenTitle.rectTransform.sizeDelta.x / 2f), MenuTitleY);
            screenBody.alignment = TextAnchor.MiddleLeft;
            screenBody.rectTransform.anchoredPosition = new Vector2(Side(MenuLeft + MenuBodySize.x / 2f), MenuBodyY);
            screenBody.rectTransform.sizeDelta = MenuBodySize;
            screenBody.fontSize = MenuBodyFontSize;
            screenBody.fontStyle = FontStyle.Normal;

            onChoice = onPick;
            unavailableChoices = unavailable;

            Vector2 size = compact ? CompactButtonSize : MenuButtonSize;
            float firstY = compact ? CompactFirstButtonY : MenuFirstButtonY;
            float step = compact ? CompactButtonStep : MenuButtonStep;
            float x = MenuLeft + size.x / 2f;

            for (int i = 0; i < labels.Count; i++)
            {
                Text text = AddListButton(new Vector2(x, firstY - step * i), size, labels[i], i);
                if (compact) text.fontSize = CompactFontSize;
                if (IsUnavailable(i)) text.color = UnavailableText;
            }

            FocusChoice(IsUnavailable(startFocus) ? startFocus + 1 : startFocus, false);
        }

        /// <summary>A menu with the run's results beside it.</summary>
        public void ShowSummary(string title, string body, string details, IReadOnlyList<string> labels, Action<int> onPick)
        {
            ShowMenu(title, body, labels, onPick);

            Text text = AddText(screen.transform, new Vector2(Side(SummaryPosition.x), SummaryPosition.y), SummarySize, SummaryFontSize);
            text.alignment = TextAnchor.UpperLeft;
            text.fontStyle = FontStyle.Normal;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.text = details;
        }

        bool IsUnavailable(int index) => unavailableChoices != null && unavailableChoices.Contains(index);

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
            AddListButton(new Vector2(PageButtonX, PageButtonY), MenuButtonSize, Loc.T("menu.back"), 0);
            FocusChoice(0, false);
        }

        /// <summary>Cards in rows, with a way back as the last choice.</summary>
        /// <param name="unavailable">Cards shown greyed out and refused, or null.</param>
        /// <param name="backdrops">A picture behind each card, or null.</param>
        public void ShowGrid(string title, IReadOnlyList<string> cards, int columns, Vector2 cardSize, float rowStep,
            Action<int> onPick, HashSet<int> unavailable = null, int startFocus = 0, IReadOnlyList<Sprite> backdrops = null)
        {
            OpenScreen(title, "");
            screenTitle.rectTransform.anchoredPosition = new Vector2(0f, OfferTitleY);
            BuildGrid(cards, columns, cardSize, rowStep, GridTopY, onPick, unavailable, startFocus, backdrops);
        }

        /// <summary>The talent tree: a grid whose columns are branches, joined top to bottom.</summary>
        /// <param name="heads">A heading for each branch.</param>
        /// <param name="learned">For each card, whether it has been learned.</param>
        public void ShowTree(string title, string body, IReadOnlyList<string> heads, IReadOnlyList<string> cards, IReadOnlyList<bool> learned,
            int columns, Vector2 cardSize, float rowStep, Action<int> onPick, HashSet<int> unavailable, int startFocus)
        {
            OpenScreen(title, body);
            screenTitle.rectTransform.anchoredPosition = new Vector2(0f, OfferTitleY);
            screenBody.rectTransform.anchoredPosition = new Vector2(0f, TreeBodyY);
            screenBody.rectTransform.sizeDelta = MenuBodySize;
            screenBody.fontSize = MenuBodyFontSize;
            screenBody.fontStyle = FontStyle.Normal;

            float startX = -CardSpacing * (columns - 1) / 2f;
            for (int i = 0; i < heads.Count; i++)
            {
                Text head = AddText(screen.transform, new Vector2(Side(startX + CardSpacing * i), TreeHeadY), new Vector2(cardSize.x, 30f), TreeHeadFontSize);
                head.color = ArenaGame.Gold;
                head.text = heads[i];
            }

            for (int i = columns; i < cards.Count; i++)
            {
                int row = i / columns;
                float x = Side(startX + CardSpacing * (i % columns));
                float y = TreeTopY - rowStep * (row - 0.5f);
                AddImage(screen.transform, new Vector2(x, y), new Vector2(TreeLineWidth, rowStep - cardSize.y), learned[i - columns] ? LineLearned : LineDark);
            }

            BuildGrid(cards, columns, cardSize, rowStep, TreeTopY, onPick, unavailable, startFocus, null);
        }

        void BuildGrid(IReadOnlyList<string> cards, int columns, Vector2 cardSize, float rowStep, float topY,
            Action<int> onPick, HashSet<int> unavailable, int startFocus, IReadOnlyList<Sprite> backdrops)
        {
            onChoice = onPick;
            unavailableChoices = unavailable;
            gridColumns = columns;

            for (int i = 0; i < cards.Count; i++)
            {
                int row = i / columns;
                int inRow = Mathf.Min(columns, cards.Count - row * columns);
                float startX = -CardSpacing * (inRow - 1) / 2f;
                var position = new Vector2(startX + CardSpacing * (i % columns), topY - rowStep * row);
                Text text = AddCardButton(position, cardSize, cards[i], i, backdrops?[i]);
                if (IsUnavailable(i)) text.color = UnavailableText;
            }

            AddListButton(new Vector2(PageButtonX, GridBackY), MenuButtonSize, Loc.T("menu.back"), cards.Count);
            FocusChoice(startFocus, false);
        }

        /// <summary>A row of cards to pick from, with any other options as buttons underneath.</summary>
        /// <param name="extras">Labels for the buttons, numbered after the cards, or null.</param>
        public void ShowCards(string title, string body, IReadOnlyList<string> cards, IReadOnlyList<string> extras, Action<int> onPick)
        {
            OpenScreen(title, body);
            screenTitle.rectTransform.anchoredPosition = new Vector2(0f, OfferTitleY);
            screenBody.rectTransform.anchoredPosition = new Vector2(0f, OfferBodyY);
            screenBody.rectTransform.sizeDelta = MenuBodySize;
            screenBody.fontSize = MenuBodyFontSize;
            screenBody.fontStyle = FontStyle.Normal;
            onChoice = onPick;

            float startX = -OfferCardSpacing * (cards.Count - 1) / 2f;
            for (int i = 0; i < cards.Count; i++)
                AddCardButton(new Vector2(startX + OfferCardSpacing * i, OfferCardY), new Vector2(OfferCardWidth, OfferCardHeight), cards[i], i);

            int extraCount = extras?.Count ?? 0;
            float spacing = extraCount == 0 ? 0f : Mathf.Min(OfferExtraSpacing, ExtrasWidth / extraCount);
            var extraSize = new Vector2(Mathf.Min(OfferExtraSize.x, spacing - 16f), OfferExtraSize.y);
            float extraStartX = -spacing * (extraCount - 1) / 2f;
            for (int i = 0; i < extraCount; i++)
            {
                var position = new Vector2(extraStartX + spacing * i, OfferExtraY);
                Text text = AddButton(position, extraSize, extras[i], cards.Count + i, ListFocusShift, false);
                text.alignment = TextAnchor.MiddleLeft;
                if (extraCount >= ManyExtras) text.fontSize = ManyExtrasFontSize;
            }

            FocusChoice(0, false);
        }

        /// <summary>White on black: the level's language, then the player's, or just one if they match.</summary>
        public void ShowIntro(string first, string second, Action onContinue)
        {
            CloseScreen();
            screen = AddFullScreen(root, Color.black).gameObject;
            screen.GetComponent<Image>().raycastTarget = true;

            var words = new GameObject("Words", typeof(RectTransform), typeof(CanvasGroup)).GetComponent<RectTransform>();
            Place(words, screen.transform, Vector2.zero, Vector2.zero);
            introText = words.GetComponent<CanvasGroup>();
            introText.alpha = 0f;

            // One text box, so the two languages flow on from each other at any length.
            string body = second == null ? first : first + Paragraph + $"<size={IntroSecondSize}><color={IntroSecondColor}>{second}</color></size>";
            Text text = AddText(words, new Vector2(0f, IntroTextY), IntroTextSize, second == null ? IntroSoloFontSize : IntroFontSize);
            text.fontStyle = FontStyle.Normal;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.lineSpacing = IntroLineSpacing;
            text.text = body;

            onChoice = _ => onContinue();
            AddListButton(new Vector2(0f, IntroButtonY), MenuButtonSize, Loc.T("menu.next"), 0);
            FocusChoice(0, false);
            screen.transform.SetAsLastSibling();
        }

        public void CloseScreen()
        {
            if (screen != null) Destroy(screen);
            screen = null;
            introText = null;
            onChoice = null;
            unavailableChoices = null;
            focusedChoice = 0;
            gridColumns = 0;
            buttons.Clear();
        }

        void OpenScreen(string title, string body)
        {
            CloseScreen();
            screen = AddFullScreen(root, Shade).gameObject;
            screen.GetComponent<Image>().raycastTarget = true;
            screenTitle = AddText(screen.transform, new Vector2(0f, 270f), new Vector2(1100f, 90f), 54);
            screenTitle.text = title;
            screenBody = AddText(screen.transform, new Vector2(0f, 40f), new Vector2(1000f, 240f), 26);
            screenBody.horizontalOverflow = HorizontalWrapMode.Wrap;
            screenBody.text = body;
            screen.transform.SetAsLastSibling();
        }

        Text AddListButton(Vector2 position, Vector2 size, string label, int index)
        {
            Text text = AddButton(position, size, label, index, ListFocusShift, true);
            text.alignment = TextAnchor.MiddleLeft;
            return text;
        }

        Text AddCardButton(Vector2 position, Vector2 size, string label, int index, Sprite backdrop = null)
        {
            Text text = AddButton(position, size, label, index, CardFocusShift, false, backdrop);
            text.fontStyle = FontStyle.Normal;
            text.supportRichText = true;
            text.alignment = TextAnchor.UpperLeft;
            text.fontSize = CardFontSize;
            return text;
        }

        Text AddButton(Vector2 position, Vector2 size, string label, int index, Vector2 focusShift, bool drawStrand, Sprite backdrop = null)
        {
            var image = AddImage(screen.transform, new Vector2(Side(position.x), position.y), size, Color.white);
            image.raycastTarget = true;

            var text = AddText(image.transform, Vector2.zero, size - new Vector2(44f, 24f), ButtonFontSize);
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.text = label;

            var button = image.gameObject.AddComponent<MenuButton>();
            button.Build(new Vector2(Side(position.x), position.y), size, text, focusShift, buttons.Count, drawStrand, Mirrored, backdrop);
            button.Hovered = () => FocusChoice(index, true);
            button.Clicked = () => PressChoice(index);
            buttons.Add(button);
            return text;
        }

        void FocusChoice(int index, bool withSound)
        {
            if (withSound && index != focusedChoice) GameSound.Play(GameSound.UiHover);

            focusedChoice = index;
            for (int i = 0; i < buttons.Count; i++) buttons[i].Focused = i == index;
        }

        void PressChoice(int index)
        {
            GameSound.Play(GameSound.UiClick);
            Choose(index);
        }

        void Choose(int index)
        {
            if (IsUnavailable(index))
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
                Color color = number == targetNumber ? TargetCell : ArenaGame.FortuneColor(meter.Rules.Judge(number), CellNormal);
                cells[i].color = number == meter.Total ? Color.Lerp(color, Color.white, 0.65f) : color;
            }

            Color flashColor = flash.color;
            flashColor.a = Mathf.Max(0f, flashColor.a - FlashFadePerSecond * Time.unscaledDeltaTime);
            flash.color = flashColor;

            if (introText != null) introText.alpha = Mathf.Min(1f, introText.alpha + IntroFadeRate * Time.unscaledDeltaTime);

            ReadScreenKeys();
        }

        void ReadScreenKeys()
        {
            var keyboard = Keyboard.current;
            if (keyboard == null || onChoice == null) return;

            if (keyboard.enterKey.wasPressedThisFrame || keyboard.spaceKey.wasPressedThisFrame)
            {
                PressChoice(focusedChoice);
                return;
            }

            bool down = keyboard.sKey.wasPressedThisFrame || keyboard.downArrowKey.wasPressedThisFrame;
            bool up = keyboard.wKey.wasPressedThisFrame || keyboard.upArrowKey.wasPressedThisFrame;
            bool right = keyboard.dKey.wasPressedThisFrame || keyboard.rightArrowKey.wasPressedThisFrame;
            bool left = keyboard.aKey.wasPressedThisFrame || keyboard.leftArrowKey.wasPressedThisFrame;
            int rowStep = gridColumns > 0 ? gridColumns : 1;

            if (down) MoveFocus(rowStep);
            else if (up) MoveFocus(-rowStep);
            else if (right) MoveFocus(Mirrored ? -1 : 1);
            else if (left) MoveFocus(Mirrored ? 1 : -1);

            Key[] digits = { Key.Digit1, Key.Digit2, Key.Digit3, Key.Digit4, Key.Digit5, Key.Digit6, Key.Digit7, Key.Digit8, Key.Digit9 };
            for (int i = 0; i < digits.Length && i < buttons.Count; i++)
            {
                if (keyboard[digits[i]].wasPressedThisFrame)
                {
                    PressChoice(i);
                    return;
                }
            }
        }

        void MoveFocus(int step)
        {
            if (buttons.Count == 0) return;

            int count = buttons.Count;
            int direction = step > 0 ? 1 : -1;
            int index = ((focusedChoice + step) % count + count) % count;
            for (int i = 0; i < count && IsUnavailable(index); i++) index = (index + direction + count) % count;
            FocusChoice(index, true);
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
            Text text = new GameObject("Text", typeof(GameText)).GetComponent<Text>();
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
