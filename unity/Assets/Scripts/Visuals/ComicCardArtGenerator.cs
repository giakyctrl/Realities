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

        public static Color GetCardTypeColor(CardType cardType, string universeId)
        {
            switch (cardType)
            {
                case CardType.Hero:
                    return Color.Lerp(
                        BonelliMaterialFactory.GetUniverseColor(universeId),
                        new Color(0.24f, 0.56f, 0.92f),
                        0.28f
                    );
                case CardType.Villain:
                    return Color.Lerp(
                        BonelliMaterialFactory.GetUniverseColor(universeId),
                        new Color(0.68f, 0.14f, 0.22f),
                        0.52f
                    );
                case CardType.Spell:
                    return new Color(0.42f, 0.22f, 0.68f);
                case CardType.Trap:
                    return new Color(0.70f, 0.16f, 0.42f);
                case CardType.Field:
                    return new Color(0.14f, 0.54f, 0.42f);
                default:
                    return BonelliMaterialFactory.GetUniverseColor(universeId);
            }
        }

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
            var cacheKey =
                card.Id + "_" + card.CardType + "_" + cost + "_" + card.TributeValue + "_v2";
            if (FrontCache.TryGetValue(cacheKey, out var existing) && existing != null)
            {
                return existing;
            }

            var tex = CreateTexture();
            var pixels = new Color32[Width * Height];
            var paper = BonelliMaterialFactory.ComicPaperCream;
            var ink = new Color(0.05f, 0.05f, 0.07f);
            var gold = new Color(0.90f, 0.72f, 0.32f);
            var goldHi = new Color(1.0f, 0.91f, 0.62f);
            var universeAccent = BonelliMaterialFactory.GetUniverseColor(card.UniverseId);
            var typeAccent = GetCardTypeColor(card.CardType, card.UniverseId);
            var softBg = Color.Lerp(universeAccent, paper, 0.62f);
            var darkType = Color.Lerp(typeAccent, ink, 0.52f);
            var lightType = Color.Lerp(typeAccent, Color.white, 0.30f);

            // Outer parchment frame with CardType color border + Universe inner trim.
            FillRect(pixels, 0, 0, Width, Height, paper);
            ApplySoftEdgeVignette(pixels, 0.14f, new Color(0.56f, 0.44f, 0.30f));
            DrawBorder(pixels, 0, 0, Width, Height, 12, ink);
            DrawBorder(
                pixels,
                12,
                12,
                Width - 24,
                Height - 24,
                6,
                card.IsTransformForm ? new Color(0.20f, 0.90f, 0.56f) : typeAccent
            );
            DrawBorder(pixels, 18, 18, Width - 36, Height - 36, 3, universeAccent);
            DrawBorder(pixels, 21, 21, Width - 42, Height - 42, 2, gold);

            // 1. TOP HEADER (y: 632..690): Name Banner + Top-Right Type Badge
            FillRect(pixels, 24, 632, 328, 58, universeAccent);
            FillRect(pixels, 28, 680, 320, 6, Color.Lerp(universeAccent, Color.white, 0.34f));
            FillRect(pixels, 28, 636, 320, 8, Color.Lerp(universeAccent, ink, 0.52f));
            DrawBorder(pixels, 24, 632, 328, 58, 4, ink);

            FillRect(pixels, 358, 632, 130, 58, typeAccent);
            FillRect(pixels, 362, 680, 122, 6, lightType);
            FillRect(pixels, 362, 636, 122, 8, darkType);
            DrawBorder(pixels, 358, 632, 130, 58, 4, ink);
            DrawBorder(pixels, 362, 636, 122, 50, 2, goldHi);

            // 2. SUMMON COST BAR (y: 584..626) directly below Name/Type header
            FillRect(pixels, 24, 584, 464, 42, new Color(0.11f, 0.13f, 0.19f));
            DrawBorder(pixels, 24, 584, 464, 42, 4, ink);
            DrawBorder(pixels, 28, 588, 456, 34, 1, new Color(0.76f, 0.62f, 0.30f));
            DrawCostRow(pixels, card, cost, ink, gold, goldHi);

            // 3. CENTER ARTWORK WINDOW (x: 24, y: 264, w: 464, h: 314)
            var artX = 24;
            var artY = 264;
            var artW = 464;
            var artH = 314;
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
                    Color.Lerp(universeAccent, Color.white, 0.28f),
                    24,
                    5.5f
                );
                DrawFallbackCrest(
                    pixels,
                    artX + artW * 0.5f,
                    artY + artH * 0.5f,
                    universeAccent,
                    darkType,
                    ink
                );
            }

            DrawBorder(pixels, artX, artY, artW, artH, 5, ink);
            DrawBorder(pixels, artX + 5, artY + 5, artW - 10, artH - 10, 2, gold);
            DrawCornerRivet(pixels, artX + 13, artY + 13, ink, gold, goldHi);
            DrawCornerRivet(pixels, artX + artW - 13, artY + 13, ink, gold, goldHi);
            DrawCornerRivet(pixels, artX + 13, artY + artH - 13, ink, gold, goldHi);
            DrawCornerRivet(pixels, artX + artW - 13, artY + artH - 13, ink, gold, goldHi);

            // 4. DESCRIPTION FRAME (y: 90..258) with Race/Class/Weight sub-strip at top
            FillRect(pixels, 24, 90, 464, 168, new Color(0.97f, 0.94f, 0.87f));
            DrawHalftonePattern(pixels, 30, 96, 452, 122, new Color(0.86f, 0.79f, 0.67f), 20, 1.8f);
            // Sub-strip for Razza · Classe · Peso
            FillRect(
                pixels,
                28,
                220,
                456,
                34,
                card.IsUnit ? new Color(0.16f, 0.17f, 0.23f) : darkType
            );
            FillRect(pixels, 28, 220, 456, 3, gold);
            DrawBorder(pixels, 24, 90, 464, 168, 4, ink);
            DrawBorder(pixels, 28, 94, 456, 160, 2, gold);

            // 5. BOTTOM STATS BAR (y: 26..84): ATK . DEF shields for units
            if (card.IsUnit)
            {
                DrawStatShield(
                    pixels,
                    26,
                    26,
                    222,
                    58,
                    new Color(0.76f, 0.19f, 0.15f),
                    new Color(0.92f, 0.36f, 0.26f),
                    new Color(0.98f, 0.76f, 0.42f),
                    ink
                );
                DrawStatShield(
                    pixels,
                    264,
                    26,
                    222,
                    58,
                    new Color(0.15f, 0.33f, 0.60f),
                    new Color(0.28f, 0.50f, 0.82f),
                    new Color(0.72f, 0.88f, 1.0f),
                    ink
                );
            }
            else
            {
                DrawStatShield(pixels, 64, 28, 384, 54, darkType, typeAccent, goldHi, ink);
            }

            tex.SetPixels32(pixels);
            tex.Apply(true, false);
            FrontCache[cacheKey] = tex;
            return tex;
        }

        private static void DrawStatShield(
            Color32[] pixels,
            int x,
            int y,
            int w,
            int h,
            Color baseColor,
            Color hiColor,
            Color trimColor,
            Color ink
        )
        {
            FillRect(pixels, x, y, w, h, baseColor);
            FillRect(pixels, x + 4, y + h - 16, w - 8, 12, hiColor);
            DrawBorder(pixels, x, y, w, h, 4, ink);
            DrawBorder(pixels, x + 4, y + 4, w - 8, h - 8, 2, trimColor);
        }

        private static void DrawCornerRivet(
            Color32[] pixels,
            float cx,
            float cy,
            Color ink,
            Color gold,
            Color goldHi
        )
        {
            DrawFilledCircle(pixels, cx, cy, 6.8f, ink);
            DrawFilledCircle(pixels, cx, cy, 4.9f, gold);
            DrawFilledCircle(pixels, cx - 1.4f, cy + 1.4f, 1.9f, goldHi);
        }

        private static void DrawCostRow(
            Color32[] pixels,
            CardDefinition card,
            int cost,
            Color ink,
            Color gold,
            Color goldHi
        )
        {
            var cy = 605f;
            if (!card.IsUnit)
            {
                var gemColor = GetCardTypeColor(card.CardType, card.UniverseId);
                DrawFilledCircle(pixels, 456f, cy, 16f, ink);
                DrawDiamond(pixels, 456f, cy, 10f, 14f, goldHi);
                DrawDiamond(pixels, 456f, cy, 7f, 10f, gemColor);
                return;
            }

            if (card.IsTransformForm)
            {
                DrawFilledCircle(pixels, 456f, cy, 16f, ink);
                DrawFilledCircle(pixels, 456f, cy, 12f, new Color(0.24f, 0.96f, 0.60f));
                DrawDiamond(pixels, 456f, cy, 6f, 8f, ink);
                return;
            }

            if (cost <= 0)
            {
                DrawDiamond(pixels, 456f, cy, 11f, 15f, new Color(0.80f, 0.84f, 0.90f));
                DrawDiamond(pixels, 456f, cy, 6f, 9f, new Color(0.11f, 0.13f, 0.19f));
                return;
            }

            Color crystalColor;
            if (cost == 1)
            {
                crystalColor = new Color(0.24f, 0.96f, 0.64f);
            }
            else if (cost == 2)
            {
                crystalColor = new Color(0.98f, 0.82f, 0.24f);
            }
            else if (cost == 3)
            {
                crystalColor = new Color(1.0f, 0.44f, 0.18f);
            }
            else
            {
                crystalColor = new Color(0.98f, 0.22f, 0.24f);
            }

            var spacing = 36f;
            var rightEdge = 458f;
            for (var i = 0; i < cost; i++)
            {
                var cx = rightEdge - (cost - 1 - i) * spacing;
                DrawDiamond(pixels, cx, cy, 13f, 16f, ink);
                DrawDiamond(pixels, cx, cy, 11f, 14f, gold);
                DrawDiamond(pixels, cx, cy, 8f, 11f, crystalColor);
                DrawDiamond(pixels, cx - 1.5f, cy + 3f, 3f, 4.5f, Color.white);
            }

            if (card.TributeValue > 1)
            {
                DrawDiamond(pixels, 46f, cy, 8f, 10f, goldHi);
            }
        }

        private static void ApplySoftEdgeVignette(Color32[] pixels, float strength, Color tint)
        {
            var invW = 1f / Width;
            var invH = 1f / Height;
            for (var py = 0; py < Height; py++)
            {
                var ny = py * invH * 2f - 1f;
                var row = py * Width;
                for (var px = 0; px < Width; px++)
                {
                    var nx = px * invW * 2f - 1f;
                    var dist = Mathf.Sqrt(nx * nx + ny * ny);
                    var v = Mathf.Clamp01((dist - 0.72f) / 0.70f) * strength;
                    if (v <= 0.001f)
                    {
                        continue;
                    }

                    var c = pixels[row + px];
                    var r = Mathf.Lerp(c.r / 255f, tint.r, v);
                    var g = Mathf.Lerp(c.g / 255f, tint.g, v);
                    var b = Mathf.Lerp(c.b / 255f, tint.b, v);
                    pixels[row + px] = new Color32(
                        (byte)Mathf.Clamp(Mathf.RoundToInt(r * 255f), 0, 255),
                        (byte)Mathf.Clamp(Mathf.RoundToInt(g * 255f), 0, 255),
                        (byte)Mathf.Clamp(Mathf.RoundToInt(b * 255f), 0, 255),
                        255
                    );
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
            DrawFilledCircle(pixels, cx, cy, 108f, ink);
            DrawFilledCircle(pixels, cx, cy, 98f, darkAccent);
            DrawDiamond(pixels, cx, cy, 66f, 88f, accent);
            DrawDiamond(pixels, cx, cy, 38f, 50f, Color.white);
        }

        private static Texture2D CreateTexture()
        {
            var tex = new Texture2D(Width, Height, TextureFormat.RGBA32, true);
            tex.filterMode = FilterMode.Trilinear;
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.anisoLevel = 8;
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
