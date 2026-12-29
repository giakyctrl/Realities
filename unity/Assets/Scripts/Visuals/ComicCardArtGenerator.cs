using System.Collections.Generic;
using Realities.Core.Cards;
using Realities.Core.Duel;
using UnityEngine;
#if UNITY_6000_5_OR_NEWER
using Unity.Scripting.LifecycleManagement;
#endif

namespace Realities.Unity.Visuals
{
#if UNITY_6000_5_OR_NEWER
    [AutoStaticsCleanup]
#endif
    public static partial class ComicCardArtGenerator
    {
        private const int Width = 512;
        private const int Height = 716;

        private static Texture2D _cardBack = null;
        private static readonly Dictionary<string, Texture2D> FrontCache =
            new Dictionary<string, Texture2D>();

        public static Texture2D GetBackTexture()
        {
            if (_cardBack != null)
            {
                return _cardBack;
            }

            var loaded = BonelliMaterialFactory.LoadStreamingTexture(
                "CardArt/card_back.png",
                false,
                true
            );
            if (loaded != null)
            {
                _cardBack = loaded;
                return _cardBack;
            }

            var tex = CreateTexture();
            var pixels = new Color32[Width * Height];
            var bg = new Color(0.08f, 0.10f, 0.18f);
            var ink = new Color(0.03f, 0.03f, 0.05f);
            var gold = new Color(0.88f, 0.70f, 0.30f);
            var cream = new Color(0.95f, 0.91f, 0.81f);

            FillRect(pixels, 0, 0, Width, Height, bg);
            DrawDiagonalCrosshatch(
                pixels,
                22,
                22,
                Width - 44,
                Height - 44,
                new Color(0.14f, 0.17f, 0.28f),
                20
            );
            DrawBorder(pixels, 0, 0, Width, Height, 14, ink);
            DrawBorder(pixels, 18, 18, Width - 36, Height - 36, 7, gold);
            DrawBorder(pixels, 32, 32, Width - 64, Height - 64, 4, cream);

            var cx = Width * 0.5f;
            var cy = Height * 0.5f;
            DrawFilledCircle(pixels, cx, cy, 130f, gold);
            DrawFilledCircle(pixels, cx, cy, 118f, ink);
            DrawFilledCircle(pixels, cx, cy, 102f, new Color(0.14f, 0.20f, 0.36f));
            DrawDiamond(pixels, cx, cy, 80f, 112f, gold);
            DrawDiamond(pixels, cx, cy, 54f, 76f, cream);
            DrawDiamond(pixels, cx, cy, 28f, 40f, new Color(0.86f, 0.28f, 0.22f));

            tex.SetPixels32(pixels);
            tex.Apply(true, false);
            _cardBack = tex;
            return _cardBack;
        }

        public static Texture2D GetFrontTexture(CardDefinition card, int requiredCrystals = -1)
        {
            var cost =
                requiredCrystals >= 0
                    ? requiredCrystals
                    : DuelRules.SpeedDuel.GetRequiredTributes(card);
            var cacheKey = card.Id + "_" + cost;
            if (FrontCache.TryGetValue(cacheKey, out var existing) && existing != null)
            {
                return existing;
            }

            var tex = CreateTexture();
            var pixels = new Color32[Width * Height];
            var paper = BonelliMaterialFactory.ComicPaperCream;
            var ink = new Color(0.05f, 0.05f, 0.07f);
            var gold = new Color(0.88f, 0.70f, 0.30f);
            var accent = BonelliMaterialFactory.GetUniverseColor(card.UniverseId);
            var softBg = Color.Lerp(accent, new Color(0.95f, 0.92f, 0.86f), 0.65f);
            var darkAccent = Color.Lerp(accent, ink, 0.52f);

            // Outer Bonelli parchment card frame with double metallic ink trim.
            FillRect(pixels, 0, 0, Width, Height, paper);
            DrawBorder(pixels, 0, 0, Width, Height, 14, ink);
            DrawBorder(
                pixels,
                14,
                14,
                Width - 28,
                Height - 28,
                6,
                card.IsTransformForm ? new Color(0.20f, 0.86f, 0.54f) : accent
            );
            DrawBorder(pixels, 22, 22, Width - 44, Height - 44, 3, gold);

            // Top title header banner (leaves crisp space on right for Cost Crystal medallion).
            FillRect(pixels, 28, Height - 98, Width - 56, 68, accent);
            DrawBorder(pixels, 28, Height - 98, Width - 56, 68, 5, ink);
            // Subtle darker shade stripe across bottom of title banner.
            FillRect(pixels, 33, Height - 93, Width - 66, 10, darkAccent);

            // Art illustration window (x: 28, y: 214, w: 456, h: 392).
            var artX = 28;
            var artY = 214;
            var artW = Width - 56;
            var artH = 392;
            FillRect(pixels, artX, artY, artW, artH, softBg);

            var artTex = BonelliMaterialFactory.LoadStreamingTexture(
                "CardArt/" + card.Id + ".png",
                false,
                false
            );
            if (artTex != null)
            {
                BlitBilinear(artTex, pixels, artX, artY, artW, artH);
                Object.Destroy(artTex);
            }
            else
            {
                DrawHalftonePattern(
                    pixels,
                    artX + 6,
                    artY + 6,
                    artW - 12,
                    artH - 12,
                    Color.Lerp(accent, Color.white, 0.28f),
                    24,
                    5.5f
                );
                DrawFallbackCrest(
                    pixels,
                    artX + artW * 0.5f,
                    artY + artH * 0.5f,
                    accent,
                    darkAccent,
                    ink
                );
            }

            DrawBorder(pixels, artX, artY, artW, artH, 6, ink);

            // Subtle corner brass pins on the illustration frame.
            DrawFilledCircle(pixels, artX + 12, artY + 12, 5.5f, gold);
            DrawFilledCircle(pixels, artX + artW - 12, artY + 12, 5.5f, gold);
            DrawFilledCircle(pixels, artX + 12, artY + artH - 12, 5.5f, gold);
            DrawFilledCircle(pixels, artX + artW - 12, artY + artH - 12, 5.5f, gold);

            // Bottom parchment description panel + crisp halftone texture.
            FillRect(pixels, 28, 28, Width - 56, 174, new Color(0.97f, 0.94f, 0.88f));
            DrawHalftonePattern(
                pixels,
                34,
                34,
                Width - 68,
                162,
                new Color(0.86f, 0.80f, 0.68f),
                22,
                2.0f
            );
            DrawBorder(pixels, 28, 28, Width - 56, 174, 5, ink);

            // Thin universe accent ribbon separating art from rules/stats box.
            FillRect(pixels, 32, 188, Width - 64, 10, darkAccent);

            if (card.CardType == CardType.Character)
            {
                // ATK (crimson) and DEF (steel blue) comic corner shields.
                FillRect(pixels, 42, 42, 198, 56, new Color(0.76f, 0.20f, 0.16f));
                DrawBorder(pixels, 42, 42, 198, 56, 4, ink);
                DrawBorder(pixels, 46, 46, 190, 48, 2, new Color(0.96f, 0.72f, 0.42f));

                FillRect(pixels, Width - 240, 42, 198, 56, new Color(0.16f, 0.34f, 0.60f));
                DrawBorder(pixels, Width - 240, 42, 198, 56, 4, ink);
                DrawBorder(pixels, Width - 236, 46, 190, 48, 2, new Color(0.68f, 0.84f, 0.98f));

                // Small prismatic ring indicator pill on characters with transform options.
                if (card.TransformOptionIds.Count > 0)
                {
                    FillRect(
                        pixels,
                        Width * 0.5f - 78,
                        128,
                        156,
                        36,
                        new Color(0.08f, 0.36f, 0.24f)
                    );
                    DrawBorder(pixels, Width * 0.5f - 78, 128, 156, 36, 3, ink);
                    DrawBorder(
                        pixels,
                        Width * 0.5f - 75,
                        131,
                        150,
                        30,
                        2,
                        new Color(0.32f, 0.95f, 0.58f)
                    );
                }
            }
            else
            {
                FillRect(pixels, 88, 44, Width - 176, 50, darkAccent);
                DrawBorder(pixels, 88, 44, Width - 176, 50, 4, ink);
                DrawBorder(pixels, 92, 48, Width - 168, 42, 2, gold);
            }

            // Inscryption-inspired Cost Medallion in TOP-RIGHT corner (Cristalli di Realtà — NOT blood!).
            DrawCostMedallion(pixels, card, cost, ink, gold);

            tex.SetPixels32(pixels);
            tex.Apply(true, false);
            FrontCache[cacheKey] = tex;
            return tex;
        }

        private static void DrawCostMedallion(
            Color32[] pixels,
            CardDefinition card,
            int cost,
            Color ink,
            Color gold
        )
        {
            var medY = Height - 64f;
            if (card.CardType != CardType.Character)
            {
                var cx = Width - 64f;
                DrawFilledCircle(pixels, cx, medY, 34f, ink);
                DrawFilledCircle(pixels, cx, medY, 29f, new Color(0.28f, 0.14f, 0.42f));
                DrawDiamond(pixels, cx, medY, 15f, 22f, new Color(0.86f, 0.58f, 1.0f));
                DrawDiamond(pixels, cx, medY, 8f, 12f, Color.white);
                return;
            }

            if (card.IsTransformForm)
            {
                var cx = Width - 64f;
                DrawFilledCircle(pixels, cx, medY, 35f, ink);
                DrawFilledCircle(pixels, cx, medY, 30f, new Color(0.06f, 0.34f, 0.22f));
                DrawFilledCircle(pixels, cx, medY, 22f, new Color(0.32f, 0.96f, 0.58f));
                DrawFilledCircle(pixels, cx, medY, 14f, new Color(0.06f, 0.34f, 0.22f));
                DrawDiamond(pixels, cx, medY, 8f, 11f, new Color(1.0f, 0.96f, 0.72f));
                return;
            }

            if (cost <= 0)
            {
                // Hollow silver crystal outline -> Base card (0 Cristalli required).
                var cx = Width - 64f;
                DrawFilledCircle(pixels, cx, medY, 30f, ink);
                DrawFilledCircle(pixels, cx, medY, 25f, new Color(0.18f, 0.20f, 0.24f));
                DrawDiamond(pixels, cx, medY, 13f, 19f, new Color(0.76f, 0.80f, 0.86f));
                DrawDiamond(pixels, cx, medY, 8f, 13f, new Color(0.18f, 0.20f, 0.24f));
            }
            else if (cost == 1)
            {
                // Single glowing emerald-gold Reality Crystal (offer 1 ally).
                var cx = Width - 64f;
                DrawFilledCircle(pixels, cx, medY, 34f, ink);
                DrawFilledCircle(pixels, cx, medY, 29f, new Color(0.10f, 0.14f, 0.20f));
                DrawDiamond(pixels, cx, medY, 16f, 24f, gold);
                DrawDiamond(pixels, cx, medY, 11f, 18f, new Color(0.28f, 0.94f, 0.62f));
                DrawDiamond(pixels, cx - 2f, medY + 5f, 4f, 7f, Color.white);
            }
            else
            {
                // Two glowing crimson-gold Reality Crystals (offer 2 allies).
                var pillX = Width - 122;
                var pillY = Height - 98;
                FillRect(pixels, pillX, pillY, 96, 68, ink);
                FillRect(pixels, pillX + 4, pillY + 4, 88, 60, new Color(0.16f, 0.10f, 0.12f));
                DrawBorder(pixels, pillX + 4, pillY + 4, 88, 60, 2, gold);

                float[] offsets = { -19f, 19f };
                for (var i = 0; i < offsets.Length; i++)
                {
                    var cx = Width - 74f + offsets[i];
                    DrawDiamond(pixels, cx, medY, 15f, 23f, gold);
                    DrawDiamond(pixels, cx, medY, 10f, 17f, new Color(0.96f, 0.30f, 0.24f));
                    DrawDiamond(pixels, cx - 2f, medY + 5f, 3.5f, 6f, Color.white);
                }
            }
        }

        private static void BlitBilinear(
            Texture2D src,
            Color32[] dst,
            int dstX,
            int dstY,
            int dstW,
            int dstH
        )
        {
            var sw = src.width;
            var sh = src.height;
            var srcPixels = src.GetPixels32();

            for (var y = 0; y < dstH; y++)
            {
                var v = (y / (float)Mathf.Max(1, dstH - 1)) * (sh - 1);
                var y0 = Mathf.FloorToInt(v);
                var y1 = Mathf.Min(sh - 1, y0 + 1);
                var fy = v - y0;

                for (var x = 0; x < dstW; x++)
                {
                    var u = (x / (float)Mathf.Max(1, dstW - 1)) * (sw - 1);
                    var x0 = Mathf.FloorToInt(u);
                    var x1 = Mathf.Min(sw - 1, x0 + 1);
                    var fx = u - x0;

                    var c00 = srcPixels[y0 * sw + x0];
                    var c10 = srcPixels[y0 * sw + x1];
                    var c01 = srcPixels[y1 * sw + x0];
                    var c11 = srcPixels[y1 * sw + x1];

                    var r = Mathf.Lerp(
                        Mathf.Lerp(c00.r, c10.r, fx),
                        Mathf.Lerp(c01.r, c11.r, fx),
                        fy
                    );
                    var g = Mathf.Lerp(
                        Mathf.Lerp(c00.g, c10.g, fx),
                        Mathf.Lerp(c01.g, c11.g, fx),
                        fy
                    );
                    var b = Mathf.Lerp(
                        Mathf.Lerp(c00.b, c10.b, fx),
                        Mathf.Lerp(c01.b, c11.b, fx),
                        fy
                    );

                    dst[(dstY + y) * Width + (dstX + x)] = new Color32(
                        (byte)Mathf.Clamp(Mathf.RoundToInt(r), 0, 255),
                        (byte)Mathf.Clamp(Mathf.RoundToInt(g), 0, 255),
                        (byte)Mathf.Clamp(Mathf.RoundToInt(b), 0, 255),
                        255
                    );
                }
            }
        }

        private static void DrawFallbackCrest(
            Color32[] pixels,
            float cx,
            float cy,
            Color accent,
            Color darkAccent,
            Color ink
        )
        {
            DrawFilledCircle(pixels, cx, cy, 118f, ink);
            DrawFilledCircle(pixels, cx, cy, 108f, darkAccent);
            DrawDiamond(pixels, cx, cy, 74f, 96f, accent);
            DrawDiamond(pixels, cx, cy, 42f, 56f, Color.white);
        }

        private static Texture2D CreateTexture()
        {
            var tex = new Texture2D(Width, Height, TextureFormat.RGBA32, true);
            tex.filterMode = FilterMode.Trilinear;
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.anisoLevel = 4;
            return tex;
        }

        private static void FillRect(
            Color32[] pixels,
            float x,
            float y,
            float w,
            float h,
            Color color
        )
        {
            var c32 = (Color32)color;
            var xMin = Mathf.Max(0, Mathf.FloorToInt(x));
            var xMax = Mathf.Min(Width, Mathf.CeilToInt(x + w));
            var yMin = Mathf.Max(0, Mathf.FloorToInt(y));
            var yMax = Mathf.Min(Height, Mathf.CeilToInt(y + h));
            for (var py = yMin; py < yMax; py++)
            {
                var row = py * Width;
                for (var px = xMin; px < xMax; px++)
                {
                    pixels[row + px] = c32;
                }
            }
        }

        private static void DrawBorder(
            Color32[] pixels,
            float x,
            float y,
            float w,
            float h,
            float thickness,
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
            var c32 = (Color32)color;
            var r2 = radius * radius;
            var xMin = Mathf.Max(0, Mathf.FloorToInt(cx - radius));
            var xMax = Mathf.Min(Width - 1, Mathf.CeilToInt(cx + radius));
            var yMin = Mathf.Max(0, Mathf.FloorToInt(cy - radius));
            var yMax = Mathf.Min(Height - 1, Mathf.CeilToInt(cy + radius));
            for (var py = yMin; py <= yMax; py++)
            {
                var dy = py - cy;
                var row = py * Width;
                for (var px = xMin; px <= xMax; px++)
                {
                    var dx = px - cx;
                    if (dx * dx + dy * dy <= r2)
                    {
                        pixels[row + px] = c32;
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
            var c32 = (Color32)color;
            var xMin = Mathf.Max(0, Mathf.FloorToInt(cx - halfW));
            var xMax = Mathf.Min(Width - 1, Mathf.CeilToInt(cx + halfW));
            var yMin = Mathf.Max(0, Mathf.FloorToInt(cy - halfH));
            var yMax = Mathf.Min(Height - 1, Mathf.CeilToInt(cy + halfH));
            for (var py = yMin; py <= yMax; py++)
            {
                var ny = Mathf.Abs(py - cy) / Mathf.Max(0.001f, halfH);
                var row = py * Width;
                for (var px = xMin; px <= xMax; px++)
                {
                    var nx = Mathf.Abs(px - cx) / Mathf.Max(0.001f, halfW);
                    if (nx + ny <= 1f)
                    {
                        pixels[row + px] = c32;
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
            for (var py = y; py < y + h; py += spacing)
            {
                var offset = ((py / spacing) % 2 == 0) ? 0 : spacing / 2;
                for (var px = x + offset; px < x + w; px += spacing)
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
            Color color,
            int step
        )
        {
            var c32 = (Color32)color;
            for (var py = y; py < y + h; py++)
            {
                var row = py * Width;
                for (var px = x; px < x + w; px++)
                {
                    if ((px + py) % step == 0 || Mathf.Abs(px - py) % (step * 2) == 0)
                    {
                        pixels[row + px] = c32;
                    }
                }
            }
        }
    }
}
