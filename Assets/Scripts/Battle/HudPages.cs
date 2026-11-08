using System;
using UnityEngine;
using UnityEngine.UI;

namespace LuckyNumber
{
    /// <summary>
    /// The main menu's reading pages: How to Play, Controls and Story. Each is built from blocks stacked
    /// down a scrolling area, under a fixed title and above a fixed Back button.
    /// </summary>
    public partial class Hud
    {
        const string ParagraphBreak = "\n\n";
        const char LineBreak = '\n';
        const char HeadingEnd = ':';
        const string KeySeparator = "  -  ";

        const float ReadingTitleY = 302f;
        const int ReadingTitleFont = 44;
        const float ReadingRuleY = 254f;
        const float ReadingTop = 240f;
        const float ReadingBottom = -276f;
        const float BlockGap = 26f;
        const float RowGap = 10f;
        const float PanelPadding = 14f;
        const float ColumnGap = 14f;
        const float HairlineHeight = 2f;

        const int SectionFont = 24;
        const float SectionLineGap = 8f;
        const float SectionBodyGap = 12f;

        const float BasicsIconWidth = 56f;
        const int BasicsIconFont = 30;
        const int BasicsFont = 24;

        const int FortuneHeadingFont = 25;
        const int FortuneBodyFont = 21;
        const float FortuneHeadingHeight = 38f;

        const int FloorGapCount = 10;
        const float FloorGap = 8f;
        const float FloorHeight = 70f;
        const int FloorNumberFont = 16;
        const int FloorIconFont = 30;
        const float FloorIconY = 26f;

        const int RunFont = 23;

        const float LandRowHeight = 42f;
        const float LandHeaderHeight = 40f;
        const int LandFont = 22;
        const int LandIconFont = 28;
        const float LandNameX = -240f;
        const float LandNameWidth = 540f;
        const float LandLuckyX = 130f;
        const float LandCursedX = 300f;
        const float LandBustX = 460f;
        const float LandNumberWidth = 170f;

        const float KeyChipX = -252f;
        const float KeyChipWidth = 340f;
        const float KeyActionX = 182f;
        const float KeyActionWidth = 480f;
        const float KeyRowHeight = 50f;
        const float KeyRowStep = 60f;
        const int KeyChipFont = 24;
        const int KeyActionFont = 27;
        const float KeyTextDrop = 7f;
        const int NoteFont = 22;

        const int LeadFont = 36;
        const int StoryPageFont = 26;
        const float SceneGap = 6f;
        const float SceneAspect = 119f / 148f;
        const int StoryNoteFont = 20;

        static readonly Color ReadingShade = new Color(0.04f, 0.03f, 0.07f, 0.985f);
        static readonly Color SpecialFloor = new Color(0.36f, 0.27f, 0.08f, 1f);
        static readonly Color LandRowLight = new Color(0.14f, 0.13f, 0.2f, 1f);
        static readonly Color LuckyColor = new Color(0.4f, 0.9f, 0.55f);
        static readonly Color CursedColor = new Color(0.76f, 0.56f, 1f);
        static readonly Color BustColor = new Color(1f, 0.45f, 0.38f);
        static readonly Color NoteColor = new Color(1f, 1f, 1f, 0.7f);

        float pageY;

        public void ShowRulesPage(Action onClose)
        {
            OpenReadingPage(Loc.T("menu.how"), onClose);
            string[] parts = Loc.T("page.rules").Split(new[] { ParagraphBreak }, StringSplitOptions.RemoveEmptyEntries);

            AddSection(Loc.T("rules.basics"));
            var basics = new System.Collections.Generic.List<string>(parts[0].Split(LineBreak));
            basics.Insert(1, Loc.T("rules.hand"));
            AddBasics(basics.ToArray());
            AddSection(Loc.T("rules.fortune"));
            AddFortuneCards(parts[1].Split(LineBreak));
            AddSection(Loc.T("rules.run"));
            AddFloorStrip();
            pageY += RowGap;
            pageY += AddBlockText(scrollContent, parts[2], RunFont, 0f, pageY, StoryWidth, Color.white).preferredHeight + BlockGap;
            AddSection(Loc.T("rules.lands"));
            AddLandTable();

            FinishReadingPage();
        }

        public void ShowControlsPage(Action onClose)
        {
            OpenReadingPage(Loc.T("menu.controls"), onClose);
            string[] parts = Loc.T("page.controls").Split(new[] { ParagraphBreak }, StringSplitOptions.RemoveEmptyEntries);

            foreach (string row in parts[0].Split(LineBreak))
            {
                string[] pair = row.Split(new[] { KeySeparator }, StringSplitOptions.None);
                AddBlockPlate(KeyChipX, pageY, KeyChipWidth, KeyRowHeight, StoryPanelColor);
                AddBlockText(scrollContent, pair[0], KeyChipFont, KeyChipX, pageY + KeyTextDrop, KeyChipWidth, ArenaGame.Gold, TextAnchor.UpperCenter);
                AddBlockText(scrollContent, pair[1], KeyActionFont, KeyActionX, pageY + KeyTextDrop, KeyActionWidth, Color.white);
                pageY += KeyRowStep;
            }

            pageY += RowGap;
            AddPanelText(parts[1], NoteFont, NoteColor);
            pageY += RowGap;
            AddPanelText(Loc.T("page.touch"), NoteFont, NoteColor);
            FinishReadingPage();
        }

        public void ShowStoryPage(Action onClose)
        {
            OpenReadingPage(Loc.T("menu.story"), onClose);
            string[] parts = Loc.T("page.story").Split(new[] { ParagraphBreak }, StringSplitOptions.RemoveEmptyEntries);

            pageY += AddBlockText(scrollContent, parts[0], LeadFont, 0f, pageY, StoryWidth, ArenaGame.Gold, TextAnchor.UpperCenter).preferredHeight + BlockGap;
            pageY += AddBlockText(scrollContent, parts[1], StoryPageFont, 0f, pageY, StoryWidth, Color.white).preferredHeight + BlockGap;
            pageY += AddBlockText(scrollContent, parts[2], StoryPageFont, 0f, pageY, StoryWidth, Color.white).preferredHeight + BlockGap;
            AddSceneStrip();
            AddPanelText(parts[3], StoryNoteFont, NoteColor);

            FinishReadingPage();
        }

        void OpenReadingPage(string title, Action onClose)
        {
            OpenScreen(title, "");
            screen.GetComponent<Image>().color = ReadingShade;
            screenTitle.rectTransform.anchoredPosition = new Vector2(0f, ReadingTitleY);
            screenTitle.fontSize = ReadingTitleFont;
            AddImage(screen.transform, new Vector2(0f, ReadingRuleY), StoryRuleLineSize, ArenaGame.Gold);

            onChoice = _ => onClose();
            AddListButton(new Vector2(0f, IntroButtonY), MenuButtonSize, Loc.T("menu.back"), 0);
            FocusChoice(0, false);

            BeginScroll(screen.transform, ReadingTop, ReadingBottom);
            pageY = 0f;
        }

        void FinishReadingPage()
        {
            EndScroll(screen.transform, ReadingTop, ReadingBottom, pageY);
        }

        /// <summary>Text hung from a point on the page, measured so whatever follows can sit below it.</summary>
        /// <param name="x">The middle of its column, from the middle of the page. Mirrored for Arabic.</param>
        /// <param name="y">How far down the page it starts.</param>
        Text AddBlockText(Transform parent, string words, int size, float x, float y, float width, Color color,
            TextAnchor alignment = TextAnchor.UpperLeft)
        {
            Text text = AddText(parent, Vector2.zero, new Vector2(width, 0f), size);
            text.fontStyle = FontStyle.Normal;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.alignment = alignment;
            text.color = color;
            text.text = words;

            float height = text.preferredHeight;
            HangFromTop(text.rectTransform, parent);
            text.rectTransform.anchoredPosition = new Vector2(Side(x), -y);
            text.rectTransform.sizeDelta = new Vector2(width, height);
            return text;
        }

        Image AddBlockPlate(float x, float y, float width, float height, Color color)
        {
            Image plate = AddImage(scrollContent, Vector2.zero, Vector2.zero, color);
            HangFromTop(plate.rectTransform, scrollContent);
            plate.rectTransform.anchoredPosition = new Vector2(Side(x), -y);
            plate.rectTransform.sizeDelta = new Vector2(width, height);
            return plate;
        }

        void AddSection(string heading)
        {
            pageY += AddBlockText(scrollContent, heading, SectionFont, 0f, pageY, StoryWidth, ArenaGame.Gold).preferredHeight + SectionLineGap;
            AddBlockPlate(0f, pageY, StoryWidth, HairlineHeight, ArenaGame.Gold);
            pageY += HairlineHeight + SectionBodyGap;
        }

        void AddPanelText(string words, int size, Color color)
        {
            Image plate = AddBlockPlate(0f, pageY, StoryWidth, 0f, StoryPanelColor);
            Text text = AddBlockText(scrollContent, words, size, 0f, pageY + PanelPadding, StoryWidth - PanelPadding * 2f, color);
            float height = text.preferredHeight + PanelPadding * 2f;
            plate.rectTransform.sizeDelta = new Vector2(StoryWidth, height);
            pageY += height;
        }

        void AddBasics(string[] lines)
        {
            string[] icons = { ":die:", ":reroll:", ":blast:", ":sig_traveller:" };
            float iconX = (BasicsIconWidth - StoryWidth) / 2f;
            float textWidth = StoryWidth - BasicsIconWidth;

            for (int i = 0; i < lines.Length; i++)
            {
                AddBlockText(scrollContent, icons[i], BasicsIconFont, iconX, pageY, BasicsIconWidth, Color.white, TextAnchor.UpperCenter);
                pageY += AddBlockText(scrollContent, lines[i], BasicsFont, BasicsIconWidth / 2f, pageY, textWidth, Color.white).preferredHeight + RowGap;
            }

            pageY += BlockGap - RowGap;
        }

        /// <summary>One card for each way a total can land. Each line of text is a heading, a colon and a sentence.</summary>
        void AddFortuneCards(string[] lines)
        {
            string[] icons = { ":lucky:", ":cursed:", ":bust:" };
            Color[] colors = { LuckyColor, CursedColor, BustColor };
            float cardWidth = (StoryWidth - ColumnGap * (lines.Length - 1)) / lines.Length;
            var plates = new Image[lines.Length];
            float tallest = 0f;

            for (int i = 0; i < lines.Length; i++)
            {
                float x = (cardWidth - StoryWidth) / 2f + i * (cardWidth + ColumnGap);
                plates[i] = AddBlockPlate(x, pageY, cardWidth, 0f, StoryPanelColor);

                int split = lines[i].IndexOf(HeadingEnd);
                string heading = lines[i].Substring(0, split);
                string body = lines[i].Substring(split + 1).Trim();

                AddBlockText(scrollContent, $"{icons[i]} {heading}", FortuneHeadingFont, x, pageY + PanelPadding, cardWidth, colors[i], TextAnchor.UpperCenter);
                Text text = AddBlockText(scrollContent, body, FortuneBodyFont, x, pageY + PanelPadding + FortuneHeadingHeight,
                    cardWidth - PanelPadding * 2f, Color.white);
                tallest = Mathf.Max(tallest, PanelPadding * 2f + FortuneHeadingHeight + text.preferredHeight);
            }

            foreach (Image plate in plates) plate.rectTransform.sizeDelta = new Vector2(cardWidth, tallest);
            pageY += tallest + BlockGap;
        }

        /// <summary>The shape of a level, drawn from the real floor plan.</summary>
        void AddFloorStrip()
        {
            int tiles = RunMap.Floors + 1;
            float width = (StoryWidth - FloorGap * FloorGapCount) / tiles;

            for (int i = 0; i < tiles; i++)
            {
                bool boss = i == RunMap.Floors;
                NodeKind node = boss ? NodeKind.Battle : RunMap.NodeAt(i, false);
                string mark = boss ? ":boss:" : node == NodeKind.Shop ? ":shop:" : node == NodeKind.Shrine ? ":shrine:" : ":die:";
                bool special = boss || node == NodeKind.Shop || node == NodeKind.Shrine;

                float x = (width - StoryWidth) / 2f + i * (width + FloorGap);
                AddBlockPlate(x, pageY, width, FloorHeight, special ? SpecialFloor : StoryPanelColor);
                if (!boss) AddBlockText(scrollContent, (i + 1).ToString(), FloorNumberFont, x, pageY + 4f, width, NoteColor, TextAnchor.UpperCenter);
                AddBlockText(scrollContent, mark, FloorIconFont, x, pageY + FloorIconY, width, Color.white, TextAnchor.UpperCenter);
            }

            pageY += FloorHeight;
        }

        void AddLandTable()
        {
            AddLandCell(":lucky:", LandIconFont, LandLuckyX, LandNumberWidth, Color.white, TextAnchor.UpperCenter);
            AddLandCell(":cursed:", LandIconFont, LandCursedX, LandNumberWidth, Color.white, TextAnchor.UpperCenter);
            AddLandCell(":bust:", LandIconFont, LandBustX, LandNumberWidth, Color.white, TextAnchor.UpperCenter);
            pageY += LandHeaderHeight;

            for (int i = 0; i < LevelRules.Levels.Length; i++)
            {
                LevelRules level = LevelRules.Levels[i];
                AddBlockPlate(0f, pageY, StoryWidth, LandRowHeight, i % 2 == 0 ? LandRowLight : StoryPanelColor);
                pageY += KeyTextDrop;
                AddLandCell($"{i + 1}.  {level.Name}", LandFont, LandNameX, LandNameWidth, Color.white, TextAnchor.UpperLeft);
                AddLandCell(level.LuckyText, LandFont, LandLuckyX, LandNumberWidth, LuckyColor, TextAnchor.UpperCenter);
                AddLandCell(level.CursedText, LandFont, LandCursedX, LandNumberWidth, CursedColor, TextAnchor.UpperCenter);
                AddLandCell($"> {level.bustLimit}", LandFont, LandBustX, LandNumberWidth, BustColor, TextAnchor.UpperCenter);
                pageY += LandRowHeight - KeyTextDrop;
            }
        }

        void AddLandCell(string words, int size, float x, float width, Color color, TextAnchor alignment)
        {
            AddBlockText(scrollContent, words, size, x, pageY, width, color, alignment);
        }

        /// <summary>The seven places, in the order the story names them.</summary>
        void AddSceneStrip()
        {
            int count = LevelRules.Levels.Length;
            float width = (StoryWidth - SceneGap * (count - 1)) / count;
            float height = width * SceneAspect;

            for (int i = 0; i < count; i++)
            {
                float x = (width - StoryWidth) / 2f + i * (width + SceneGap);
                Image picture = AddBlockPlate(x, pageY, width, height, Color.white);
                picture.sprite = Art.Get("scene/" + LevelRules.Levels[i].id);
            }

            pageY += height + BlockGap;
        }
    }
}
