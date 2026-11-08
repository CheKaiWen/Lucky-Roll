using System.Collections;
using System.Collections.Generic;
using System.Linq;
using LuckyRoll.ArtAssets;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace LuckyNumber
{
    /// <summary>
    /// Runs the menus and one run: the intro, ten floors with a shop before each fight, then the
    /// boss. In endless mode, shorter levels follow one another until the player dies.
    /// Builds everything at startup, so the scene only needs this component.
    /// </summary>
    public class ArenaGame : MonoBehaviour
    {
        const float CameraSize = 6.367f;
        const int BlessingChoices = 3;
        const int ShopBlessings = 2;
        const int BigShopBlessings = 3;
        const int CurioChoices = 2;
        const int MaxEnhanceRows = 9;
        const int RestHeal = 3;
        const float FloorHpGrowth = 0.12f;
        const float EliteHpScale = 4f;
        const float SpawnWarningSeconds = 0.6f;
        const float MinSpawnDistance = 5f;
        const float MaxSpawnDistance = 12f;
        const float SpawnEdgeMargin = 1f;
        const int SpawnAttempts = 30;
        const float SpecialHpScale = 1.5f;
        const float TeachSeconds = 3f;
        const float PropPlayerClearance = 3f;
        const float BlastSeconds = 0.3f;
        const float EchoSeconds = 0.5f;
        const float FadeSeconds = 0.25f;
        const float ClearNoticeSeconds = 1.2f;
        const float DeathScreenDelaySeconds = 1.4f;
        const float GuideDistance = 1.8f;
        const float GuideSize = 0.5f;
        const int SealCount = 3;
        const float SealSpread = 3f;
        const float SealRadius = 1.3f;
        const float SealWarningSeconds = 0.9f;
        const float SlowedEnemySpeed = 0.5f;

        const int LevelColumns = 4;
        const float LevelRowStep = 250f;
        const float StyleRowStep = 262f;
        const float TalentRowStep = 112f;
        static readonly Vector2 LevelCardSize = new Vector2(296f, 238f);
        static readonly Vector2 StyleCardSize = new Vector2(296f, 252f);
        static readonly Vector2 TalentCardSize = new Vector2(286f, 102f);

        const int CoinsPerKill = 1;
        const int CoinsPerElite = 12;
        const int CoinsPerRoom = 5;
        const int CoinsPerEliteRoom = 15;
        const int RerollCost = 6;
        const int SkipCoins = 8;
        const int CommonPrice = 22;
        const int RarePrice = 38;
        const int LegendaryPrice = 70;
        const int PactPrice = 18;
        const int CurioPrice = 45;
        const int EnhanceCommonPrice = 20;
        const int EnhanceRarePrice = 35;
        const float HagglePerLevel = 0.1f;
        const float RareBonusPerLevel = 0.06f;
        const float ThrowSpeedPerLevel = 0.05f;
        const float RegenPerLevel = 1f;
        const float ChargePerLevel = 0.2f;
        const float RadiusPerLevel = 0.1f;
        const float InterestPerLevel = 0.1f;
        const int MaxInterest = 10;
        const float HoardPerLevel = 0.25f;
        const int CoinsPerTalentLevel = 10;
        const int BoxCost = 15;
        const int IdolHpCost = 2;
        const int DiceEventHp = 2;
        const int SpringCoins = 25;
        const int ShardsPerFloor = 3;
        const int ShardsPerElite = 4;
        const int ShardsForClear = 25;
        const int ShardsPerEndlessStage = 10;
        const float BossHpPerEndlessStage = 0.3f;
        const int ScorePerKill = 10;
        const int ScorePerElite = 50;
        const int ScorePerLuckyBlast = 25;
        const int ScorePerRoom = 100;
        const int ScorePerBoss = 1000;
        const float ScoreGrowthPerStage = 0.25f;

        static readonly Vector2 BossSpawn = new Vector2(0f, 3f);

        public static readonly Color Gold = new Color(1f, 0.78f, 0.2f);
        public static readonly Color Curse = new Color(0.69f, 0.48f, 0.91f);
        public static readonly Color Hurt = new Color(0.9f, 0.2f, 0.25f);
        public static readonly Color Calm = new Color(0.7f, 0.82f, 1f);
        public static readonly Color Mend = new Color(0.45f, 0.9f, 0.55f);

        static readonly Color Backdrop = new Color(0.05f, 0.04f, 0.09f);
        static readonly Color SpawnWarning = new Color(1f, 0.3f, 0.3f, 0.5f);
        static readonly Color SealWarning = new Color(0.69f, 0.48f, 0.91f, 0.4f);

        const string BackdropRegion = "china";
        const string VoiceFolder = "Voice/intro_";

        enum StartMode { Menu, LevelSelect, Intro, Retry, Load }

        // How the next scene load begins. Static because the scene reloads.
        static StartMode startMode = StartMode.Menu;
        static int startLevel;
        static int startStyle;
        static bool startEndless;

        // Codex's art lives outside Resources, so the scene holds these references.
        [SerializeField] GameObject heroVisual;
        [SerializeField] GameAudioLibrary audioLibrary;
        [SerializeField] Sprite chinaBackdrop;

        readonly System.Random rng = new System.Random();
        readonly List<EnemyController> enemies = new List<EnemyController>();
        readonly HashSet<string> enemiesTaught = new HashSet<string>();
        readonly Queue<string> lessons = new Queue<string>();

        Camera gameCamera;
        Hud hud;
        Room room;
        LuckMeter meter;
        LevelRules level;
        BlessingDeck deck;
        AttackStyle style;
        EndlessRun endlessRun;
        EnemyController boss;
        SpriteRenderer guide;
        string roomLabel;
        string killedBy = "";
        int levelIndex;
        int styleIndex;
        int floor;
        int coins;
        int freeRerolls;
        int stagesCleared;
        int score;
        int lastLayout = -1;
        int elitesBeaten;
        int floorsCleared;
        int pendingSpawns;
        float runStartedAt;
        float enemiesSlowUntil;
        bool running;
        bool paused;
        bool choosing;
        bool endless;
        bool teaching;

        public GameFeel Feel { get; private set; }
        public TouchPad Touch => hud.Touch;
        public AttackEffects Effects { get; private set; }
        public PlayerController Player { get; private set; }
        public LevelMechanic Mechanic { get; private set; }
        public IReadOnlyList<EnemyController> Enemies => enemies;
        public Room CurrentRoom => room;
        public EnemyController Boss => boss;

        /// <summary>How far into the difficulty curve the run is: floors, plus earlier endless levels.</summary>
        public int Depth => floor + stagesCleared * RunMap.DepthPerEndlessStage;

        public bool Ended { get; private set; }
        public bool Won { get; private set; }
        public int RoomsEntered { get; private set; }
        public int Coins => coins;
        public bool PlayerHasControl => running && !Ended && !paused && !choosing;
        public float EnemySpeedScale => Time.time < enemiesSlowUntil ? SlowedEnemySpeed : 1f;

        public static Color FortuneColor(Fortune fortune, Color normal)
        {
            switch (fortune)
            {
                case Fortune.Lucky: return Gold;
                case Fortune.Cursed: return Curse;
                default: return normal;
            }
        }

        void Awake()
        {
            Time.timeScale = 1f;
            GameSound.Init(gameObject, audioLibrary);

            gameCamera = Camera.main;
            gameCamera.orthographic = true;
            gameCamera.orthographicSize = CameraSize;
            gameCamera.backgroundColor = Backdrop;

            Feel = gameObject.AddComponent<GameFeel>();
            Feel.Init(gameCamera);

            level = LevelRules.Levels[0];
            meter = new LuckMeter(level, rng);
            deck = new BlessingDeck(rng);
            Effects = gameObject.AddComponent<AttackEffects>();
            Effects.Init(deck);
            Player = PlayerController.Spawn(this, meter, gameCamera, heroVisual);
            Player.SetRegion(level);
            Feel.Follow(Player.transform);

            var guideObject = new GameObject("Guide Arrow");
            guideObject.transform.localScale = Vector3.one * GuideSize;
            guide = Greybox.AddSprite(guideObject, Greybox.Triangle, Gold, 30);
            guideObject.SetActive(false);

            hud = gameObject.AddComponent<Hud>();
            hud.Init(meter);
            hud.RefreshRules();
        }

        void Start()
        {
            StartCoroutine(RunGame());
        }

        void Update()
        {
            hud.SetHearts(Player.Hp, Player.MaxHp);
            hud.SetCoins(running ? coins : -1);
            if (boss != null) hud.SetBossHealth(boss.Hp, boss.MaxHp);
            UpdateGuide();
            Mechanic?.Tick();
            ShowRunState();

            var keyboard = Keyboard.current;
            bool pausePressed = keyboard != null && keyboard.escapeKey.wasPressedThisFrame;
            if (hud.Touch.TakePause()) pausePressed = true;
            if (running && !Ended && !choosing && pausePressed) SetPaused(!paused);
        }

        void ShowRunState()
        {
            hud.SetBattleHud(running);
            if (running && style != null) hud.SetSignature(Icons.Get("sig_" + style.Id), Player.Charge / AttackStyle.FullCharge);

            bool fighting = PlayerHasControl && Mechanic != null;
            hud.SetStatus(fighting ? Mechanic.Status : "");
            hud.SetTarget(fighting ? Mechanic.Target : 0);
            hud.SetScore(running && endless ? Loc.F("hud.score", score) : "");

        }

        /// <summary>Points to the open door, or to the nearest enemy when none are in view.</summary>
        void UpdateGuide()
        {
            bool toDoor = room != null && room.DoorIsOpen;
            EnemyController nearest = toDoor || AnEnemyIsInView() ? null : NearestEnemy(Player.Position, null);

            bool show = PlayerHasControl && (toDoor || nearest != null);
            guide.gameObject.SetActive(show);
            if (!show) return;

            Vector2 target = toDoor ? room.ExitPoint : (Vector2)nearest.transform.position;
            Vector2 direction = (target - Player.Position).normalized;
            guide.transform.position = Player.Position + direction * GuideDistance;
            guide.transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg - 90f);
            guide.color = toDoor ? Gold : Hurt;
        }

        bool AnEnemyIsInView()
        {
            foreach (var enemy in enemies)
            {
                Vector3 view = gameCamera.WorldToViewportPoint(enemy.transform.position);
                if (view.x >= 0f && view.x <= 1f && view.y >= 0f && view.y <= 1f) return true;
            }
            return false;
        }

        /// <param name="except">An enemy to leave out, or null.</param>
        public EnemyController NearestEnemy(Vector2 point, EnemyController except)
        {
            EnemyController nearest = null;
            float best = float.MaxValue;
            foreach (var enemy in enemies)
            {
                if (enemy == except) continue;

                float distance = Vector2.SqrMagnitude((Vector2)enemy.transform.position - point);
                if (distance < best)
                {
                    best = distance;
                    nearest = enemy;
                }
            }
            return nearest;
        }

        void SetPaused(bool value)
        {
            paused = value;
            Feel.Frozen = value;
            GameSound.Play(paused ? GameSound.UiClick : GameSound.UiBack);

            if (!paused)
            {
                hud.CloseScreen();
                return;
            }

            string body = style == null ? RulesLine(level, meter.BustLimit)
                : $"{RulesLine(level, meter.BustLimit)}\n{Loc.F("style.pause", style.Name, style.SignatureName, style.SignatureDescription)}";
            hud.ShowMenu(Loc.T("menu.paused"), body,
                new[] { Loc.T("menu.resume"), Loc.T("menu.restart"), Loc.T("menu.levels"), Loc.T("menu.main") }, index =>
                {
                    switch (index)
                    {
                        case 0: SetPaused(false); break;
                        case 1: Reload(StartMode.Retry); break;
                        case 2: Reload(StartMode.LevelSelect); break;
                        default: Reload(StartMode.Menu); break;
                    }
                });
        }

        IEnumerator RunGame()
        {
            StartMode mode = startMode;
            levelIndex = startLevel;
            styleIndex = startStyle;
            endless = startEndless;
            startMode = StartMode.Menu;

            if (mode == StartMode.Menu || mode == StartMode.LevelSelect)
            {
                var menu = new MenuResult();
                yield return ShowMenus(menu, mode == StartMode.LevelSelect);
                mode = menu.Mode;
                levelIndex = menu.Level;
                styleIndex = menu.Style;
                endless = menu.Endless;
            }

            SaveData save = mode == StartMode.Load ? SaveGame.Load() : null;
            if (save != null)
            {
                levelIndex = save.levelIndex;
                styleIndex = save.style;
                endless = save.endless;
            }

            if (endless)
            {
                endlessRun = save != null
                    ? new EndlessRun(rng, save.endlessOrder, save.endlessPosition)
                    : new EndlessRun(rng);
                levelIndex = endlessRun.Current;
            }

            StartRun(LevelRules.Levels[levelIndex]);
            if (save != null) RestoreRun(save);

            if (mode == StartMode.Intro && !endless) yield return ShowIntro();

            running = true;
            runStartedAt = Time.realtimeSinceStartup;

            if (save == null && MetaProgress.HeadStart.Level > 0)
            {
                hud.SetFade(1f);
                yield return ChooseBlessing(Rarity.Common);
            }

            int firstFloor = save != null ? save.floor : 0;
            bool showRules = mode != StartMode.Intro || endless;

            while (true)
            {
                yield return PlayStage(firstFloor, showRules);
                if (Ended) yield break;

                if (!endless)
                {
                    ClearRoom();
                    GameSound.Play(GameSound.RoomClear);
                    hud.ShowBanner(Loc.T("room.clear"));
                    yield return new WaitForSeconds(ClearNoticeSeconds);
                    hud.ShowBanner("");
                    Win();
                    yield break;
                }

                AddScore(ScorePerBoss);
                yield return FinishRoom(NodeKind.Elite);

                stagesCleared++;
                levelIndex = endlessRun.Next();
                ChangeLevel(LevelRules.Levels[levelIndex]);
                GameSound.Play(level.CombatMusic);
                firstFloor = 0;
                showRules = true;
            }
        }

        /// <summary>One level from a given floor up to the end of its boss fight.</summary>
        IEnumerator PlayStage(int firstFloor, bool showRules)
        {
            int floors = RunMap.FloorsIn(endless);

            for (floor = firstFloor; floor < floors; floor++)
            {
                SaveCheckpoint();
                NodeKind node = RunMap.NodeAt(floor, endless);

                if (node == NodeKind.Shop) yield return VisitShop(true);
                else if (node == NodeKind.Shrine) yield return VisitShrine();
                else
                {
                    bool elite = node == NodeKind.Elite;
                    yield return VisitShop(false);
                    yield return EnterRoom(false, elite);
                    if (showRules) yield return ShowRulesCard();
                    showRules = false;

                    yield return RunWaves(elite);
                    if (Ended) yield break;

                    if (elite) elitesBeaten++;
                    yield return FinishRoom(node);
                }
                floorsCleared++;
            }

            floor = floors;
            SaveCheckpoint();
            yield return VisitBossDoor(showRules);
        }

        IEnumerator VisitBossDoor(bool showRules)
        {
            yield return EnterRoom(true, false);
            if (showRules) yield return ShowRulesCard();
            yield return FightBoss();
        }

        class MenuResult
        {
            public StartMode Mode;
            public int Level;
            public int Style;
            public bool Endless;
        }

        /// <summary>Sets a fresh run up with its level and any permanent talents.</summary>
        void StartRun(LevelRules next)
        {
            ChangeLevel(next);

            style = AttackStyle.Make(styleIndex);
            Player.Style = style;
            style.Bind(this, Player);
            deck.FavouredTag = style.FavouredTag;

            PlayerStats stats = Player.Stats;
            Player.RaiseMaxHp(MetaProgress.Sturdy.Level, MetaProgress.Sturdy.Level);
            stats.regenSeconds -= RegenPerLevel * MetaProgress.Recovery.Level;
            stats.shieldsPerRoom += MetaProgress.Guard.Level;
            stats.revives += MetaProgress.LastStand.Level;
            stats.interest = InterestPerLevel * MetaProgress.Interest.Level;
            stats.throwInterval *= 1f - ThrowSpeedPerLevel * MetaProgress.FastHands.Level;
            stats.dieDamageBonus += MetaProgress.HeavyDice.Level;
            stats.chargeScale += ChargePerLevel * MetaProgress.Focus.Level;
            stats.blastRadius *= 1f + RadiusPerLevel * MetaProgress.BigBang.Level;
            deck.RareBonus = RareBonusPerLevel * MetaProgress.LuckyStar.Level;
            coins = CoinsPerTalentLevel * MetaProgress.PocketMoney.Level;
            freeRerolls = MetaProgress.SecondLook.Level;
        }

        void ChangeLevel(LevelRules next)
        {
            level = next;
            meter.Rules = next;
            meter.Clear();
            Player.SetRegion(next);
            Mechanic = LevelMechanic.For(next, this);
            hud.RefreshRules();
        }

        public void RefreshRules()
        {
            hud.RefreshRules();
        }

        IEnumerator ShowMenus(MenuResult result, bool openOnLevels)
        {
            GameSound.Play(GameSound.MusicMenu);
            ShowRoom(0, false);

            const int NewGameOption = 0;
            const int ContinueOption = 1;
            const int EndlessOption = 2;
            const int TalentsOption = 3;
            const int RulesOption = 4;
            const int ControlsOption = 5;
            const int StoryOption = 6;

            bool toLevels = openOnLevels;
            while (true)
            {
                if (toLevels)
                {
                    toLevels = false;
                    yield return ShowLevelSelect(result);
                    if (result.Mode == StartMode.Intro) yield break;
                }

                // Rebuilt each time round, so a language change shows at once.
                string[] options =
                {
                    Loc.T("menu.new"), Loc.T("menu.continue"), Loc.T("menu.endless"), Loc.T("menu.talents"), Loc.T("menu.how"),
                    Loc.T("menu.controls"), Loc.T("menu.story"), Loc.T("menu.settings"),
                };

                int picked = -1;
                string body = SaveGame.Exists ? Loc.F("menu.saved", DescribeSave(SaveGame.Load())) : Loc.T("game.tagline");
                var unavailable = SaveGame.Exists ? new HashSet<int>() : new HashSet<int> { ContinueOption };
                hud.ShowMenu(Loc.T("game.title"), body, options, index => picked = index, unavailable);
                while (picked < 0) yield return null;

                if (picked == NewGameOption) toLevels = true;
                else if (picked == ContinueOption)
                {
                    result.Mode = StartMode.Load;
                    yield break;
                }
                else if (picked == EndlessOption)
                {
                    yield return ShowEndless(result);
                    if (result.Mode == StartMode.Intro) yield break;
                }
                else if (picked == TalentsOption) yield return ShowTalents();
                else if (picked == RulesOption) yield return ShowPage(hud.ShowRulesPage);
                else if (picked == ControlsOption) yield return ShowPage(hud.ShowControlsPage);
                else if (picked == StoryOption) yield return ShowPage(hud.ShowStoryPage);
                else yield return ShowSettings();
            }
        }

        IEnumerator ShowPage(System.Action<System.Action> show)
        {
            bool closed = false;
            show(() => closed = true);
            while (!closed) yield return null;
        }

        IEnumerator ShowLevelSelect(MenuResult result)
        {
            while (true)
            {
                int picked = -1;
                hud.ShowGrid(Loc.T("menu.choose_level"), LevelRules.Levels.Select(DescribeLevel).ToList(), LevelColumns,
                    LevelCardSize, LevelRowStep, index => picked = index, null, 0,
                    LevelRules.Levels.Select(place => Art.Get("scene/" + place.id)).ToList());
                while (picked < 0) yield return null;

                if (picked >= LevelRules.Levels.Length) yield break;

                result.Level = picked;
                result.Endless = false;
                yield return ShowStyleSelect(result);
                if (result.Mode == StartMode.Intro) yield break;
            }
        }

        /// <summary>Picks how to fight, unless only one style has been learned so far.</summary>
        IEnumerator ShowStyleSelect(MenuResult result)
        {
            var styles = Enumerable.Range(0, AttackStyle.Count).Select(AttackStyle.Make).ToList();
            if (styles.Count(known => known.IsUnlocked) == 1)
            {
                result.Style = 0;
                result.Mode = StartMode.Intro;
                yield break;
            }

            var locked = new HashSet<int>(Enumerable.Range(0, styles.Count).Where(index => !styles[index].IsUnlocked));
            int focus = locked.Contains(startStyle) ? 0 : startStyle;

            int picked = -1;
            hud.ShowGrid(Loc.T("style.title"), styles.Select(DescribeStyle).ToList(), LevelColumns, StyleCardSize, StyleRowStep,
                index => picked = index, locked, focus);
            while (picked < 0) yield return null;

            if (picked >= styles.Count) yield break;

            result.Style = picked;
            result.Mode = StartMode.Intro;
        }

        IEnumerator ShowEndless(MenuResult result)
        {
            int picked = -1;
            string body = Loc.F("endless.body", SaveGame.BestScore, SaveGame.BestStages);
            hud.ShowMenu(Loc.T("menu.endless"), body, new[] { Loc.T("menu.begin"), Loc.T("menu.back") }, index => picked = index);
            while (picked < 0) yield return null;

            if (picked != 0) yield break;

            result.Endless = true;
            yield return ShowStyleSelect(result);
        }

        static string DescribeLevel(LevelRules place, int index)
        {
            string cleared = SaveGame.IsCleared(place) ? $"\n<size=20><color=#ffc733>:check: {Loc.T("level.cleared")}</color></size>" : "";
            return $"<size=20>{Loc.F("level.number", index + 1)}\n{place.Name}</size>\n<size=19>{Loc.F("level.lucky", place.LuckyText)}\n" +
                $"{Loc.F("level.cursed", place.CursedText)}\n{Loc.F("level.bust", place.bustLimit)}</size>{cleared}";
        }

        static string DescribeStyle(AttackStyle known)
        {
            if (!known.IsUnlocked)
                return $"<size=22>{known.Name}</size>\n\n<size=17>{Loc.F("style.locked", Loc.T($"level.{known.TaughtBy}.name"))}</size>";

            return $"<size=22>{known.Name}</size>\n<size=15>{known.Description}\n\n" +
                $"<size=19>:sig_{known.Id}:</size> <color=#e08a00>{known.SignatureName}</color>\n{known.SignatureDescription}</size>";
        }

        IEnumerator ShowSettings()
        {
            var languages = GameSettings.AllLanguages.Where(GameSettings.CanShow).ToArray();
            int focus = System.Array.IndexOf(languages, GameSettings.Language);

            while (true)
            {
                int picked = -1;
                var labels = languages.Select(language =>
                    (language == GameSettings.Language ? "> " : "") + GameSettings.NameOf(language)).ToList();
                labels.Add(Loc.T("menu.back"));

                hud.ShowMenu(Loc.T("menu.settings"), Loc.T("menu.settings_body"), labels, index => picked = index, null, focus);
                while (picked < 0) yield return null;

                if (picked >= languages.Length) yield break;

                // The screen rebuilds on the next pass, so every word changes straight away.
                GameSettings.Language = languages[picked];
                focus = picked;
                hud.RefreshRules();
            }
        }

        IEnumerator ShowTalents()
        {
            Talent[] tree = MetaProgress.All;
            int focus = 0;

            while (true)
            {
                int picked = -1;
                var closed = new HashSet<int>(Enumerable.Range(0, tree.Length).Where(index => !tree[index].IsOpen));
                var heads = Enumerable.Range(0, MetaProgress.Branches).Select(branch => Loc.T($"talent.branch{branch}")).ToList();

                hud.ShowTree(Loc.T("talent.title"), Loc.F("talent.body", MetaProgress.Shards, MetaProgress.LevelsLearned),
                    heads, tree.Select(DescribeTalent).ToList(), tree.Select(talent => talent.Level > 0).ToList(), MetaProgress.Branches,
                    TalentCardSize, TalentRowStep, index => picked = index, closed, focus);
                while (picked < 0) yield return null;

                if (picked >= tree.Length) yield break;

                focus = picked;
                bool bought = MetaProgress.TryBuy(tree[picked]);
                GameSound.Play(bought ? GameSound.LootUpgrade : GameSound.UiDeny);
            }
        }

        static string DescribeTalent(Talent talent)
        {
            string state;
            if (talent.IsMaxed) state = Loc.T("talent.max");
            else if (talent.Parent != null && talent.Parent.Level == 0) state = Loc.F("talent.needs", talent.Parent.Name);
            else if (!talent.IsOpen) state = Loc.F("talent.needs_levels", talent.LevelsNeeded);
            else state = Loc.F("talent.cost", talent.NextCost);

            return $"<size=19>{talent.Name}  {talent.Level}/{talent.MaxLevel}</size>\n<size=15>{talent.Description}\n<color=#e08a00>{state}</color></size>";
        }

        static string RulesLine(LevelRules place, int bustLimit)
        {
            return Loc.F("page.rule_line", place.Name, place.LuckyText, place.CursedText, bustLimit);
        }

        static string DescribeSave(SaveData save)
        {
            if (save == null) return "";
            return save.endless ? Loc.T("menu.endless") : LevelRules.Levels[save.levelIndex].Name;
        }

        void RestoreRun(SaveData save)
        {
            foreach (int index in save.upgrades) TakeBlessing(Upgrade.At(index), false);
            foreach (int index in save.enhanced) deck.Enhance(Upgrade.At(index), Player);
            Player.Restore(save.hp, save.maxHp);
            Player.Charge = save.charge;
            coins = save.coins;
            freeRerolls = save.freeRerolls;
            stagesCleared = save.stagesCleared;
            score = save.score;
        }

        void SaveCheckpoint()
        {
            SaveGame.Write(new SaveData
            {
                levelIndex = levelIndex,
                floor = floor,
                style = styleIndex,
                hp = Player.Hp,
                maxHp = Player.MaxHp,
                coins = coins,
                freeRerolls = freeRerolls,
                charge = Player.Charge,
                upgrades = deck.Taken.Select(Upgrade.IndexOf).ToArray(),
                enhanced = deck.Enhanced.Select(Upgrade.IndexOf).ToArray(),
                endless = endless,
                stagesCleared = stagesCleared,
                score = score,
                endlessOrder = endless ? endlessRun.Order : new int[0],
                endlessPosition = endless ? endlessRun.Position : 0,
            });
        }

        /// <summary>White text on black in the level's language, plus the player's if it differs.</summary>
        IEnumerator ShowIntro()
        {
            GameSound.StopMusic();
            hud.SetFade(1f);

            Language mine = GameSettings.Language;
            bool hasNarrator = level.language != mine && GameSettings.CanShow(level.language);

            var voice = Resources.Load<AudioClip>(VoiceFolder + level.id);
            if (voice != null) GameSound.PlayVoice(voice);

            bool done = false;
            hud.ShowIntro(LevelIntros.Page(level, mine), hasNarrator ? LevelIntros.Page(level, level.language) : null,
                GameSettings.NameInGameLanguage(mine), GameSettings.NameInGameLanguage(level.language), () => done = true);
            while (!done) yield return null;

            GameSound.StopVoice();
        }

        IEnumerator EnterRoom(bool isBoss, bool isElite)
        {
            ClearProjectiles();

            lastLayout = isBoss ? Room.BossLayout : RunMap.PickLayout(rng, lastLayout);
            ShowRoom(lastLayout, isBoss);
            Mechanic.OnRoomStarted(isBoss);

            RoomsEntered++;
            if (!isBoss && hud.Touch.Active) Teach("lesson.touch");
            if (!isBoss) Teach(hud.Touch.Active ? "lesson.hand_touch" : "lesson.hand");
            GameSound.Play(isBoss ? level.BossMusic : level.CombatMusic);

            roomLabel = isBoss ? Loc.F("hud.boss", level.Name) : Loc.F("hud.floor", level.Name, floor + 1, RunMap.FloorsIn(endless));
            hud.SetRoomLabel(roomLabel);

            yield return Fade(1f, 0f);
        }

        void ShowRoom(int layout, bool isBoss)
        {
            room?.Destroy();
            room = new Room(level, layout, isBoss, level.id == BackdropRegion ? chinaBackdrop : null);
            Player.EnterRoom(Room.PlayerStart);
            Feel.ViewArea = room.ViewArea;
            Feel.Snap();
        }

        /// <summary>Waits for the player, so the rules are never gone before they are read.</summary>
        IEnumerator ShowRulesCard()
        {
            bool ready = false;
            choosing = true;
            Feel.Frozen = true;

            hud.ShowScreen(level.Name, Loc.F("card.rules", level.LuckyText, level.CursedText, meter.BustLimit, level.Twist),
                Loc.T("menu.begin"), () => ready = true);

            while (!ready) yield return null;
            Feel.Frozen = false;
            choosing = false;
        }

        /// <summary>Plays out a room's waves. Each one comes when the last is cleared.</summary>
        IEnumerator RunWaves(bool elite)
        {
            Wave[] waves = RunMap.MakeWaves(rng, level, Depth);
            for (int i = 0; i < waves.Length; i++)
            {
                hud.SetRoomLabel(Loc.F("hud.wave", roomLabel, i + 1, waves.Length));
                yield return SpawnWave(waves[i], elite && i == waves.Length - 1);

                while (!Ended && (enemies.Count > 0 || pendingSpawns > 0)) yield return null;
                if (Ended) yield break;
            }
        }

        IEnumerator SpawnWave(Wave wave, bool withElite)
        {
            var waiting = new List<(EnemyKind kind, Vector2 point, GameObject marker, bool elite)>();
            for (int i = 0; i < wave.chasers + wave.shooters + wave.specials; i++)
            {
                EnemyKind kind = i < wave.chasers ? EnemyKind.Chaser : i < wave.chasers + wave.shooters ? EnemyKind.Shooter : EnemyKind.Special;
                Vector2 point = PickSpawnPoint();
                waiting.Add((kind, point, AddSpawnMarker(point), withElite && i == 0));
            }

            pendingSpawns = waiting.Count;
            GameSound.Play(GameSound.SpawnWarning);
            yield return new WaitForSeconds(SpawnWarningSeconds);

            foreach (var (kind, point, marker, elite) in waiting)
            {
                Destroy(marker);
                SpawnEnemy(kind, point, elite);
            }
            pendingSpawns = 0;
        }

        IEnumerator FightBoss()
        {
            int hp = Mathf.RoundToInt(level.bossHp * (1f + BossHpPerEndlessStage * stagesCleared));
            boss = EnemyController.Spawn(this, EnemyKind.Boss, level, BossSpawn, hp, false);
            enemies.Add(boss);
            Mechanic.OnBossSpawned(boss);
            hud.ShowBoss(level.BossName);
            hud.SetBossHealth(boss.Hp, boss.MaxHp);
            GameSound.Play(GameSound.BossWarning);

            while (!Ended && enemies.Count > 0) yield return null;
        }

        /// <summary>Lets a boss bring in reinforcements, with no warning marker.</summary>
        public void SummonChaser()
        {
            GameSound.Play(GameSound.SpawnWarning);
            SpawnEnemy(EnemyKind.Chaser, PickSpawnPoint(), false);
        }

        void SpawnEnemy(EnemyKind kind, Vector2 point, bool elite)
        {
            EnemyTrait trait = EnemyTrait.For(level, kind);
            int baseHp = kind == EnemyKind.Shooter ? level.shooterHp : level.chaserHp;
            float scale = (1f + FloorHpGrowth * Depth) * Player.Stats.enemyHpScale * (elite ? EliteHpScale : 1f)
                * (kind == EnemyKind.Special ? SpecialHpScale : 1f) * (trait?.HpScale ?? 1f);

            var enemy = EnemyController.Spawn(this, kind, level, point, Mathf.RoundToInt(baseHp * scale), elite, trait);
            enemies.Add(enemy);
            Mechanic.OnEnemySpawned(enemy);
            TeachEnemy(kind);
        }

        /// <summary>Brings in a helper or a split-off piece, outside the wave's own count.</summary>
        /// <param name="share">Its health, as a share of the level's chaser at this depth.</param>
        public EnemyController SpawnExtra(EnemyKind kind, Vector2 point, float share, EnemyTrait trait)
        {
            int hp = Mathf.Max(1, Mathf.RoundToInt(level.chaserHp * (1f + FloorHpGrowth * Depth) * share));
            var enemy = EnemyController.Spawn(this, kind, level, point, hp, false, trait);
            enemies.Add(enemy);
            return enemy;
        }

        /// <summary>The first time a kind of enemy turns up, says in one line what it does.</summary>
        void TeachEnemy(EnemyKind kind)
        {
            Teach($"enemy.{level.id}.{kind.ToString().ToLowerInvariant()}");
        }

        void Teach(string key)
        {
            if (!Loc.Has(key) || !enemiesTaught.Add(key)) return;

            lessons.Enqueue(Loc.T(key));
            if (!teaching) StartCoroutine(TeachInTurn());
        }

        IEnumerator TeachInTurn()
        {
            teaching = true;
            while (lessons.Count > 0)
            {
                hud.ShowLesson(lessons.Dequeue());
                yield return new WaitForSecondsRealtime(TeachSeconds);
            }
            hud.ShowLesson("");
            teaching = false;
        }

        /// <summary>A marked circle that bursts after a moment, hurting enemies and player alike.</summary>
        public void DelayedBurst(Vector2 center, float radius, float delay, int enemyDamage)
        {
            StartCoroutine(Burst(center, radius, delay, enemyDamage));
        }

        IEnumerator Burst(Vector2 center, float radius, float delay, int enemyDamage)
        {
            if (delay > 0f)
            {
                var marker = new GameObject("Burst Warning");
                marker.transform.position = center;
                marker.transform.localScale = Vector3.one * (radius * 2f);
                Greybox.AddSprite(marker, Greybox.Circle, SpawnWarning, 4);
                yield return new WaitForSeconds(delay);
                Destroy(marker);
            }
            if (Ended) yield break;

            GameSound.Play(GameSound.BlastNormal);
            StartCoroutine(BlastRing(center, new Color(1f, 0.55f, 0.2f), radius));
            foreach (var enemy in EnemiesWithin(center, radius))
                enemy.TakeDamage(enemyDamage, ((Vector2)enemy.transform.position - center).normalized);
            if (Vector2.Distance(Player.Position, center) <= radius) Player.TakeHit(center, "cause.burst");
            BreakObstacles(center, radius);
        }

        GameObject AddSpawnMarker(Vector2 point)
        {
            var marker = new GameObject("Spawn Warning");
            marker.transform.position = point;
            Greybox.AddSprite(marker, Greybox.Circle, SpawnWarning, 4);
            return marker;
        }

        /// <summary>Near the player, so a wave arrives on screen rather than across the room.</summary>
        Vector2 PickSpawnPoint()
        {
            float maxX = Room.HalfWidth - SpawnEdgeMargin;
            float maxY = Room.HalfHeight - SpawnEdgeMargin;

            for (int i = 0; i < SpawnAttempts; i++)
            {
                Vector2 offset = Random.insideUnitCircle.normalized * Random.Range(MinSpawnDistance, MaxSpawnDistance);
                Vector2 candidate = Player.Position + offset;
                if (Mathf.Abs(candidate.x) <= maxX && Mathf.Abs(candidate.y) <= maxY && room.IsOpen(candidate))
                    return candidate;
            }
            return new Vector2(Player.Position.x > 0f ? -maxX : maxX, Player.Position.y > 0f ? -maxY : maxY);
        }

        /// <summary>Somewhere free in the room for a prop, away from where the player starts.</summary>
        public Vector2 PickOpenPoint()
        {
            float maxX = Room.HalfWidth - 2f;
            float maxY = Room.HalfHeight - 2f;

            for (int i = 0; i < SpawnAttempts; i++)
            {
                var candidate = new Vector2(Random.Range(-maxX, maxX), Random.Range(-maxY, maxY));
                if (room.IsOpen(candidate) && Vector2.Distance(candidate, Room.PlayerStart) >= PropPlayerClearance)
                    return candidate;
            }
            return Vector2.zero;
        }

        /// <summary>Marks the ground near the player. Each seal stays put, then bursts.</summary>
        public void DropSeals()
        {
            GameSound.Play(GameSound.SpawnWarning);
            for (int i = 0; i < SealCount; i++)
                StartCoroutine(Seal(Player.Position + Random.insideUnitCircle * SealSpread));
        }

        IEnumerator Seal(Vector2 point)
        {
            var marker = new GameObject("Seal Warning");
            marker.transform.position = point;
            marker.transform.localScale = Vector3.one * (SealRadius * 2f);
            Greybox.AddSprite(marker, Greybox.Circle, SealWarning, 4);

            yield return new WaitForSeconds(SealWarningSeconds);
            Destroy(marker);
            if (Ended || boss == null) yield break;

            GameSound.Play(GameSound.BlastNormal);
            StartCoroutine(BlastRing(point, Curse, SealRadius));
            if (Vector2.Distance(Player.Position, point) <= SealRadius) Player.TakeHit(point, "cause.seal");
        }

        public void SlowEnemies(float seconds)
        {
            enemiesSlowUntil = Time.time + seconds;
        }

        /// <summary>A second, weaker explosion in the same spot.</summary>
        public void EchoBlast(Vector2 center, int damage, float radius)
        {
            StartCoroutine(Echo(center, damage, radius));
        }

        IEnumerator Echo(Vector2 center, int damage, float radius)
        {
            yield return new WaitForSeconds(EchoSeconds);
            if (Ended) yield break;

            GameSound.Play(GameSound.BlastNormal);
            ShowBlast(center, false, radius);
            foreach (var enemy in EnemiesWithin(center, radius))
                enemy.TakeDamage(damage, ((Vector2)enemy.transform.position - center).normalized);
            BreakObstacles(center, radius);
        }

        /// <summary>Shows a line of text for a moment, unless something else takes the banner.</summary>
        public void ShowNotice(string message, float seconds)
        {
            StartCoroutine(Notice(message, seconds));
        }

        IEnumerator Notice(string message, float seconds)
        {
            hud.ShowBanner(message);
            yield return new WaitForSecondsRealtime(seconds);
            hud.ShowBanner("");
        }

        void ClearRoom()
        {
            boss = null;
            hud.HideBoss();
            hud.SetRoomLabel(roomLabel);
            RemoveAllEnemies();
            ClearProjectiles();
            Player.ClearRoomState();
        }

        IEnumerator FinishRoom(NodeKind node)
        {
            ClearRoom();
            GameSound.Play(GameSound.RoomClear);
            AddScore(ScorePerRoom);
            PayForRoom(node);

            hud.ShowBanner(Loc.T("room.clear"));
            yield return new WaitForSeconds(ClearNoticeSeconds);
            hud.ShowBanner("");

            yield return ChooseBlessing(node == NodeKind.Elite ? Rarity.Rare : Rarity.Common);
            if (node == NodeKind.Elite) yield return ChooseCurio();

            room.OpenDoor();
            GameSound.Play(GameSound.DoorOpen);
            hud.ShowBanner(Loc.T("room.door"));
            while (!room.IsAtExit(Player.Position)) yield return null;
            hud.ShowBanner("");
            yield return Fade(0f, 1f);
        }

        void PayForRoom(NodeKind node)
        {
            int interest = Mathf.Min(MaxInterest, Mathf.RoundToInt(coins * Player.Stats.interest));
            AddCoins((node == NodeKind.Elite ? CoinsPerEliteRoom : CoinsPerRoom) + Player.Stats.bonusRoomCoins + interest);
        }

        int BlessingCardCount => BlessingChoices + MetaProgress.FourthCard.Level;

        /// <summary>Elites leave a curio behind, chosen from a small offer.</summary>
        IEnumerator ChooseCurio()
        {
            var offered = new List<Upgrade>();
            for (int i = 0; i < CurioChoices; i++)
            {
                Upgrade curio = deck.DrawCurio(offered);
                if (curio != null) offered.Add(curio);
            }
            if (offered.Count == 0) yield break;

            choosing = true;
            Feel.Frozen = true;
            int picked = -1;
            hud.ShowCards(Loc.T("curio.title"), Loc.T("curio.body"), offered.Select(DescribeBlessing).ToList(), null, index => picked = index);
            while (picked < 0) yield return null;

            GameSound.Play(GameSound.LootUpgrade);
            TakeBlessing(offered[picked], true);
            Feel.Frozen = false;
            choosing = false;
        }

        IEnumerator ChooseBlessing(Rarity minimum)
        {
            choosing = true;
            Feel.Frozen = true;
            GameSound.Play(GameSound.LootCoin);

            var offered = deck.Draw(BlessingCardCount, minimum);
            while (offered.Count > 0)
            {
                string reroll = freeRerolls > 0 ? Loc.F("reward.reroll_free", freeRerolls) : Loc.F("reward.reroll", RerollCost);
                int skipCoins = Mathf.RoundToInt(SkipCoins * Player.Stats.coinScale);
                var extras = new[] { reroll, Loc.F("reward.skip", skipCoins) };

                int picked = -1;
                hud.ShowCards(Loc.T("reward.title"), Loc.F("hud.coins", coins), offered.Select(DescribeBlessing).ToList(), extras,
                    index => picked = index);
                while (picked < 0) yield return null;

                if (picked < offered.Count)
                {
                    GameSound.Play(GameSound.LootUpgrade);
                    TakeBlessing(offered[picked], true);
                    break;
                }

                if (picked == offered.Count + 1)
                {
                    coins += skipCoins;
                    break;
                }

                if (freeRerolls > 0) freeRerolls--;
                else if (!SpendCoins(RerollCost))
                {
                    GameSound.Play(GameSound.UiDeny);
                    continue;
                }
                offered = deck.Draw(BlessingCardCount, minimum);
            }

            Feel.Frozen = false;
            choosing = false;
        }

        string DescribeBlessing(Upgrade upgrade)
        {
            return $"<size=24>{upgrade.Name}</size>\n<size=15><color={RarityColor(upgrade.Rarity)}>{Loc.T("rarity." + upgrade.Rarity.ToString().ToLowerInvariant())}</color>   " +
                $"{SetLabel(upgrade)}</size>\n\n<size=20>{upgrade.Description}</size>";
        }

        string SetLabel(Upgrade upgrade)
        {
            if (upgrade.IsCurio) return "";
            if (upgrade.Tag == "dice") return upgrade.TagName;

            int count = deck.CountOf(upgrade.Tag);
            return Loc.F("set.count", upgrade.TagName, count, BlessingDeck.NextSetSize(count));
        }

        static string RarityColor(Rarity rarity)
        {
            switch (rarity)
            {
                case Rarity.Rare: return "#6fb7ff";
                case Rarity.Legendary: return "#ffc733";
                case Rarity.Pact: return "#e0507a";
                case Rarity.Curio: return "#7fe0c8";
                default: return "#b9b4c6";
            }
        }

        void TakeBlessing(Upgrade upgrade, bool announce)
        {
            upgrade.Apply(Player);
            int tier = deck.Take(upgrade);
            if (tier > 0)
            {
                Synergy.Apply(upgrade.Tag, tier, Player);
                if (announce) ShowNotice(Loc.F("set.active", Loc.T((tier == 1 ? "set." : "set2.") + upgrade.Tag)), 2.5f);
            }
            hud.RefreshRules();
        }

        int Price(int amount)
        {
            float discount = 1f - HagglePerLevel * MetaProgress.Haggler.Level - Player.Stats.shopDiscount;
            return Mathf.Max(1, Mathf.RoundToInt(amount * discount));
        }

        int PriceOf(Upgrade upgrade)
        {
            switch (upgrade.Rarity)
            {
                case Rarity.Rare: return Price(RarePrice);
                case Rarity.Legendary: return Price(LegendaryPrice);
                case Rarity.Pact: return Price(PactPrice);
                case Rarity.Curio: return Price(CurioPrice);
                default: return Price(CommonPrice);
            }
        }

        int EnhancePriceOf(Upgrade upgrade)
        {
            return Price(upgrade.Rarity == Rarity.Common ? EnhanceCommonPrice : EnhanceRarePrice);
        }

        /// <summary>
        /// A small stall before each fight, skipped when nothing could be afforded. The big one
        /// before the boss always opens, stocks more, sells a curio and lets the player rest.
        /// </summary>
        IEnumerator VisitShop(bool big)
        {
            // Healing is no longer for sale, so a small shop with nothing affordable is skipped.
            if (!big && coins < Price(CommonPrice)) yield break;

            choosing = true;
            Feel.Frozen = true;
            hud.SetFade(1f);

            Player.Heal(Player.Stats.shopHeal + (big ? RestHeal : 0));

            var stock = deck.Draw(big ? BigShopBlessings : ShopBlessings, Rarity.Common);
            Upgrade curio = big ? deck.DrawCurio(stock) : null;
            if (curio != null) stock.Add(curio);
            while (true)
            {
                var cards = stock.Select(upgrade => $"{DescribeBlessing(upgrade)}\n\n<size=20><color=#e08a00>{Loc.F("shop.price", PriceOf(upgrade))}</color></size>").ToList();

                int enhanceChoice = deck.CanStillEnhance().Count > 0 ? stock.Count : -1;
                var extras = new List<string>();
                if (enhanceChoice >= 0) extras.Add(Loc.T("shop.enhance"));
                extras.Add(Loc.T("shop.leave"));

                int picked = -1;
                string title = Loc.T(big ? "shop.big_title" : "shop.title");
                string body = big ? Loc.F("shop.big_body", coins, RestHeal) : Loc.F("shop.coins", coins);
                hud.ShowCards(title, body, cards, extras, index => picked = index);
                while (picked < 0) yield return null;

                if (picked < stock.Count)
                {
                    Upgrade upgrade = stock[picked];
                    if (SpendCoins(PriceOf(upgrade)))
                    {
                        GameSound.Play(GameSound.LootUpgrade);
                        stock.RemoveAt(picked);
                        TakeBlessing(upgrade, true);
                    }
                    else GameSound.Play(GameSound.UiDeny);
                }
                else if (picked == enhanceChoice) yield return EnhanceBlessing();
                else break;
            }

            Feel.Frozen = false;
            choosing = false;
        }

        /// <summary>Pays to apply a held blessing's effect a second time.</summary>
        IEnumerator EnhanceBlessing()
        {
            List<Upgrade> held = deck.CanStillEnhance().Take(MaxEnhanceRows).ToList();
            var labels = held.Select(upgrade => $"{upgrade.Name}  -  {upgrade.Description}  ({Loc.F("shop.price", EnhancePriceOf(upgrade))})").ToList();
            labels.Add(Loc.T("menu.back"));

            int picked = -1;
            hud.ShowMenu(Loc.T("enhance.title"), Loc.F("enhance.body", coins), labels, index => picked = index, null, 0, true);
            while (picked < 0) yield return null;

            if (picked >= held.Count) yield break;

            if (SpendCoins(EnhancePriceOf(held[picked])))
            {
                GameSound.Play(GameSound.LootUpgrade);
                deck.Enhance(held[picked], Player);
                hud.RefreshRules();
            }
            else GameSound.Play(GameSound.UiDeny);
        }

        /// <summary>The halfway rest: a free heal, then one strange offer.</summary>
        IEnumerator VisitShrine()
        {
            choosing = true;
            Feel.Frozen = true;
            hud.SetFade(1f);
            Player.Heal(RestHeal);

            switch (rng.Next(5))
            {
                case 0: yield return DiceShrine(); break;
                case 1: yield return OfferingShrine(); break;
                case 2: yield return IdolShrine(); break;
                case 3: yield return CurioShrine(); break;
                default: yield return SpringShrine(); break;
            }

            Feel.Frozen = false;
            choosing = false;
        }

        IEnumerator AskShrine(string body, string[] options, System.Action<int> onPick)
        {
            int picked = -1;
            var cards = options.Select(option => $"<size=22>{option}</size>").ToList();
            hud.ShowCards(Loc.T("event.title"), $"{Loc.F("event.rest", RestHeal)}\n{body}", cards, new[] { Loc.T("event.leave") }, index => picked = index);
            while (picked < 0) yield return null;
            if (picked < options.Length) onPick(picked);
        }

        IEnumerator DiceShrine()
        {
            return AskShrine(Loc.T("event.dice.body"), new[] { Loc.T("event.dice.yes") }, _ =>
            {
                if (rng.Next(2) == 0)
                {
                    GameSound.Play(GameSound.LootUpgrade);
                    Player.RaiseMaxHp(DiceEventHp, DiceEventHp);
                    ShowNotice(Loc.T("event.good"), 1.5f);
                }
                else
                {
                    GameSound.Play(GameSound.Curse);
                    Player.LoseHealth(DiceEventHp);
                    ShowNotice(Loc.T("event.bad"), 1.5f);
                }
            });
        }

        IEnumerator OfferingShrine()
        {
            Upgrade reward = null;
            yield return AskShrine(Loc.T("event.box.body"), new[] { Loc.T("event.box.yes") }, _ =>
            {
                if (!SpendCoins(BoxCost))
                {
                    GameSound.Play(GameSound.UiDeny);
                    return;
                }
                reward = deck.Draw(1, Rarity.Rare).FirstOrDefault();
            });
            if (reward != null) yield return ShowGift(reward);
        }

        IEnumerator IdolShrine()
        {
            Upgrade reward = null;
            yield return AskShrine(Loc.T("event.idol.body"), new[] { Loc.T("event.idol.yes") }, _ =>
            {
                Player.RaiseMaxHp(-IdolHpCost, 0);
                reward = deck.Draw(1, Rarity.Legendary).FirstOrDefault();
            });
            if (reward != null) yield return ShowGift(reward);
        }

        IEnumerator CurioShrine()
        {
            Upgrade reward = null;
            yield return AskShrine(Loc.T("event.curio.body"), new[] { Loc.T("event.curio.yes") }, _ =>
            {
                Player.RaiseMaxHp(-1, 0);
                reward = deck.DrawCurio(new List<Upgrade>());
            });
            if (reward != null) yield return ShowGift(reward);
        }

        IEnumerator SpringShrine()
        {
            return AskShrine(Loc.T("event.spring.body"), new[] { Loc.T("event.spring.heal"), Loc.T("event.spring.coins") }, index =>
            {
                GameSound.Play(GameSound.LootCoin);
                if (index == 0) Player.Heal(Player.MaxHp);
                else AddCoins(SpringCoins);
            });
        }

        IEnumerator ShowGift(Upgrade reward)
        {
            int picked = -1;
            hud.ShowCards(Loc.T("reward.title"), "", new List<string> { DescribeBlessing(reward) }, null, index => picked = index);
            while (picked < 0) yield return null;

            GameSound.Play(GameSound.LootUpgrade);
            TakeBlessing(reward, true);
        }

        /// <summary>Coins shaken out of something broken.</summary>
        public void FindCoins(Vector2 at, int amount)
        {
            AddCoins(amount);
            GameSound.Play(GameSound.LootCoin);
            Feel.Popup(at + Vector2.up, "+" + amount, Gold);
        }

        /// <summary>Breaks anything breakable the blast reaches, which can set off a chain.</summary>
        public void BreakObstacles(Vector2 center, float radius)
        {
            if (room != null) room.BlastObstacles(center, radius, this);
        }

        public float GroundSpeedAt(Vector2 point) => room != null ? room.SpeedAt(point) : 1f;

        public void AddCoins(int amount)
        {
            coins += Mathf.RoundToInt(amount * Player.Stats.coinScale);
        }

        public bool SpendCoins(int amount)
        {
            if (coins < amount) return false;
            coins -= amount;
            return true;
        }

        void RemoveAllEnemies()
        {
            foreach (var enemy in enemies) Destroy(enemy.gameObject);
            enemies.Clear();
        }

        public static void ClearEnemyShots()
        {
            foreach (var bullet in FindObjectsByType<EnemyBullet>()) Destroy(bullet.gameObject);
        }

        static void ClearProjectiles()
        {
            ClearEnemyShots();
            foreach (var die in FindObjectsByType<DieProjectile>()) Destroy(die.gameObject);
            foreach (var blast in FindObjectsByType<BlastProjectile>()) Destroy(blast.gameObject);
        }

        IEnumerator Fade(float from, float to)
        {
            for (float elapsed = 0f; elapsed < FadeSeconds; elapsed += Time.unscaledDeltaTime)
            {
                hud.SetFade(Mathf.Lerp(from, to, elapsed / FadeSeconds));
                yield return null;
            }
            hud.SetFade(to);
        }

        public List<EnemyController> EnemiesWithin(Vector2 center, float radius)
        {
            var found = new List<EnemyController>();
            foreach (var enemy in enemies)
            {
                float reach = radius + (enemy.IsBoss ? 1.3f : 0f);
                if (Vector2.Distance(enemy.transform.position, center) <= reach) found.Add(enemy);
            }
            return found;
        }

        public void OnEnemyDied(EnemyController enemy)
        {
            enemies.Remove(enemy);
            AddCoins((enemy.IsElite ? CoinsPerElite : CoinsPerKill) + Player.Stats.killCoins);
            AddScore(enemy.IsElite ? ScorePerElite : ScorePerKill);
            Player.OnEnemyKilled();
        }

        public void OnLuckyBlast()
        {
            AddScore(ScorePerLuckyBlast);
        }

        /// <summary>Only endless mode keeps score, and later levels are worth more.</summary>
        void AddScore(int points)
        {
            if (endless) score += Mathf.RoundToInt(points * (1f + ScoreGrowthPerStage * stagesCleared));
        }

        /// <summary>A thief got away. It leaves, but pays nothing.</summary>
        public void OnEnemyEscaped(EnemyController enemy)
        {
            enemies.Remove(enemy);
        }

        public void OnPlayerDied(string causeKey)
        {
            Ended = true;
            killedBy = Loc.T(causeKey);
            SaveGame.Clear();
            GameSound.Play(GameSound.PlayerDeath);
            GameSound.Play(GameSound.MusicDeath);
            StartCoroutine(ShowDefeat());
        }

        /// <summary>Holds on the fall before the screen covers it.</summary>
        IEnumerator ShowDefeat()
        {
            yield return new WaitForSecondsRealtime(DeathScreenDelaySeconds);

            int shards = EarnShards(stagesCleared * ShardsPerEndlessStage);
            string summary = Loc.F("summary.killer", killedBy) + "\n" + RunSummary(shards);

            if (endless)
            {
                bool record = SaveGame.RecordEndless(score, stagesCleared);
                summary = $"{Loc.F("endless.result", score, stagesCleared)}\n{(record ? Loc.T("endless.record") : Loc.F("endless.best", SaveGame.BestScore))}\n{summary}";
            }

            hud.ShowSummary(Loc.T("defeat.title"), level.DefeatLine, summary,
                new[] { Loc.T("menu.again"), Loc.T("menu.levels"), Loc.T("menu.main") }, index =>
                {
                    StartMode[] modes = { StartMode.Retry, StartMode.LevelSelect, StartMode.Menu };
                    Reload(modes[index]);
                });
        }

        void Win()
        {
            Ended = true;
            Won = true;
            SaveGame.Clear();
            bool firstClear = !SaveGame.IsCleared(level);
            SaveGame.MarkCleared(level);
            GameSound.Play(GameSound.MusicVictory);

            int shards = EarnShards(ShardsForClear);

            bool allCleared = LevelRules.Levels.All(SaveGame.IsCleared);
            string title = Loc.T(allCleared ? "win.all_title" : "win.title");
            string body = allCleared ? Loc.T("win.all_body") : level.Name;

            AttackStyle learned = Enumerable.Range(0, AttackStyle.Count).Select(AttackStyle.Make)
                .FirstOrDefault(known => known.TaughtBy == level.id);
            if (firstClear && learned != null) body += "\n" + Loc.F("win.learned", learned.Name);

            hud.ShowSummary(title, body, RunSummary(shards),
                new[] { Loc.T("menu.levels"), Loc.T("menu.again"), Loc.T("menu.main") }, index =>
                {
                    StartMode[] modes = { StartMode.LevelSelect, StartMode.Retry, StartMode.Menu };
                    Reload(modes[index]);
                });
        }

        int EarnShards(int bonus)
        {
            float earned = bonus + floorsCleared * ShardsPerFloor + elitesBeaten * ShardsPerElite;
            int shards = Mathf.RoundToInt(earned * (1f + HoardPerLevel * MetaProgress.ShardHoard.Level));
            MetaProgress.AddShards(shards);
            return shards;
        }

        /// <summary>The end-of-run panel: how far, how it went, and what the build was.</summary>
        string RunSummary(int shards)
        {
            int seconds = Mathf.RoundToInt(Time.realtimeSinceStartup - runStartedAt);
            string time = $"{seconds / 60}:{seconds % 60:00}";
            string build = deck.Taken.Count == 0
                ? Loc.T("summary.empty")
                : string.Join(", ", deck.Taken.Select(upgrade => deck.IsEnhanced(upgrade) ? upgrade.Name + " +" : upgrade.Name));

            return string.Join("\n", new[]
            {
                Loc.F("summary.level", level.Name, Mathf.Min(floor + 1, RunMap.FloorsIn(endless)), RunMap.FloorsIn(endless)),
                Loc.F("summary.style", style.Name),
                Loc.F("summary.damage", Player.DiceDamage, Player.BlastDamage),
                Loc.F("summary.luck", Player.LuckyBlasts, Player.Busts, time),
                "",
                Loc.T("summary.build"),
                build,
                "",
                $"<color=#ffc733>{Loc.F("summary.shards", shards)}</color>",
            });
        }

        void Reload(StartMode mode)
        {
            startMode = mode;
            startLevel = levelIndex;
            startStyle = styleIndex;
            startEndless = endless;
            SceneManager.LoadScene(SceneManager.GetActiveScene().name);
        }

        /// <summary>The ring of an explosion, with none of the screen effects of a blast.</summary>
        public void ShowRing(Vector2 position, Color color, float radius)
        {
            StartCoroutine(BlastRing(position, color, radius));
        }

        public void ShowBlast(Vector2 position, bool lucky, float radius)
        {
            if (lucky) hud.FlashScreen();
            StartCoroutine(BlastRing(position, lucky ? Gold : Color.white, radius));
            Effects.Blast(position, radius, lucky);
        }

        IEnumerator BlastRing(Vector2 position, Color color, float radius)
        {
            var ring = new GameObject("Blast");
            ring.transform.position = position;
            var sprite = Greybox.AddSprite(ring, Greybox.Circle, color, 5);

            for (float elapsed = 0f; elapsed < BlastSeconds; elapsed += Time.unscaledDeltaTime)
            {
                float progress = elapsed / BlastSeconds;
                ring.transform.localScale = Vector3.one * (radius * 2f * progress);
                color.a = 0.6f * (1f - progress);
                sprite.color = color;
                yield return null;
            }
            Destroy(ring);
        }
    }
}
