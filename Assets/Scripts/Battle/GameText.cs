using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace LuckyNumber
{
    /// <summary>
    /// A Text that can show Arabic, Tamil and icons. It keeps the plain words as its text and only
    /// swaps in glyphs and pictures while drawing. Anything else goes through the normal Text path.
    /// </summary>
    public class GameText : Text
    {
        readonly UIVertex[] quad = new UIVertex[4];

        CanvasRenderer iconRenderer;
        Mesh iconMesh;
        Rect iconClip;
        bool iconsClipped;

        public override float preferredWidth
        {
            get
            {
                if (!IsSpecial) return base.preferredWidth;

                var settings = GetGenerationSettings(Vector2.zero);
                return cachedTextGeneratorForLayout.GetPreferredWidth(ScriptText.ForOneLine(Icons.Insert(m_Text)), settings) / pixelsPerUnit;
            }
        }

        public override float preferredHeight
        {
            get
            {
                if (!IsSpecial) return base.preferredHeight;

                var settings = GetGenerationSettings(new Vector2(GetPixelAdjustedRect().size.x, 0f));
                return cachedTextGeneratorForLayout.GetPreferredHeight(ScriptText.Shape(Icons.Insert(m_Text)), settings) / pixelsPerUnit;
            }
        }

        bool IsSpecial => ScriptText.NeedsShaping(m_Text) || Icons.HasMarks(m_Text);

        public override void SetClipRect(Rect clipRect, bool validRect)
        {
            base.SetClipRect(clipRect, validRect);
            iconClip = clipRect;
            iconsClipped = validRect;
            ClipIcons();
        }

        public override void Cull(Rect clipRect, bool validRect)
        {
            base.Cull(clipRect, validRect);
            if (iconRenderer != null) iconRenderer.cull = canvasRenderer.cull;
        }

        void ClipIcons()
        {
            if (iconRenderer == null) return;

            if (iconsClipped) iconRenderer.EnableRectClipping(iconClip);
            else iconRenderer.DisableRectClipping();
        }

        protected override void OnPopulateMesh(VertexHelper toFill)
        {
            if (font == null || !IsSpecial)
            {
                base.OnPopulateMesh(toFill);
                ClearIcons();
                return;
            }

            m_DisableFontTextureRebuiltCallback = true;

            var settings = GetGenerationSettings(rectTransform.rect.size);
            string shaped = ScriptText.Shape(Icons.Insert(m_Text));
            if (ScriptText.HasRightToLeft(shaped)) shaped = LayOutRightToLeft(shaped, ref settings);

            cachedTextGenerator.PopulateWithErrors(shaped, settings, gameObject);
            AddQuads(toFill);
            DrawIcons(shaped);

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

        /// <summary>
        /// Puts each picture in the gap its blank glyph left. Pictures use another texture from the
        /// font, so they get a renderer of their own on a child object.
        /// </summary>
        void DrawIcons(string shaped)
        {
            IList<UICharInfo> characters = cachedTextGenerator.characters;
            IList<UILineInfo> lines = cachedTextGenerator.lines;
            float unitsPerPixel = 1f / pixelsPerUnit;

            using (var helper = new VertexHelper())
            {
                int line = 0;
                int count = Mathf.Min(shaped.Length, characters.Count);
                for (int i = 0; i < count; i++)
                {
                    while (line + 1 < lines.Count && lines[line + 1].startCharIdx <= i) line++;
                    if (!Icons.IsIcon(shaped[i])) continue;

                    float width = characters[i].charWidth * unitsPerPixel;
                    float size = width * Icons.PictureShare;
                    float left = characters[i].cursorPos.x * unitsPerPixel + (width - size) / 2f;
                    float middle = (lines[line].topY - lines[line].height / 2f) * unitsPerPixel;
                    AddIcon(helper, shaped[i], new Rect(left, middle - size / 2f, size, size));
                }

                if (helper.currentVertCount == 0)
                {
                    ClearIcons();
                    return;
                }

                PrepareIconRenderer();
                helper.FillMesh(iconMesh);
                iconRenderer.SetMesh(iconMesh);
            }
        }

        static void AddIcon(VertexHelper helper, char icon, Rect rect)
        {
            Rect uv = Icons.Uv(icon);
            int start = helper.currentVertCount;
            helper.AddVert(new Vector3(rect.xMin, rect.yMin), Color.white, new Vector4(uv.xMin, uv.yMin));
            helper.AddVert(new Vector3(rect.xMin, rect.yMax), Color.white, new Vector4(uv.xMin, uv.yMax));
            helper.AddVert(new Vector3(rect.xMax, rect.yMax), Color.white, new Vector4(uv.xMax, uv.yMax));
            helper.AddVert(new Vector3(rect.xMax, rect.yMin), Color.white, new Vector4(uv.xMax, uv.yMin));
            helper.AddTriangle(start, start + 1, start + 2);
            helper.AddTriangle(start + 2, start + 3, start);
        }

        void PrepareIconRenderer()
        {
            if (iconRenderer != null) return;

            var layer = new GameObject("Icons", typeof(RectTransform), typeof(CanvasRenderer));
            var rect = (RectTransform)layer.transform;
            rect.SetParent(rectTransform, false);
            rect.anchorMin = rect.anchorMax = rectTransform.pivot;
            rect.sizeDelta = Vector2.zero;

            iconMesh = new Mesh();
            iconRenderer = layer.GetComponent<CanvasRenderer>();
            iconRenderer.materialCount = 1;
            iconRenderer.SetMaterial(Canvas.GetDefaultCanvasMaterial(), 0);
            iconRenderer.SetTexture(Icons.Texture);
            ClipIcons();
        }

        void ClearIcons()
        {
            if (iconRenderer != null) iconRenderer.Clear();
            if (iconRenderer != null) iconRenderer = null;
            Transform old = transform.Find("Icons");
            if (old != null) Destroy(old.gameObject);
        }

        protected override void OnDestroy()
        {
            if (iconMesh != null) Destroy(iconMesh);
            base.OnDestroy();
        }
    }
}
