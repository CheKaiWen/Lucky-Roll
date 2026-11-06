using UnityEngine;

namespace LuckyNumber
{
    /// <summary>Runtime helpers for sprites, the plain circle used by effects, and world text.</summary>
    public static class Greybox
    {
        const int TextureSize = 32;

        // Bundled because a WebGL build has no system font to fall back on for Chinese.
        const string FontResource = "Fonts/NotoSansSC-Regular";
        const int WorldFontSize = 64;
        const float WorldCharacterSize = 0.06f;

        static Sprite circle;
        static Sprite square;
        static Sprite triangle;
        static Font font;

        public static Sprite Circle => circle ? circle : circle = MakeCircle();
        public static Sprite Square => square ? square : square = MakeSquare();
        public static Sprite Triangle => triangle ? triangle : triangle = MakeTriangle();
        public static Font Font => font ? font : font = Resources.Load<Font>(FontResource);

        public static SpriteRenderer AddSprite(GameObject target, Sprite sprite, Color color, int sortingOrder)
        {
            var renderer = target.AddComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.color = color;
            renderer.sortingOrder = sortingOrder;
            return renderer;
        }

        public static TextMesh AddWorldText(Transform parent, Vector3 position, float scale, int sortingOrder)
        {
            var textObject = new GameObject("World Text");
            textObject.transform.SetParent(parent, false);
            textObject.transform.localPosition = position;
            textObject.transform.localScale = Vector3.one * scale;

            var text = textObject.AddComponent<TextMesh>();
            text.font = Font;
            text.fontSize = WorldFontSize;
            text.characterSize = WorldCharacterSize;
            text.anchor = TextAnchor.MiddleCenter;
            text.alignment = TextAlignment.Center;

            var renderer = textObject.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = Font.material;
            renderer.sortingOrder = sortingOrder;
            return text;
        }

        static Sprite MakeSquare()
        {
            Texture2D white = Texture2D.whiteTexture;
            var rect = new Rect(0f, 0f, white.width, white.height);
            return Sprite.Create(white, rect, new Vector2(0.5f, 0.5f), white.width);
        }

        /// <summary>Points up.</summary>
        static Sprite MakeTriangle()
        {
            var texture = new Texture2D(TextureSize, TextureSize, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Point,
            };

            float center = (TextureSize - 1) / 2f;
            for (int y = 0; y < TextureSize; y++)
            {
                float halfWidth = (TextureSize - y) / 2f;
                for (int x = 0; x < TextureSize; x++)
                    texture.SetPixel(x, y, Mathf.Abs(x - center) <= halfWidth ? Color.white : Color.clear);
            }
            texture.Apply();

            var rect = new Rect(0f, 0f, TextureSize, TextureSize);
            return Sprite.Create(texture, rect, new Vector2(0.5f, 0.5f), TextureSize);
        }

        static Sprite MakeCircle()
        {
            var texture = new Texture2D(TextureSize, TextureSize, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Point,
            };

            float center = (TextureSize - 1) / 2f;
            float radius = TextureSize / 2f;
            for (int y = 0; y < TextureSize; y++)
            {
                for (int x = 0; x < TextureSize; x++)
                {
                    bool inside = new Vector2(x - center, y - center).magnitude <= radius;
                    texture.SetPixel(x, y, inside ? Color.white : Color.clear);
                }
            }
            texture.Apply();

            var rect = new Rect(0f, 0f, TextureSize, TextureSize);
            return Sprite.Create(texture, rect, new Vector2(0.5f, 0.5f), TextureSize);
        }
    }
}
