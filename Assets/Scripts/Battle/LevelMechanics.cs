using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace LuckyNumber
{
    /// <summary>Something solid in a room that reacts to being hit by a die.</summary>
    public class RoomProp : MonoBehaviour
    {
        public System.Action<RoomProp, int> Hit { get; set; }
    }

    /// <summary>
    /// What makes a level play differently. The dice, totals and enemies are shared; each level
    /// adds one rule that changes what a good decision looks like there.
    /// </summary>
    public abstract class LevelMechanic
    {
        protected readonly ArenaGame game;

        protected LevelMechanic(ArenaGame game)
        {
            this.game = game;
        }

        protected PlayerController Player => game.Player;

        public static LevelMechanic For(LevelRules level, ArenaGame game)
        {
            switch (level.id)
            {
                case "china": return new LanternRule(game);
                case "vegas": return new CasinoRule(game);
                case "japan": return new TollRule(game);
                case "india": return new MokshaRule(game);
                case "arabia": return new EyeRule(game, level);
                case "russia": return new TicketRule(game);
                default: return new ToyolRule(game);
            }
        }

        /// <summary>A line about the rule's current state, shown above the track.</summary>
        public virtual string Status => "";

        /// <summary>A number to pick out on the track, or 0 for none.</summary>
        public virtual int Target => 0;

        public virtual void OnRoomStarted(bool boss) { }
        public virtual void OnBossSpawned(EnemyController boss) { }
        public virtual void OnDieScored(int face) { }
        public virtual void OnDetonated(int total) { }
        public virtual void Tick() { }
        public virtual void OnEnemySpawned(EnemyController enemy) { }
        public virtual void OnDieMissed(Vector2 point) { }

        /// <summary>What landing on this enemy adds to the total.</summary>
        public virtual int ScoreFor(EnemyController enemy, int face) => face;

        /// <summary>A chaser's lunge connected. Returns true if the rule replaces the damage.</summary>
        public virtual bool OnChaserHit(EnemyController enemy) => false;

        protected void PlaceProps(string art, int count, System.Action<RoomProp, int> hit)
        {
            for (int i = 0; i < count; i++)
            {
                Vector2 point = game.PickOpenPoint();
                game.CurrentRoom.AddProp(Art.Get(art), point).Hit = hit;
            }
        }
    }

    /// <summary>Level 1: lanterns are bombs that also count as a hit, and fire scares the Nian.</summary>
    public class LanternRule : LevelMechanic
    {
        const string LanternArt = "prop/lantern";
        const int RoomLanterns = 5;
        const int BossLanterns = 7;
        const int LanternDamage = 10;
        const float BlastRadius = 2.6f;
        const float ChainRadius = 3.6f;
        const float ChainDelay = 0.15f;
        const float NianReach = 4f;
        const float NianStunSeconds = 3f;

        readonly List<RoomProp> lanterns = new List<RoomProp>();

        public LanternRule(ArenaGame game) : base(game) { }

        public override void OnRoomStarted(bool boss)
        {
            lanterns.Clear();
            for (int i = 0; i < (boss ? BossLanterns : RoomLanterns); i++)
            {
                RoomProp lantern = game.CurrentRoom.AddProp(Art.Get(LanternArt), game.PickOpenPoint());
                lantern.Hit = OnHit;
                lanterns.Add(lantern);
            }
        }

        void OnHit(RoomProp lantern, int face)
        {
            Player.OnPropHit(face);
            Ignite(lantern);
        }

        void Ignite(RoomProp lantern)
        {
            if (lantern == null || !lanterns.Remove(lantern)) return;

            Vector2 center = lantern.transform.position;
            Object.Destroy(lantern.gameObject);

            GameSound.Play(GameSound.BlastNormal);
            game.ShowBlast(center, false, BlastRadius);
            game.Feel.Shake(0.25f);

            foreach (var enemy in game.EnemiesWithin(center, BlastRadius))
                enemy.TakeDamage(LanternDamage, ((Vector2)enemy.transform.position - center).normalized);

            foreach (var enemy in game.EnemiesWithin(center, NianReach))
            {
                if (!enemy.IsBoss || enemy.IsStunned) continue;
                enemy.Stun(NianStunSeconds);
                game.Feel.Popup((Vector2)enemy.transform.position + Vector2.up * 2f, Loc.T("nian.stunned"), ArenaGame.Gold);
            }

            var neighbours = lanterns.FindAll(other => Vector2.Distance(other.transform.position, center) <= ChainRadius);
            foreach (var next in neighbours) game.StartCoroutine(IgniteLater(next));
        }

        IEnumerator IgniteLater(RoomProp lantern)
        {
            yield return new WaitForSeconds(ChainDelay);
            Ignite(lantern);
        }
    }

    /// <summary>
    /// Level 2: cards score their printed number, so choosing a target is choosing your total.
    /// Slot machines are an optional gamble that costs coins.
    /// </summary>
    public class CasinoRule : LevelMechanic
    {
        const string SlotArt = "prop/slot";
        const int RoomSlots = 2;
        const int MinCard = 2;
        const int MaxCard = 10;
        const int SpinCost = 3;
        const int JackpotDamage = 30;
        const int JackpotCoins = 30;
        const int BellCoins = 15;
        const int ThirteenChasers = 2;
        const float SpinCooldown = 0.6f;

        float nextSpinAt;

        public CasinoRule(ArenaGame game) : base(game) { }

        public override void OnRoomStarted(bool boss)
        {
            PlaceProps(SlotArt, RoomSlots, Spin);
        }

        public override void OnEnemySpawned(EnemyController enemy)
        {
            if (enemy.IsChaser) enemy.ShowCard(Random.Range(MinCard, MaxCard + 1));
        }

        public override int ScoreFor(EnemyController enemy, int face)
        {
            return enemy.CardValue > 0 ? enemy.CardValue : face;
        }

        void Spin(RoomProp slot, int face)
        {
            if (Time.time < nextSpinAt) return;
            nextSpinAt = Time.time + SpinCooldown;

            Vector2 above = (Vector2)slot.transform.position + Vector2.up * 1.2f;
            if (!game.SpendCoins(SpinCost))
            {
                GameSound.Play(GameSound.UiDeny);
                game.Feel.Popup(above, Loc.T("slot.broke"), ArenaGame.Calm);
                return;
            }

            float roll = Random.value;
            if (roll < 0.06f) Jackpot(above);
            else if (roll < 0.3f) Pay(above, BellCoins, "slot.bells");
            else if (roll < 0.6f) Cherry(above);
            else if (roll < 0.85f) game.Feel.Popup(above, Loc.T("slot.lemon"), Color.white);
            else Thirteen(above);
        }

        void Jackpot(Vector2 above)
        {
            GameSound.Play(GameSound.BlastLucky);
            game.Feel.Popup(above, Loc.T("slot.jackpot"), ArenaGame.Gold);
            game.AddCoins(JackpotCoins);
            game.ShowBlast(Player.Position, true, 1f);
            foreach (var enemy in new List<EnemyController>(game.Enemies))
                enemy.TakeDamage(JackpotDamage, Vector2.up);
        }

        void Pay(Vector2 above, int coins, string message)
        {
            GameSound.Play(GameSound.LootCoin);
            game.AddCoins(coins);
            game.Feel.Popup(above, Loc.T(message), ArenaGame.Gold);
        }

        void Cherry(Vector2 above)
        {
            GameSound.Play(GameSound.LootCoin);
            Player.Heal(1);
            game.Feel.Popup(above, Loc.T("slot.cherry"), ArenaGame.Mend);
        }

        void Thirteen(Vector2 above)
        {
            game.Feel.Popup(above, Loc.T("slot.thirteen"), ArenaGame.Curse);
            Player.SufferCurse(above);
            for (int i = 0; i < ThirteenChasers; i++) game.SummonChaser();
        }
    }

    /// <summary>Level 3: a rhythm of tolls. Stillness at the toll is rewarded, movement is cursed.</summary>
    public class TollRule : LevelMechanic
    {
        const float SecondsBetweenTolls = 9f;
        const float WarningSeconds = 1.4f;
        const float RingRadius = 7f;

        float tollAt;
        bool warned;

        public TollRule(ArenaGame game) : base(game) { }

        public override void OnRoomStarted(bool boss)
        {
            tollAt = Time.time + SecondsBetweenTolls;
            warned = false;
        }

        public override void Tick()
        {
            if (game.Enemies.Count == 0 || !game.PlayerHasControl) return;

            if (!warned && Time.time >= tollAt - WarningSeconds)
            {
                warned = true;
                GameSound.Play(GameSound.SpawnWarning);
                game.ShowNotice(Loc.T("toll.warn"), WarningSeconds);
            }

            if (Time.time < tollAt) return;

            tollAt = Time.time + SecondsBetweenTolls;
            warned = false;
            Toll();
        }

        void Toll()
        {
            GameSound.Play(GameSound.Bell);
            game.ShowBlast(Player.Position, false, RingRadius);
            foreach (var enemy in game.Enemies) enemy.Trait?.OnBellToll();

            Vector2 above = Player.Position + Vector2.up * 1.7f;
            if (Player.IsMoving)
            {
                Player.SufferCurse(above);
                return;
            }

            Player.GrantLuckyBlast();
            game.Feel.Popup(above, Loc.T("toll.still"), ArenaGame.Gold);
        }
    }

    /// <summary>
    /// Level 4: toyol go for your total instead of your health, so a big total is a target to
    /// protect. They love marbles, and a missed die leaves one behind.
    /// </summary>
    public class ToyolRule : LevelMechanic
    {
        const string MarbleArt = "prop/marble";
        const float MarbleSeconds = 4f;
        const float LureReach = 7f;

        public ToyolRule(ArenaGame game) : base(game) { }

        public override bool OnChaserHit(EnemyController enemy)
        {
            int total = Player.Meter.Total;
            if (total == 0 || enemy.IsThief) return false;

            Player.Meter.Clear();
            enemy.StealAndFlee(total);
            GameSound.Play(GameSound.Curse);
            game.Feel.Popup(Player.Position + Vector2.up * 1.7f, Loc.F("toyol.stole", total), ArenaGame.Curse);
            return true;
        }

        public override void OnDieMissed(Vector2 point)
        {
            var marble = new GameObject("Marble");
            marble.transform.position = point;
            Greybox.AddSprite(marble, Art.Get(MarbleArt), Color.white, 3);
            Object.Destroy(marble, MarbleSeconds);

            foreach (var enemy in game.Enemies)
                if (enemy.IsChaser && !enemy.IsThief && Vector2.Distance(enemy.transform.position, point) <= LureReach)
                    enemy.Distract(point, MarbleSeconds);
        }
    }

    /// <summary>
    /// Level 5: the floor is a Moksha Patam board. Ladders and snakes move the total by five and a
    /// shagun coin by one, so walking steers the total. The Vetala asks for an exact number.
    /// </summary>
    public class MokshaRule : LevelMechanic
    {
        const string LadderArt = "prop/ladder";
        const string SnakeArt = "prop/snake";
        const string CoinArt = "prop/shagun";
        const int LadderStep = 5;
        const int SnakeStep = -5;
        const int CoinStep = 1;
        const int RoomLadders = 3;
        const int RoomSnakes = 3;
        const int RoomCoins = 4;
        const float StepReach = 0.8f;
        const float RegrowSeconds = 8f;
        const float RiddleSeconds = 12f;
        const float AnsweredStunSeconds = 3f;
        const int UnansweredChasers = 2;
        const int LowestRiddle = 6;
        const int RiddleAttempts = 20;

        class Tile
        {
            public GameObject Marker;
            public string Art;
            public int Step;
        }

        readonly List<Tile> tiles = new List<Tile>();
        int riddle;
        float riddleEndsAt;

        public MokshaRule(ArenaGame game) : base(game) { }

        public override int Target => riddle;

        public override string Status => riddle > 0
            ? Loc.F("vetala.asks", riddle, Mathf.Max(0, Mathf.CeilToInt(riddleEndsAt - Time.time)))
            : "";

        public override void OnRoomStarted(bool boss)
        {
            tiles.Clear();
            riddle = 0;

            for (int i = 0; i < RoomLadders; i++) AddTile(LadderArt, LadderStep);
            for (int i = 0; i < RoomSnakes; i++) AddTile(SnakeArt, SnakeStep);
            for (int i = 0; i < RoomCoins; i++) AddTile(CoinArt, CoinStep);
        }

        void AddTile(string art, int step)
        {
            GameObject marker = game.CurrentRoom.AddDecal(Art.Get(art), game.PickOpenPoint());
            tiles.Add(new Tile { Marker = marker, Art = art, Step = step });
        }

        public override void Tick()
        {
            if (!game.PlayerHasControl) return;

            CheckSteps();
            if (game.Boss != null) TickRiddle();
        }

        void CheckSteps()
        {
            for (int i = tiles.Count - 1; i >= 0; i--)
            {
                Tile tile = tiles[i];
                if (Vector2.Distance(tile.Marker.transform.position, Player.Feet) > StepReach) continue;

                tiles.RemoveAt(i);
                Object.Destroy(tile.Marker);
                Vector2 above = Player.Position + Vector2.up * 2.2f;
                string signed = tile.Step > 0 ? "+" + tile.Step : tile.Step.ToString();
                game.Feel.Popup(above, signed, tile.Step > 0 ? ArenaGame.Gold : ArenaGame.Calm);
                GameSound.Play(tile.Step > 0 ? GameSound.LootCoin : GameSound.DiceMiss);
                Player.AddToTotal(tile.Step);
                game.StartCoroutine(Regrow(tile, game.CurrentRoom));
            }
        }

        /// <summary>The closest tile to a point, for monkeys to raid.</summary>
        public bool NearestTile(Vector2 point, out Vector2 found)
        {
            found = point;
            float best = float.MaxValue;
            foreach (Tile tile in tiles)
            {
                float distance = Vector2.Distance(tile.Marker.transform.position, point);
                if (distance >= best) continue;
                best = distance;
                found = tile.Marker.transform.position;
            }
            return tiles.Count > 0;
        }

        /// <summary>Takes the tile at a point off the board. It grows back as usual.</summary>
        public void StealTile(Vector2 point)
        {
            Tile tile = tiles.Find(candidate => (Vector2)candidate.Marker.transform.position == point);
            if (tile == null) return;

            tiles.Remove(tile);
            Object.Destroy(tile.Marker);
            game.StartCoroutine(Regrow(tile, game.CurrentRoom));
        }

        IEnumerator Regrow(Tile tile, Room room)
        {
            yield return new WaitForSeconds(RegrowSeconds);
            if (game.CurrentRoom == room) AddTile(tile.Art, tile.Step);
        }

        void TickRiddle()
        {
            if (riddle == 0)
            {
                AskRiddle();
                return;
            }

            if (Time.time < riddleEndsAt) return;

            game.ShowNotice(Loc.T("vetala.silence"), 1.2f);
            GameSound.Play(GameSound.Curse);
            for (int i = 0; i < UnansweredChasers; i++) game.SummonChaser();
            AskRiddle();
        }

        void AskRiddle()
        {
            riddleEndsAt = Time.time + RiddleSeconds;
            LuckMeter meter = Player.Meter;
            for (int i = 0; i < RiddleAttempts; i++)
            {
                riddle = Random.Range(LowestRiddle, meter.BustLimit + 1);
                if (meter.Rules.Judge(riddle) == Fortune.Normal) return;
            }
        }

        public override void OnDetonated(int total)
        {
            if (riddle == 0 || total != riddle || game.Boss == null) return;

            game.Boss.Stun(AnsweredStunSeconds);
            game.ShowNotice(Loc.T("vetala.answered"), 1.2f);
            GameSound.Play(GameSound.LuckyReady);
            AskRiddle();
        }
    }

    /// <summary>
    /// Level 6: no number is cursed here, but the evil eye stares at one, and moves on. A die that
    /// strikes an eye shuts it for a while and counts as five, whatever its face says.
    /// </summary>
    public class EyeRule : LevelMechanic
    {
        const string EyeArt = "prop/eye";
        const int RoomEyes = 2;
        const int BossEyes = 3;
        const int KhamsaScore = 5;
        const float StareSeconds = 15f;
        const float ShutSeconds = 8f;
        const int LowestStare = 6;
        const int StareAttempts = 20;

        readonly LevelRules rules;
        float moveAt;

        public EyeRule(ArenaGame game, LevelRules rules) : base(game)
        {
            this.rules = rules;
            rules.cursedNumbers = new int[0];
        }

        public override string Status => rules.cursedNumbers.Length > 0
            ? Loc.F("eye.status", rules.cursedNumbers[0])
            : Loc.T("eye.shut");

        public override void OnRoomStarted(bool boss)
        {
            Stare();
            PlaceProps(EyeArt, boss ? BossEyes : RoomEyes, Shut);
        }

        public override void Tick()
        {
            if (game.Enemies.Count > 0 && game.PlayerHasControl && Time.time >= moveAt) Stare();
        }

        void Stare()
        {
            moveAt = Time.time + StareSeconds;
            LuckMeter meter = Player.Meter;
            for (int i = 0; i < StareAttempts; i++)
            {
                int number = Random.Range(LowestStare, meter.BustLimit);
                if (number == meter.Total || System.Array.IndexOf(rules.luckyNumbers, number) >= 0) continue;

                rules.cursedNumbers = new[] { number };
                break;
            }
            game.RefreshRules();
        }

        void Shut(RoomProp eye, int face)
        {
            Object.Destroy(eye.gameObject);
            rules.cursedNumbers = new int[0];
            moveAt = Time.time + ShutSeconds;
            game.RefreshRules();

            GameSound.Play(GameSound.LootUpgrade);
            game.Feel.Popup((Vector2)eye.transform.position + Vector2.up * 1.2f, Loc.T("eye.khamsa"), ArenaGame.Gold);
            Player.AddToTotal(KhamsaScore);
        }
    }

    /// <summary>
    /// Level 7: an even blast is weak, because even numbers are for funerals. Six landed dice fill
    /// a tram ticket, and it is a lucky ticket if both halves add up the same. Koschei cannot be
    /// hurt until his death is found: chest, hare, duck, egg, then the needle.
    /// </summary>
    public class TicketRule : LevelMechanic
    {
        const int TicketLength = 6;
        const int HalfTicket = 3;
        const int LuckyTicketHeal = 1;
        const int LuckyTicketCoins = 10;
        const string EmptyDigit = "\u00B7";

        struct Link
        {
            public string Art;
            public string Key;
            public int Hits;
            public float Speed;

            public Link(string art, string key, int hits, float speed)
            {
                Art = art;
                Key = key;
                Hits = hits;
                Speed = speed;
            }
        }

        static readonly Link[] Chain =
        {
            new Link("prop/chest", "koschei.chest", 4, 0f),
            new Link("prop/hare", "koschei.hare", 3, 3.6f),
            new Link("prop/duck", "koschei.duck", 3, 4.4f),
            new Link("prop/egg", "koschei.egg", 2, 0f),
            new Link("prop/needle", "koschei.needle", 1, 0f),
        };

        readonly List<int> digits = new List<int>();
        EnemyController koschei;
        int link;
        int hitsLeft;

        public TicketRule(ArenaGame game) : base(game) { }

        bool HuntingDeath => koschei != null && koschei.IsDeathless;

        public override string Status => HuntingDeath ? Loc.T(Chain[link].Key) : Loc.F("ticket.status", Half(0), Half(HalfTicket));

        string Half(int start)
        {
            var shown = new string[HalfTicket];
            for (int i = 0; i < HalfTicket; i++)
                shown[i] = start + i < digits.Count ? digits[start + i].ToString() : EmptyDigit;
            return string.Join(" ", shown);
        }

        public override void OnRoomStarted(bool boss)
        {
            digits.Clear();
            koschei = null;
        }

        public override void OnBossSpawned(EnemyController boss)
        {
            koschei = boss;
            boss.IsDeathless = true;
            link = -1;
            NextLink(game.PickOpenPoint());
        }

        void NextLink(Vector2 point)
        {
            link++;
            if (link >= Chain.Length)
            {
                koschei.IsDeathless = false;
                GameSound.Play(GameSound.BlastLucky);
                game.ShowNotice(Loc.T("koschei.mortal"), 2f);
                return;
            }

            hitsLeft = Chain[link].Hits;
            RoomProp carrier = game.CurrentRoom.AddProp(Art.Get(Chain[link].Art), point);
            carrier.Hit = OnCarrierHit;
            if (Chain[link].Speed > 0f) carrier.gameObject.AddComponent<Runner>().Run(Player, Chain[link].Speed);
            game.ShowNotice(Loc.T(Chain[link].Key), 1.5f);
        }

        void OnCarrierHit(RoomProp carrier, int face)
        {
            Player.OnPropHit(face);
            hitsLeft--;
            if (hitsLeft > 0)
            {
                game.Feel.Popup((Vector2)carrier.transform.position + Vector2.up, hitsLeft.ToString(), ArenaGame.Gold);
                return;
            }

            Vector2 point = carrier.transform.position;
            Object.Destroy(carrier.gameObject);
            NextLink(point);
        }

        public override void OnDieScored(int face)
        {
            digits.Add(face);
            if (digits.Count < TicketLength) return;

            int first = digits[0] + digits[1] + digits[2];
            int second = digits[3] + digits[4] + digits[5];
            digits.Clear();

            Vector2 above = Player.Position + Vector2.up * 2.2f;
            if (first != second)
            {
                game.Feel.Popup(above, Loc.T("ticket.plain"), ArenaGame.Calm);
                return;
            }

            GameSound.Play(GameSound.LootUpgrade);
            Player.GrantLuckyBlast();
            Player.Heal(LuckyTicketHeal);
            game.AddCoins(LuckyTicketCoins);
            game.ShowNotice(Loc.T("ticket.lucky"), 2f);
        }
    }

    /// <summary>Keeps a prop running from the player, sliding along the walls when cornered.</summary>
    public class Runner : MonoBehaviour
    {
        const float WallMargin = 1.5f;
        const float Wander = 0.6f;
        const float WanderRate = 2f;

        PlayerController chaser;
        float speed;

        public void Run(PlayerController from, float pace)
        {
            chaser = from;
            speed = pace;
        }

        void Update()
        {
            Vector2 here = transform.position;
            Vector2 away = (here - chaser.Position).normalized;
            float sway = Mathf.Sin(Time.time * WanderRate) * Wander;
            Vector2 step = (away + new Vector2(-away.y, away.x) * sway).normalized * (speed * Time.deltaTime);

            float maxX = Room.HalfWidth - WallMargin;
            float maxY = Room.HalfHeight - WallMargin;
            transform.position = new Vector2(Mathf.Clamp(here.x + step.x, -maxX, maxX), Mathf.Clamp(here.y + step.y, -maxY, maxY));
        }
    }
}
