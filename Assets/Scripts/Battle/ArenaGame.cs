using System.Collections;
using System.Collections.Generic;
using LuckyRoll.ArtAssets;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace LuckyNumber
{
    /// <summary>
    /// Runs one journey: three regions of three rooms and a boss. Builds everything at startup,
    /// so the scene only needs this component.
    /// </summary>
    public class ArenaGame : MonoBehaviour
    {
        const float CameraSize = 6.367f;
        const int UpgradeRooms = 2;
        const int UpgradeChoices = 3;
        const int BossHeal = 2;
        const float SpawnWarningSeconds = 0.6f;
        const float MinSpawnDistance = 5f;
        const float MaxSpawnDistance = 12f;
        const float SpawnEdgeMargin = 1f;
        const int SpawnAttempts = 30;
        const float BlastSeconds = 0.3f;
        const float FadeSeconds = 0.25f;
        const float ClearNoticeSeconds = 1.2f;
        const float DeathScreenDelaySeconds = 1.4f;
        const float GuideDistance = 1.8f;
        const float GuideSize = 0.5f;
        const int SealCount = 3;
        const float SealSpread = 3f;
        const float SealRadius = 1.3f;
        const float SealWarningSeconds = 0.9f;
        static readonly Vector2 BossSpawn = new Vector2(0f, 3f);

        public static readonly Color Gold = new Color(1f, 0.78f, 0.2f);
        public static readonly Color Curse = new Color(0.69f, 0.48f, 0.91f);
        public static readonly Color Hurt = new Color(0.9f, 0.2f, 0.25f);
        public static readonly Color Calm = new Color(0.7f, 0.82f, 1f);
        public static readonly Color Mend = new Color(0.45f, 0.9f, 0.55f);

        static readonly Color Backdrop = new Color(0.05f, 0.04f, 0.09f);
        static readonly Color SpawnWarning = new Color(1f, 0.3f, 0.3f, 0.5f);
        static readonly Color SealWarning = new Color(0.69f, 0.48f, 0.91f, 0.4f);

        const string StoryPage =
            "You found a die that drinks up good fortune.\n\n" +
            "It turns luck into power, but it also feeds on whatever people fear, wherever you carry it. " +
            "Throw it away and it comes back to your hand.\n\n" +
            "To be free of it you must walk through three places where numbers have power: " +
            "the Lantern Night Market, the Neon Casino and the Mountain Temple.\n\n" +
            "At the end of the road hangs an old bell, sealed in misfortune. " +
            "Deal it 108 points of damage and the last toll will break the curse.\n\n" +
            "The rules of each region are fiction made for this game. " +
            "They are inspired by some traditions and do not speak for everyone who lives there.";

        const string ControlsPage =
            "WASD  -  Move\n" +
            "Mouse  -  Aim\n" +
            "Left click  -  Throw a die\n" +
            "Right click  -  Detonate your total\n" +
            "Left Shift  -  Dash through danger\n" +
            "Esc  -  Pause\n\n" +
            "Menus: click, or press the number shown on a button.";

        const string StoryEnding = "After the last toll, the die fell quiet.\nThis time, did luck choose you, or did you catch it?";
        const string BackdropRegion = "china";
        const string OpeningCutscene = "opening_malaysia";

        enum StartMode { Menu, NewGame, LoadGame }

        // How the next scene load begins. Static because the scene reloads.
        static StartMode startMode = StartMode.Menu;

        // Codex's art lives outside Resources, so the scene holds these references.
        [SerializeField] GameObject heroVisual;
        [SerializeField] GameAudioLibrary audioLibrary;
        [SerializeField] Sprite chinaBackdrop;

        readonly System.Random rng = new System.Random();
        readonly List<EnemyController> enemies = new List<EnemyController>();
        readonly List<Upgrade> taken = new List<Upgrade>();

        Camera gameCamera;
        Hud hud;
        CutscenePlayer cutscenes;
        Room room;
        LuckMeter meter;
        LevelRules region;
        EnemyController boss;
        SpriteRenderer guide;
        string roomLabel;
        int regionIndex;
        int roomIndex;
        int pendingSpawns;
        float runStartedAt;
        bool running;
        bool paused;
        bool choosing;

        public GameFeel Feel { get; private set; }
        public PlayerController Player { get; private set; }
        public IReadOnlyList<EnemyController> Enemies => enemies;
        public Room CurrentRoom => room;
        public bool Ended { get; private set; }
        public bool Won { get; private set; }
        public int RoomsEntered { get; private set; }
        public CutscenePlayer Cutscenes => cutscenes;
        public bool PlayerHasControl => running && !Ended && !paused && !choosing;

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

            region = LevelRules.Journey[0];
            meter = new LuckMeter(region, rng);
            Player = PlayerController.Spawn(this, meter, gameCamera, heroVisual);
            Player.SetRegion(region);
            Feel.Follow(Player.transform);

            var guideObject = new GameObject("Guide Arrow");
            guideObject.transform.localScale = Vector3.one * GuideSize;
            guide = Greybox.AddSprite(guideObject, Greybox.Triangle, Gold, 30);
            guideObject.SetActive(false);

            hud = gameObject.AddComponent<Hud>();
            hud.Init(meter);
            hud.RefreshRules();

            cutscenes = gameObject.AddComponent<CutscenePlayer>();
        }

        void Start()
        {
            StartCoroutine(RunJourney());
        }

        void Update()
        {
            hud.SetHearts(Player.Hp, Player.MaxHp);
            if (boss != null) hud.SetBossHealth(boss.Hp, boss.MaxHp);
            UpdateGuide();

            var keyboard = Keyboard.current;
            if (running && !Ended && !choosing && keyboard != null && keyboard.escapeKey.wasPressedThisFrame)
                SetPaused(!paused);
        }

        /// <summary>Points to the open door, or to the nearest enemy when none are in view.</summary>
        void UpdateGuide()
        {
            bool toDoor = room != null && room.DoorIsOpen;
            EnemyController nearest = toDoor || AnEnemyIsInView() ? null : NearestEnemy();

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

        EnemyController NearestEnemy()
        {
            EnemyController nearest = null;
            float best = float.MaxValue;
            foreach (var enemy in enemies)
            {
                float distance = Vector2.SqrMagnitude((Vector2)enemy.transform.position - Player.Position);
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

            hud.ShowMenu("PAUSED", RegionRulesLine(region, meter.BustLimit),
                new[] { "RESUME", "RESTART RUN", "MAIN MENU" }, index =>
                {
                    if (index == 0) SetPaused(false);
                    else Reload(index == 1 ? StartMode.NewGame : StartMode.Menu);
                });
        }

        IEnumerator RunJourney()
        {
            StartMode mode = startMode;
            startMode = StartMode.Menu;

            if (mode == StartMode.Menu)
            {
                var menu = new MenuResult();
                yield return ShowMainMenu(menu);
                mode = menu.Mode;

                // Only from the menu: a retry after dying goes straight back to the action.
                if (mode == StartMode.NewGame) yield return cutscenes.Play(OpeningCutscene);
            }

            SaveData save = mode == StartMode.LoadGame ? SaveGame.Load() : null;
            if (save != null) RestoreRun(save);

            running = true;
            runStartedAt = Time.realtimeSinceStartup;

            int firstRegion = save != null ? save.regionIndex : 0;
            for (regionIndex = firstRegion; regionIndex < LevelRules.Journey.Length; regionIndex++)
            {
                EnterRegion(LevelRules.Journey[regionIndex]);

                int firstRoom = save != null && regionIndex == firstRegion ? save.roomIndex : 0;
                for (roomIndex = firstRoom; roomIndex <= region.rooms.Length; roomIndex++)
                {
                    bool isBoss = roomIndex == region.rooms.Length;
                    yield return EnterRoom(isBoss);
                    if (roomIndex == firstRoom) yield return ShowRegionCard();

                    if (isBoss) yield return FightBoss();
                    else yield return RunWaves(region.rooms[roomIndex]);
                    if (Ended) yield break;

                    yield return FinishRoom(isBoss);
                }
            }

            Win();
        }

        class MenuResult
        {
            public StartMode Mode;
        }

        IEnumerator ShowMainMenu(MenuResult result)
        {
            GameSound.Play(GameSound.MusicMenu);
            ShowRoom(region.rooms[0].layout, false);

            string[] options = { "NEW GAME", "LOAD LAST GAME", "HOW TO PLAY", "CONTROLS", "STORY" };
            const int NewGameOption = 0;
            const int LoadOption = 1;
            const int RulesOption = 2;
            const int ControlsOption = 3;

            while (true)
            {
                int picked = -1;
                string body = SaveGame.Exists ? "Saved run: " + DescribeSave(SaveGame.Load()) : "Roll the dice. Choose when to stop.";
                hud.ShowMenu("LUCKY ROLL", body, options, index => picked = index, SaveGame.Exists ? -1 : LoadOption);
                while (picked < 0) yield return null;

                if (picked == NewGameOption)
                {
                    result.Mode = StartMode.NewGame;
                    yield break;
                }
                if (picked == LoadOption)
                {
                    result.Mode = StartMode.LoadGame;
                    yield break;
                }

                bool closed = false;
                if (picked == RulesOption) hud.ShowPage("HOW TO PLAY", RulesPage(), () => closed = true);
                else if (picked == ControlsOption) hud.ShowPage("CONTROLS", ControlsPage, () => closed = true);
                else hud.ShowPage("STORY", StoryPage, () => closed = true);
                while (!closed) yield return null;
            }
        }

        static string RulesPage()
        {
            string page =
                "Left click throws a die. Only a hit counts: it deals its face as damage and adds its face to your total.\n\n" +
                "Right click fires your whole total as a blast. It always empties your total, even on a miss.\n\n" +
                "LUCKY: stop exactly on a lucky number and your blast deals triple damage.\n" +
                "CURSED: land exactly on a cursed number and you slow down for 2 seconds.\n" +
                "BUST: go over the limit and you lose your total and stand stunned for 1 second. Neither costs health.\n\n" +
                "Your total resets after each room. Avoid being hit for 5 seconds and your health slowly returns.\n\n";

            foreach (var place in LevelRules.Journey) page += RegionRulesLine(place, place.bustLimit) + "\n";
            return page;
        }

        static string RegionRulesLine(LevelRules place, int bustLimit)
        {
            return $"{place.regionName}:  lucky {string.Join(", ", place.luckyNumbers)}   " +
                $"cursed {string.Join(", ", place.cursedNumbers)}   limit {bustLimit}";
        }

        static string DescribeSave(SaveData save)
        {
            if (save == null) return "";

            LevelRules place = LevelRules.Journey[save.regionIndex];
            string stage = save.roomIndex >= place.rooms.Length ? "BOSS" : $"ROOM {save.roomIndex + 1}";
            return $"{place.regionName} - {stage}";
        }

        void RestoreRun(SaveData save)
        {
            foreach (int index in save.upgrades)
            {
                Upgrade upgrade = Upgrade.At(index);
                taken.Add(upgrade);
                upgrade.Apply(Player);
            }
            Player.Restore(save.hp, save.maxHp);
        }

        void SaveCheckpoint()
        {
            var upgrades = new int[taken.Count];
            for (int i = 0; i < upgrades.Length; i++) upgrades[i] = Upgrade.IndexOf(taken[i]);

            SaveGame.Write(new SaveData
            {
                regionIndex = regionIndex,
                roomIndex = roomIndex,
                hp = Player.Hp,
                maxHp = Player.MaxHp,
                upgrades = upgrades,
            });
        }

        void EnterRegion(LevelRules next)
        {
            region = next;
            meter.Rules = next;
            Player.SetRegion(next);
            hud.RefreshRules();
        }

        IEnumerator EnterRoom(bool isBoss)
        {
            ClearProjectiles();
            ShowRoom(isBoss ? Room.BossLayout : region.rooms[roomIndex].layout, isBoss);
            RoomsEntered++;
            SaveCheckpoint();
            GameSound.Play(isBoss ? GameSound.MusicBoss : region.combatMusic);

            roomLabel = isBoss ? $"{region.regionName} - BOSS" : $"{region.regionName} - ROOM {roomIndex + 1}";
            hud.SetRoomLabel(roomLabel);

            yield return Fade(1f, 0f);
        }

        void ShowRoom(int layout, bool isBoss)
        {
            room?.Destroy();
            room = new Room(region, layout, isBoss, region.id == BackdropRegion ? chinaBackdrop : null);
            Player.EnterRoom(Room.PlayerStart);
            Feel.ViewArea = room.ViewArea;
            Feel.Snap();
        }

        /// <summary>Waits for the player, so the rules are never gone before they are read.</summary>
        IEnumerator ShowRegionCard()
        {
            bool ready = false;
            choosing = true;
            Feel.Frozen = true;

            string lucky = string.Join(", ", region.luckyNumbers);
            string cursed = string.Join(", ", region.cursedNumbers);
            hud.ShowScreen(region.regionName, $"Lucky number: {lucky}\nCursed: {cursed}\nBust over: {meter.BustLimit}",
                "BEGIN", () => ready = true);

            while (!ready) yield return null;
            Feel.Frozen = false;
            choosing = false;
        }

        /// <summary>Plays out a room's waves. Each one comes when the last is cleared.</summary>
        IEnumerator RunWaves(RoomPlan plan)
        {
            for (int i = 0; i < plan.waves.Length; i++)
            {
                hud.SetRoomLabel($"{roomLabel}  -  WAVE {i + 1}/{plan.waves.Length}");
                yield return SpawnWave(plan.waves[i]);

                while (!Ended && enemies.Count > 0) yield return null;
                if (Ended) yield break;
            }
        }

        IEnumerator SpawnWave(Wave wave)
        {
            var waiting = new List<(EnemyKind kind, Vector2 point, GameObject marker)>();
            for (int i = 0; i < wave.chasers + wave.shooters; i++)
            {
                EnemyKind kind = i < wave.chasers ? EnemyKind.Chaser : EnemyKind.Shooter;
                Vector2 point = PickSpawnPoint();
                waiting.Add((kind, point, AddSpawnMarker(point)));
            }

            pendingSpawns = waiting.Count;
            GameSound.Play(GameSound.SpawnWarning);
            yield return new WaitForSeconds(SpawnWarningSeconds);

            foreach (var (kind, point, marker) in waiting)
            {
                Destroy(marker);
                SpawnEnemy(kind, point);
            }
            pendingSpawns = 0;
        }

        IEnumerator FightBoss()
        {
            boss = EnemyController.Spawn(this, EnemyKind.Boss, region, BossSpawn, region.bossHp);
            enemies.Add(boss);
            hud.ShowBoss(region.bossName);
            hud.SetBossHealth(boss.Hp, boss.MaxHp);
            GameSound.Play(GameSound.BossWarning);

            while (!Ended && enemies.Count > 0) yield return null;
        }

        /// <summary>Lets a boss bring in reinforcements, with no warning marker.</summary>
        public void SummonChaser()
        {
            GameSound.Play(GameSound.SpawnWarning);
            SpawnEnemy(EnemyKind.Chaser, PickSpawnPoint());
        }

        void SpawnEnemy(EnemyKind kind, Vector2 point)
        {
            int hp = kind == EnemyKind.Shooter ? region.shooterHp : region.chaserHp;
            enemies.Add(EnemyController.Spawn(this, kind, region, point, hp));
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
            if (Vector2.Distance(Player.Position, point) <= SealRadius) Player.TakeHit(point, "SEAL");
        }

        IEnumerator FinishRoom(bool isBoss)
        {
            boss = null;
            hud.HideBoss();
            hud.SetRoomLabel(roomLabel);
            RemoveAllEnemies();
            ClearProjectiles();

            bool finalRoom = isBoss && regionIndex == LevelRules.Journey.Length - 1;
            GameSound.Play(GameSound.RoomClear);
            if (isBoss && !finalRoom)
            {
                GameSound.Play(GameSound.MusicMenu);
                Player.Heal(BossHeal);
            }

            bool hadPoints = meter.Total > 0;
            Player.ClearRoomState();
            hud.ShowBanner(hadPoints ? "ROOM CLEAR\nYour total resets" : "ROOM CLEAR");
            yield return new WaitForSeconds(ClearNoticeSeconds);
            hud.ShowBanner("");

            if (!isBoss && roomIndex < UpgradeRooms) yield return ChooseUpgrade();

            if (finalRoom) yield break;

            room.OpenDoor();
            GameSound.Play(GameSound.DoorOpen);
            hud.ShowBanner("The door is open");
            while (!room.IsAtExit(Player.Position)) yield return null;
            hud.ShowBanner("");
            yield return Fade(0f, 1f);
        }

        IEnumerator ChooseUpgrade()
        {
            var offered = Upgrade.Draw(taken, rng, UpgradeChoices);
            bool picked = false;

            choosing = true;
            Feel.Frozen = true;
            GameSound.Play(GameSound.LootCoin);
            hud.ShowChoices("CHOOSE A BLESSING", offered, index =>
            {
                GameSound.Play(GameSound.LootUpgrade);
                taken.Add(offered[index]);
                offered[index].Apply(Player);
                hud.RefreshRules();
                picked = true;
            });

            while (!picked) yield return null;
            Feel.Frozen = false;
            choosing = false;
        }

        void RemoveAllEnemies()
        {
            foreach (var enemy in enemies) Destroy(enemy.gameObject);
            enemies.Clear();
        }

        static void ClearProjectiles()
        {
            foreach (var bullet in FindObjectsByType<EnemyBullet>(FindObjectsSortMode.None)) Destroy(bullet.gameObject);
            foreach (var die in FindObjectsByType<DieProjectile>(FindObjectsSortMode.None)) Destroy(die.gameObject);
            foreach (var blast in FindObjectsByType<BlastProjectile>(FindObjectsSortMode.None)) Destroy(blast.gameObject);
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
        }

        public void OnPlayerDied()
        {
            Ended = true;
            GameSound.Play(GameSound.PlayerDeath);
            GameSound.Play(GameSound.MusicDeath);
            StartCoroutine(ShowDefeat());
        }

        /// <summary>Holds on the fall before the screen covers it.</summary>
        IEnumerator ShowDefeat()
        {
            yield return new WaitForSecondsRealtime(DeathScreenDelaySeconds);

            hud.ShowMenu("THE DICE RUN OUT", $"Your luck ended in the {region.regionName}.\n{RunSummary()}",
                new[] { "NEW RUN", "LOAD LAST GAME", "MAIN MENU" }, index =>
                {
                    StartMode[] modes = { StartMode.NewGame, StartMode.LoadGame, StartMode.Menu };
                    Reload(modes[index]);
                });
        }

        void Win()
        {
            Ended = true;
            Won = true;
            SaveGame.Clear();
            GameSound.Play(GameSound.MusicVictory);

            hud.ShowMenu("THE BELL IS SILENT", $"{StoryEnding}\n{RunSummary()}", new[] { "PLAY AGAIN", "MAIN MENU" },
                index => Reload(index == 0 ? StartMode.NewGame : StartMode.Menu));
        }

        string RunSummary()
        {
            int seconds = Mathf.RoundToInt(Time.realtimeSinceStartup - runStartedAt);
            return $"Time {seconds / 60}:{seconds % 60:00}   Lucky blasts {Player.LuckyBlasts}   Busts {Player.Busts}";
        }

        static void Reload(StartMode mode)
        {
            startMode = mode;
            SceneManager.LoadScene(SceneManager.GetActiveScene().name);
        }

        public void ShowBlast(Vector2 position, bool lucky, float radius)
        {
            if (lucky) hud.FlashScreen();
            StartCoroutine(BlastRing(position, lucky ? Gold : Color.white, radius));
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
