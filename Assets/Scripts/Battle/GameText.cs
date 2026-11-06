using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace LuckyNumber
{
    /// <summary>
    /// A Text that can show Arabic and Tamil. It keeps the plain words as its text and only swaps in
    /// the shaped glyphs while drawing. Other languages go through the normal Text path untouched.
    /// </summary>
    public class GameText : Text
    {
        readonly UIVertex[] quad = new UIVertex[4];

        public override float preferredWidth
        {
            get
            {
                if (!ScriptText.NeedsShaping(m_Text)) return base.preferredWidth;

                var settings = GetGenerationSettings(Vector2.zero);
                return cachedTextGeneratorForLayout.GetPreferredWidth(ScriptText.ForOneLine(m_Text), settings) / pixelsPerUnit;
            }
        }

        protected override void OnPopulateMesh(VertexHelper toFill)
        {
            if (font == null || !ScriptText.NeedsShaping(m_Text))
            {
                base.OnPopulateMesh(toFill);
                return;
            }

            m_DisableFontTextureRebuiltCallback = true;

            var settings = GetGenerationSettings(rectTransform.rect.size);
            string shaped = ScriptText.Shape(m_Text);
            if (ScriptText.HasRightToLeft(shaped)) shaped = LayOutRightToLeft(shaped, ref settings);

            cachedTextGenerator.PopulateWithErrors(shaped, settings, gameObject);
            AddQuads(toFill);

            m_DisableFontTextureRebuiltCallback = false;
        }

        /// <summary>Lets Unity choose the line breaks, then fixes each line so nothing wraps again.</summary>
        string LayOutRightToLeft(string shaped, ref TextGenerationSettings settings)
        {
            settings.textAnchor = ReadingSide(settings.textAnchor);

            cachedTextGeneratorForLayout.PopulateWithErrors(shaped, settings, gameObject);

            var starts = new List<int>();
            foreach (UILineInfo line in cachedTextGeneratorForLayout.lines) starts.Add(line.startCharIdx);

            settings.horizontalOverflow = HorizontalWrapMode.Overflow;
            return ScriptText.InVisualOrder(shaped, starts);
        }

        static TextAnchor ReadingSide(TextAnchor anchor)
        {
            switch (anchor)
            {
                case TextAnchor.UpperLeft: return TextAnchor.UpperRight;
                case TextAnchor.MiddleLeft: return TextAnchor.MiddleRight;
                case TextAnchor.LowerLeft: return TextAnchor.LowerRight;
                default: return anchor;
            }
        }

        void AddQuads(VertexHelper toFill)
        {
            toFill.Clear();

            IList<UIVertex> verts = cachedTextGenerator.verts;
            if (verts.Count == 0) return;

            float unitsPerPixel = 1f / pixelsPerUnit;
            Vector2 first = new Vector2(verts[0].position.x, verts[0].position.y) * unitsPerPixel;
            Vector2 rounding = PixelAdjustPoint(first) - first;

            for (int i = 0; i < verts.Count; i++)
            {
                int corner = i & 3;
                quad[corner] = verts[i];
                quad[corner].position *= unitsPerPixel;
                quad[corner].position.x += rounding.x;
                quad[corner].position.y += rounding.y;
                if (corner == 3) toFill.AddUIVertexQuad(quad);
            }
        }
    }
}
