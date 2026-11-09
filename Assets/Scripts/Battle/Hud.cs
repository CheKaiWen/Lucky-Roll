using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace LuckyNumber
{
    /// <summary>All screen UI: hearts, the number track, banners, and the menu and upgrade screens.</summary>
    public partial class Hud : MonoBehaviour
    {
        const float ReferenceWidth = 1280f;
        const float ReferenceHeight = 720f;
        const float CornerShare = 0.03f;
        const float MinimumScale = 0.1f;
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

        const float PageButtonX = -335f;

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

        const float IntroButtonY = -320f;
        const float IntroFadeRate = 1.5f;
        const int IntroSwitchFontSize = 22;
        const int IntroSwitchChoice = 1;
        const string IntroCurrentColor = "#e08a00";
        static readonly Vector2 IntroSwitchSize = new Vector2(330f, 48f);
        static readonly Vector2 IntroSwitchPosition = new Vector2(433f, 322f);

        const float StoryWidth = 1060f;
        const float StoryNumberY = 304f;
        const float StoryNameY = 256f;
        const float StoryRuleLineY = 208f;
        const float StoryBodyTop = 190f;
        const float StoryPanelBottom = -278f;
        const float StoryPanelPadding = 14f;
        const float StoryPanelGap = 14f;
        const float StoryNumbersHeight = 40f;
        const float StoryParagraphGap = 16f;
        const float StoryBarX = 552f;
        const float StoryBarWidth = 5f;
        const float StoryThumbMinimum = 40f;
        const float StoryWheelStep = 80f;
        const float StoryKeySpeed = 480f;
        const float StoryScrollRate = 16f;
        const int StoryNumberFont = 22;
        const int StoryNameFont = 46;
        const int StoryBodyFont = 30;
        const int StoryNumbersFont = 28;
        const int StoryRuleFont = 23;
        static readonly Vector2 StoryRuleLineSize = new Vector2(220f, 2f);
        static readonly Color StoryPanelColor = new Color(0.1f, 0.09f, 0.15f, 1f);
        static readonly Color StoryBarColor = new Color(1f, 1f, 1f, 0.14f);
        static readonly Color StoryRuleColor = new Color(1f, 1f, 1f, 0.82f);

        const int NoChoice = -1;
        const float ZoomSeconds = 0.6f;
        const float ZoomBlackoutStart = 0.6f;
        const float ZoomOvershoot = 1.25f;
        const float CurtainSeconds = 0.2f;

        static bool Mirrored => GameSettings.Language == Language.Arabic;

        /// <summary>A horizontal position, swapped to the other side for right-to-left reading.</summary>
        static float Side(float x) => Mirrored ? -x : x;

        const float HandX = 360f;
        const float HandStep = 52f;
        const float HandY = -286f;
        const float HandLift = 6f;
        const float HandDieSize = 40f;
        const float HandFrameSize = 48f;
        const float PreviewPulseSpeed = 8f;
        const float PreviewLight = 0.55f;
        static readonly Color HandResting = new Color(1f, 1f, 1f, 0.55f);
        static readonly Color PreviewBust = new Color(1f, 0.25f, 0.3f);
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
        CanvasScaler scaler;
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
        GameObject storyPage;
        RectTransform scrollContent;
        RectTransform scrollThumb;
        float scrollRest;
        float scrollOverflow;
        float scrollTravel;
        float scrollPosition;
        float scrollTarget;
        Action<int> onChoice;
        HashSet<int> unavailableChoices;
        int focusedChoice;
        int gridColumns;
        int targetNumber;
        readonly Image[] handDice = new Image[LuckMeter.HandSize];
        Image handFrame;
        int stayOpenChoice = NoChoice;
        bool zoomIntoCards;

        public void Init(LuckMeter meter)
        {
            this.meter = meter;

            var canvasObject = new GameObject("Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasObject.transform.SetParent(transform, false);
            var canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.pixelPerfect = true;

            scaler = canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ConstantPixelSize;
            FitToScreen();

            var eventSystem = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
            eventSystem.transform.SetParent(transform, false);

            root = canvasObject.transform;

            flash = AddFullScreen(root, FlashGold);

            battleHud = new GameObject("Battle HUD", typeof(RectTransform)).transform;
            Place((RectTransform)battleHud, root, Vector2.zero, Vector2.zero);
            StretchAcross((RectTransform)battleHud);

            // Keeps the text readable over a busy painted backdrop.
            AddStrip(new Vector2(0f, (ReferenceHeight - TopStripHeight) / 2f), TopStripHeight);
            AddStrip(new Vector2(0f, (BottomStripHeight - ReferenceHeight) / 2f), BottomStripHeight);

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
            BuildHand();
            BuildTouch();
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

        /// <summary>
        /// Scales the whole 1280 by 720 layout so it fits inside the part of the screen that is safe to
        /// draw on: clear of notches, punch-hole cameras and the home bar, which Screen.safeArea reports,
        /// and on phones a little in from the rounded corners too. The space is kept even on both sides,
        /// so everything placed from the middle stays inside however lopsided the screen is.
        /// </summary>
        void FitToScreen()
        {
            if (scaler == null || Screen.width <= 0 || Screen.height <= 0) return;

            Rect safe = SafeAreaOverride ?? Screen.safeArea;
            bool phone = Application.isMobilePlatform || Touch.Active;
            float scale = FitScale(Screen.width, Screen.height, safe, phone ? CornerShare : 0f);
            if (!Mathf.Approximately(scaler.scaleFactor, scale)) scaler.scaleFactor = scale;
        }

        /// <summary>Set by tests to stand in for a phone's safe area.</summary>
        public static Rect? SafeAreaOverride { get; set; }

        /// <summary>The largest scale at which the layout fits inside the safe area, kept centred on the screen.</summary>
        /// <param name="cornerShare">A margin for rounded corners, as a share of the screen's shorter side.</param>
        public static float FitScale(float width, float height, Rect safe, float cornerShare)
        {
            float corner = cornerShare * Mathf.Min(width, height);
            float sides = Mathf.Max(corner, Mathf.Max(safe.xMin, width - safe.xMax));
            float ends = Mathf.Max(corner, Mathf.Max(safe.yMin, height - safe.yMax));
            float scale = Mathf.Min((width - sides * 2f) / ReferenceWidth, (height - ends * 2f) / ReferenceHeight);
            return Mathf.Max(scale, MinimumScale);
        }

        /// <summary>A dark band across the whole width of the screen, however wide it is.</summary>
        void AddStrip(Vector2 position, float height)
        {
            Image strip = AddImage(battleHud, position, new Vector2(0f, height), StripColor);
            strip.name = "Strip";
            strip.rectTransform.anchorMin = new Vector2(0f, 0.5f);
            strip.rectTransform.anchorMax = new Vector2(1f, 0.5f);
            strip.rectTransform.sizeDelta = new Vector2(0f, height);
            strip.rectTransform.anchoredPosition = position;
        }

        static void StretchAcross(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }

        /// <summary>The three dice in hand, face up, with a frame round the one the next throw uses.</summary>
        void BuildHand()
        {
            handFrame = AddImage(battleHud, Vector2.zero, Vector2.one * HandFrameSize, ArenaGame.Gold);
            for (int i = 0; i < handDice.Length; i++)
                handDice[i] = AddImage(battleHud, new Vector2(Side(HandX + HandStep * i), HandY), Vector2.one * HandDieSize, Color.white);
        }

        void UpdateHand()
        {
            for (int i = 0; i < handDice.Length; i++)
            {
                bool chosen = i == meter.Selected;
                handDice[i].sprite = Art.Get("ui/die_" + meter.HandFace(i));
                handDice[i].color = chosen ? Color.white : HandResting;
                handDice[i].rectTransform.anchoredPosition = new Vector2(Side(HandX + HandStep * i), HandY + (chosen ? HandLift : 0f));
            }
            handFrame.rectTransform.anchoredPosition = handDice[meter.Selected].rectTransform.anchoredPosition;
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
            zoomIntoCards = backdrops != null;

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

        /// <summary>
        /// The level's story, white on black, in one language at a time. It opens in the player's own
        /// language so nothing unreadable appears unexplained, and a corner button offers the narrator's.
        /// </summary>
        /// <param name="mine">The story in the player's language.</param>
        /// <param name="narrators">The story in the level's language, or null when there is nothing to switch to.</param>
        /// <param name="myName">The player's language, named in the player's language.</param>
        /// <param name="narratorName">The level's language, named in the player's language.</param>
        public void ShowIntro(StoryPage mine, StoryPage narrators, string myName, string narratorName, Action onContinue)
        {
            CloseScreen();
            screen = AddFullScreen(root, Color.black).gameObject;
            screen.GetComponent<Image>().raycastTarget = true;

            var words = new GameObject("Words", typeof(RectTransform), typeof(CanvasGroup)).GetComponent<RectTransform>();
            Place(words, screen.transform, Vector2.zero, Vector2.zero);
            introText = words.GetComponent<CanvasGroup>();

            AddListButton(new Vector2(0f, IntroButtonY), MenuButtonSize, Loc.T("menu.next"), 0);

            Text languages = null;
            if (narrators != null)
            {
                languages = AddButton(IntroSwitchPosition, IntroSwitchSize, "", IntroSwitchChoice, ListFocusShift, false);
                languages.fontSize = IntroSwitchFontSize;
                stayOpenChoice = IntroSwitchChoice;
            }

            bool showingMine = true;

            void ShowLanguage()
            {
                LayOutStory(words, showingMine ? mine : narrators);
                introText.alpha = 0f;
                if (languages != null) languages.text = $"{MarkCurrent(narratorName, !showingMine)} / {MarkCurrent(myName, showingMine)}";
            }

            ShowLanguage();

            onChoice = index =>
            {
                if (index != IntroSwitchChoice)
                {
                    onContinue();
                    return;
                }

                showingMine = !showingMine;
                ShowLanguage();
                FocusChoice(0, false);
            };

            FocusChoice(0, false);
            screen.transform.SetAsLastSibling();
        }

        /// <summary>
        /// The heading and the rules stay put, and the story fills the space between them. A story
        /// too long for that space scrolls, so the type never has to shrink to fit.
        /// </summary>
        void LayOutStory(Transform parent, StoryPage page)
        {
            if (storyPage != null) Destroy(storyPage);
            storyPage = new GameObject("Page", typeof(RectTransform));
            Transform holder = storyPage.transform;
            Place((RectTransform)holder, parent, Vector2.zero, Vector2.zero);

            Text number = AddText(holder, new Vector2(0f, StoryNumberY), new Vector2(StoryWidth / 2f, 30f), StoryNumberFont);
            number.color = ArenaGame.Gold;
            number.text = page.Number;
            Text name = AddText(holder, new Vector2(0f, StoryNameY), new Vector2(StoryWidth, 60f), StoryNameFont);
            name.text = page.Name;
            AddImage(holder, new Vector2(0f, StoryRuleLineY), StoryRuleLineSize, ArenaGame.Gold);

            float panelTop = AddRulesPanel(holder, page);
            AddStoryBody(holder, page, StoryBodyTop, panelTop + StoryPanelGap);
        }

        /// <summary>Returns where the top of the panel ended up, which depends on the rule's length.</summary>
        float AddRulesPanel(Transform holder, StoryPage page)
        {
            Image panel = AddImage(holder, Vector2.zero, Vector2.zero, StoryPanelColor);

            float innerWidth = StoryWidth - StoryPanelPadding * 2f;
            Text rule = AddText(panel.transform, Vector2.zero, new Vector2(innerWidth, 0f), StoryRuleFont);
            rule.fontStyle = FontStyle.Normal;
            rule.horizontalOverflow = HorizontalWrapMode.Wrap;
            rule.alignment = TextAnchor.UpperLeft;
            rule.color = StoryRuleColor;
            rule.text = page.Rule;

            float ruleHeight = rule.preferredHeight;
            float height = StoryPanelPadding * 2f + StoryNumbersHeight + ruleHeight;
            float top = StoryPanelBottom + height;
            panel.rectTransform.anchoredPosition = new Vector2(0f, StoryPanelBottom + height / 2f);
            panel.rectTransform.sizeDelta = new Vector2(StoryWidth, height);

            rule.rectTransform.sizeDelta = new Vector2(innerWidth, ruleHeight);
            rule.rectTransform.anchoredPosition = new Vector2(0f, StoryPanelPadding - height / 2f + ruleHeight / 2f);

            Text numbers = AddText(panel.transform, new Vector2(0f, height / 2f - StoryPanelPadding - StoryNumbersHeight / 2f),
                new Vector2(innerWidth, StoryNumbersHeight), StoryNumbersFont);
            numbers.fontStyle = FontStyle.Normal;
            numbers.text = page.Numbers;

            AddImage(holder, new Vector2(0f, top), new Vector2(StoryWidth, StoryRuleLineSize.y), ArenaGame.Gold);
            return top;
        }

        void AddStoryBody(Transform holder, StoryPage page, float top, float bottom)
        {
            BeginScroll(holder, top, bottom);

            float height = 0f;
            foreach (string paragraph in page.Paragraphs)
            {
                Text text = AddText(scrollContent, Vector2.zero, new Vector2(StoryWidth, 0f), StoryBodyFont);
                text.fontStyle = FontStyle.Normal;
                text.horizontalOverflow = HorizontalWrapMode.Wrap;
                text.alignment = TextAnchor.UpperLeft;
                text.text = paragraph;

                float paragraphHeight = text.preferredHeight;
                HangFromTop(text.rectTransform, scrollContent);
                text.rectTransform.anchoredPosition = new Vector2(0f, -height);
                text.rectTransform.sizeDelta = new Vector2(StoryWidth, paragraphHeight);
                height += paragraphHeight + StoryParagraphGap;
            }

            EndScroll(holder, top, bottom, height - StoryParagraphGap);
        }

        /// <summary>A clipped area between two heights, with scrollContent ready to fill from the top.</summary>
        void BeginScroll(Transform holder, float top, float bottom)
        {
            var view = new GameObject("View", typeof(RectTransform), typeof(RectMask2D)).GetComponent<RectTransform>();
            Place(view, holder, new Vector2(0f, (top + bottom) / 2f), new Vector2(StoryWidth, top - bottom));

            scrollContent = new GameObject("Content", typeof(RectTransform)).GetComponent<RectTransform>();
            HangFromTop(scrollContent, view);
        }

        void EndScroll(Transform holder, float top, float bottom, float height)
        {
            float viewHeight = top - bottom;

            // Anything short sits in the middle of the space instead of leaving a gap at the bottom.
            scrollRest = -Mathf.Max(0f, (viewHeight - height) / 2f);
            scrollOverflow = Mathf.Max(0f, height - viewHeight);
            scrollPosition = 0f;
            scrollTarget = 0f;
            scrollThumb = null;
            if (scrollOverflow > 0f) AddScrollBar(holder, (top + bottom) / 2f, viewHeight, height);
            PlaceScroll();
        }

        void AddScrollBar(Transform holder, float middle, float viewHeight, float contentHeight)
        {
            Image bar = AddImage(holder, new Vector2(Side(StoryBarX), middle), new Vector2(StoryBarWidth, viewHeight), StoryBarColor);
            float thumbHeight = Mathf.Max(StoryThumbMinimum, viewHeight * viewHeight / contentHeight);
            scrollThumb = AddImage(bar.transform, Vector2.zero, new Vector2(StoryBarWidth, thumbHeight), ArenaGame.Gold).rectTransform;
            scrollThumb.anchorMin = scrollThumb.anchorMax = new Vector2(0.5f, 1f);
            scrollThumb.pivot = new Vector2(0.5f, 1f);
            scrollTravel = viewHeight - thumbHeight;
        }

        static void HangFromTop(RectTransform rect, Transform parent)
        {
            rect.SetParent(parent, false);
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 1f);
            rect.pivot = new Vector2(0.5f, 1f);
            rect.anchoredPosition = Vector2.zero;
            rect.sizeDelta = new Vector2(StoryWidth, 0f);
        }

        void PlaceScroll()
        {
            scrollContent.anchoredPosition = new Vector2(0f, scrollRest + scrollPosition);
            if (scrollThumb != null) scrollThumb.anchoredPosition = new Vector2(0f, -scrollTravel * scrollPosition / scrollOverflow);
        }

        /// <summary>Takes the wheel anywhere on the page, or the movement keys, which have no other use while it scrolls.</summary>
        void UpdateScroll()
        {
            if (scrollContent == null || scrollOverflow <= 0f) return;

            float wheel = Mouse.current != null ? Mathf.Clamp(Mouse.current.scroll.ReadValue().y, -1f, 1f) : 0f;
            var keyboard = Keyboard.current;
            float held = 0f;
            if (keyboard != null)
            {
                if (keyboard.sKey.isPressed || keyboard.downArrowKey.isPressed) held += 1f;
                if (keyboard.wKey.isPressed || keyboard.upArrowKey.isPressed) held -= 1f;
            }

            float deltaTime = Time.unscaledDeltaTime;
            scrollTarget = Mathf.Clamp(scrollTarget - wheel * StoryWheelStep + held * StoryKeySpeed * deltaTime + TouchScroll(),
                0f, scrollOverflow);
            scrollPosition = Mathf.Lerp(scrollPosition, scrollTarget, 1f - Mathf.Exp(-StoryScrollRate * deltaTime));
            PlaceScroll();
        }

        static string MarkCurrent(string language, bool current)
        {
            return current ? $"<color={IntroCurrentColor}>{language}</color>" : language;
        }

        public void CloseScreen()
        {
            if (screen != null) Destroy(screen);
            screen = null;
            introText = null;
            storyPage = null;
            scrollContent = null;
            scrollThumb = null;
            scrollOverflow = 0f;
            onChoice = null;
            unavailableChoices = null;
            focusedChoice = 0;
            gridColumns = 0;
            stayOpenChoice = NoChoice;
            zoomIntoCards = false;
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
            if (onChoice == null) return;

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

            if (index == stayOpenChoice)
            {
                onChoice(index);
                return;
            }

            // The last choice on a grid is the way back, which has no picture to enter.
            if (zoomIntoCards && index < buttons.Count - 1)
            {
                StartCoroutine(ZoomIntoCard(index));
                return;
            }

            var callback = onChoice;
            CloseScreen();
            callback?.Invoke(index);
        }

        /// <summary>
        /// Grows the picked card over the screen as if stepping into its picture, goes dark, and lets
        /// whatever comes next fade up from that dark.
        /// </summary>
        IEnumerator ZoomIntoCard(int index)
        {
            Action<int> picked = onChoice;
            onChoice = null;

            MenuButton card = buttons[index];
            card.transform.SetAsLastSibling();
            foreach (MenuButton other in buttons)
                if (other != card) other.Leave();
            screenTitle.CrossFadeAlpha(0f, ZoomSeconds / 2f, true);

            Rect area = ((RectTransform)screen.transform).rect;
            float fullSize = ZoomOvershoot * Mathf.Max(area.width / card.Size.x, area.height / card.Size.y);
            Image dark = AddFullScreen(screen.transform, Color.clear);

            for (float time = 0f; time < ZoomSeconds; time += Time.unscaledDeltaTime)
            {
                float share = time / ZoomSeconds;
                card.ZoomIn(share * share, fullSize);
                dark.color = new Color(0f, 0f, 0f, Mathf.InverseLerp(ZoomBlackoutStart, 1f, share));
                yield return null;
            }

            CloseScreen();
            picked(index);

            Image curtain = AddFullScreen(root, Color.black);
            for (float time = 0f; time < CurtainSeconds; time += Time.unscaledDeltaTime)
            {
                curtain.transform.SetAsLastSibling();
                curtain.color = new Color(0f, 0f, 0f, 1f - time / CurtainSeconds);
                yield return null;
            }

            Destroy(curtain.gameObject);
        }

        void Update()
        {
            FitToScreen();
            // Where the chosen die would take the total, pulsing, so each throw can be planned.
            int preview = meter.Total + meter.SelectedFace;
            float pulse = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * PreviewPulseSpeed);
            for (int i = 0; i < cells.Length; i++)
            {
                int number = i + 1;
                Color color = number == targetNumber ? TargetCell : ArenaGame.FortuneColor(meter.Rules.Judge(number), CellNormal);
                if (number == meter.Total) color = Color.Lerp(color, Color.white, 0.65f);
                else if (number == preview) color = Color.Lerp(color, Color.white, PreviewLight * pulse);
                if (preview > cells.Length && i == cells.Length - 1) color = Color.Lerp(color, PreviewBust, pulse);
                cells[i].color = color;
            }
            if (battleHud.gameObject.activeSelf) UpdateHand();

            Color flashColor = flash.color;
            flashColor.a = Mathf.Max(0f, flashColor.a - FlashFadePerSecond * Time.unscaledDeltaTime);
            flash.color = flashColor;

            if (introText != null) introText.alpha = Mathf.Min(1f, introText.alpha + IntroFadeRate * Time.unscaledDeltaTime);

            UpdateTouch();
            UpdateScroll();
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

            bool down = scrollOverflow <= 0f && (keyboard.sKey.wasPressedThisFrame || keyboard.downArrowKey.wasPressedThisFrame);
            bool up = scrollOverflow <= 0f && (keyboard.wKey.wasPressedThisFrame || keyboard.upArrowKey.wasPressedThisFrame);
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
