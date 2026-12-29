using System.Collections.Generic;
using Realities.Core.Cards;
using UnityEngine;

namespace Realities.Unity.Visuals
{
    public static class ComicCardArtGenerator
    {
        private const int Width = 320;
        private const int Height = 448;

        private static Texture2D _cardBack;
        private static readonly Dictionary<string, Texture2D> FrontCache =
            new Dictionary<string, Texture2D>();

        public static Texture2D GetBackTexture()
        {
            if (_cardBack != null)
            {
                return _cardBack;
            }

            var tex = CreateTexture();
            var pixels = new Color32[Width * Height];
            var bg = new Color(0.09f, 0.10f, 0.16f);
            var ink = new Color(0.03f, 0.03f, 0.05f);
            var gold = new Color(0.92f, 0.72f, 0.28f);
            var cream = new Color(0.94f, 0.90f, 0.80f);

            FillRect(pixels, 0, 0, Width, Height, bg);
            DrawDiagonalCrosshatch(
                pixels,
                14,
                14,
                Width - 28,
                Height - 28,
                new Color(0.14f, 0.16f, 0.24f),
                16
            );
            DrawBorder(pixels, 0, 0, Width, Height, 10, ink);
            DrawBorder(pixels, 12, 12, Width - 24, Height - 24, 5, gold);
            DrawBorder(pixels, 22, 22, Width - 44, Height - 44, 3, cream);

            var cx = Width / 2f;
            var cy = Height / 2f;
            DrawFilledCircle(pixels, cx, cy, 86f, gold);
            DrawFilledCircle(pixels, cx, cy, 78f, ink);
            DrawFilledCircle(pixels, cx, cy, 68f, new Color(0.16f, 0.22f, 0.36f));
            DrawDiamond(pixels, cx, cy, 56f, 76f, gold);
            DrawDiamond(pixels, cx, cy, 38f, 52f, cream);
            DrawDiamond(pixels, cx, cy, 18f, 26f, new Color(0.88f, 0.32f, 0.24f));

            tex.SetPixels32(pixels);
            tex.Apply(false, false);
            _cardBack = tex;
            return _cardBack;
        }

        public static Texture2D GetFrontTexture(CardDefinition card)
        {
            if (FrontCache.TryGetValue(card.Id, out var existing) && existing != null)
            {
                return existing;
            }

            var tex = CreateTexture();
            var pixels = new Color32[Width * Height];
            var paper = BonelliMaterialFactory.ComicPaperCream;
            var ink = new Color(0.05f, 0.05f, 0.07f);
            var accent = BonelliMaterialFactory.GetUniverseColor(card.UniverseId);
            var softBg = Color.Lerp(accent, new Color(0.96f, 0.94f, 0.90f), 0.62f);
            var darkAccent = Color.Lerp(accent, ink, 0.55f);

            // Base vintage Italian comic paper frame.
            FillRect(pixels, 0, 0, Width, Height, paper);
            DrawBorder(pixels, 0, 0, Width, Height, 9, ink);
            DrawBorder(pixels, 10, 10, Width - 20, Height - 20, 4, accent);

            // Top title header banner.
            FillRect(pixels, 18, Height - 64, Width - 36, 46, accent);
            DrawBorder(pixels, 18, Height - 64, Width - 36, 46, 4, ink);

            // Art frame window with subtle comic halftone dots.
            var artX = 24;
            var artY = 148;
            var artW = Width - 48;
            var artH = 220;
            FillRect(pixels, artX, artY, artW, artH, softBg);
            DrawHalftonePattern(
                pixels,
                artX + 4,
                artY + 4,
                artW - 8,
                artH - 8,
                Color.Lerp(accent, Color.white, 0.25f),
                18,
                4.2f
            );

            // Procedural cute character / spell artwork centered in art window.
            var cx = artX + artW * 0.5f;
            var cy = artY + artH * 0.50f;
            var seed = Mathf.Abs(card.Id.GetHashCode());
            if (card.CardType == CardType.Spell)
            {
                DrawSpellIllustration(pixels, cx, cy, accent, darkAccent, ink, seed);
            }
            else
            {
                DrawCharacterIllustration(
                    pixels,
                    cx,
                    cy,
                    card.UniverseId,
                    accent,
                    darkAccent,
                    ink,
                    card.Level >= 5,
                    seed
                );
            }

            DrawBorder(pixels, artX, artY, artW, artH, 5, ink);

            // Level stars bar above art frame for characters.
            if (card.CardType == CardType.Character)
            {
                var starCount = Mathf.Clamp(card.Level, 1, 8);
                var startX = Width * 0.5f - (starCount - 1) * 14f;
                for (var s = 0; s < starCount; s++)
                {
                    var sx = startX + s * 28f;
                    var starColor =
                        card.Level >= 5
                            ? new Color(1.0f, 0.58f, 0.14f)
                            : new Color(0.98f, 0.80f, 0.18f);
                    DrawFilledCircle(pixels, sx, artY + artH + 14f, 9f, ink);
                    DrawFilledCircle(pixels, sx, artY + artH + 14f, 6.5f, starColor);
                }
            }

            // Bottom parchment description box.
            FillRect(pixels, 20, 22, Width - 40, 114, new Color(0.98f, 0.96f, 0.91f));
            DrawBorder(pixels, 20, 22, Width - 40, 114, 4, ink);

            if (card.CardType == CardType.Character)
            {
                // ATK (crimson) and DEF (steel blue) comic corner badges.
                FillRect(pixels, 28, 28, 122, 34, new Color(0.84f, 0.24f, 0.18f));
                DrawBorder(pixels, 28, 28, 122, 34, 3, ink);
                FillRect(pixels, Width - 150, 28, 122, 34, new Color(0.20f, 0.38f, 0.68f));
                DrawBorder(pixels, Width - 150, 28, 122, 34, 3, ink);
            }
            else
            {
                FillRect(pixels, 54, 28, Width - 108, 30, darkAccent);
                DrawBorder(pixels, 54, 28, Width - 108, 30, 3, ink);
            }

            tex.SetPixels32(pixels);
            tex.Apply(false, false);
            FrontCache[card.Id] = tex;
            return tex;
        }

        private static void DrawCharacterIllustration(
            Color32[] pixels,
            float cx,
            float cy,
            string universeId,
            Color accent,
            Color darkAccent,
            Color ink,
            bool isBoss,
            int seed
        )
        {
            var skinWarm = new Color(0.98f, 0.88f, 0.78f);
            var highlight = new Color(1.0f, 0.99f, 0.95f);
            var blush = new Color(0.96f, 0.56f, 0.56f);
            var scale = isBoss ? 1.12f : 1.0f;

            // Sunburst ring behind boss cards.
            if (isBoss)
            {
                DrawFilledCircle(pixels, cx, cy, 86f, new Color(1.0f, 0.88f, 0.38f));
                DrawFilledCircle(pixels, cx, cy, 74f, Color.Lerp(accent, Color.white, 0.45f));
            }

            // Cute shoulder/torso capsule.
            DrawFilledCircle(pixels, cx, cy - 52f * scale, 52f * scale, ink);
            DrawFilledCircle(pixels, cx, cy - 52f * scale, 46f * scale, darkAccent);
            DrawDiamond(pixels, cx, cy - 42f * scale, 18f * scale, 22f * scale, accent);

            // Universe-specific headgear / ears / crown.
            if (universeId == "vanguard_prime")
            {
                // Sleek cosmic visor helmet + star crest.
                DrawFilledCircle(pixels, cx, cy + 12f * scale, 56f * scale, ink);
                DrawFilledCircle(pixels, cx, cy + 12f * scale, 50f * scale, accent);
                DrawFilledCircle(pixels, cx, cy + 6f * scale, 38f * scale, skinWarm);
                FillRect(
                    pixels,
                    (int)(cx - 42f * scale),
                    (int)(cy + 8f * scale),
                    (int)(84f * scale),
                    (int)(18f * scale),
                    new Color(0.14f, 0.86f, 0.98f)
                );
                DrawBorder(
                    pixels,
                    (int)(cx - 42f * scale),
                    (int)(cy + 8f * scale),
                    (int)(84f * scale),
                    (int)(18f * scale),
                    3,
                    ink
                );
                DrawDiamond(
                    pixels,
                    cx,
                    cy + 56f * scale,
                    12f * scale,
                    20f * scale,
                    new Color(1f, 0.85f, 0.25f)
                );
            }
            else if (universeId == "noir_citadel")
            {
                // Cute detective fedora silhouette + glowing moon.
                DrawFilledCircle(pixels, cx + 68f, cy + 62f, 26f, new Color(0.98f, 0.92f, 0.65f));
                DrawFilledCircle(pixels, cx, cy + 10f * scale, 48f * scale, ink);
                DrawFilledCircle(pixels, cx, cy + 10f * scale, 42f * scale, skinWarm);
                FillRect(
                    pixels,
                    (int)(cx - 64f * scale),
                    (int)(cy + 34f * scale),
                    (int)(128f * scale),
                    (int)(14f * scale),
                    ink
                );
                FillRect(
                    pixels,
                    (int)(cx - 38f * scale),
                    (int)(cy + 46f * scale),
                    (int)(76f * scale),
                    (int)(30f * scale),
                    darkAccent
                );
                DrawBorder(
                    pixels,
                    (int)(cx - 38f * scale),
                    (int)(cy + 46f * scale),
                    (int)(76f * scale),
                    (int)(30f * scale),
                    3,
                    ink
                );
                DrawCuteEyes(pixels, cx, cy + 10f * scale, 16f * scale, ink, highlight, blush);
            }
            else if (universeId == "toon_rift")
            {
                // Expressive bouncy toon head with twin tufts!
                var earOffset = 38f * scale;
                DrawFilledCircle(pixels, cx - earOffset, cy + 54f * scale, 22f * scale, ink);
                DrawFilledCircle(pixels, cx - earOffset, cy + 54f * scale, 16f * scale, accent);
                DrawFilledCircle(pixels, cx + earOffset, cy + 54f * scale, 22f * scale, ink);
                DrawFilledCircle(pixels, cx + earOffset, cy + 54f * scale, 16f * scale, accent);
                DrawFilledCircle(pixels, cx, cy + 12f * scale, 52f * scale, ink);
                DrawFilledCircle(pixels, cx, cy + 12f * scale, 46f * scale, highlight);
                DrawCuteEyes(pixels, cx, cy + 16f * scale, 17f * scale, ink, highlight, blush);
                // Cheerful comic grin.
                DrawFilledCircle(pixels, cx, cy - 8f * scale, 16f * scale, ink);
                DrawFilledCircle(pixels, cx, cy - 4f * scale, 16f * scale, highlight);
            }
            else
            {
                // Abyssal Forge cute horned golem / titan.
                var hornColor = new Color(1.0f, 0.72f, 0.24f);
                DrawDiamond(
                    pixels,
                    cx - 38f * scale,
                    cy + 56f * scale,
                    14f * scale,
                    26f * scale,
                    hornColor
                );
                DrawDiamond(
                    pixels,
                    cx + 38f * scale,
                    cy + 56f * scale,
                    14f * scale,
                    26f * scale,
                    hornColor
                );
                DrawFilledCircle(pixels, cx, cy + 12f * scale, 54f * scale, ink);
                DrawFilledCircle(
                    pixels,
                    cx,
                    cy + 12f * scale,
                    48f * scale,
                    new Color(0.26f, 0.19f, 0.22f)
                );
                var eyeGlow =
                    seed % 2 == 0 ? new Color(1.0f, 0.56f, 0.14f) : new Color(1.0f, 0.30f, 0.24f);
                DrawFilledCircle(pixels, cx - 18f * scale, cy + 16f * scale, 10f * scale, eyeGlow);
                DrawFilledCircle(pixels, cx + 18f * scale, cy + 16f * scale, 10f * scale, eyeGlow);
                DrawFilledCircle(
                    pixels,
                    cx - 15f * scale,
                    cy + 19f * scale,
                    3.5f * scale,
                    highlight
                );
                DrawFilledCircle(
                    pixels,
                    cx + 21f * scale,
                    cy + 19f * scale,
                    3.5f * scale,
                    highlight
                );
            }
        }

        private static void DrawSpellIllustration(
            Color32[] pixels,
            float cx,
            float cy,
            Color accent,
            Color darkAccent,
            Color ink,
            int seed
        )
        {
            var glow = Color.Lerp(accent, Color.white, 0.55f);
            DrawFilledCircle(pixels, cx, cy, 78f, darkAccent);
            DrawFilledCircle(pixels, cx, cy, 70f, glow);
            DrawDiamond(pixels, cx, cy, 62f, 62f, ink);
            DrawDiamond(pixels, cx, cy, 54f, 54f, accent);
            DrawFilledCircle(pixels, cx, cy, 30f, ink);
            DrawFilledCircle(pixels, cx, cy, 24f, new Color(1f, 0.96f, 0.78f));

            var sparkOffset = 52f + (seed % 3) * 8f;
            DrawDiamond(pixels, cx - sparkOffset, cy + 40f, 10f, 16f, Color.white);
            DrawDiamond(pixels, cx + sparkOffset, cy - 36f, 10f, 16f, Color.white);
        }

        private static void DrawCuteEyes(
            Color32[] pixels,
            float cx,
            float cy,
            float spacing,
            Color ink,
            Color highlight,
            Color blush
        )
        {
            DrawFilledCircle(pixels, cx - spacing, cy, 9f, ink);
            DrawFilledCircle(pixels, cx + spacing, cy, 9f, ink);
            DrawFilledCircle(pixels, cx - spacing + 2.5f, cy + 3f, 3f, highlight);
            DrawFilledCircle(pixels, cx + spacing + 2.5f, cy + 3f, 3f, highlight);
            DrawFilledCircle(pixels, cx - spacing - 6f, cy - 11f, 5.5f, blush);
            DrawFilledCircle(pixels, cx + spacing + 6f, cy - 11f, 5.5f, blush);
        }

        private static Texture2D CreateTexture()
        {
            var tex = new Texture2D(Width, Height, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Bilinear;
            tex.wrapMode = TextureWrapMode.Clamp;
            return tex;
        }

        private static void FillRect(Color32[] pixels, int x, int y, int w, int h, Color color)
        {
            Color32 c = color;
            var x0 = Mathf.Max(0, x);
            var y0 = Mathf.Max(0, y);
            var x1 = Mathf.Min(Width, x + w);
            var y1 = Mathf.Min(Height, y + h);
            for (var py = y0; py < y1; py++)
            {
                var row = py * Width;
                for (var px = x0; px < x1; px++)
                {
                    pixels[row + px] = c;
                }
            }
        }

        private static void DrawBorder(
            Color32[] pixels,
            int x,
            int y,
            int w,
            int h,
            int thickness,
            Color color
        )
        {
            FillRect(pixels, x, y, w, thickness, color);
            FillRect(pixels, x, y + h - thickness, w, thickness, color);
            FillRect(pixels, x, y, thickness, h, color);
            FillRect(pixels, x + w - thickness, y, thickness, h, color);
        }

        private static void DrawFilledCircle(
            Color32[] pixels,
            float cx,
            float cy,
            float radius,
            Color color
        )
        {
            Color32 c = color;
            var rSq = radius * radius;
            var x0 = Mathf.Max(0, Mathf.FloorToInt(cx - radius));
            var x1 = Mathf.Min(Width - 1, Mathf.CeilToInt(cx + radius));
            var y0 = Mathf.Max(0, Mathf.FloorToInt(cy - radius));
            var y1 = Mathf.Min(Height - 1, Mathf.CeilToInt(cy + radius));
            for (var py = y0; py <= y1; py++)
            {
                var dy = py - cy;
                var row = py * Width;
                for (var px = x0; px <= x1; px++)
                {
                    var dx = px - cx;
                    if (dx * dx + dy * dy <= rSq)
                    {
                        pixels[row + px] = c;
                    }
                }
            }
        }

        private static void DrawDiamond(
            Color32[] pixels,
            float cx,
            float cy,
            float halfW,
            float halfH,
            Color color
        )
        {
            Color32 c = color;
            var x0 = Mathf.Max(0, Mathf.FloorToInt(cx - halfW));
            var x1 = Mathf.Min(Width - 1, Mathf.CeilToInt(cx + halfW));
            var y0 = Mathf.Max(0, Mathf.FloorToInt(cy - halfH));
            var y1 = Mathf.Min(Height - 1, Mathf.CeilToInt(cy + halfH));
            for (var py = y0; py <= y1; py++)
            {
                var ny = Mathf.Abs(py - cy) / Mathf.Max(1f, halfH);
                var row = py * Width;
                for (var px = x0; px <= x1; px++)
                {
                    var nx = Mathf.Abs(px - cx) / Mathf.Max(1f, halfW);
                    if (nx + ny <= 1f)
                    {
                        pixels[row + px] = c;
                    }
                }
            }
        }

        private static void DrawHalftonePattern(
            Color32[] pixels,
            int x,
            int y,
            int w,
            int h,
            Color dotColor,
            int spacing,
            float radius
        )
        {
            for (var py = y + spacing / 2; py < y + h; py += spacing)
            {
                var offset = ((py / spacing) % 2 == 0) ? 0 : spacing / 2;
                for (var px = x + offset + spacing / 2; px < x + w; px += spacing)
                {
                    DrawFilledCircle(pixels, px, py, radius, dotColor);
                }
            }
        }

        private static void DrawDiagonalCrosshatch(
            Color32[] pixels,
            int x,
            int y,
            int w,
            int h,
            Color lineColor,
            int spacing
        )
        {
            Color32 c = lineColor;
            for (var py = y; py < y + h; py++)
            {
                var row = py * Width;
                for (var px = x; px < x + w; px++)
                {
                    if ((px + py) % spacing < 2 || Mathf.Abs(px - py) % spacing < 1)
                    {
                        pixels[row + px] = c;
                    }
                }
            }
        }
    }
}
