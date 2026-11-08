using UnityEngine;

namespace LuckyNumber
{
    public enum ObstacleKind { Low, Breakable, Explosive, Bumper }

    /// <summary>
    /// Something in a room that does more than stand in the way. A low barrier stops feet but not
    /// dice. A breakable one gives way to dice and blasts and sometimes holds coins. An explosive one
    /// goes off when struck, hurting whoever is close, the player included. A bumper turns dice aside.
    /// </summary>
    public class Obstacle : MonoBehaviour
    {
        const int BreakableHits = 3;
        const float CoinChance = 0.5f;
        const int Coins = 3;
        const float FuseSeconds = 0.45f;
        const float ExplosionRadius = 2.4f;
        const int BaseExplosionDamage = 10;
        const int ExplosionDamagePerDepth = 2;
        const float RubbleScale = 0.6f;
        const int RubbleOrder = 1;
        const float KnockScale = 1.18f;
        const float KnockSeconds = 0.14f;
        const float BreakRing = 0.9f;

        static readonly Color RubbleColor = new Color(0.55f, 0.5f, 0.6f, 0.75f);
        static readonly Color CoinRing = new Color(1f, 0.8f, 0.25f);

        SpriteRenderer sprite;
        int hitsLeft;
        bool broken;
        float knockedAt = -1f;

        public ObstacleKind Kind { get; private set; }
        public bool LetsDiceThrough => Kind == ObstacleKind.Low;
        public bool Bounces => Kind == ObstacleKind.Bumper;
        bool Breaks => Kind == ObstacleKind.Breakable || Kind == ObstacleKind.Explosive;

        public void Init(ObstacleKind kind, SpriteRenderer renderer)
        {
            Kind = kind;
            sprite = renderer;
            hitsLeft = kind == ObstacleKind.Explosive ? 1 : BreakableHits;
        }

        /// <summary>A die struck it.</summary>
        public void Strike(ArenaGame game)
        {
            if (broken) return;

            knockedAt = Time.time;
            if (Bounces)
            {
                GameSound.Play(GameSound.DiceHit);
                return;
            }

            if (!Breaks) return;
            if (--hitsLeft > 0)
            {
                GameSound.Play(GameSound.EnemyHit);
                return;
            }
            Break(game);
        }

        /// <summary>A blast reached it. Anything breakable gives way at once.</summary>
        public void Blasted(ArenaGame game)
        {
            if (Breaks && !broken) Break(game);
        }

        void Break(ArenaGame game)
        {
            broken = true;
            Vector2 at = transform.position;
            GetComponent<Collider2D>().enabled = false;

            if (Kind == ObstacleKind.Explosive)
            {
                game.DelayedBurst(at, ExplosionRadius, FuseSeconds, BaseExplosionDamage + ExplosionDamagePerDepth * game.Depth);
                Destroy(gameObject);
                return;
            }

            GameSound.Play(GameSound.EnemyDeath);
            bool coins = Random.value < CoinChance;
            game.ShowRing(at, coins ? CoinRing : Color.white, BreakRing);
            if (coins) game.FindCoins(at, Coins);

            // A little rubble stays behind, flat on the ground.
            knockedAt = -1f;
            transform.localScale = Vector3.one * RubbleScale;
            sprite.color = RubbleColor;
            sprite.sortingOrder = RubbleOrder;
        }

        void Update()
        {
            if (knockedAt < 0f) return;

            float progress = (Time.time - knockedAt) / KnockSeconds;
            if (progress >= 1f)
            {
                knockedAt = -1f;
                transform.localScale = Vector3.one;
                return;
            }
            transform.localScale = Vector3.one * Mathf.Lerp(KnockScale, 1f, progress);
        }
    }
}
