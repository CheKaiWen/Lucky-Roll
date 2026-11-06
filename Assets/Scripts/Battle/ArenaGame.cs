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
        // Frames the painted night market exactly. Every region uses it, which leaves the HUD
        // outside the room, clear of the door at the top.
        const float CameraSize = 6.367f;
        static readonly Vector3 CameraPosition = new Vector3(0f, 0.49f, -10f);

        const int NormalRooms = 3;
        const int UpgradeRooms = 2;
        const int UpgradeChoices = 3;
        const float SpawnWarningSeconds = 0.8f;
        const float MinSpawnDistance = 4f;
        const int SpawnAttempts = 30;
        const float RegionHpGrowth = 0.3f;
        const float BlastSeconds = 0.3f;
        const float FadeSeconds = 0.25f;
        const float SignSeconds = 3.5f;
        const float ClearNoticeSeconds = 1.2f;
        const float DeathScreenDelaySeconds = 1.4f;
        static readonly Vector2 BossSpawn = new Vector2(0f, 1.5f);

        public static readonly Color Gold = new Color(1f, 0.78f, 0.2f);
        public static readonly Color Curse = new Color(0.85f, 0.2f, 0.25f);

        static readonly Color Backdrop = new Color(0.05f, 0.04f, 0.09f);
        static readonly Color SpawnWarning = new Color(1f, 0.3f, 0.3f, 0.5f);

        // Chasers and shooters in each normal room. Later regions add chasers and HP.
        static readonly (int chasers, int shooters)[] RoomEnemies = { (3, 0), (3, 1), (4, 2) };

        const string StoryOpening = "Some people believe numbers bring good fortune.\nThe die in your hand makes those beliefs real.";
        const string StoryEnding = "After the last toll, the die fell quiet.\nThis time, did luck choose you, or did you catch it?";
        const string ControlsHelp = "WASD move    Mouse aim    Left click throw a die    Right click detonate    Shift dash    Esc pause";
        const string BackdropRegion = "china";

        // A retry skips the title screen. Static because the scene reloads.
        static bool skipMenu;

        // Codex's art lives outside Resources, so the scene holds these references.
        [SerializeField] GameObject heroVisual;
        [SerializeField] GameAudioLibrary audioLibrary;
        [SerializeField] Sprite chinaBackdrop;

        readonly System.Random rng = new System.Random();
        readonly List<EnemyController> enemies = new List<EnemyController>();
        readonly List<Upgrade> taken = new List<Upgrade>();

        Hud hud;
        Room room;
        LuckMeter meter;
        LevelRules region;
        EnemyController boss;
        int regionIndex;
        int pendingSpawns;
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

            Camera gameCamera = Camera.main;
            gameCamera.orthographic = true;
            gameCamera.orthographicSize = CameraSize;
            gameCamera.transform.position = CameraPosition;
            gameCamera.backgroundColor = Backdrop;

            Feel = gameObject.AddComponent<GameFeel>();
            Feel.Init(gameCamera);

            region = LevelRules.Journey[0];
            meter = new LuckMeter(region, rng);
            Player = PlayerController.Spawn(this, meter, gameCamera, heroVisual);
            Player.SetRegion(region);

            hud = gameObject.AddComponent<Hud>();
            hud.Init(meter);
            hud.RefreshRules();
        }

        void Start()
        {
            StartCoroutine(RunJourney());
        }

        void Update()
        {
            hud.SetHearts(Player.Hp, Player.MaxHp);
            if (boss != null) hud.SetBossHealth(boss.Hp, boss.MaxHp);

            var keyboard = Keyboard.current;
            if (running && !Ended && !choosing && keyboard != null && keyboard.escapeKey.wasPressedThisFrame)
                SetPaused(!paused);
        }

        void SetPaused(bool value)
        {
            paused = value;
            Feel.Frozen = value;
            GameSound.Play(paused ? GameSound.UiClick : GameSound.UiBack);

            if (paused) hud.ShowScreen("PAUSED", ControlsHelp, "RESUME", () => SetPaused(false));
            else hud.CloseScreen();
        }

        IEnumerator RunJourney()
        {
            if (!skipMenu) yield return ShowTitle();
            skipMenu = false;
            running = true;

            for (regionIndex = 0; regionIndex < LevelRules.Journey.Length; regionIndex++)
            {
                EnterRegion(LevelRules.Journey[regionIndex]);

                for (int roomIndex = 0; roomIndex <= NormalRooms; roomIndex++)
                {
                    bool isBoss = roomIndex == NormalRooms;
                    yield return EnterRoom(roomIndex, isBoss);
                    if (roomIndex == 0) yield return ShowRegionSign();

                    if (isBoss) SpawnBoss();
                    else yield return SpawnRoomEnemies(roomIndex);

                    while (!Ended && (enemies.Count > 0 || pendingSpawns > 0)) yield return null;
                    if (Ended) yield break;

                    yield return FinishRoom(roomIndex, isBoss);
                }
            }

            Win();
        }

        IEnumerator ShowTitle()
        {
            bool started = false;
            GameSound.Play(GameSound.MusicMenu);
            ShowRoom(0, false);
            hud.ShowScreen("LUCKY ROLL", StoryOpening + "\n\n" + ControlsHelp, "START", () => started = true);
            while (!started) yield return null;
        }

        void EnterRegion(LevelRules next)
        {
            region = next;
            meter.Rules = next;
            Player.SetRegion(next);
            hud.RefreshRules();
        }

        IEnumerator EnterRoom(int roomIndex, bool isBoss)
        {
            ClearProjectiles();
            ShowRoom(regionIndex + roomIndex, isBoss);
            RoomsEntered++;
            GameSound.Play(isBoss ? GameSound.MusicBoss : region.combatMusic);
            hud.SetRoomLabel(isBoss ? $"{region.regionName} - BOSS" : $"{region.regionName} - ROOM {roomIndex + 1}");

            yield return Fade(1f, 0f);
        }

        void ShowRoom(int layoutIndex, bool isBoss)
        {
            room?.Destroy();
            room = new Room(region, layoutIndex, isBoss, region.id == BackdropRegion ? chinaBackdrop : null);
            Player.EnterRoom(Room.PlayerStart);
        }

        IEnumerator ShowRegionSign()
        {
            string lucky = string.Join(", ", region.luckyNumbers);
            string cursed = string.Join(", ", region.cursedNumbers);
            hud.ShowBanner($"{region.regionName}\nHere {lucky} is lucky and {cursed} is cursed.\nGo over {meter.BustLimit} and you bust.");
            yield return new WaitForSeconds(SignSeconds);
            hud.ShowBanner("");
        }

        IEnumerator SpawnRoomEnemies(int roomIndex)
        {
            var (chasers, shooters) = RoomEnemies[roomIndex];
            chasers += regionIndex;

            var waiting = new List<(EnemyKind kind, Vector2 point, GameObject marker)>();
            for (int i = 0; i < chasers + shooters; i++)
            {
                EnemyKind kind = i < chasers ? EnemyKind.Chaser : EnemyKind.Shooter;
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

        void SpawnBoss()
        {
            boss = EnemyController.Spawn(this, EnemyKind.Boss, region, BossSpawn, region.bossHp);
            enemies.Add(boss);
            hud.ShowBoss(region.bossName);
            hud.SetBossHealth(boss.Hp, boss.MaxHp);
            GameSound.Play(GameSound.BossWarning);
        }

        /// <summary>Lets a boss bring in reinforcements, with no warning marker.</summary>
        public void SummonChaser()
        {
            GameSound.Play(GameSound.SpawnWarning);
            SpawnEnemy(EnemyKind.Chaser, PickSpawnPoint());
        }

        void SpawnEnemy(EnemyKind kind, Vector2 point)
        {
            int hp = Mathf.RoundToInt(EnemyController.BaseHp(kind) * (1f + RegionHpGrowth * regionIndex));
            enemies.Add(EnemyController.Spawn(this, kind, region, point, hp));
        }

        GameObject AddSpawnMarker(Vector2 point)
        {
            var marker = new GameObject("Spawn Warning");
            marker.transform.position = point;
            Greybox.AddSprite(marker, Greybox.Circle, SpawnWarning, 4);
            return marker;
        }

        Vector2 PickSpawnPoint()
        {
            float maxX = Room.HalfWidth - 1f;
            float maxY = Room.HalfHeight - 1f;
            var point = new Vector2(maxX, maxY);

            for (int i = 0; i < SpawnAttempts; i++)
            {
                var candidate = new Vector2(Random.Range(-maxX, maxX), Random.Range(-maxY, maxY));
                if (room.IsOpen(candidate) && Vector2.Distance(candidate, Player.Position) >= MinSpawnDistance)
                    return candidate;
            }
            return point;
        }

        IEnumerator FinishRoom(int roomIndex, bool isBoss)
        {
            boss = null;
            hud.HideBoss();
            RemoveAllEnemies();
            ClearProjectiles();

            bool finalRoom = isBoss && regionIndex == LevelRules.Journey.Length - 1;
            GameSound.Play(GameSound.RoomClear);
            if (isBoss && !finalRoom) GameSound.Play(GameSound.MusicMenu);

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
            hud.ShowScreen("THE DICE RUN OUT", "Your luck ended in the " + region.regionName + ".", "TRY AGAIN", Retry);
        }

        void Win()
        {
            Ended = true;
            Won = true;
            GameSound.Play(GameSound.MusicVictory);
            hud.ShowScreen("THE BELL IS SILENT", StoryEnding, "PLAY AGAIN", Restart);
        }

        static void Retry()
        {
            skipMenu = true;
            Restart();
        }

        static void Restart()
        {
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
