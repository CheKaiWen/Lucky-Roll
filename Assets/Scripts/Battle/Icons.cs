using System.Collections.Generic;
using System.Text.RegularExpressions;
using UnityEngine;

namespace LuckyNumber
{
    /// <summary>
    /// Small pictures that sit in a line of text. The game's text writes one as :coin:, and GameText
    /// draws it. The names follow the same order as the icons sheet in Tools/generate_art.py.
    /// </summary>
    public static class Icons
    {
        const string Sheet = "ui/icons";
        const int Columns = 8;
        const int CellSize = 18;
        const int IconSize = 16;
        const char FirstCode = '';

        /// <summary>The share of a blank icon glyph's width that the picture fills.</summary>
        public const float PictureShare = 0.83f;

        static readonly string[] Names =
        {
            "coin", "shard", "heart", "lucky", "cursed", "bust", "blast", "die",
            "shop", "shrine", "enhance", "leave", "reroll", "skip", "score", "time",
            "ticket", "eye", "boss", "check", "sig_traveller", "sig_firecracker", "sig_highroller", "sig_iaido",
            "sig_marble", "sig_chakram", "sig_khamsa", "sig_matryoshka",
        };

        static readonly Regex Mark = new Regex(":([a-z_]+):");
        static readonly Dictionary<string, Sprite> Sprites = new Dictionary<string, Sprite>();
        static Texture2D texture;

        public static Texture2D Texture => texture ? texture : texture = Art.Get(Sheet).texture;

        public static bool HasMarks(string text) => text.IndexOf(':') >= 0 && Mark.IsMatch(text);

        public static bool IsIcon(char c) => c >= FirstCode && c < FirstCode + Names.Length;

        /// <summary>Turns each :name: into the blank glyph that holds its place.</summary>
        public static string Insert(string text)
        {
            if (text.IndexOf(':') < 0) return text;

            return Mark.Replace(text, match =>
            {
                int index = System.Array.IndexOf(Names, match.Groups[1].Value);
                return index >= 0 ? ((char)(FirstCode + index)).ToString() : match.Value;
            });
        }

        static Rect Cell(int index)
        {
            int rows = Mathf.CeilToInt((float)Names.Length / Columns);
            int row = rows - 1 - index / Columns;
            return new Rect(index % Columns * CellSize + 1, row * CellSize + 1, IconSize, IconSize);
        }

        /// <summary>The part of the sheet an icon sits in, from 0 to 1.</summary>
        public static Rect Uv(char icon)
        {
            Rect cell = Cell(icon - FirstCode);
            return new Rect(cell.x / Texture.width, cell.y / Texture.height, cell.width / Texture.width, cell.height / Texture.height);
        }

        public static Sprite Get(string name)
        {
            if (Sprites.TryGetValue(name, out Sprite sprite)) return sprite;

            sprite = Sprite.Create(Texture, Cell(System.Array.IndexOf(Names, name)), new Vector2(0.5f, 0.5f), IconSize);
            Sprites[name] = sprite;
            return sprite;
        }
    }
}
