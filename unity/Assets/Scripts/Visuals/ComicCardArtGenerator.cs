using System.Collections.Generic;
using Realities.Core.Cards;
using Realities.Core.Duel;
using UnityEngine;
using Object = UnityEngine.Object;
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
        private const int TexWidth = 512;
        private const int TexHeight = 512;

        private static Texture2D _cardBack = null;
        private static Color32[] _workBuffer = null;
        private static Color32[] _potBuffer = null;
        private static readonly Dictionary<string, Texture2D> FrontCache =
            new Dictionary<string, Texture2D>();

        private static Color32[] GetWorkBuffer()
        {
            if (_workBuffer == null || _workBuffer.Length != Width * Height)
            {
                _workBuffer = new Color32[Width * Height];
            }

            return _workBuffer;
        }

        private static Color32[] GetPotBuffer()
        {
            if (_potBuffer == null || _potBuffer.Length != TexWidth * TexHeight)
            {
                _potBuffer = new Color32[TexWidth * TexHeight];
            }

            return _potBuffer;
        }

        public static Color GetCardTypeColor(CardType cardType, string universeId)
        {
            switch (cardType)
            {
                case CardType.Hero:
                    return Color.Lerp(
                        BonelliMaterialFactory.GetUniverseColor(universeId),
                        new Color(0.28f, 0.72f, 0.80f),
                        0.32f
                    );
                case CardType.Villain:
                    return Color.Lerp(
                        BonelliMaterialFactory.GetUniverseColor(universeId),
                        new Color(0.56f, 0.16f, 0.18f),
                        0.55f
                    );
                case CardType.Spell:
                    return new Color(0.46f, 0.28f, 0.68f);
                case CardType.Trap:
                    return new Color(0.62f, 0.22f, 0.36f);
                case CardType.Field:
                    return new Color(0.20f, 0.50f, 0.44f);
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
                true,
                true,
                4,
                true
            );
            if (loaded != null)
            {
                _cardBack = loaded;
                return _cardBack;
            }

            // Dark distressed woodcut Toy Pad fallback if card_back.png is missing.
            var tex = CreateTexture();
            var pixels = GetWorkBuffer();
            var bg = new Color(0.11f, 0.09f, 0.08f);
            var ink = new Color(0.02f, 0.02f, 0.02f);
            var bone = new Color(0.76f, 0.68f, 0.54f);
            var cyan = new Color(0.30f, 0.76f, 0.82f);
            var violet = new Color(0.58f, 0.36f, 0.84f);
            var amber = new Color(0.84f, 0.58f, 0.24f);

            FillRect(pixels, 0, 0, Width, Height, bg);
            DrawDiagonalCrosshatch(pixels, 20, 20, Width - 40, Height - 40, ink, 14);
            ApplyDistressedParchmentNoise(pixels, 901, 0.14f);
            DrawFrayedEdgeMask(pixels, 14, ink, 902);
            DrawBorder(pixels, 22, 22, Width - 44, Height - 44, 5, ink);
            DrawBorder(pixels, 30, 30, Width - 60, Height - 60, 2, bone);
            DrawLegoStudBorder(pixels, 42, 42, Width - 84, Height - 84, 28, ink, bone);

            var cx = Width * 0.5f;
            var cy = Height * 0.5f;
            DrawRing(pixels, cx, cy, 168f, 158f, bone);
            DrawRing(pixels, cx - 82f, cy, 48f, 41f, cyan);
            DrawRing(pixels, cx, cy, 56f, 48f, violet);
            DrawRing(pixels, cx + 82f, cy, 48f, 41f, amber);
            DrawTriangleOutline(pixels, cx - 72f, cy + 114f, 20f, 3f, cyan);
            DrawTriangleOutline(pixels, cx, cy + 136f, 20f, 3f, violet);
            DrawTriangleOutline(pixels, cx + 72f, cy + 114f, 20f, 3f, violet);
            DrawTriangleOutline(pixels, cx - 72f, cy - 114f, 20f, 3f, cyan);
            DrawTriangleOutline(pixels, cx + 72f, cy - 114f, 20f, 3f, amber);

            UploadPotTexture(tex, pixels);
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
                card.Id + "_" + card.CardType + "_" + cost + "_" + card.TributeValue + "_v3_vorton";
            if (FrontCache.TryGetValue(cacheKey, out var existing) && existing != null)
            {
                return existing;
            }

            var tex = CreateTexture();
            var pixels = GetWorkBuffer();
            var seed = ComputeDeterministicSeed(card.Id);
            var paper = new Color(0.76f, 0.67f, 0.52f);
            var paperLight = new Color(0.82f, 0.74f, 0.59f);
            var ink = new Color(0.06f, 0.045f, 0.035f);
            var bone = new Color(0.87f, 0.80f, 0.66f);
            var universeAccent = BonelliMaterialFactory.GetUniverseColor(card.UniverseId);
            var typeAccent = GetCardTypeColor(card.CardType, card.UniverseId);
            var frameTint = Color.Lerp(typeAccent, new Color(0.18f, 0.14f, 0.11f), 0.56f);
            var headerDark = Color.Lerp(universeAccent, new Color(0.09f, 0.08f, 0.09f), 0.64f);

            // Base heavily aged stained parchment with ink stains and frayed edges
            FillRect(pixels, 0, 0, Width, Height, paper);
            ApplyDistressedParchmentNoise(pixels, seed, 0.24f);
            ApplySoftEdgeVignette(pixels, 0.42f, new Color(0.14f, 0.09f, 0.06f));
            DrawInkStainBlotches(pixels, seed + 17, 16, new Color(0.09f, 0.06f, 0.04f));
            DrawFrayedEdgeMask(pixels, 10, ink, seed + 31);

            // Outer worn woodcut card frame + subtle LEGO stud border
            DrawBorder(pixels, 0, 0, Width, Height, 9, ink);
            DrawBorder(
                pixels,
                9,
                9,
                Width - 18,
                Height - 18,
                5,
                card.IsTransformForm ? new Color(0.28f, 0.84f, 0.76f) : frameTint
            );
            DrawBorder(pixels, 14, 14, Width - 28, Height - 28, 3, ink);
            DrawLegoStudBorder(
                pixels,
                19,
                19,
                Width - 38,
                Height - 38,
                22,
                ink,
                new Color(0.56f, 0.47f, 0.34f)
            );

            // 1. TOP HEADER (y: 632..690): Stained Name Banner + Dark Circular Attribute Symbol
            FillRect(pixels, 24, 632, 368, 58, headerDark);
            DrawDiagonalCrosshatch(pixels, 28, 636, 360, 50, ink, 16);
            DrawBorder(pixels, 24, 632, 368, 58, 4, ink);
            DrawBorder(pixels, 28, 636, 360, 50, 1, Color.Lerp(bone, universeAccent, 0.35f));

            // Dark circular attribute/type symbol on top-right (centered at 438, 661)
            DrawFilledCircle(pixels, 438f, 661f, 31f, ink);
            DrawFilledCircle(
                pixels,
                438f,
                661f,
                27f,
                Color.Lerp(typeAccent, new Color(0.08f, 0.06f, 0.06f), 0.50f)
            );
            DrawRing(pixels, 438f, 661f, 25f, 22f, bone);
            DrawRing(pixels, 438f, 661f, 18f, 16f, Color.Lerp(typeAccent, bone, 0.45f));

            // 2. SUMMON COST BAR (y: 584..626): Row of tiny etched LEGO stud icons
            FillRect(pixels, 24, 584, 464, 42, new Color(0.11f, 0.09f, 0.08f));
            DrawDiagonalCrosshatch(pixels, 28, 588, 456, 34, ink, 12);
            DrawBorder(pixels, 24, 584, 464, 42, 4, ink);
            DrawBorder(pixels, 28, 588, 456, 34, 1, new Color(0.56f, 0.48f, 0.35f));
            DrawLegoStudCostRow(pixels, card, cost, ink, bone, universeAccent);

            // 3. CENTER ARTWORK WINDOW (x: 24, y: 264, w: 464, h: 314)
            var artX = 24;
            var artY = 264;
            var artW = 464;
            var artH = 314;
            FillRect(pixels, artX, artY, artW, artH, new Color(0.20f, 0.16f, 0.12f));

            var artTex = BonelliMaterialFactory.LoadStreamingTexture(
                "CardArt/" + card.Id + ".png",
                false,
                false,
                false,
                0,
                false
            );
            if (artTex != null)
            {
                BlitBilinear(artTex, pixels, artX, artY, artW, artH);
                Object.Destroy(artTex);
            }
            else
            {
                DrawDiagonalCrosshatch(pixels, artX + 6, artY + 6, artW - 12, artH - 12, ink, 12);
                DrawFallbackCrest(
                    pixels,
                    artX + artW * 0.5f,
                    artY + artH * 0.5f,
                    universeAccent,
                    ink,
                    bone
                );
            }

            // Distressed ink-edge border inside artwork window + 4 triangular keystone corner motifs
            DrawBorder(pixels, artX, artY, artW, artH, 6, ink);
            DrawBorder(pixels, artX + 6, artY + 6, artW - 12, artH - 12, 2, bone);
            DrawKeystoneCorner(pixels, artX + 18, artY + 18, 12f, ink, universeAccent, bone);
            DrawKeystoneCorner(pixels, artX + artW - 18, artY + 18, 12f, ink, universeAccent, bone);
            DrawKeystoneCorner(pixels, artX + 18, artY + artH - 18, 12f, ink, universeAccent, bone);
            DrawKeystoneCorner(
                pixels,
                artX + artW - 18,
                artY + artH - 18,
                12f,
                ink,
                universeAccent,
                bone
            );

            // 4. DESCRIPTION FRAME (y: 90..258) with ink sub-strip for Razza · Classe · Peso
            FillRect(pixels, 24, 90, 464, 168, paperLight);
            DrawInkStainBlotches(
                pixels,
                seed + 53,
                8,
                new Color(0.24f, 0.17f, 0.11f),
                26,
                94,
                460,
                124
            );
            FillRect(
                pixels,
                28,
                220,
                456,
                34,
                card.IsUnit ? new Color(0.11f, 0.09f, 0.08f) : frameTint
            );
            FillRect(pixels, 28, 220, 456, 3, new Color(0.58f, 0.49f, 0.35f));
            DrawBorder(pixels, 24, 90, 464, 168, 4, ink);
            DrawBorder(pixels, 28, 94, 456, 160, 2, new Color(0.42f, 0.34f, 0.24f));

            // 5. BOTTOM HAND-ETCHED STATS PLAQUE (y: 26..84)
            FillRect(pixels, 24, 26, 464, 58, new Color(0.09f, 0.075f, 0.065f));
            DrawDiagonalCrosshatch(pixels, 28, 30, 456, 50, ink, 10);
            DrawBorder(pixels, 24, 26, 464, 58, 4, ink);
            DrawBorder(pixels, 28, 30, 456, 50, 2, new Color(0.60f, 0.50f, 0.36f));
            if (card.IsUnit)
            {
                // Etched divider line & side triangular keystone ticks for ATK / DEF
                FillRect(pixels, 254, 34, 4, 42, new Color(0.68f, 0.58f, 0.42f));
                DrawTriangleOutline(pixels, 42f, 55f, 9f, 2f, new Color(0.76f, 0.64f, 0.44f));
                DrawTriangleOutline(pixels, 470f, 55f, 9f, 2f, new Color(0.76f, 0.64f, 0.44f));
            }
            else
            {
                DrawTriangleOutline(pixels, 54f, 55f, 10f, 2f, universeAccent);
                DrawTriangleOutline(pixels, 458f, 55f, 10f, 2f, universeAccent);
            }

            UploadPotTexture(tex, pixels);
            FrontCache[cacheKey] = tex;
            return tex;
        }

        private static void DrawLegoStudCostRow(
            Color32[] pixels,
            CardDefinition card,
            int cost,
            Color ink,
            Color bone,
            Color accent
        )
        {
            var cy = 605f;
            if (!card.IsUnit)
            {
                DrawLegoStudIcon(pixels, 454f, cy, 13f, ink, accent, bone, false);
                return;
            }

            if (card.IsTransformForm)
            {
                DrawLegoStudIcon(
                    pixels,
                    454f,
                    cy,
                    13f,
                    ink,
                    new Color(0.30f, 0.88f, 0.82f),
                    bone,
                    false
                );
                return;
            }

            if (cost <= 0)
            {
                DrawLegoStudIcon(
                    pixels,
                    454f,
                    cy,
                    11f,
                    ink,
                    new Color(0.24f, 0.21f, 0.18f),
                    bone,
                    true
                );
                return;
            }

            Color studColor;
            if (cost == 1)
            {
                studColor = new Color(0.30f, 0.82f, 0.88f); // pale cyan
            }
            else if (cost == 2)
            {
                studColor = new Color(0.90f, 0.66f, 0.24f); // amber
            }
            else if (cost == 3)
            {
                studColor = new Color(0.68f, 0.38f, 0.94f); // violet
            }
            else
            {
                studColor = new Color(0.84f, 0.28f, 0.24f); // cursed crimson
            }

            var spacing = 34f;
            var rightEdge = 456f;
            for (var i = 0; i < cost; i++)
            {
                var cx = rightEdge - (cost - 1 - i) * spacing;
                DrawLegoStudIcon(pixels, cx, cy, 12.5f, ink, studColor, bone, false);
            }

            if (card.TributeValue > 1)
            {
                DrawLegoStudIcon(pixels, 46f, cy, 10f, ink, bone, studColor, false);
                DrawRing(pixels, 46f, cy, 14f, 12f, bone);
            }
        }

        private static void DrawLegoStudIcon(
            Color32[] pixels,
            float cx,
            float cy,
            float r,
            Color ink,
            Color fill,
            Color rim,
            bool hollow
        )
        {
            DrawFilledCircle(pixels, cx, cy, r + 2.2f, ink);
            DrawFilledCircle(pixels, cx, cy, r, hollow ? new Color(0.11f, 0.09f, 0.08f) : fill);
            DrawRing(pixels, cx, cy, r, r - 2.2f, rim);
            if (!hollow)
            {
                DrawRing(pixels, cx, cy, r * 0.56f, r * 0.40f, ink);
                DrawFilledCircle(pixels, cx - r * 0.22f, cy + r * 0.22f, r * 0.16f, rim);
            }
        }

        private static void DrawLegoStudBorder(
            Color32[] pixels,
            int x,
            int y,
            int w,
            int h,
            int step,
            Color ink,
            Color rim
        )
        {
            for (var sx = x + step; sx <= x + w - step; sx += step)
            {
                DrawRing(pixels, sx, y, 4.4f, 2.8f, ink);
                DrawRing(pixels, sx, y, 3.2f, 2.0f, rim);
                DrawRing(pixels, sx, y + h, 4.4f, 2.8f, ink);
                DrawRing(pixels, sx, y + h, 3.2f, 2.0f, rim);
            }

            for (var sy = y + step; sy <= y + h - step; sy += step)
            {
                DrawRing(pixels, x, sy, 4.4f, 2.8f, ink);
                DrawRing(pixels, x, sy, 3.2f, 2.0f, rim);
                DrawRing(pixels, x + w, sy, 4.4f, 2.8f, ink);
                DrawRing(pixels, x + w, sy, 3.2f, 2.0f, rim);
            }
        }

        private static void DrawKeystoneCorner(
            Color32[] pixels,
            float cx,
            float cy,
            float radius,
            Color ink,
            Color accent,
            Color bone
        )
        {
            DrawFilledCircle(pixels, cx, cy, radius + 2f, ink);
            DrawTriangleOutline(pixels, cx, cy, radius, 2.4f, accent);
            DrawTriangleOutline(pixels, cx, cy, radius * 0.52f, 1.5f, bone);
        }

        private static void ApplyDistressedParchmentNoise(
            Color32[] pixels,
            int seed,
            float strength
        )
        {
            var invW = 1f / Width;
            var invH = 1f / Height;
            for (var py = 0; py < Height; py++)
            {
                var row = py * Width;
                var ny = py * invH;
                for (var px = 0; px < Width; px++)
                {
                    var nx = px * invW;
                    var n1 = Mathf.PerlinNoise(nx * 6.5f + seed * 0.13f, ny * 8.5f + seed * 0.19f);
                    var n2 = Mathf.PerlinNoise(nx * 24f + seed * 0.31f, ny * 30f + seed * 0.27f);
                    var delta = ((n1 * 0.68f + n2 * 0.32f) - 0.5f) * strength;
                    var c = pixels[row + px];
                    var r = Mathf.Clamp01(c.r / 255f + delta);
                    var g = Mathf.Clamp01(c.g / 255f + delta * 0.92f);
                    var b = Mathf.Clamp01(c.b / 255f + delta * 0.78f);
                    pixels[row + px] = new Color32(
                        (byte)Mathf.Clamp(Mathf.RoundToInt(r * 255f), 0, 255),
                        (byte)Mathf.Clamp(Mathf.RoundToInt(g * 255f), 0, 255),
                        (byte)Mathf.Clamp(Mathf.RoundToInt(b * 255f), 0, 255),
                        255
                    );
                }
            }
        }

        private static void DrawInkStainBlotches(
            Color32[] pixels,
            int seed,
            int count,
            Color tint,
            int minX = 10,
            int minY = 10,
            int maxX = Width - 10,
            int maxY = Height - 10
        )
        {
            var prev = Random.state;
            Random.InitState(seed);
            for (var i = 0; i < count; i++)
            {
                var cx = Random.Range(minX, maxX);
                var cy = Random.Range(minY, maxY);
                var rad = Random.Range(3f, 22f);
                var alpha = Random.Range(0.08f, 0.28f);
                var r2 = rad * rad;
                var x0 = Mathf.Max(minX, Mathf.FloorToInt(cx - rad));
                var x1 = Mathf.Min(maxX - 1, Mathf.CeilToInt(cx + rad));
                var y0 = Mathf.Max(minY, Mathf.FloorToInt(cy - rad));
                var y1 = Mathf.Min(maxY - 1, Mathf.CeilToInt(cy + rad));
                for (var py = y0; py <= y1; py++)
                {
                    var dy = py - cy;
                    var row = py * Width;
                    for (var px = x0; px <= x1; px++)
                    {
                        var dx = px - cx;
                        var d2 = dx * dx + dy * dy;
                        if (d2 <= r2)
                        {
                            var falloff = (1f - Mathf.Sqrt(d2) / rad) * alpha;
                            var c = pixels[row + px];
                            pixels[row + px] = new Color32(
                                (byte)
                                    Mathf.Clamp(
                                        Mathf.RoundToInt(
                                            Mathf.Lerp(c.r / 255f, tint.r, falloff) * 255f
                                        ),
                                        0,
                                        255
                                    ),
                                (byte)
                                    Mathf.Clamp(
                                        Mathf.RoundToInt(
                                            Mathf.Lerp(c.g / 255f, tint.g, falloff) * 255f
                                        ),
                                        0,
                                        255
                                    ),
                                (byte)
                                    Mathf.Clamp(
                                        Mathf.RoundToInt(
                                            Mathf.Lerp(c.b / 255f, tint.b, falloff) * 255f
                                        ),
                                        0,
                                        255
                                    ),
                                255
                            );
                        }
                    }
                }
            }

            Random.state = prev;
        }

        private static void DrawFrayedEdgeMask(Color32[] pixels, int maxDepth, Color ink, int seed)
        {
            var prev = Random.state;
            Random.InitState(seed);
            var c32 = (Color32)ink;
            for (var x = 0; x < Width; x += 6)
            {
                var dBot = Random.Range(2, maxDepth);
                var dTop = Random.Range(2, maxDepth);
                FillRect(pixels, x, 0, 5, dBot, c32);
                FillRect(pixels, x, Height - dTop, 5, dTop, c32);
            }

            for (var y = 0; y < Height; y += 6)
            {
                var dL = Random.Range(2, maxDepth);
                var dR = Random.Range(2, maxDepth);
                FillRect(pixels, 0, y, dL, 5, c32);
                FillRect(pixels, Width - dR, y, dR, 5, c32);
            }

            Random.state = prev;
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
                    var v = Mathf.Clamp01((dist - 0.56f) / 0.80f) * strength;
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
            var invDstW = 1f / Mathf.Max(1, dstW - 1);
            var invDstH = 1f / Mathf.Max(1, dstH - 1);

            if (src.format == TextureFormat.RGBA32)
            {
                var raw = src.GetRawTextureData<Color32>();
                for (var y = 0; y < dstH; y++)
                {
                    var v = (y * invDstH) * (sh - 1);
                    var y0 = Mathf.FloorToInt(v);
                    var y1 = Mathf.Min(sh - 1, y0 + 1);
                    var fy = v - y0;
                    var row0 = y0 * sw;
                    var row1 = y1 * sw;
                    var dstRow = (dstY + y) * Width + dstX;

                    for (var x = 0; x < dstW; x++)
                    {
                        var u = (x * invDstW) * (sw - 1);
                        var x0 = Mathf.FloorToInt(u);
                        var x1 = Mathf.Min(sw - 1, x0 + 1);
                        var fx = u - x0;

                        dst[dstRow + x] = BilinearColor32(
                            raw[row0 + x0],
                            raw[row0 + x1],
                            raw[row1 + x0],
                            raw[row1 + x1],
                            fx,
                            fy
                        );
                    }
                }

                return;
            }

            if (src.format == TextureFormat.RGB24)
            {
                var raw = src.GetRawTextureData<byte>();
                for (var y = 0; y < dstH; y++)
                {
                    var v = (y * invDstH) * (sh - 1);
                    var y0 = Mathf.FloorToInt(v);
                    var y1 = Mathf.Min(sh - 1, y0 + 1);
                    var fy = v - y0;
                    var row0 = y0 * sw;
                    var row1 = y1 * sw;
                    var dstRow = (dstY + y) * Width + dstX;

                    for (var x = 0; x < dstW; x++)
                    {
                        var u = (x * invDstW) * (sw - 1);
                        var x0 = Mathf.FloorToInt(u);
                        var x1 = Mathf.Min(sw - 1, x0 + 1);
                        var fx = u - x0;

                        var i00 = (row0 + x0) * 3;
                        var i10 = (row0 + x1) * 3;
                        var i01 = (row1 + x0) * 3;
                        var i11 = (row1 + x1) * 3;

                        var r = Mathf.Lerp(
                            Mathf.Lerp(raw[i00], raw[i10], fx),
                            Mathf.Lerp(raw[i01], raw[i11], fx),
                            fy
                        );
                        var g = Mathf.Lerp(
                            Mathf.Lerp(raw[i00 + 1], raw[i10 + 1], fx),
                            Mathf.Lerp(raw[i01 + 1], raw[i11 + 1], fx),
                            fy
                        );
                        var b = Mathf.Lerp(
                            Mathf.Lerp(raw[i00 + 2], raw[i10 + 2], fx),
                            Mathf.Lerp(raw[i01 + 2], raw[i11 + 2], fx),
                            fy
                        );

                        dst[dstRow + x] = new Color32(
                            (byte)Mathf.Clamp(Mathf.RoundToInt(r), 0, 255),
                            (byte)Mathf.Clamp(Mathf.RoundToInt(g), 0, 255),
                            (byte)Mathf.Clamp(Mathf.RoundToInt(b), 0, 255),
                            255
                        );
                    }
                }

                return;
            }

            var srcPixels = src.GetPixels32();
            for (var y = 0; y < dstH; y++)
            {
                var v = (y * invDstH) * (sh - 1);
                var y0 = Mathf.FloorToInt(v);
                var y1 = Mathf.Min(sh - 1, y0 + 1);
                var fy = v - y0;
                var row0 = y0 * sw;
                var row1 = y1 * sw;
                var dstRow = (dstY + y) * Width + dstX;

                for (var x = 0; x < dstW; x++)
                {
                    var u = (x * invDstW) * (sw - 1);
                    var x0 = Mathf.FloorToInt(u);
                    var x1 = Mathf.Min(sw - 1, x0 + 1);
                    var fx = u - x0;

                    dst[dstRow + x] = BilinearColor32(
                        srcPixels[row0 + x0],
                        srcPixels[row0 + x1],
                        srcPixels[row1 + x0],
                        srcPixels[row1 + x1],
                        fx,
                        fy
                    );
                }
            }
        }

        private static Color32 BilinearColor32(
            Color32 c00,
            Color32 c10,
            Color32 c01,
            Color32 c11,
            float fx,
            float fy
        )
        {
            var r = Mathf.Lerp(Mathf.Lerp(c00.r, c10.r, fx), Mathf.Lerp(c01.r, c11.r, fx), fy);
            var g = Mathf.Lerp(Mathf.Lerp(c00.g, c10.g, fx), Mathf.Lerp(c01.g, c11.g, fx), fy);
            var b = Mathf.Lerp(Mathf.Lerp(c00.b, c10.b, fx), Mathf.Lerp(c01.b, c11.b, fx), fy);

            return new Color32(
                (byte)Mathf.Clamp(Mathf.RoundToInt(r), 0, 255),
                (byte)Mathf.Clamp(Mathf.RoundToInt(g), 0, 255),
                (byte)Mathf.Clamp(Mathf.RoundToInt(b), 0, 255),
                255
            );
        }

        private static void UploadPotTexture(Texture2D tex, Color32[] layoutPixels)
        {
            var pot = GetPotBuffer();
            var invDstH = 1f / (TexHeight - 1);
            for (var y = 0; y < TexHeight; y++)
            {
                var v = (y * invDstH) * (Height - 1);
                var y0 = Mathf.FloorToInt(v);
                var y1 = Mathf.Min(Height - 1, y0 + 1);
                var fy = v - y0;
                var row0 = y0 * Width;
                var row1 = y1 * Width;
                var dstRow = y * TexWidth;

                for (var x = 0; x < TexWidth; x++)
                {
                    var c0 = layoutPixels[row0 + x];
                    var c1 = layoutPixels[row1 + x];
                    pot[dstRow + x] = new Color32(
                        (byte)Mathf.Clamp(Mathf.RoundToInt(Mathf.Lerp(c0.r, c1.r, fy)), 0, 255),
                        (byte)Mathf.Clamp(Mathf.RoundToInt(Mathf.Lerp(c0.g, c1.g, fy)), 0, 255),
                        (byte)Mathf.Clamp(Mathf.RoundToInt(Mathf.Lerp(c0.b, c1.b, fy)), 0, 255),
                        255
                    );
                }
            }

            tex.SetPixels32(pot);
            tex.Apply(true, false);
            tex.Compress(false);
            tex.Apply(false, true);
        }

        private static void DrawFallbackCrest(
            Color32[] pixels,
            float cx,
            float cy,
            Color accent,
            Color ink,
            Color bone
        )
        {
            DrawRing(pixels, cx, cy, 108f, 96f, bone);
            DrawRing(pixels, cx, cy, 82f, 74f, accent);
            DrawTriangleOutline(pixels, cx, cy, 62f, 4f, ink);
            DrawTriangleOutline(pixels, cx, cy, 56f, 2f, bone);
        }

        private static int ComputeDeterministicSeed(string text)
        {
            var h = 23;
            if (!string.IsNullOrEmpty(text))
            {
                for (var i = 0; i < text.Length; i++)
                {
                    h = h * 31 + text[i];
                }
            }

            return Mathf.Abs(h);
        }

        private static Texture2D CreateTexture()
        {
            var tex = new Texture2D(TexWidth, TexHeight, TextureFormat.RGB24, true);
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

        private static void DrawRing(
            Color32[] pixels,
            float cx,
            float cy,
            float rOuter,
            float rInner,
            Color color
        )
        {
            var c32 = (Color32)color;
            var ro2 = rOuter * rOuter;
            var ri2 = rInner * rInner;
            var xMin = Mathf.Max(0, Mathf.FloorToInt(cx - rOuter));
            var xMax = Mathf.Min(Width - 1, Mathf.CeilToInt(cx + rOuter));
            var yMin = Mathf.Max(0, Mathf.FloorToInt(cy - rOuter));
            var yMax = Mathf.Min(Height - 1, Mathf.CeilToInt(cy + rOuter));
            for (var py = yMin; py <= yMax; py++)
            {
                var dy = py - cy;
                var row = py * Width;
                for (var px = xMin; px <= xMax; px++)
                {
                    var dx = px - cx;
                    var d2 = dx * dx + dy * dy;
                    if (d2 <= ro2 && d2 >= ri2)
                    {
                        pixels[row + px] = c32;
                    }
                }
            }
        }

        private static void DrawTriangleOutline(
            Color32[] pixels,
            float cx,
            float cy,
            float radius,
            float thickness,
            Color color
        )
        {
            var a0 = Mathf.Deg2Rad * 90f;
            var a1 = Mathf.Deg2Rad * 210f;
            var a2 = Mathf.Deg2Rad * 330f;
            var p0 = new Vector2(cx + Mathf.Cos(a0) * radius, cy + Mathf.Sin(a0) * radius);
            var p1 = new Vector2(cx + Mathf.Cos(a1) * radius, cy + Mathf.Sin(a1) * radius);
            var p2 = new Vector2(cx + Mathf.Cos(a2) * radius, cy + Mathf.Sin(a2) * radius);

            DrawLine(pixels, p0, p1, thickness, color);
            DrawLine(pixels, p1, p2, thickness, color);
            DrawLine(pixels, p2, p0, thickness, color);
        }

        private static void DrawLine(
            Color32[] pixels,
            Vector2 a,
            Vector2 b,
            float thickness,
            Color color
        )
        {
            var c32 = (Color32)color;
            var steps = Mathf.Max(8, Mathf.CeilToInt(Vector2.Distance(a, b) * 1.5f));
            var hr = Mathf.Max(0.5f, thickness * 0.5f);
            for (var s = 0; s <= steps; s++)
            {
                var p = Vector2.Lerp(a, b, s / (float)steps);
                var xMin = Mathf.Max(0, Mathf.FloorToInt(p.x - hr));
                var xMax = Mathf.Min(Width - 1, Mathf.CeilToInt(p.x + hr));
                var yMin = Mathf.Max(0, Mathf.FloorToInt(p.y - hr));
                var yMax = Mathf.Min(Height - 1, Mathf.CeilToInt(p.y + hr));
                for (var py = yMin; py <= yMax; py++)
                {
                    var row = py * Width;
                    for (var px = xMin; px <= xMax; px++)
                    {
                        pixels[row + px] = c32;
                    }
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
