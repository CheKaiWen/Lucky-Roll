using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace LuckyNumber
{
    /// <summary>
    /// How the player fights. A style changes what a throw and a blast do, and adds a signature move
    /// that charges up in battle. Each one is learned by clearing the level it comes from.
    /// </summary>
    public abstract class AttackStyle
    {
        public const float FullCharge = 100f;

        const float BaseSignatureDamage = 12f;
        const float SignatureDamagePerDepth = 2f;

        static readonly System.Func<AttackStyle>[] Makers =
        {
            () => new TravellerStyle(),
            () => new FirecrackerStyle(),
            () => new HighRollerStyle(),
            () => new IaidoStyle(),
            () => new MarbleStyle(),
            () => new ChakramStyle(),
            () => new KhamsaStyle(),
            () => new MatryoshkaStyle(),
        };

        protected ArenaGame game;
        protected PlayerController player;

        public static int Count => Makers.Length;

        public static AttackStyle Make(int index) => Makers[Mathf.Clamp(index, 0, Count - 1)]();

        public abstract string Id { get; }

        /// <summary>The blessing tag this style is offered more often.</summary>
        public abstract string FavouredTag { get; }

        /// <summary>The level that teaches this style, or null if it is known from the start.</summary>
        public abstract string TaughtBy { get; }

        public string Name => Loc.T($"style.{Id}.name");
        public string Description => Loc.T($"style.{Id}.desc");
        public string SignatureName => Loc.T($"style.{Id}.sig");
        public string SignatureDescription => Loc.T($"style.{Id}.sigdesc");
        public bool IsUnlocked => TaughtBy == null || SaveGame.IsCleared(TaughtBy);

        protected int SignatureDamage => Mathf.RoundToInt(BaseSignatureDamage + SignatureDamagePerDepth * game.Depth)
            + player.Stats.dieDamageBonus * 2 + player.Stats.blastDamageBonus;

        public void Bind(ArenaGame game, PlayerController player)
        {
            this.game = game;
            this.player = player;
            OnEquipped();
        }

        protected virtual void OnEquipped() { }

        /// <summary>Throws a die, returning the one that holds up the next throw.</summary>
        public virtual DieProjectile Throw(Vector2 start, Vector2 aim)
        {
            return DieProjectile.Spawn(player, start, aim, player.Meter.TakeDie(), player.Stats.dieRange);
        }

        /// <summary>A scoring die hit an enemy.</summary>
        public virtual void OnDieLanded(EnemyController enemy, Vector2 hitPoint, Vector2 direction, int damage) { }

        public virtual void OnDieMissed(Vector2 point) { }

        /// <summary>Sends the blast off. It lands now or later through PlayerController.LandBlast.</summary>
        public virtual void Fire(Vector2 start, Vector2 aim, Detonation blast, int bonus)
        {
            BlastProjectile.Spawn(game, player, start, aim, blast, bonus, player.Stats.blastRadius);
        }

        public virtual void OnBlastLanded(Vector2 center, int damage, float radius) { }

        public abstract void UseSignature(Vector2 aim);

        /// <summary>The colour of this style's smaller explosions.</summary>
        protected virtual Color PopColor => Color.white;

        /// <summary>A plain explosion, for everything a style sets off besides the main blast.</summary>
        protected void Pop(Vector2 center, int damage, float radius)
        {
            GameSound.Play(GameSound.BlastNormal);
            game.ShowRing(center, PopColor, radius);
            foreach (var enemy in game.EnemiesWithin(center, radius))
                enemy.TakeDamage(damage, ((Vector2)enemy.transform.position - center).normalized);
            game.BreakObstacles(center, radius);
        }

        /// <summary>A die that deals damage but adds nothing to the total.</summary>
        protected void ThrowFree(Vector2 start, Vector2 aim)
        {
            DieProjectile.Spawn(player, start, aim, player.Meter.RollFace(), player.Stats.dieRange).Scores = false;
        }

        protected static Vector2 Rotate(Vector2 direction, float degrees)
        {
            float radians = degrees * Mathf.Deg2Rad;
            float cos = Mathf.Cos(radians);
            float sin = Mathf.Sin(radians);
            return new Vector2(direction.x * cos - direction.y * sin, direction.x * sin + direction.y * cos);
        }
    }

    /// <summary>Where every journey starts: nothing special, and a way to reach a lucky number.</summary>
    public class TravellerStyle : AttackStyle
    {
        public override string Id => "traveller";
        public override string FavouredTag => "luck";
        public override string TaughtBy => null;

        public override void UseSignature(Vector2 aim)
        {
            int next = int.MaxValue;
            int lowest = int.MaxValue;
            foreach (int lucky in player.Meter.Rules.luckyNumbers)
            {
                if (lucky > player.Meter.BustLimit) continue;
                lowest = Mathf.Min(lowest, lucky);
                if (lucky > player.Meter.Total) next = Mathf.Min(next, lucky);
            }

            player.SetLuckyTotal(next != int.MaxValue ? next : lowest);
        }
    }

    /// <summary>China: a blast sets off a string of smaller bangs around it.</summary>
    public class FirecrackerStyle : AttackStyle
    {
        const int Pops = 3;
        const float PopDelay = 0.12f;
        const float PopShare = 0.3f;
        const float PopRadiusShare = 0.6f;
        const float PopSpread = 1.5f;
        const int StringLength = 10;
        const float StringStep = 1.3f;
        const float StringDelay = 0.08f;
        const float StringRadius = 1.6f;

        protected override Color PopColor => new Color(1f, 0.35f, 0.2f);

        public override string Id => "firecracker";
        public override string FavouredTag => "blast";
        public override string TaughtBy => "china";

        public override void OnBlastLanded(Vector2 center, int damage, float radius)
        {
            game.StartCoroutine(Crackle(center, Mathf.CeilToInt(damage * PopShare), radius));
        }

        IEnumerator Crackle(Vector2 center, int damage, float radius)
        {
            for (int i = 0; i < Pops; i++)
            {
                yield return new WaitForSeconds(PopDelay);
                Pop(center + Random.insideUnitCircle * (radius * PopSpread), damage, radius * PopRadiusShare);
            }
        }

        public override void UseSignature(Vector2 aim)
        {
            game.StartCoroutine(LongString(player.Position, aim));
        }

        IEnumerator LongString(Vector2 start, Vector2 aim)
        {
            for (int i = 1; i <= StringLength; i++)
            {
                Pop(start + aim * (StringStep * i), SignatureDamage, StringRadius);
                yield return new WaitForSeconds(StringDelay);
            }
        }
    }

    /// <summary>Las Vegas: two dice a throw, bigger lucky wins, and harder busts.</summary>
    public class HighRollerStyle : AttackStyle
    {
        const float ThrowDelayScale = 1.4f;
        const float BustStunScale = 1.5f;
        const float SpreadDegrees = 7f;

        public override string Id => "highroller";
        public override string FavouredTag => "bust";
        public override string TaughtBy => "vegas";

        protected override void OnEquipped()
        {
            player.Stats.throwInterval *= ThrowDelayScale;
            player.Stats.bustStunScale *= BustStunScale;
            player.Meter.LuckyMultiplierBonus += 1;
        }

        public override DieProjectile Throw(Vector2 start, Vector2 aim)
        {
            // The chosen die, and a second straight from the bag.
            DieProjectile.Spawn(player, start, Rotate(aim, SpreadDegrees), player.Meter.TakeDie(), player.Stats.dieRange);
            return DieProjectile.Spawn(player, start, Rotate(aim, -SpreadDegrees), player.Meter.RollFace(), player.Stats.dieRange);
        }

        public override void UseSignature(Vector2 aim)
        {
            player.Meter.SetTotal(Mathf.Min(player.Meter.BustLimit, Mathf.Max(1, player.Meter.Total * 2)));
            player.GrantLuckyBlast();
            game.ShowNotice(Loc.T("style.highroller.used"), 1.2f);
        }
    }

    /// <summary>Japan: the blast is a single cut along the aim, and patience sharpens it.</summary>
    public class IaidoStyle : AttackStyle
    {
        const float DiceRangeScale = 0.7f;
        const float CutLength = 7f;
        const float CutWidth = 1.1f;
        const float BossWidth = 1.3f;
        const float WallGap = 0.7f;
        const float StillSeconds = 1f;
        const float StillDamageShare = 0.5f;
        const float SlashSeconds = 0.25f;
        const float SlashThickness = 0.35f;
        const float StopAllSeconds = 2.5f;

        public override string Id => "iaido";
        public override string FavouredTag => "move";
        public override string TaughtBy => "japan";

        protected override void OnEquipped()
        {
            player.Stats.dieRange *= DiceRangeScale;
        }

        public override void Fire(Vector2 start, Vector2 aim, Detonation blast, int bonus)
        {
            Vector2 from = player.Position;
            Vector2 to = from + aim * CutReach(from, aim);

            var hit = new List<EnemyController>();
            foreach (var enemy in game.Enemies)
            {
                float reach = CutWidth + (enemy.IsBoss ? BossWidth : 0f);
                if (DistanceToCut(enemy.transform.position, from, to) <= reach) hit.Add(enemy);
            }

            int patience = player.StillFor >= StillSeconds ? Mathf.CeilToInt(blast.Damage * StillDamageShare) : 0;

            GameSound.Play(blast.IsLucky ? GameSound.BlastLucky : GameSound.BlastNormal);
            game.Feel.HitStop(blast.IsLucky ? 0.12f : 0.05f);
            game.Feel.Shake(blast.IsLucky ? 1f : 0.45f);
            game.StartCoroutine(Slash(from, to, blast.IsLucky ? ArenaGame.Gold : Color.white));

            player.TeleportTo(to);
            player.LandBlast(hit, to, blast, bonus + patience, CutWidth);
        }

        float CutReach(Vector2 from, Vector2 aim)
        {
            foreach (var wall in Physics2D.LinecastAll(from, from + aim * CutLength))
                if (wall.collider.attachedRigidbody == null && !wall.collider.isTrigger)
                    return Mathf.Max(0f, wall.distance - WallGap);
            return CutLength;
        }

        static float DistanceToCut(Vector2 point, Vector2 from, Vector2 to)
        {
            Vector2 cut = to - from;
            float along = cut.sqrMagnitude < 0.001f ? 0f : Mathf.Clamp01(Vector2.Dot(point - from, cut) / cut.sqrMagnitude);
            return Vector2.Distance(point, from + cut * along);
        }

        IEnumerator Slash(Vector2 from, Vector2 to, Color color)
        {
            var line = new GameObject("Slash");
            line.transform.position = (from + to) / 2f;
            line.transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(to.y - from.y, to.x - from.x) * Mathf.Rad2Deg);
            SpriteRenderer sprite = Greybox.AddSprite(line, Greybox.Square, color, 30);

            float length = Vector2.Distance(from, to);
            for (float elapsed = 0f; elapsed < SlashSeconds; elapsed += Time.unscaledDeltaTime)
            {
                float left = 1f - elapsed / SlashSeconds;
                line.transform.localScale = new Vector3(length, SlashThickness * left, 1f);
                color.a = left;
                sprite.color = color;
                yield return null;
            }
            Object.Destroy(line);
        }

        public override void UseSignature(Vector2 aim)
        {
            foreach (var enemy in game.Enemies) enemy.Stun(StopAllSeconds);
            player.GrantLuckyBlast();
            GameSound.Play(GameSound.Bell);
            game.ShowNotice(Loc.T("style.iaido.used"), 1.2f);
        }
    }

    /// <summary>Malaysia: dice bounce between enemies, and missed ones wait on the ground.</summary>
    public class MarbleStyle : AttackStyle
    {
        const int Bounces = 2;
        const float BounceReach = 6f;
        const float BounceShare = 0.6f;
        const float BounceMark = 0.5f;
        const int MarbleDamage = 6;
        const float MarbleReach = 1f;
        const float MarbleBlast = 1.5f;
        const float MarbleSeconds = 8f;
        const float MarbleCheck = 0.1f;
        const int SpillDice = 12;

        protected override Color PopColor => new Color(0.45f, 0.85f, 1f);

        public override string Id => "marble";
        public override string FavouredTag => "attack";
        public override string TaughtBy => "malaysia";

        public override void OnDieLanded(EnemyController enemy, Vector2 hitPoint, Vector2 direction, int damage)
        {
            var struck = new HashSet<EnemyController> { enemy };
            Vector2 from = hitPoint;
            int bounce = Mathf.CeilToInt(damage * BounceShare);

            for (int i = 0; i < Bounces; i++)
            {
                EnemyController next = Nearest(from, struck);
                if (next == null) return;

                struck.Add(next);
                from = next.transform.position;
                game.ShowBlast(from, false, BounceMark);
                next.TakeDamage(bounce, direction);
            }
        }

        EnemyController Nearest(Vector2 from, HashSet<EnemyController> struck)
        {
            EnemyController nearest = null;
            float best = BounceReach;
            foreach (var enemy in game.Enemies)
            {
                if (struck.Contains(enemy)) continue;
                float distance = Vector2.Distance(enemy.transform.position, from);
                if (distance < best)
                {
                    best = distance;
                    nearest = enemy;
                }
            }
            return nearest;
        }

        public override void OnDieMissed(Vector2 point)
        {
            game.StartCoroutine(Marble(point));
        }

        IEnumerator Marble(Vector2 point)
        {
            var marble = new GameObject("Marble Mine");
            marble.transform.position = point;
            Greybox.AddSprite(marble, Art.Get("prop/marble"), Color.white, 3);

            for (float left = MarbleSeconds; left > 0f && !game.Ended; left -= MarbleCheck)
            {
                if (game.EnemiesWithin(point, MarbleReach).Count > 0)
                {
                    Pop(point, MarbleDamage + player.Stats.dieDamageBonus, MarbleBlast);
                    break;
                }
                yield return new WaitForSeconds(MarbleCheck);
            }
            Object.Destroy(marble);
        }

        public override void UseSignature(Vector2 aim)
        {
            for (int i = 0; i < SpillDice; i++)
            {
                Vector2 direction = Rotate(aim, 360f * i / SpillDice);
                ThrowFree(player.Position + direction, direction);
            }
        }
    }

    /// <summary>India: each die flies out and comes back, cutting through everything both ways.</summary>
    public class ChakramStyle : AttackStyle
    {
        const float DiceRangeScale = 0.8f;
        const int Orbiters = 3;
        const float OrbitSeconds = 6f;
        const float OrbitRadius = 2.2f;
        const float OrbitDegreesPerSecond = 300f;
        const float OrbitHitEvery = 0.4f;
        const float OrbitReach = 3f;

        public override string Id => "chakram";
        public override string FavouredTag => "survive";
        public override string TaughtBy => "india";

        protected override void OnEquipped()
        {
            player.Stats.dieRange *= DiceRangeScale;
        }

        public override DieProjectile Throw(Vector2 start, Vector2 aim)
        {
            DieProjectile die = base.Throw(start, aim);
            die.MakeBoomerang();
            return die;
        }

        public override void UseSignature(Vector2 aim)
        {
            game.StartCoroutine(Whirl());
        }

        IEnumerator Whirl()
        {
            var dice = new List<GameObject>();
            for (int i = 0; i < Orbiters; i++)
            {
                var die = new GameObject("Whirling Die");
                Greybox.AddSprite(die, Art.Get("ui/die_blank"), Color.white, 20);
                dice.Add(die);
            }

            float nextHit = 0f;
            for (float elapsed = 0f; elapsed < OrbitSeconds && !game.Ended; elapsed += Time.deltaTime)
            {
                for (int i = 0; i < Orbiters; i++)
                {
                    float angle = OrbitDegreesPerSecond * elapsed + 360f * i / Orbiters;
                    dice[i].transform.position = player.Position + Rotate(Vector2.right, angle) * OrbitRadius;
                }

                if (elapsed >= nextHit)
                {
                    nextHit = elapsed + OrbitHitEvery;
                    foreach (var enemy in game.EnemiesWithin(player.Position, OrbitReach))
                        enemy.TakeDamage(SignatureDamage / 2, ((Vector2)enemy.transform.position - player.Position).normalized);
                }
                yield return null;
            }

            foreach (var die in dice) Object.Destroy(die);
        }
    }

    /// <summary>Arabia: every fifth landed die spreads into a hand of five.</summary>
    public class KhamsaStyle : AttackStyle
    {
        const int HandSize = 5;
        const float FanDegrees = 72f;
        const int WardsGiven = 5;
        const float GuardSeconds = 2f;
        const float SignatureRing = 4f;

        int landed;

        public override string Id => "khamsa";
        public override string FavouredTag => "curse";
        public override string TaughtBy => "arabia";

        public override void OnDieLanded(EnemyController enemy, Vector2 hitPoint, Vector2 direction, int damage)
        {
            landed++;
            if (landed % HandSize != 0) return;

            game.Feel.Popup(player.Position + Vector2.up * 1.7f, Loc.T("style.khamsa.hand"), ArenaGame.Gold);
            for (int i = 0; i < HandSize; i++)
            {
                Vector2 fan = Rotate(direction, -FanDegrees / 2f + FanDegrees * i / (HandSize - 1));
                ThrowFree(player.Position + fan, fan);
            }
        }

        public override void UseSignature(Vector2 aim)
        {
            ArenaGame.ClearEnemyShots();
            player.Stats.curseWards += WardsGiven;
            player.GuardFor(GuardSeconds);
            GameSound.Play(GameSound.LootUpgrade);
            game.ShowBlast(player.Position, true, SignatureRing);
            game.ShowNotice(Loc.T("style.khamsa.used"), 1.2f);
        }
    }

    /// <summary>Russia: a blast opens into a smaller one, and that into a smaller one again.</summary>
    public class MatryoshkaStyle : AttackStyle
    {
        const float NestDelay = 0.28f;
        const float NestRadius = 0.75f;
        const float NestDamage = 0.5f;
        const int DollLayers = 3;
        const float DollSeconds = 5f;
        const float DollRadius = 3.5f;
        const float DollReach = 7f;
        const float DollSize = 2f;
        const float DollThrow = 3f;

        protected override Color PopColor => new Color(0.95f, 0.3f, 0.35f);

        public override string Id => "matryoshka";
        public override string FavouredTag => "survive";
        public override string TaughtBy => "russia";

        public override void OnBlastLanded(Vector2 center, int damage, float radius)
        {
            game.StartCoroutine(Open(center, damage, radius));
        }

        IEnumerator Open(Vector2 center, int damage, float radius)
        {
            for (int i = 0; i < DollLayers - 1; i++)
            {
                yield return new WaitForSeconds(NestDelay);
                damage = Mathf.CeilToInt(damage * NestDamage);
                radius *= NestRadius;
                Pop(center, damage, radius);
            }
        }

        public override void UseSignature(Vector2 aim)
        {
            game.StartCoroutine(BigDoll(player.Position + aim * DollThrow));
        }

        IEnumerator BigDoll(Vector2 point)
        {
            var doll = new GameObject("Big Doll");
            doll.transform.position = point;
            doll.transform.localScale = Vector3.one * DollSize;
            Greybox.AddSprite(doll, Art.Get("prop/doll"), Color.white, 9);

            foreach (var enemy in game.Enemies)
                if (!enemy.IsBoss && Vector2.Distance(enemy.transform.position, point) <= DollReach)
                    enemy.Distract(point, DollSeconds);

            yield return new WaitForSeconds(DollSeconds);
            Object.Destroy(doll);

            float radius = DollRadius;
            int damage = SignatureDamage * 2;
            for (int i = 0; i < DollLayers; i++)
            {
                Pop(point, damage, radius);
                radius *= NestRadius;
                yield return new WaitForSeconds(NestDelay);
            }
        }
    }
}
