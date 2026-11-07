using System.Collections.Generic;
using UnityEngine;

namespace LuckyNumber
{
    /// <summary>
    /// What an enhanced blessing adds to the look of every attack. Dice leave a trail in the blessing's
    /// colours and blasts throw sparks, and each tag has a look of its own, so a build can be read from
    /// its attacks. These are plain sprites, which need no extra shader in a web build.
    /// </summary>
    public class AttackEffects : MonoBehaviour
    {
        const int MaxSparks = 360;
        const int SortingOrder = 22;
        const float Drag = 3f;
        const float DieTrailSeconds = 0.02f;
        const float BlastTrailSeconds = 0.012f;
        const float TrailJitter = 0.14f;
        const float DieTintShare = 0.45f;
        const float FadeShare = 0.4f;
        const float StreakLength = 3.5f;
        const float StreakWidth = 0.6f;
        const float TwinkleRate = 26f;
        const int HitSparks = 6;
        const int RingSparks = 26;
        const int LooseSparks = 10;
        const int LooseSparksPerExtra = 6;
        const float LuckyScale = 1.8f;

        class Flair
        {
            public Color Main;
            public Color Second;
            public float Size;
            public float Speed;
            public Vector2 Drift;
            public float Life;
            public bool Star;
            public bool Streak;
            public int Strength;
        }

        class Spark
        {
            public Transform Transform;
            public SpriteRenderer Renderer;
            public Color Start;
            public Color End;
            public Vector2 Velocity;
            public Vector2 Drift;
            public float Size;
            public float Age;
            public float Life;
            public bool Star;
            public bool Streak;
        }

        readonly Spark[] sparks = new Spark[MaxSparks];
        readonly List<Flair> flairs = new List<Flair>();
        BlessingDeck deck;
        Sprite star;
        int next;
        int enhancedSeen;

        /// <summary>The colour a die takes on, or white if nothing has been enhanced yet.</summary>
        public Color DieTint
        {
            get
            {
                Refresh();
                return flairs.Count == 0 ? Color.white : Color.Lerp(Color.white, flairs[0].Main, DieTintShare);
            }
        }

        public int LiveSparks
        {
            get
            {
                int live = 0;
                foreach (Spark spark in sparks)
                    if (spark != null && spark.Life > 0f) live++;
                return live;
            }
        }

        public float DieTrailStep => DieTrailSeconds;
        public float BlastTrailStep => BlastTrailSeconds;

        public void Init(BlessingDeck blessings)
        {
            deck = blessings;
            star = MakeStar();
        }

        static Sprite MakeStar()
        {
            var texture = new Texture2D(3, 3, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
            for (int y = 0; y < 3; y++)
                for (int x = 0; x < 3; x++)
                    texture.SetPixel(x, y, x == 1 || y == 1 ? Color.white : Color.clear);
            texture.Apply();
            return Sprite.Create(texture, new Rect(0f, 0f, 3f, 3f), new Vector2(0.5f, 0.5f), 3f);
        }

        static Flair LookOf(string tag)
        {
            switch (tag)
            {
                case "attack":
                    return new Flair { Main = new Color(1f, 0.3f, 0.15f), Second = new Color(1f, 0.8f, 0.25f), Size = 0.2f, Speed = 3f, Drift = new Vector2(0f, 2f), Life = 0.3f };
                case "blast":
                    return new Flair { Main = new Color(1f, 0.55f, 0.1f), Second = new Color(1f, 0.95f, 0.6f), Size = 0.26f, Speed = 5f, Drift = new Vector2(0f, -3f), Life = 0.42f };
                case "luck":
                    return new Flair { Main = new Color(1f, 0.84f, 0.2f), Second = new Color(1f, 1f, 0.85f), Size = 0.32f, Speed = 2f, Life = 0.5f, Star = true };
                case "curse":
                    return new Flair { Main = new Color(0.7f, 0.35f, 1f), Second = new Color(0.35f, 0.12f, 0.6f), Size = 0.24f, Speed = 1.5f, Drift = new Vector2(0f, 3f), Life = 0.6f };
                case "bust":
                    return new Flair { Main = new Color(1f, 0.16f, 0.32f), Second = new Color(1f, 0.8f, 0.85f), Size = 0.16f, Speed = 6f, Life = 0.24f, Streak = true };
                case "move":
                    return new Flair { Main = new Color(0.4f, 0.95f, 1f), Second = Color.white, Size = 0.14f, Speed = 7f, Life = 0.26f, Streak = true };
                default:
                    return new Flair { Main = new Color(0.35f, 1f, 0.5f), Second = new Color(0.85f, 1f, 0.7f), Size = 0.2f, Speed = 1.2f, Drift = new Vector2(0f, 2.4f), Life = 0.6f, Star = true };
            }
        }

        /// <summary>Works out the looks again whenever another blessing has been enhanced.</summary>
        void Refresh()
        {
            if (deck.Enhanced.Count == enhancedSeen) return;
            enhancedSeen = deck.Enhanced.Count;

            flairs.Clear();
            var byTag = new Dictionary<string, Flair>();
            foreach (Upgrade upgrade in deck.Enhanced)
            {
                if (!byTag.TryGetValue(upgrade.Tag, out Flair flair))
                {
                    flair = LookOf(upgrade.Tag);
                    byTag[upgrade.Tag] = flair;
                    flairs.Add(flair);
                }
                flair.Strength++;
            }
        }

        /// <summary>Leaves a little of each look behind something in flight.</summary>
        public void Trail(Vector2 position, Vector2 heading)
        {
            Refresh();
            foreach (Flair flair in flairs)
            {
                Vector2 scatter = Random.insideUnitCircle;
                Emit(flair, position + scatter * TrailJitter, (scatter - heading) * (flair.Speed * 0.4f), 1f);
            }
        }

        /// <summary>A small spit of sparks where a die lands.</summary>
        public void Hit(Vector2 position)
        {
            Refresh();
            foreach (Flair flair in flairs)
                for (int i = 0; i < HitSparks; i++)
                    Emit(flair, position, Random.insideUnitCircle.normalized * (flair.Speed * Random.Range(0.6f, 1.4f)), 1f);
        }

        /// <summary>An even ring running out to the edge of the blast, and loose sparks inside it.</summary>
        public void Blast(Vector2 position, float radius, bool lucky)
        {
            Refresh();
            float scale = lucky ? LuckyScale : 1f;

            for (int index = 0; index < flairs.Count; index++)
            {
                Flair flair = flairs[index];

                // Drag slows every spark, so the ring starts fast enough to reach the blast's edge.
                float ringSpeed = radius * Drag * 1.35f * (1f + 0.25f * index);
                float offset = Random.value * Mathf.PI * 2f;
                int ring = Mathf.RoundToInt(RingSparks * scale);
                for (int i = 0; i < ring; i++)
                {
                    float angle = offset + Mathf.PI * 2f * i / ring;
                    Emit(flair, position, new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * ringSpeed, scale);
                }

                int loose = Mathf.RoundToInt((LooseSparks + LooseSparksPerExtra * flair.Strength) * scale);
                for (int i = 0; i < loose; i++)
                {
                    Vector2 way = Random.insideUnitCircle.normalized;
                    Emit(flair, position, way * (flair.Speed + radius * Random.Range(0.5f, 2.6f)), scale);
                }
            }
        }

        void Emit(Flair flair, Vector2 position, Vector2 velocity, float scale)
        {
            Spark spark = sparks[next] ?? (sparks[next] = MakeSpark());
            next = (next + 1) % MaxSparks;

            bool main = Random.value < 0.6f;
            spark.Start = main ? flair.Main : flair.Second;
            spark.End = main ? flair.Second : flair.Main;
            spark.Velocity = velocity;
            spark.Drift = flair.Drift;
            spark.Size = flair.Size * scale * Random.Range(0.75f, 1.25f);
            spark.Age = 0f;
            spark.Life = flair.Life * Random.Range(0.8f, 1.2f);
            spark.Star = flair.Star;
            spark.Streak = flair.Streak;

            spark.Renderer.sprite = flair.Star ? star : Greybox.Square;
            spark.Renderer.enabled = true;
            spark.Transform.position = position;
            spark.Transform.rotation = flair.Streak
                ? Quaternion.Euler(0f, 0f, Mathf.Atan2(velocity.y, velocity.x) * Mathf.Rad2Deg)
                : Quaternion.identity;
            Draw(spark);
        }

        Spark MakeSpark()
        {
            var sparkObject = new GameObject("Spark");
            sparkObject.transform.SetParent(transform, false);
            return new Spark
            {
                Transform = sparkObject.transform,
                Renderer = Greybox.AddSprite(sparkObject, Greybox.Square, Color.white, SortingOrder),
            };
        }

        static void Draw(Spark spark)
        {
            float left = 1f - spark.Age / spark.Life;
            Color color = Color.Lerp(spark.End, spark.Start, left);
            color.a = Mathf.Clamp01(left / FadeShare);
            spark.Renderer.color = color;

            float size = spark.Size * (0.5f + left * 0.5f);
            if (spark.Star) size *= 0.75f + 0.25f * Mathf.Sin(spark.Age * TwinkleRate);
            spark.Transform.localScale = spark.Streak
                ? new Vector3(size * StreakLength, size * StreakWidth, 1f)
                : new Vector3(size, size, 1f);
        }

        void Update()
        {
            float deltaTime = Time.deltaTime;
            foreach (Spark spark in sparks)
            {
                if (spark == null || spark.Life <= 0f) continue;

                spark.Age += deltaTime;
                if (spark.Age >= spark.Life)
                {
                    spark.Life = 0f;
                    spark.Renderer.enabled = false;
                    continue;
                }

                spark.Velocity += (spark.Drift - spark.Velocity * Drag) * deltaTime;
                spark.Transform.position += (Vector3)(spark.Velocity * deltaTime);
                Draw(spark);
            }
        }
    }
}
