using System.Collections.Generic;
using UnityEngine;

namespace LuckyNumber
{
    /// <summary>
    /// What makes an enemy belong to its level. The shared controller handles health, knockback and
    /// the plain chase; a trait changes how that one kind moves, scores, or takes damage.
    /// </summary>
    public abstract class EnemyTrait
    {
        protected ArenaGame game;
        protected EnemyController self;

        protected PlayerController Player => game.Player;
        protected Vector2 Here => self.transform.position;
        protected Vector2 ToPlayer => Player.Position - Here;

        public static EnemyTrait For(LevelRules region, EnemyKind kind)
        {
            switch (region.id + "/" + kind)
            {
                case "china/Chaser": return new BurstingLantern();
                case "china/Shooter": return new FusedFirecracker();
                case "china/Special": return new GoldIngot();
                case "vegas/Shooter": return new BouncingChip();
                case "vegas/Special": return new Joker();
                case "japan/Chaser": return new WatchfulUmbrella();
                case "japan/Shooter": return new DriftingSpirit();
                case "japan/Special": return new StoneGuardian();
                case "malaysia/Shooter": return new GuardingLamp();
                case "malaysia/Special": return new Kancil();
                case "india/Chaser": return new BlinkingGhost();
                case "india/Shooter": return new SnakeOnTheBoard();
                case "india/Special": return new TempleMonkey();
                case "arabia/Chaser": return new DisguisedGhoul();
                case "arabia/Shooter": return new HiddenWisp();
                case "arabia/Special": return new Mirage();
                case "russia/Chaser": return new WolfPack();
                case "russia/Shooter": return new OddSpirit();
                case "russia/Special": return new NestingDoll(3);
                default: return null;
            }
        }

        public void Bind(ArenaGame game, EnemyController self)
        {
            this.game = game;
            this.self = self;
            OnSpawned();
        }

        /// <summary>Its health relative to the level's chaser.</summary>
        public virtual float HpScale => 1f;

        /// <summary>A multiplier on walking speed.</summary>
        public virtual float SpeedScale => 1f;

        public virtual bool HurtsOnTouch => false;

        /// <summary>False stops a shooter from using the ordinary aimed shot.</summary>
        public virtual bool Shoots => true;

        /// <summary>True holds the ordinary attack, as when waiting in disguise.</summary>
        public virtual bool IsWaiting => false;

        protected virtual void OnSpawned() { }

        public virtual void Tick() { }

        /// <summary>Returns true and a velocity to replace the ordinary walk.</summary>
        public virtual bool Moves(out Vector2 velocity)
        {
            velocity = Vector2.zero;
            return false;
        }

        /// <summary>What a landed die adds to the total.</summary>
        public virtual int ScoreFor(int face) => face;

        /// <param name="face">The die's face, or 0 for anything that is not a die.</param>
        public virtual int AdjustDamage(int damage, int face) => damage;

        public virtual void OnDamaged() { }

        public virtual void OnDied() { }

        public virtual void OnBellToll() { }

        public virtual Color Tint(Color color) => color;

        protected Vector2 AwayFromPlayer(float speed, float sway)
        {
            Vector2 away = -ToPlayer.normalized;
            var side = new Vector2(-away.y, away.x);
            Vector2 run = (away + side * (Mathf.Sin(Time.time * 5f) * sway)).normalized;

            // Against a wall, running straight away goes nowhere, so slide along it.
            if (Mathf.Abs(Here.x) > Room.HalfWidth - 1.5f) run.x = -Mathf.Sign(Here.x) * 0.3f;
            if (Mathf.Abs(Here.y) > Room.HalfHeight - 1.5f) run.y = -Mathf.Sign(Here.y) * 0.3f;
            return run.normalized * speed;
        }

        /// <summary>Leaves the room with no reward.</summary>
        protected void Leave()
        {
            game.OnEnemyEscaped(self);
            Object.Destroy(self.gameObject);
        }
    }

    /// <summary>China: bursts a moment after it dies, hurting anything near, so kill it at range.</summary>
    public class BurstingLantern : EnemyTrait
    {
        const float Radius = 2f;
        const float Delay = 0.5f;
        const int EnemyDamage = 10;

        public override void OnDied() => game.DelayedBurst(Here, Radius, Delay, EnemyDamage);
    }

    /// <summary>China: runs at the player and goes off. Shooting it first blows up whatever is nearby.</summary>
    public class FusedFirecracker : EnemyTrait
    {
        const float RunSpeed = 3.4f;
        const float LightReach = 2.4f;
        const float FuseSeconds = 0.9f;
        const float Radius = 2.4f;
        const int EnemyDamage = 12;

        float blowsAt;

        public override bool Shoots => false;

        public override bool Moves(out Vector2 velocity)
        {
            velocity = blowsAt > 0f ? Vector2.zero : ToPlayer.normalized * RunSpeed;
            return true;
        }

        public override void Tick()
        {
            if (blowsAt == 0f && ToPlayer.magnitude <= LightReach) blowsAt = Time.time + FuseSeconds;
            if (blowsAt == 0f || Time.time < blowsAt) return;

            game.DelayedBurst(Here, Radius, 0f, EnemyDamage);
            Leave();
        }

        public override Color Tint(Color color) => blowsAt > 0f && Mathf.Sin(Time.time * 30f) > 0f ? Color.red : color;

        public override void OnDied() => game.DelayedBurst(Here, Radius, 0.1f, EnemyDamage);
    }

    /// <summary>China: a fleeing gold ingot. Catching it is worth 8, the luckiest number there is.</summary>
    public class GoldIngot : EnemyTrait
    {
        const float RunSpeed = 3.8f;
        const float StaysSeconds = 9f;
        const int Coins = 12;
        const int Score = 8;

        float leavesAt;

        public override float HpScale => 0.6f;

        protected override void OnSpawned()
        {
            leavesAt = Time.time + StaysSeconds;
            self.ShowTag(Score.ToString());
        }

        public override int ScoreFor(int face) => Score;

        public override bool Moves(out Vector2 velocity)
        {
            velocity = AwayFromPlayer(RunSpeed, 0.6f);
            return true;
        }

        public override void Tick()
        {
            if (Time.time >= leavesAt) Leave();
        }

        public override void OnDied() => game.AddCoins(Coins);
    }

    /// <summary>Las Vegas: skims around the room like a spun chip, bouncing off every wall.</summary>
    public class BouncingChip : EnemyTrait
    {
        const float Speed = 5f;
        const float LookAhead = 0.3f;
        static readonly RaycastHit2D[] Hits = new RaycastHit2D[4];

        Vector2 heading;

        public override bool Shoots => false;
        public override bool HurtsOnTouch => true;

        protected override void OnSpawned()
        {
            heading = Random.insideUnitCircle.normalized;
        }

        public override bool Moves(out Vector2 velocity)
        {
            int count = self.Collider.Cast(heading, Hits, LookAhead);
            for (int i = 0; i < count; i++)
            {
                if (Hits[i].collider.attachedRigidbody != null) continue;
                heading = Vector2.Reflect(heading, Hits[i].normal);
                break;
            }

            velocity = heading * Speed;
            return true;
        }
    }

    /// <summary>Las Vegas: landing a die on the Joker doubles the total, bust or not.</summary>
    public class Joker : EnemyTrait
    {
        const float Speed = 3f;
        const float TurnSeconds = 0.8f;

        Vector2 heading;
        float turnAt;

        protected override void OnSpawned() => self.ShowTag("x2");

        public override int ScoreFor(int face) => Mathf.Max(face, Player.Meter.Total);

        public override bool Moves(out Vector2 velocity)
        {
            if (Time.time >= turnAt)
            {
                turnAt = Time.time + TurnSeconds;
                heading = (Random.insideUnitCircle.normalized + ToPlayer.normalized * 0.4f).normalized;
            }

            velocity = heading * Speed;
            return true;
        }
    }

    /// <summary>Japan: it only comes for you while you move. Stand still and it stops too.</summary>
    public class WatchfulUmbrella : EnemyTrait
    {
        const float MovingSpeed = 1.5f;

        public override float SpeedScale => MovingSpeed;
        public override bool IsWaiting => !Player.IsMoving;

        public override bool Moves(out Vector2 velocity)
        {
            velocity = Vector2.zero;
            return !Player.IsMoving;
        }
    }

    /// <summary>Japan: a spirit that drifts straight through walls and blocks.</summary>
    public class DriftingSpirit : EnemyTrait
    {
        const float Speed = 1.8f;
        const float PreferredDistance = 5f;
        const float WallMargin = 1f;
        const float EdgePull = 4f;

        protected override void OnSpawned() => self.Collider.isTrigger = true;

        public override bool Moves(out Vector2 velocity)
        {
            float distance = ToPlayer.magnitude;
            velocity = Mathf.Abs(distance - PreferredDistance) < 1f
                ? Vector2.zero
                : ToPlayer.normalized * (distance > PreferredDistance ? Speed : -Speed);
            velocity = KeptInRoom(velocity);
            return true;
        }

        /// <summary>
        /// It drifts through blocks but not out of the room, where no die could reach it. The limit
        /// tightens with the distance to the edge, so it settles there and comes back if knocked past.
        /// </summary>
        Vector2 KeptInRoom(Vector2 wanted)
        {
            float width = Room.HalfWidth - WallMargin;
            float height = Room.HalfHeight - WallMargin;
            wanted.x = Mathf.Clamp(wanted.x, (-width - Here.x) * EdgePull, (width - Here.x) * EdgePull);
            wanted.y = Mathf.Clamp(wanted.y, (-height - Here.y) * EdgePull, (height - Here.y) * EdgePull);
            return wanted;
        }
    }

    /// <summary>Japan: solid stone that nothing can hurt, until the bell tolls and cracks it.</summary>
    public class StoneGuardian : EnemyTrait
    {
        const float Speed = 1.3f;
        const float CrackedSeconds = 4.5f;

        static readonly Color Cracked = new Color(1f, 0.55f, 0.45f);

        float crackedUntil;

        bool IsCracked => Time.time < crackedUntil;

        public override float HpScale => 2f;
        public override bool HurtsOnTouch => true;

        public override bool Moves(out Vector2 velocity)
        {
            velocity = IsCracked ? Vector2.zero : ToPlayer.normalized * Speed;
            return true;
        }

        public override int AdjustDamage(int damage, int face) => IsCracked ? damage : 0;

        public override void OnBellToll() => crackedUntil = Time.time + CrackedSeconds;

        public override Color Tint(Color color) => IsCracked ? Cracked : color;
    }

    /// <summary>Malaysia: the lamp's glow halves all damage to nearby enemies. Put it out first.</summary>
    public class GuardingLamp : EnemyTrait
    {
        const float Reach = 3.5f;
        const float CheckSeconds = 0.25f;
        static readonly Color Glow = new Color(1f, 0.8f, 0.4f, 0.14f);

        float nextCheckAt;

        protected override void OnSpawned()
        {
            var glow = new GameObject("Lamp Glow");
            glow.transform.SetParent(self.transform, false);
            glow.transform.localScale = Vector3.one * (Reach * 2f);
            Greybox.AddSprite(glow, Greybox.Circle, Glow, 4);
        }

        public override void Tick()
        {
            if (Time.time < nextCheckAt) return;
            nextCheckAt = Time.time + CheckSeconds;

            foreach (var enemy in game.EnemiesWithin(Here, Reach))
                if (enemy != self) enemy.Shield(CheckSeconds * 2f);
        }
    }

    /// <summary>Malaysia: Sang Kancil the trickster. Hard to catch, but it jumps you to a lucky number.</summary>
    public class Kancil : EnemyTrait
    {
        const float RunSpeed = 4.4f;
        const float StaysSeconds = 10f;

        float leavesAt;

        public override float HpScale => 0.6f;

        protected override void OnSpawned() => leavesAt = Time.time + StaysSeconds;

        public override int ScoreFor(int face)
        {
            int total = Player.Meter.Total;
            int best = int.MaxValue;
            foreach (int lucky in Player.Meter.Rules.luckyNumbers)
                if (lucky > total) best = Mathf.Min(best, lucky);
            return best == int.MaxValue ? face : best - total;
        }

        public override bool Moves(out Vector2 velocity)
        {
            velocity = AwayFromPlayer(RunSpeed, 1.2f);
            return true;
        }

        public override void Tick()
        {
            if (Time.time >= leavesAt) Leave();
        }
    }

    /// <summary>India: blinks out when struck and returns right behind you.</summary>
    public class BlinkingGhost : EnemyTrait
    {
        const float GoneSeconds = 0.8f;
        const float ReturnDistance = 3f;

        float backAt;

        public override bool IsWaiting => backAt > 0f;

        public override int AdjustDamage(int damage, int face) => backAt > 0f ? 0 : damage;

        public override void OnDamaged()
        {
            if (backAt == 0f) backAt = Time.time + GoneSeconds;
        }

        public override void Tick()
        {
            if (backAt == 0f || Time.time < backAt) return;

            backAt = 0f;
            Vector2 behind = Player.Position - Player.Aim * ReturnDistance;
            if (game.CurrentRoom.IsOpen(behind) && Mathf.Abs(behind.x) < Room.HalfWidth - 1f && Mathf.Abs(behind.y) < Room.HalfHeight - 1f)
                self.transform.position = behind;
        }

        public override bool Moves(out Vector2 velocity)
        {
            velocity = Vector2.zero;
            return backAt > 0f;
        }

        public override Color Tint(Color color)
        {
            if (backAt > 0f) color.a = 0.15f;
            return color;
        }
    }

    /// <summary>India: like the snakes on the board, landing on one takes away from the total.</summary>
    public class SnakeOnTheBoard : EnemyTrait
    {
        protected override void OnSpawned() => self.ShowTag("-");

        public override int ScoreFor(int face) => -face;
    }

    /// <summary>India: raids the board for tiles, and a die on it adds exactly one.</summary>
    public class TempleMonkey : EnemyTrait
    {
        const float RunSpeed = 3.6f;
        const float GrabReach = 0.8f;

        public override float HpScale => 0.8f;

        protected override void OnSpawned() => self.ShowTag("+1");

        public override int ScoreFor(int face) => 1;

        public override bool Moves(out Vector2 velocity)
        {
            var board = game.Mechanic as MokshaRule;
            if (board == null || !board.NearestTile(Here, out Vector2 tile))
            {
                velocity = AwayFromPlayer(RunSpeed, 0.8f);
                return true;
            }

            Vector2 toTile = tile - Here;
            if (toTile.magnitude <= GrabReach) board.StealTile(tile);
            velocity = toTile.normalized * RunSpeed;
            return true;
        }
    }

    /// <summary>Arabia: a ghoul waits as a harmless jar until you walk too close.</summary>
    public class DisguisedGhoul : EnemyTrait
    {
        const float RevealReach = 3.2f;

        bool revealed;

        public override bool IsWaiting => !revealed;

        protected override void OnSpawned() => self.Disguise(Art.Get("prop/jar"));

        public override bool Moves(out Vector2 velocity)
        {
            velocity = Vector2.zero;
            return !revealed;
        }

        void Reveal()
        {
            revealed = true;
            self.Disguise(null);
            GameSound.Play(GameSound.SpawnWarning);
        }

        public override void Tick()
        {
            if (!revealed && ToPlayer.magnitude <= RevealReach) Reveal();
        }

        public override void OnDamaged()
        {
            if (!revealed) Reveal();
        }
    }

    /// <summary>Arabia: nearly unseen, showing itself only as it takes aim or gets hit.</summary>
    public class HiddenWisp : EnemyTrait
    {
        const float HiddenAlpha = 0.14f;
        const float ShownSeconds = 1f;

        float shownUntil;

        public override void OnDamaged() => shownUntil = Time.time + ShownSeconds;

        public override Color Tint(Color color)
        {
            if (self.IsTakingAim) shownUntil = Time.time + ShownSeconds;
            if (Time.time >= shownUntil) color.a = HiddenAlpha;
            return color;
        }
    }

    /// <summary>Arabia: one of five shapes is real. The false ones vanish at a touch and score nothing.</summary>
    public class Mirage : EnemyTrait
    {
        const int FalseShapes = 4;
        const float CircleDistance = 5f;
        const float CircleRate = 0.7f;
        const float ShotSeconds = 2.6f;
        const int FanShots = 5;
        const float FanDegrees = 50f;

        readonly List<EnemyController> shapes = new List<EnemyController>();
        float nextShotAt;

        public override float HpScale => 1.5f;

        protected override void OnSpawned()
        {
            nextShotAt = Time.time + ShotSeconds;
            for (int i = 0; i < FalseShapes; i++)
                shapes.Add(game.SpawnExtra(EnemyKind.Special, Here + Random.insideUnitCircle * 2f, 1f, new FalseShape(i + 1)));
        }

        public override void Tick()
        {
            if (Time.time < nextShotAt) return;
            nextShotAt = Time.time + ShotSeconds;

            float aim = Mathf.Atan2(ToPlayer.y, ToPlayer.x) * Mathf.Rad2Deg;
            for (int i = 0; i < FanShots; i++)
            {
                float radians = (aim - FanDegrees / 2f + FanDegrees * i / (FanShots - 1)) * Mathf.Deg2Rad;
                EnemyBullet.Spawn(Here, new Vector2(Mathf.Cos(radians), Mathf.Sin(radians)));
            }
        }

        public static Vector2 Circle(Vector2 centre, int place)
        {
            float angle = Time.time * CircleRate + place * Mathf.PI * 2f / (FalseShapes + 1);
            return centre + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * CircleDistance;
        }

        public override bool Moves(out Vector2 velocity)
        {
            velocity = (Circle(Player.Position, 0) - Here) * 2f;
            return true;
        }

        public override void OnDied()
        {
            foreach (var shape in shapes) shape.Vanish();
        }
    }

    /// <summary>The false shapes around a Mirage.</summary>
    public class FalseShape : EnemyTrait
    {
        readonly int place;

        public FalseShape(int place) => this.place = place;

        public override int ScoreFor(int face) => 0;

        public override bool Moves(out Vector2 velocity)
        {
            velocity = (Mirage.Circle(Player.Position, place) - Here) * 2f;
            return true;
        }
    }

    /// <summary>Russia: wolves are braver together, and run faster the more are close by.</summary>
    public class WolfPack : EnemyTrait
    {
        const float PackReach = 5f;
        const float SpeedPerWolf = 0.15f;
        const float MostSpeed = 1.6f;

        public override float SpeedScale
        {
            get
            {
                int pack = 0;
                foreach (var enemy in game.EnemiesWithin(Here, PackReach))
                    if (enemy != self && enemy.IsChaser) pack++;
                return Mathf.Min(MostSpeed, 1f + SpeedPerWolf * pack);
            }
        }
    }

    /// <summary>Russia: only odd dice can hurt it, because even numbers belong to the dead.</summary>
    public class OddSpirit : EnemyTrait
    {
        protected override void OnSpawned() => self.ShowTag("1 3 5");

        public override int AdjustDamage(int damage, int face) => face > 0 && face % 2 == 0 ? 0 : damage;
    }

    /// <summary>Russia: a doll that opens into two smaller dolls when it falls, twice over.</summary>
    public class NestingDoll : EnemyTrait
    {
        const float Speed = 1.6f;
        const float SmallerSize = 0.75f;
        const float ChildSpread = 0.8f;

        readonly int layers;

        public NestingDoll(int layers) => this.layers = layers;

        public override float HpScale => layers;
        public override bool HurtsOnTouch => true;

        protected override void OnSpawned()
        {
            self.transform.localScale = Vector3.one * Mathf.Pow(SmallerSize, 3 - layers);
        }

        public override bool Moves(out Vector2 velocity)
        {
            velocity = ToPlayer.normalized * (Speed * (1f + (3 - layers) * 0.3f));
            return true;
        }

        public override void OnDied()
        {
            if (layers <= 1) return;

            for (int i = -1; i <= 1; i += 2)
                game.SpawnExtra(EnemyKind.Special, Here + Vector2.right * (i * ChildSpread), layers - 1f, new NestingDoll(layers - 1));
        }
    }
}
