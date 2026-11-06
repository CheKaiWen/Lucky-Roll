using System.Collections.Generic;
using System.Text;
using System.Text.RegularExpressions;
using UnityEngine;

namespace LuckyNumber
{
    /// <summary>
    /// Arabic and Tamil for a text system that can do neither. Tools/build_script_fonts.py shapes
    /// every Arabic word and Tamil syllable ahead of time into a single glyph, so this only swaps
    /// them in and, for Arabic, lays each line out from right to left.
    /// </summary>
    public static class ScriptText
    {
        const string GlyphTable = "Fonts/script_glyphs";
        const int LongestSyllable = 4;
        const char FirstArabic = '؀';
        const char LastArabic = 'ݿ';
        const char FirstTamil = '஀';
        const char LastTamil = '௿';
        const char FirstArabicGlyph = '';
        const char LastArabicGlyph = '';

        // A number or Latin word stays in reading order inside a right-to-left line.
        static readonly Regex LeftToRight = new Regex(@"[+\-]?[A-Za-z0-9]+(?:[.,:/'\-][A-Za-z0-9]+)*%?");
        static readonly Regex RichTag = new Regex(@"</?(?:size|color|b|i)(?:=[^>]*)?>");

        static Dictionary<string, char> glyphs;

        struct Piece
        {
            public string Text;
            public string Open;
            public string Close;
        }

        static Dictionary<string, char> Glyphs
        {
            get
            {
                if (glyphs != null) return glyphs;

                glyphs = new Dictionary<string, char>();
                var table = Resources.Load<TextAsset>(GlyphTable);
                if (table == null) return glyphs;

                foreach (string line in table.text.Split('\n'))
                {
                    int tab = line.IndexOf('\t');
                    if (tab > 0) glyphs[line.Substring(tab + 1)] = (char)System.Convert.ToInt32(line.Substring(0, tab), 16);
                }
                return glyphs;
            }
        }

        static bool IsArabic(char c) => c >= FirstArabic && c <= LastArabic;

        static bool IsTamil(char c) => c >= FirstTamil && c <= LastTamil;

        public static bool NeedsShaping(string text)
        {
            foreach (char c in text)
                if (IsArabic(c) || IsTamil(c)) return true;
            return false;
        }

        public static bool HasRightToLeft(string shaped)
        {
            foreach (char c in shaped)
                if (c >= FirstArabicGlyph && c <= LastArabicGlyph) return true;
            return false;
        }

        /// <summary>Replaces each Arabic word and Tamil syllable with its one baked glyph.</summary>
        public static string Shape(string text)
        {
            var shaped = new StringBuilder(text.Length);
            int i = 0;
            while (i < text.Length)
            {
                if (IsArabic(text[i])) i = ShapeArabicWord(text, i, shaped);
                else if (IsTamil(text[i])) i = ShapeTamilSyllable(text, i, shaped);
                else shaped.Append(text[i++]);
            }
            return shaped.ToString();
        }

        static int ShapeArabicWord(string text, int start, StringBuilder shaped)
        {
            int end = start;
            while (end < text.Length && IsArabic(text[end])) end++;

            string word = text.Substring(start, end - start);
            if (Glyphs.TryGetValue(word, out char glyph)) shaped.Append(glyph);
            else shaped.Append(word);
            return end;
        }

        static int ShapeTamilSyllable(string text, int start, StringBuilder shaped)
        {
            int longest = Mathf.Min(LongestSyllable, text.Length - start);
            for (int length = longest; length > 0; length--)
            {
                if (!Glyphs.TryGetValue(text.Substring(start, length), out char glyph)) continue;

                shaped.Append(glyph);
                return start + length;
            }

            shaped.Append(text[start]);
            return start + 1;
        }

        /// <summary>A short text with no wrapping, such as a pop-up in the world.</summary>
        public static string ForOneLine(string text)
        {
            if (!NeedsShaping(text)) return text;

            string shaped = Shape(text);
            return HasRightToLeft(shaped) ? InVisualOrder(shaped, new[] { 0 }) : shaped;
        }

        /// <summary>Rewrites shaped text line by line, so it reads correctly when drawn left to right.</summary>
        /// <param name="lineStarts">Where each wrapped line begins in the text.</param>
        public static string InVisualOrder(string shaped, IList<int> lineStarts)
        {
            var result = new StringBuilder(shaped.Length * 2);
            var open = new List<string>();

            for (int line = 0; line < lineStarts.Count; line++)
            {
                int start = lineStarts[line];
                int end = line + 1 < lineStarts.Count ? lineStarts[line + 1] : shaped.Length;
                if (start > shaped.Length) break;

                string segment = shaped.Substring(start, end - start).TrimEnd();
                List<Piece> pieces = Split(segment, open);
                if (HasRightToLeft(segment))
                {
                    pieces.Reverse();
                    MirrorBrackets(pieces);
                }

                if (line > 0) result.Append('\n');
                AppendWithTags(result, pieces);
            }
            return result.ToString();
        }

        /// <summary>Cuts a line into pieces that stay whole, each remembering the tags around it.</summary>
        static List<Piece> Split(string segment, List<string> open)
        {
            var pieces = new List<Piece>();
            int i = 0;
            while (i < segment.Length)
            {
                Match tag = RichTag.Match(segment, i);
                if (tag.Success && tag.Index == i)
                {
                    if (tag.Value.StartsWith("</")) { if (open.Count > 0) open.RemoveAt(open.Count - 1); }
                    else open.Add(tag.Value);
                    i += tag.Length;
                    continue;
                }

                Match word = LeftToRight.Match(segment, i);
                int length = word.Success && word.Index == i ? word.Length : 1;
                pieces.Add(MakePiece(segment.Substring(i, length), open));
                i += length;
            }
            return pieces;
        }

        static Piece MakePiece(string text, List<string> open)
        {
            var opening = new StringBuilder();
            var closing = new StringBuilder();
            foreach (string tag in open) opening.Append(tag);
            for (int i = open.Count - 1; i >= 0; i--)
                closing.Append("</").Append(open[i].Substring(1, TagNameLength(open[i]))).Append('>');

            return new Piece { Text = text, Open = opening.ToString(), Close = closing.ToString() };
        }

        static int TagNameLength(string tag)
        {
            int equals = tag.IndexOf('=');
            return (equals > 0 ? equals : tag.Length - 1) - 1;
        }

        static void MirrorBrackets(List<Piece> pieces)
        {
            for (int i = 0; i < pieces.Count; i++)
            {
                Piece piece = pieces[i];
                piece.Text = Mirror(piece.Text);
                pieces[i] = piece;
            }
        }

        static string Mirror(string text)
        {
            switch (text)
            {
                case "(": return ")";
                case ")": return "(";
                case "[": return "]";
                case "]": return "[";
                case "«": return "»";
                case "»": return "«";
                default: return text;
            }
        }

        static void AppendWithTags(StringBuilder result, List<Piece> pieces)
        {
            string open = "";
            string close = "";
            foreach (Piece piece in pieces)
            {
                if (piece.Open != open)
                {
                    result.Append(close).Append(piece.Open);
                    open = piece.Open;
                    close = piece.Close;
                }
                result.Append(piece.Text);
            }
            result.Append(close);
        }
    }
}
