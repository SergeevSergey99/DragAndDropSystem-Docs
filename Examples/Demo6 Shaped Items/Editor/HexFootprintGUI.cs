using UDND.Core;
using UnityEngine;

namespace UDND.Examples.ShapedItems.Editor
{
    /// <summary>
    /// IMGUI helpers for drawing and hit-testing hexagons in an inspector. The hexagon fill and
    /// outline are generated once as alpha masks and tinted per cell, which keeps the drawing code
    /// independent of any project texture.
    /// </summary>
    internal static class HexFootprintGUI
    {
        private const int FillResolution = 128;
        private const float OutlineThickness = 0.035f;
        private const int SamplesPerAxis = 3;

        private static Texture2D _pointyFill;
        private static Texture2D _pointyOutline;
        private static Texture2D _flatFill;
        private static Texture2D _flatOutline;

        public static void DrawHex(Rect rect, HexOffsetLayout layout, Color color)
            => DrawTinted(rect, GetFill(layout), color);

        public static void DrawHexOutline(Rect rect, HexOffsetLayout layout, Color color)
            => DrawTinted(rect, GetOutline(layout), color);

        /// <summary>Whether a GUI-space point falls inside the hexagon inscribed in <paramref name="rect"/>.</summary>
        public static bool ContainsPoint(Rect rect, HexOffsetLayout layout, Vector2 point)
        {
            if (rect.width <= 0f || rect.height <= 0f)
                return false;

            float x = Mathf.Abs(point.x - rect.center.x) / (rect.width * 0.5f);
            float y = Mathf.Abs(point.y - rect.center.y) / (rect.height * 0.5f);
            return IsInsideNormalizedHex(x, y, HexCoordinateUtility.IsPointyTop(layout));
        }

        public static void DrawSprite(Rect rect, Sprite sprite)
        {
            Texture texture = sprite != null ? sprite.texture : null;
            if (texture == null)
                return;

            Rect spriteRect = sprite.rect;
            var uv = new Rect(
                spriteRect.x / texture.width,
                spriteRect.y / texture.height,
                spriteRect.width / texture.width,
                spriteRect.height / texture.height);

            var previousColor = GUI.color;
            GUI.color = Color.white;
            GUI.DrawTextureWithTexCoords(rect, texture, uv, true);
            GUI.color = previousColor;
        }

        private static void DrawTinted(Rect rect, Texture2D texture, Color color)
        {
            if (texture == null || color.a <= 0f)
                return;

            var previousColor = GUI.color;
            GUI.color = color;
            GUI.DrawTexture(rect, texture);
            GUI.color = previousColor;
        }

        private static Texture2D GetFill(HexOffsetLayout layout)
        {
            bool pointyTop = HexCoordinateUtility.IsPointyTop(layout);
            if (pointyTop)
                return _pointyFill != null ? _pointyFill : _pointyFill = CreateMask(true, false);

            return _flatFill != null ? _flatFill : _flatFill = CreateMask(false, false);
        }

        private static Texture2D GetOutline(HexOffsetLayout layout)
        {
            bool pointyTop = HexCoordinateUtility.IsPointyTop(layout);
            if (pointyTop)
                return _pointyOutline != null ? _pointyOutline : _pointyOutline = CreateMask(true, true);

            return _flatOutline != null ? _flatOutline : _flatOutline = CreateMask(false, true);
        }

        // The mask stores hex coverage in alpha; DrawTinted supplies the colour. Coverage is
        // supersampled so the slanted edges do not read as stair steps at inspector sizes.
        private static Texture2D CreateMask(bool pointyTop, bool outlineOnly)
        {
            // Corner-to-corner is 2/sqrt(3) of flat-to-flat for a regular hexagon.
            int longSide = Mathf.RoundToInt(FillResolution * 2f / Mathf.Sqrt(3f));
            int width = pointyTop ? FillResolution : longSide;
            int height = pointyTop ? longSide : FillResolution;

            var texture = new Texture2D(width, height, TextureFormat.RGBA32, false)
            {
                hideFlags = HideFlags.HideAndDontSave,
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };

            float innerScale = 1f - OutlineThickness * 2f;
            var pixels = new Color32[width * height];
            for (int pixelY = 0; pixelY < height; pixelY++)
            {
                for (int pixelX = 0; pixelX < width; pixelX++)
                {
                    float coverage = SampleCoverage(
                        pixelX,
                        pixelY,
                        width,
                        height,
                        pointyTop,
                        outlineOnly,
                        innerScale);

                    byte alpha = (byte)Mathf.RoundToInt(Mathf.Clamp01(coverage) * 255f);
                    pixels[pixelY * width + pixelX] = new Color32(255, 255, 255, alpha);
                }
            }

            texture.SetPixels32(pixels);
            texture.Apply(false, false);
            return texture;
        }

        private static float SampleCoverage(
            int pixelX,
            int pixelY,
            int width,
            int height,
            bool pointyTop,
            bool outlineOnly,
            float innerScale)
        {
            int inside = 0;
            for (int sampleY = 0; sampleY < SamplesPerAxis; sampleY++)
            {
                for (int sampleX = 0; sampleX < SamplesPerAxis; sampleX++)
                {
                    float sampleU = (pixelX + (sampleX + 0.5f) / SamplesPerAxis) / width;
                    float sampleV = (pixelY + (sampleY + 0.5f) / SamplesPerAxis) / height;

                    float x = Mathf.Abs(sampleU - 0.5f) * 2f;
                    float y = Mathf.Abs(sampleV - 0.5f) * 2f;

                    if (!IsInsideNormalizedHex(x, y, pointyTop))
                        continue;

                    if (outlineOnly &&
                        IsInsideNormalizedHex(x / innerScale, y / innerScale, pointyTop))
                        continue;

                    inside++;
                }
            }

            return inside / (float)(SamplesPerAxis * SamplesPerAxis);
        }

        /// <summary>
        /// Coordinates are absolute distances from the centre, normalized so 1 is the edge of the
        /// bounding box. The slanted edge runs from (1, 0.5) to (0, 1) for a pointy-top hexagon.
        /// </summary>
        private static bool IsInsideNormalizedHex(float x, float y, bool pointyTop)
        {
            return pointyTop
                ? x <= 1f && y <= 1f - x * 0.5f
                : y <= 1f && x <= 1f - y * 0.5f;
        }
    }
}
