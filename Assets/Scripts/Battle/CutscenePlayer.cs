using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace LuckyNumber
{
    /// <summary>
    /// Plays a cutscene from its timeline: layered paintings that drift and scale, with subtitles,
    /// simple mouth and blink changes, effects, voice and music. Any missing sound is skipped.
    /// </summary>
    public class CutscenePlayer : MonoBehaviour
    {
        const float Width = 1920f;
        const float Height = 1080f;
        const int CanvasOrder = 2000;
        const string PackFolder = "Cutscenes/";

        const float SubtitleBandHeight = 190f;
        const float SubtitleChineseY = -395f;
        const float SubtitleEnglishY = -460f;
        const int SubtitleChineseSize = 38;
        const int SubtitleEnglishSize = 30;
        const int SkipHintSize = 24;
        static readonly Color BandColor = new Color(0f, 0f, 0f, 0.55f);
        static readonly Color TextOutline = new Color(0f, 0f, 0f, 0.85f);
        static readonly Vector2 TextOutlineOffset = new Vector2(1.5f, -1.5f);
        const string SkipHint = "Enter / Esc: skip";

        const string MouthSuffix = "_mouth_open.png";
        const string BlinkSuffix = "_blink.png";
        const string ImageSuffix = ".png";
        const float MouthRate = 9f;
        const float BlinkEverySeconds = 3.1f;
        const float BlinkSeconds = 0.1f;

        // The opening ends on the title, set in the empty sky the last shot leaves for it.
        const string TitleCutscene = "opening_malaysia";
        const float TitleStart = 81f;
        const float TitleEnd = 87.3f;
        const float TitleFadeSeconds = 0.8f;
        const float TitleY = 340f;
        const float TitleLineY = 235f;
        const float TitleEnglishY = 185f;
        const int TitleSize = 84;
        const int TitleLineSize = 36;
        const int TitleEnglishSize = 28;
        const string TitleText = "幸运旅骰  Lucky Roll";
        const string TitleLine = "有人相信数字带来好运。你手中的骰子,让这些信念成了真。";
        const string TitleEnglish = "Some believe numbers bring good fortune. The die in your hand makes those beliefs real.";

        class ActiveLayer
        {
            public CutsceneLayer data;
            public RectTransform rect;
            public RawImage image;
            public Texture normal;
            public Texture mouthOpen;
            public Texture blink;
        }

        readonly List<ActiveLayer> activeLayers = new List<ActiveLayer>();

        CutscenePack pack;
        CutsceneData data;
        CutsceneFx fx;
        GameObject canvasObject;
        RectTransform shotRoot;
        CanvasGroup shotFade;
        CanvasGroup titleGroup;
        Text subtitleChinese;
        Text subtitleEnglish;
        GameObject subtitleBand;
        AudioSource musicSource;
        AudioSource voiceSource;
        AudioSource ambienceSource;
        CutsceneShot currentShot;
        CutsceneAmbience currentAmbience;
        int nextVoiceLine;

        public bool IsPlaying { get; private set; }

        /// <summary>Seconds into the cutscene. Jump by setting it.</summary>
        public float Position { get; set; }

        /// <summary>Loads and plays a cutscene. Without a pack, it simply returns.</summary>
        public IEnumerator Play(string id)
        {
            ResourceRequest request = Resources.LoadAsync<CutscenePack>(PackFolder + id);
            yield return request;

            pack = request.asset as CutscenePack;
            if (pack == null)
            {
                Debug.LogWarning($"No cutscene pack for {id}. Skipping it.");
                yield break;
            }

            data = JsonUtility.FromJson<CutsceneData>(pack.timeline.text);
            BuildCanvas();
            StartMusic();

            IsPlaying = true;
            Position = 0f;
            nextVoiceLine = 0;

            yield return null;
            while (Position < data.duration && !SkipPressed())
            {
                ShowShot();
                ShowLines();
                ShowTitle();
                PlayAmbience();
                fx.Tick(Position, Time.unscaledDeltaTime);

                yield return null;
                Position += Time.unscaledDeltaTime;
            }

            Finish();
        }

        static bool SkipPressed()
        {
            var keyboard = Keyboard.current;
            return keyboard != null && (keyboard.enterKey.wasPressedThisFrame || keyboard.escapeKey.wasPressedThisFrame);
        }

        void Finish()
        {
            IsPlaying = false;
            activeLayers.Clear();
            currentShot = null;
            currentAmbience = null;
            Destroy(canvasObject);
            Destroy(musicSource);
            Destroy(voiceSource);
            Destroy(ambienceSource);
            pack = null;
            data = null;
            Resources.UnloadUnusedAssets();
        }

        void BuildCanvas()
        {
            canvasObject = new GameObject("Cutscene", typeof(Canvas), typeof(CanvasScaler));
            canvasObject.transform.SetParent(transform, false);

            var canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = CanvasOrder;

            // Expand keeps the whole 16:9 frame in view, with black bars on any other window shape.
            var scaler = canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(Width, Height);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;

            AddFullScreen(canvasObject.transform, Color.black);

            var frame = new GameObject("Frame", typeof(RectTransform), typeof(RectMask2D)).GetComponent<RectTransform>();
            frame.SetParent(canvasObject.transform, false);
            frame.sizeDelta = new Vector2(Width, Height);

            shotRoot = new GameObject("Shot", typeof(RectTransform), typeof(CanvasGroup)).GetComponent<RectTransform>();
            shotRoot.SetParent(frame, false);
            shotRoot.sizeDelta = new Vector2(Width, Height);
            shotFade = shotRoot.GetComponent<CanvasGroup>();

            var fxRoot = new GameObject("Effects", typeof(RectTransform)).GetComponent<RectTransform>();
            fxRoot.SetParent(frame, false);
            fxRoot.sizeDelta = new Vector2(Width, Height);
            fx = new CutsceneFx(fxRoot);

            BuildSubtitles(frame);
            BuildTitle(frame);

            AddText(frame, new Vector2(Width / 2f - 170f, Height / 2f - 40f), SkipHintSize).text = SkipHint;
        }

        void BuildSubtitles(Transform parent)
        {
            subtitleBand = new GameObject("Subtitle Band", typeof(Image));
            var band = subtitleBand.GetComponent<Image>();
            band.color = BandColor;
            band.raycastTarget = false;
            band.rectTransform.SetParent(parent, false);
            band.rectTransform.sizeDelta = new Vector2(Width, SubtitleBandHeight);
            band.rectTransform.anchoredPosition = new Vector2(0f, (SubtitleBandHeight - Height) / 2f);
            subtitleBand.SetActive(false);

            subtitleChinese = AddText(parent, new Vector2(0f, SubtitleChineseY), SubtitleChineseSize);
            subtitleEnglish = AddText(parent, new Vector2(0f, SubtitleEnglishY), SubtitleEnglishSize);
        }

        void BuildTitle(Transform parent)
        {
            var title = new GameObject("Title", typeof(RectTransform), typeof(CanvasGroup)).GetComponent<RectTransform>();
            title.SetParent(parent, false);
            title.sizeDelta = new Vector2(Width, Height);
            titleGroup = title.GetComponent<CanvasGroup>();
            titleGroup.alpha = 0f;

            AddText(title, new Vector2(0f, TitleY), TitleSize).text = TitleText;
            AddText(title, new Vector2(0f, TitleLineY), TitleLineSize).text = TitleLine;
            AddText(title, new Vector2(0f, TitleEnglishY), TitleEnglishSize).text = TitleEnglish;
        }

        void StartMusic()
        {
            musicSource = gameObject.AddComponent<AudioSource>();
            voiceSource = gameObject.AddComponent<AudioSource>();
            ambienceSource = gameObject.AddComponent<AudioSource>();

            var music = pack.Find<AudioClip>(data.music);
            if (music == null) return;

            GameSound.Player.StopMusic();
            musicSource.clip = music;
            musicSource.Play();
        }

        void ShowShot()
        {
            CutsceneShot shot = data.shots.FirstOrDefault(s => Position >= s.start && Position < s.end);
            if (shot == null) return;

            if (shot != currentShot) EnterShot(shot);

            float progress = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(shot.start, shot.end, Position));
            foreach (var layer in activeLayers)
            {
                layer.rect.anchoredPosition = new Vector2(
                    Mathf.Lerp(layer.data.fromPosition[0], layer.data.toPosition[0], progress) * Width,
                    Mathf.Lerp(layer.data.fromPosition[1], layer.data.toPosition[1], progress) * Height);
                layer.rect.localScale = Vector3.one * Mathf.Lerp(layer.data.fromScale, layer.data.toScale, progress);
                layer.image.texture = FaceFor(layer);
            }

            float fadeIn = shot.fadeIn > 0f ? (Position - shot.start) / shot.fadeIn : 1f;
            float fadeOut = shot.fadeOut > 0f ? (shot.end - Position) / shot.fadeOut : 1f;
            shotFade.alpha = Mathf.Clamp01(Mathf.Min(fadeIn, fadeOut));
        }

        void EnterShot(CutsceneShot shot)
        {
            currentShot = shot;
            foreach (var layer in activeLayers) Destroy(layer.rect.gameObject);
            activeLayers.Clear();

            foreach (var layer in shot.layers.OrderBy(l => l.order))
            {
                var image = new GameObject(layer.file, typeof(RawImage)).GetComponent<RawImage>();
                image.rectTransform.SetParent(shotRoot, false);
                image.rectTransform.sizeDelta = new Vector2(Width, Height);
                image.raycastTarget = false;

                string stem = layer.file.Substring(0, layer.file.Length - ImageSuffix.Length);
                string mouth = stem + MouthSuffix;
                string blink = stem + BlinkSuffix;

                image.texture = pack.Find<Texture>(layer.file);
                activeLayers.Add(new ActiveLayer
                {
                    data = layer,
                    rect = image.rectTransform,
                    image = image,
                    normal = image.texture,
                    mouthOpen = pack.Has(mouth) ? pack.Find<Texture>(mouth) : null,
                    blink = pack.Has(blink) ? pack.Find<Texture>(blink) : null,
                });
            }

            fx.BeginShot(shot);
        }

        /// <summary>Whole-layer swaps, because each variant shares the base layer's canvas.</summary>
        Texture FaceFor(ActiveLayer layer)
        {
            CutsceneLine line = data.lines.FirstOrDefault(l => Position >= l.start && Position < l.end);
            bool talking = line != null && layer.mouthOpen != null && line.mouthLayer.EndsWith(FileName(layer.mouthOpen));

            if (talking && Mathf.PerlinNoise(Position * MouthRate, 0f) > 0.5f) return layer.mouthOpen;
            if (layer.blink != null && Position % BlinkEverySeconds < BlinkSeconds) return layer.blink;
            return layer.normal;
        }

        static string FileName(Texture texture)
        {
            return texture.name + ImageSuffix;
        }

        void ShowLines()
        {
            CutsceneLine line = data.lines.FirstOrDefault(l => Position >= l.start && Position < l.end);
            subtitleBand.SetActive(line != null);
            subtitleChinese.text = line != null ? line.zh : "";
            subtitleEnglish.text = line != null ? line.en : "";

            while (nextVoiceLine < data.lines.Length && Position >= data.lines[nextVoiceLine].start)
            {
                CutsceneLine next = data.lines[nextVoiceLine++];
                var voice = pack.Find<AudioClip>(next.voice);
                if (voice == null) continue;

                voiceSource.Stop();
                voiceSource.clip = voice;
                voiceSource.Play();
            }
        }

        void ShowTitle()
        {
            if (data.id != TitleCutscene) return;

            float fadeIn = (Position - TitleStart) / TitleFadeSeconds;
            float fadeOut = (TitleEnd - Position) / TitleFadeSeconds;
            titleGroup.alpha = Mathf.Clamp01(Mathf.Min(fadeIn, fadeOut));
        }

        void PlayAmbience()
        {
            CutsceneAmbience ambience = data.ambience.FirstOrDefault(a => Position >= a.start && Position < a.end);
            if (ambience == currentAmbience) return;

            currentAmbience = ambience;
            ambienceSource.Stop();
            if (ambience == null) return;

            ambienceSource.clip = pack.Find<AudioClip>(ambience.file);
            ambienceSource.volume = ambience.volume;
            ambienceSource.loop = true;
            ambienceSource.Play();
        }

        static void AddFullScreen(Transform parent, Color color)
        {
            var image = new GameObject("Black", typeof(Image)).GetComponent<Image>();
            image.rectTransform.SetParent(parent, false);
            image.rectTransform.anchorMin = Vector2.zero;
            image.rectTransform.anchorMax = Vector2.one;
            image.rectTransform.sizeDelta = Vector2.zero;
            image.color = color;
        }

        static Text AddText(Transform parent, Vector2 position, int fontSize)
        {
            var text = new GameObject("Text", typeof(Text)).GetComponent<Text>();
            text.rectTransform.SetParent(parent, false);
            text.rectTransform.anchoredPosition = position;
            text.rectTransform.sizeDelta = new Vector2(Width, fontSize * 1.6f);
            text.font = Greybox.Font;
            text.fontSize = fontSize;
            text.color = Color.white;
            text.alignment = TextAnchor.MiddleCenter;
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            text.raycastTarget = false;

            var outline = text.gameObject.AddComponent<Outline>();
            outline.effectColor = TextOutline;
            outline.effectDistance = TextOutlineOffset;
            return text;
        }
    }
}
