using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace LuckyNumber
{
    /// <summary>Rain, dust and gold light drawn over a cutscene shot, in 1920 by 1080 canvas units.</summary>
    public class CutsceneFx
    {
        const float Width = 1920f;
        const float Height = 1080f;
        const float Margin = 80f;

        const int RainDrops = 70;
        const float RainSpeed = 1500f;
        const float RainDrift = 320f;
        const float RainAngle = 12f;
        static readonly Vector2 RainSize = new Vector2(2.5f, 56f);
        static readonly Color RainColor = new Color(0.75f, 0.85f, 1f, 0.28f);

        const int DustMotes = 30;
        const float DustSpeed = 18f;
        static readonly Color DustColor = new Color(1f, 0.92f, 0.7f, 0.3f);

        const int Sparks = 12;
        const float SparkSpeed = 90f;
        const float SparkSpread = 90f;
        const float SparkRange = 240f;
        const float GlowSize = 340f;
        const float GlowPulseRate = 3f;
        const float GlowArrivalSeconds = 0.35f;
        const float MapMarkSeconds = 1.6f;
        const float MapMarkSize = 300f;
        static readonly Color GoldColor = new Color(1f, 0.84f, 0.36f, 0.5f);

        const string MapShot = "s09";

        // Where the die sits in each shot, as a fraction of the frame from its top left.
        static readonly Dictionary<string, Vector2> GlowPoints = new Dictionary<string, Vector2>
        {
            { "s03", new Vector2(0.53f, 0.62f) },
            { "s04", new Vector2(0.40f, 0.78f) },
            { "s07", new Vector2(0.56f, 0.90f) },
            { "s08b", new Vector2(0.375f, 0.81f) },
            { "s09", new Vector2(0.07f, 0.82f) },
        };

        // Shots of the shop doorway: only the street on the right is out in the rain.
        static readonly Dictionary<string, float> RainFromX = new Dictionary<string, float>
        {
            { "s02", 0.74f },
            { "s08a", 0.74f },
        };

        // The stops on the map, lit one by one: seconds into the cutscene, then frame position.
        static readonly (float time, Vector2 point)[] MapMarks =
        {
            (63.4f, new Vector2(0.23f, 0.44f)),
            (65.2f, new Vector2(0.44f, 0.58f)),
            (67.0f, new Vector2(0.68f, 0.27f)),
            (69.5f, new Vector2(0.83f, 0.54f)),
        };

        class Particle
        {
            public RectTransform rect;
            public Image image;
            public Vector2 position;
            public Vector2 velocity;
            public float phase;
            public Color color;
        }

        static Sprite softDot;

        readonly RectTransform root;
        readonly List<Particle> rain = new List<Particle>();
        readonly List<Particle> dust = new List<Particle>();
        readonly List<Particle> sparks = new List<Particle>();
        readonly List<(Image image, float time)> marks = new List<(Image image, float time)>();
        Image glow;
        Vector2 glowCenter;
        float rainFrom;
        float shotStart;

        public CutsceneFx(RectTransform root)
        {
            this.root = root;
        }

        static Sprite SoftDot => softDot ? softDot : softDot = MakeSoftDot();

        public void BeginShot(CutsceneShot shot)
        {
            Clear();
            shotStart = shot.start;

            foreach (string effect in shot.fx)
            {
                switch (effect)
                {
                    case "rain": AddRain(shot.id); break;
                    case "dust": AddDust(); break;
                    case "gold_glow": AddGlow(shot.id); break;
                }
            }
        }

        public void Tick(float time, float deltaTime)
        {
            foreach (var drop in rain)
            {
                drop.position += drop.velocity * deltaTime;
                if (drop.position.y < -Height / 2f - Margin)
                {
                    drop.position.y += Height + Margin * 2f;
                    drop.position.x = RandomRainX();
                }
                drop.rect.anchoredPosition = drop.position;
            }

            foreach (var mote in dust)
            {
                mote.position += mote.velocity * deltaTime;
                mote.position.x = Wrap(mote.position.x, Width / 2f + Margin);
                mote.position.y = Wrap(mote.position.y, Height / 2f + Margin);
                mote.rect.anchoredPosition = mote.position + Vector2.right * (Mathf.Sin(time + mote.phase) * 12f);
            }

            foreach (var spark in sparks)
            {
                spark.position += spark.velocity * deltaTime;
                float travelled = spark.position.y - glowCenter.y;
                if (travelled > SparkRange)
                {
                    spark.position = glowCenter + Vector2.right * Random.Range(-SparkSpread, SparkSpread);
                    travelled = 0f;
                }
                Color color = spark.color;
                color.a *= 1f - travelled / SparkRange;
                spark.image.color = color;
                spark.rect.anchoredPosition = spark.position;
            }

            if (glow != null)
            {
                float arrival = 1f + 1.2f * Mathf.Clamp01(1f - (time - shotStart) / GlowArrivalSeconds);
                Color color = GoldColor;
                color.a *= (0.75f + 0.25f * Mathf.Sin(time * GlowPulseRate)) * arrival;
                glow.color = color;
            }

            foreach (var (image, markTime) in marks)
            {
                float age = (time - markTime) / MapMarkSeconds;
                Color color = GoldColor;
                color.a *= age < 0f || age > 1f ? 0f : Mathf.Sin(age * Mathf.PI);
                image.color = color;
            }
        }

        public void Clear()
        {
            foreach (Transform child in root) Object.Destroy(child.gameObject);
            rain.Clear();
            dust.Clear();
            sparks.Clear();
            marks.Clear();
            glow = null;
        }

        void AddRain(string shotId)
        {
            rainFrom = RainFromX.TryGetValue(shotId, out float from) ? from : 0f;

            for (int i = 0; i < RainDrops; i++)
            {
                var drop = AddParticle(null, RainSize, RainColor);
                drop.rect.localRotation = Quaternion.Euler(0f, 0f, -RainAngle);
                drop.position = new Vector2(RandomRainX(), Random.Range(-Height / 2f, Height / 2f));
                drop.velocity = new Vector2(RainDrift, -RainSpeed) * Random.Range(0.85f, 1.15f);
                rain.Add(drop);
            }
        }

        float RandomRainX()
        {
            return Random.Range((rainFrom - 0.5f) * Width, Width / 2f);
        }

        void AddDust()
        {
            for (int i = 0; i < DustMotes; i++)
            {
                float size = Random.Range(5f, 11f);
                var mote = AddParticle(SoftDot, new Vector2(size, size), DustColor);
                mote.position = new Vector2(Random.Range(-Width / 2f, Width / 2f), Random.Range(-Height / 2f, Height / 2f));
                mote.velocity = Random.insideUnitCircle * DustSpeed;
                mote.phase = Random.Range(0f, Mathf.PI * 2f);
                dust.Add(mote);
            }
        }

        void AddGlow(string shotId)
        {
            if (!GlowPoints.TryGetValue(shotId, out Vector2 point)) point = new Vector2(0.5f, 0.5f);
            glowCenter = FrameToCanvas(point);

            var light = AddParticle(SoftDot, new Vector2(GlowSize, GlowSize), GoldColor);
            light.rect.anchoredPosition = glowCenter;
            glow = light.image;

            for (int i = 0; i < Sparks; i++)
            {
                float size = Random.Range(5f, 10f);
                var spark = AddParticle(SoftDot, new Vector2(size, size), GoldColor);
                spark.position = glowCenter + new Vector2(Random.Range(-SparkSpread, SparkSpread), Random.Range(0f, SparkRange));
                spark.velocity = Vector2.up * (SparkSpeed * Random.Range(0.7f, 1.3f));
                spark.color = new Color(1f, 0.9f, 0.5f, 0.9f);
                sparks.Add(spark);
            }

            if (shotId != MapShot) return;

            foreach (var (time, mapPoint) in MapMarks)
            {
                var mark = AddParticle(SoftDot, new Vector2(MapMarkSize, MapMarkSize), Color.clear);
                mark.rect.anchoredPosition = FrameToCanvas(mapPoint);
                marks.Add((mark.image, time));
            }
        }

        Particle AddParticle(Sprite sprite, Vector2 size, Color color)
        {
            var image = new GameObject("Fx", typeof(Image)).GetComponent<Image>();
            image.rectTransform.SetParent(root, false);
            image.rectTransform.sizeDelta = size;
            image.sprite = sprite;
            image.color = color;
            image.raycastTarget = false;
            return new Particle { rect = image.rectTransform, image = image, color = color };
        }

        static Vector2 FrameToCanvas(Vector2 frame)
        {
            return new Vector2((frame.x - 0.5f) * Width, (0.5f - frame.y) * Height);
        }

        static float Wrap(float value, float limit)
        {
            if (value > limit) return -limit;
            return value < -limit ? limit : value;
        }

        static Sprite MakeSoftDot()
        {
            const int Size = 64;
            var texture = new Texture2D(Size, Size, TextureFormat.RGBA32, false);
            float center = (Size - 1) / 2f;

            for (int y = 0; y < Size; y++)
            {
                for (int x = 0; x < Size; x++)
                {
                    float distance = new Vector2(x - center, y - center).magnitude / (Size / 2f);
                    float alpha = Mathf.Clamp01(1f - distance);
                    texture.SetPixel(x, y, new Color(1f, 1f, 1f, alpha * alpha));
                }
            }
            texture.Apply();

            return Sprite.Create(texture, new Rect(0f, 0f, Size, Size), new Vector2(0.5f, 0.5f));
        }
    }
}
