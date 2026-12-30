using System;
using System.Collections.Generic;
using System.IO;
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
    public static partial class BonelliMaterialFactory
    {
        private readonly struct ColorIntensityKey : IEquatable<ColorIntensityKey>
        {
            private readonly byte _r;
            private readonly byte _g;
            private readonly byte _b;
            private readonly byte _a;
            private readonly int _intensityQ;

            public ColorIntensityKey(Color color, float intensity)
            {
                var c32 = (Color32)color;
                _r = c32.r;
                _g = c32.g;
                _b = c32.b;
                _a = c32.a;
                _intensityQ = Mathf.RoundToInt(intensity * 100f);
            }

            public bool Equals(ColorIntensityKey other)
            {
                return _r == other._r
                    && _g == other._g
                    && _b == other._b
                    && _a == other._a
                    && _intensityQ == other._intensityQ;
            }

            public override bool Equals(object obj)
            {
                return obj is ColorIntensityKey other && Equals(other);
            }

            public override int GetHashCode()
            {
                unchecked
                {
                    var hash = (_r << 24) | (_g << 16) | (_b << 8) | _a;
                    return (hash * 397) ^ _intensityQ;
                }
            }
        }

        private static readonly int BaseMapId = Shader.PropertyToID("_BaseMap");
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int MidColorId = Shader.PropertyToID("_MidColor");
        private static readonly int ShadowColorId = Shader.PropertyToID("_ShadowColor");
        private static readonly int OutlineColorId = Shader.PropertyToID("_OutlineColor");
        private static readonly int OutlineWidthId = Shader.PropertyToID("_OutlineWidth");
        private static readonly int HatchStrengthId = Shader.PropertyToID("_HatchStrength");
        private static readonly int HatchScaleId = Shader.PropertyToID("_HatchScale");
        private static readonly int DitherStrengthId = Shader.PropertyToID("_DitherStrength");
        private static readonly int ColorStepsId = Shader.PropertyToID("_ColorSteps");
        private static readonly int VertexSnapId = Shader.PropertyToID("_VertexSnap");
        private static readonly int RimColorId = Shader.PropertyToID("_RimColor");
        private static readonly int SpecSmoothnessId = Shader.PropertyToID("_SpecSmoothness");
        private static readonly int EmissionMapId = Shader.PropertyToID("_EmissionMap");
        private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");
        private static readonly int SurfaceId = Shader.PropertyToID("_Surface");
        private static readonly int BlendId = Shader.PropertyToID("_Blend");
        private static readonly int ZWriteId = Shader.PropertyToID("_ZWrite");
        private static readonly int SrcBlendId = Shader.PropertyToID("_SrcBlend");
        private static readonly int DstBlendId = Shader.PropertyToID("_DstBlend");
        private static readonly int CullId = Shader.PropertyToID("_Cull");
        private static readonly int SmoothnessId = Shader.PropertyToID("_Smoothness");
        private static readonly int MetallicId = Shader.PropertyToID("_Metallic");

        private static Shader _cachedToonShader = null;
        private static Shader _cachedFallbackShader = null;
        private static Shader _cachedUrpLitShader = null;
        private static Shader _cachedUrpUnlitShader = null;

        private static Texture2D _woodTexture = null;
        private static Texture2D _plasterTexture = null;
        private static Texture2D _feltTexture = null;
        private static Texture2D _toyPadSurfaceTexture = null;
        private static Texture2D _toyPadEmissionTexture = null;
        private static Texture2D _vortonStoneTexture = null;
        private static Texture2D _legoBrickTexture = null;
        private static Texture2D _agedParchmentTexture = null;

        private static readonly Dictionary<Texture2D, Material> CardFaceCache =
            new Dictionary<Texture2D, Material>();
        private static readonly Dictionary<ColorIntensityKey, Material> EmissiveCache =
            new Dictionary<ColorIntensityKey, Material>();
        private static readonly Dictionary<ColorIntensityKey, Material> TranslucentStudCache =
            new Dictionary<ColorIntensityKey, Material>();
        private static readonly Dictionary<string, Material> TileBaseCache =
            new Dictionary<string, Material>();
        private static readonly Dictionary<string, Material> TileRimCache =
            new Dictionary<string, Material>();

        private static Material _sharedCardEdgeMat = null;
        private static Material _sharedTileStudMat = null;
        private static Material _sharedBiomeDarkBrickMat = null;
        private static Material _sharedVfxUnlitMat = null;
        private static Material _sharedDeckStackMat = null;
        private static Material _sharedGraveStackMat = null;

        public static Color InkBlack
        {
            get { return new Color(0.02f, 0.02f, 0.03f, 1f); }
        }

        public static Color ComicPaperCream
        {
            get { return new Color(0.76f, 0.68f, 0.54f, 1f); }
        }

        public static Shader GetToonShader()
        {
            if (_cachedToonShader == null)
            {
                _cachedToonShader = Shader.Find("Realities/AnalogHorror");
                if (_cachedToonShader == null)
                {
                    _cachedToonShader = Shader.Find("Realities/BonelliToon");
                }
            }

            return _cachedToonShader;
        }

        private static Shader GetUrpLitShader()
        {
            if (_cachedUrpLitShader == null)
            {
                _cachedUrpLitShader = Shader.Find("Universal Render Pipeline/Lit");
            }

            return _cachedUrpLitShader;
        }

        private static Shader GetUrpUnlitShader()
        {
            if (_cachedUrpUnlitShader == null)
            {
                _cachedUrpUnlitShader = Shader.Find("Universal Render Pipeline/Unlit");
            }

            return _cachedUrpUnlitShader;
        }

        private static Shader GetFallbackShader()
        {
            if (_cachedFallbackShader == null)
            {
                _cachedFallbackShader = GetUrpLitShader();
                if (_cachedFallbackShader == null)
                {
                    _cachedFallbackShader = Shader.Find("Universal Render Pipeline/Simple Lit");
                }

                if (_cachedFallbackShader == null)
                {
                    _cachedFallbackShader = Shader.Find("Standard");
                }
            }

            return _cachedFallbackShader;
        }

        public static Texture2D LoadStreamingTexture(
            string relativePath,
            bool repeat = true,
            bool trilinear = false,
            bool markNonReadable = true,
            int anisoLevel = 4,
            bool compress = true
        )
        {
            var fullPath = Path.Combine(Application.streamingAssetsPath, relativePath);
            if (!File.Exists(fullPath))
            {
                return null;
            }

            var bytes = File.ReadAllBytes(fullPath);
            var tex = new Texture2D(2, 2, TextureFormat.RGBA32, trilinear);
            if (compress && markNonReadable)
            {
                if (!ImageConversion.LoadImage(tex, bytes, false))
                {
                    Object.Destroy(tex);
                    return null;
                }

                tex.wrapMode = repeat ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
                tex.filterMode = trilinear ? FilterMode.Trilinear : FilterMode.Bilinear;
                tex.anisoLevel = anisoLevel;
                if ((tex.width & 3) == 0 && (tex.height & 3) == 0)
                {
                    tex.Apply(trilinear, false);
                    tex.Compress(false);
                    tex.Apply(false, true);
                }
                else
                {
                    tex.Apply(trilinear, true);
                }

                return tex;
            }

            if (!ImageConversion.LoadImage(tex, bytes, markNonReadable))
            {
                Object.Destroy(tex);
                return null;
            }

            tex.wrapMode = repeat ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
            tex.filterMode = trilinear ? FilterMode.Trilinear : FilterMode.Bilinear;
            tex.anisoLevel = anisoLevel;
            return tex;
        }

        public static Texture2D GetToyPadSurfaceTexture()
        {
            if (_toyPadSurfaceTexture == null)
            {
                _toyPadSurfaceTexture = LoadStreamingTexture(
                    "Textures/vorton_toypad_surface.png",
                    false,
                    true
                ) ?? GetVortonStoneTexture();
            }

            return _toyPadSurfaceTexture;
        }

        public static Texture2D GetToyPadEmissionTexture()
        {
            if (_toyPadEmissionTexture == null)
            {
                _toyPadEmissionTexture = LoadStreamingTexture(
                    "Textures/vorton_toypad_emission.png",
                    false,
                    true
                );
            }

            return _toyPadEmissionTexture;
        }

        public static Texture2D GetVortonStoneTexture()
        {
            if (_vortonStoneTexture == null)
            {
                _vortonStoneTexture = LoadStreamingTexture(
                    "Textures/env_vorton_stone.png",
                    true,
                    true
                ) ?? CreateFallbackNoiseTexture(new Color(0.11f, 0.12f, 0.16f), 0.06f, 101);
            }

            return _vortonStoneTexture;
        }

        public static Texture2D GetLegoBrickTexture()
        {
            if (_legoBrickTexture == null)
            {
                _legoBrickTexture = LoadStreamingTexture("Textures/env_lego_brick.png", true, true)
                    ?? CreateFallbackNoiseTexture(new Color(0.13f, 0.14f, 0.18f), 0.05f, 202);
            }

            return _legoBrickTexture;
        }

        public static Texture2D GetAgedParchmentTexture()
        {
            if (_agedParchmentTexture == null)
            {
                _agedParchmentTexture = LoadStreamingTexture(
                    "Textures/env_aged_parchment.png",
                    false,
                    true
                ) ?? CreateFallbackNoiseTexture(new Color(0.66f, 0.56f, 0.42f), 0.12f, 303);
            }

            return _agedParchmentTexture;
        }

        public static Texture2D GetWoodTexture()
        {
            if (_woodTexture == null)
            {
                _woodTexture = LoadStreamingTexture("Textures/env_wood_grain.png", true, true)
                    ?? GetVortonStoneTexture();
            }

            return _woodTexture;
        }

        public static Texture2D GetPlasterTexture()
        {
            if (_plasterTexture == null)
            {
                _plasterTexture = LoadStreamingTexture("Textures/env_plaster_wall.png", true, true)
                    ?? GetVortonStoneTexture();
            }

            return _plasterTexture;
        }

        public static Texture2D GetFeltTexture()
        {
            if (_feltTexture == null)
            {
                _feltTexture = LoadStreamingTexture("Textures/env_playmat_felt.png", true, true)
                    ?? GetLegoBrickTexture();
            }

            return _feltTexture;
        }

        public static Material CreateAnalogMaterial(
            Texture2D baseMap,
            Color baseColor,
            Vector2 tiling,
            float outlineWidth = 0.0025f,
            float hatchStrength = 0.26f,
            float ditherStrength = 0.22f,
            float vertexSnap = 140f,
            float colorSteps = 28f,
            Texture2D emissionMap = null,
            Color? emissionColor = null,
            float specSmoothness = 0.20f,
            Color? rimColor = null
        )
        {
            var shader = GetToonShader();
            if (shader != null && shader.isSupported)
            {
                var mat = new Material(shader);
                mat.enableInstancing = true;
                var clampedOutline = Mathf.Max(0f, outlineWidth);
                mat.SetShaderPassEnabled("SRPDefaultUnlit", clampedOutline > 0.00001f);

                if (baseMap != null)
                {
                    mat.SetTexture(BaseMapId, baseMap);
                    mat.SetTextureScale(BaseMapId, tiling);
                }

                mat.SetColor(BaseColorId, baseColor);
                mat.SetColor(MidColorId, new Color(0.36f, 0.39f, 0.45f, 1f));
                mat.SetColor(ShadowColorId, new Color(0.04f, 0.05f, 0.08f, 1f));
                mat.SetColor(OutlineColorId, InkBlack);
                mat.SetFloat(OutlineWidthId, clampedOutline);
                mat.SetFloat(HatchStrengthId, Mathf.Clamp01(hatchStrength));
                mat.SetFloat(HatchScaleId, 10.5f);
                if (mat.HasProperty(DitherStrengthId))
                {
                    mat.SetFloat(DitherStrengthId, Mathf.Clamp01(ditherStrength));
                }

                if (mat.HasProperty(ColorStepsId))
                {
                    mat.SetFloat(ColorStepsId, colorSteps);
                }

                if (mat.HasProperty(VertexSnapId))
                {
                    mat.SetFloat(VertexSnapId, vertexSnap);
                }

                mat.SetFloat(SpecSmoothnessId, Mathf.Clamp(specSmoothness, 0.05f, 1f));
                if (rimColor.HasValue)
                {
                    mat.SetColor(RimColorId, rimColor.Value);
                }

                if (emissionMap != null && mat.HasProperty(EmissionMapId))
                {
                    mat.SetTexture(EmissionMapId, emissionMap);
                    mat.SetTextureScale(EmissionMapId, tiling);
                    mat.EnableKeyword("_REALITIES_EMISSION_MAP");
                }
                else
                {
                    mat.DisableKeyword("_REALITIES_EMISSION_MAP");
                }

                if (emissionColor.HasValue)
                {
                    mat.SetColor(EmissionColorId, emissionColor.Value);
                }

                return mat;
            }

            var fallback = new Material(GetFallbackShader());
            fallback.enableInstancing = true;
            if (baseMap != null)
            {
                if (fallback.HasProperty(BaseMapId))
                {
                    fallback.SetTexture(BaseMapId, baseMap);
                    fallback.SetTextureScale(BaseMapId, tiling);
                }
                else
                {
                    fallback.mainTexture = baseMap;
                    fallback.mainTextureScale = tiling;
                }
            }

            if (fallback.HasProperty(BaseColorId))
            {
                fallback.SetColor(BaseColorId, baseColor);
            }
            else
            {
                fallback.color = baseColor;
            }

            if (emissionColor.HasValue && fallback.HasProperty(EmissionColorId))
            {
                fallback.EnableKeyword("_EMISSION");
                if (emissionMap != null && fallback.HasProperty(EmissionMapId))
                {
                    fallback.SetTexture(EmissionMapId, emissionMap);
                    fallback.SetTextureScale(EmissionMapId, tiling);
                }

                fallback.SetColor(EmissionColorId, emissionColor.Value);
            }

            return fallback;
        }

        public static Material CreateInkedMaterial(
            Color baseColor,
            float outlineWidth = 0.0025f,
            float hatchStrength = 0.24f,
            Color? emission = null,
            float specSmoothness = 0.20f
        )
        {
            return CreateAnalogMaterial(
                null,
                baseColor,
                Vector2.one,
                outlineWidth,
                hatchStrength,
                0.22f,
                140f,
                28f,
                null,
                emission,
                specSmoothness
            );
        }

        public static Material CreateTexturedInkedMaterial(
            Texture2D texture,
            Color tint,
            Vector2 tiling,
            float outlineWidth = 0.002f,
            float hatchStrength = 0.22f,
            Color? emission = null,
            float specSmoothness = 0.18f
        )
        {
            return CreateAnalogMaterial(
                texture,
                tint,
                tiling,
                outlineWidth,
                hatchStrength,
                0.22f,
                140f,
                28f,
                null,
                emission,
                specSmoothness
            );
        }

        public static Material CreateCardFaceMaterial(Texture2D texture)
        {
            if (
                texture != null
                && CardFaceCache.TryGetValue(texture, out var cached)
                && cached != null
            )
            {
                return cached;
            }

            Material mat;
            var shader = GetToonShader();
            if (shader != null && shader.isSupported)
            {
                mat = CreateAnalogMaterial(
                    texture,
                    Color.white,
                    Vector2.one,
                    0f,
                    0.06f,
                    0.14f,
                    0f,
                    36f,
                    texture,
                    new Color(0.34f, 0.32f, 0.28f, 1f),
                    0.10f,
                    new Color(0.30f, 0.56f, 0.64f, 1f)
                );
                mat.SetColor(MidColorId, new Color(0.74f, 0.70f, 0.64f, 1f));
                mat.SetColor(ShadowColorId, new Color(0.28f, 0.26f, 0.26f, 1f));
            }
            else
            {
                var lit = GetUrpLitShader();
                if (lit != null && lit.isSupported)
                {
                    mat = new Material(lit);
                    mat.enableInstancing = true;
                    mat.SetTexture(BaseMapId, texture);
                    mat.SetColor(BaseColorId, Color.white);
                    mat.SetFloat(SmoothnessId, 0.10f);
                    mat.SetFloat(MetallicId, 0.02f);
                    mat.EnableKeyword("_EMISSION");
                    mat.SetTexture(EmissionMapId, texture);
                    mat.SetColor(EmissionColorId, new Color(0.36f, 0.34f, 0.30f, 1f));
                }
                else
                {
                    var unlit = GetUrpUnlitShader();
                    if (unlit != null && unlit.isSupported)
                    {
                        mat = new Material(unlit);
                        mat.enableInstancing = true;
                        mat.SetTexture(BaseMapId, texture);
                        mat.SetColor(BaseColorId, Color.white);
                    }
                    else
                    {
                        mat = CreateInkedMaterial(
                            Color.white,
                            0f,
                            0f,
                            new Color(0.18f, 0.16f, 0.14f)
                        );
                    }
                }
            }

            if (texture != null)
            {
                CardFaceCache[texture] = mat;
            }

            return mat;
        }

        public static Material GetSharedCardEdgeMaterial()
        {
            if (_sharedCardEdgeMat == null)
            {
                _sharedCardEdgeMat = CreateInkedMaterial(
                    new Color(0.08f, 0.06f, 0.05f),
                    0.0012f,
                    0.20f
                );
            }

            return _sharedCardEdgeMat;
        }

        public static Material GetSharedTileStudMaterial()
        {
            if (_sharedTileStudMat == null)
            {
                _sharedTileStudMat = CreateAnalogMaterial(
                    GetLegoBrickTexture(),
                    new Color(0.32f, 0.35f, 0.42f),
                    Vector2.one,
                    0.001f,
                    0.24f,
                    0.20f,
                    140f,
                    24f,
                    null,
                    null,
                    0.30f
                );
            }

            return _sharedTileStudMat;
        }

        public static Material GetSharedBiomeDarkBrickMaterial()
        {
            if (_sharedBiomeDarkBrickMat == null)
            {
                _sharedBiomeDarkBrickMat = CreateAnalogMaterial(
                    GetLegoBrickTexture(),
                    new Color(0.24f, 0.26f, 0.34f),
                    Vector2.one,
                    0.002f,
                    0.28f,
                    0.22f,
                    140f,
                    24f,
                    null,
                    null,
                    0.28f
                );
            }

            return _sharedBiomeDarkBrickMat;
        }

        public static Material GetSharedVfxUnlitMaterial()
        {
            if (_sharedVfxUnlitMat == null)
            {
                var unlit = GetUrpUnlitShader();
                if (unlit != null && unlit.isSupported)
                {
                    _sharedVfxUnlitMat = new Material(unlit);
                    _sharedVfxUnlitMat.enableInstancing = true;
                    _sharedVfxUnlitMat.SetColor(BaseColorId, Color.white);
                }
                else
                {
                    _sharedVfxUnlitMat = CreateInkedMaterial(Color.white, 0f, 0f, Color.white);
                }
            }

            return _sharedVfxUnlitMat;
        }

        public static Material GetSharedDeckStackMaterial()
        {
            if (_sharedDeckStackMat == null)
            {
                _sharedDeckStackMat = CreateAnalogMaterial(
                    GetAgedParchmentTexture(),
                    new Color(0.32f, 0.27f, 0.21f),
                    Vector2.one,
                    0.002f,
                    0.28f,
                    0.20f,
                    140f,
                    26f,
                    null,
                    null,
                    0.12f
                );
            }

            return _sharedDeckStackMat;
        }

        public static Material GetSharedGraveStackMaterial()
        {
            if (_sharedGraveStackMat == null)
            {
                _sharedGraveStackMat = CreateAnalogMaterial(
                    GetAgedParchmentTexture(),
                    new Color(0.24f, 0.19f, 0.17f),
                    Vector2.one,
                    0.002f,
                    0.32f,
                    0.22f,
                    140f,
                    24f,
                    null,
                    null,
                    0.10f
                );
            }

            return _sharedGraveStackMat;
        }

        public static Material GetSharedTileBaseMaterial(string universeId)
        {
            var normalized = universeId ?? string.Empty;
            if (TileBaseCache.TryGetValue(normalized, out var cached) && cached != null)
            {
                return cached;
            }

            Material mat;
            if (string.IsNullOrEmpty(normalized))
            {
                mat = CreateAnalogMaterial(
                    GetVortonStoneTexture(),
                    new Color(0.24f, 0.26f, 0.32f),
                    new Vector2(1.2f, 1.2f),
                    0.002f,
                    0.28f,
                    0.22f,
                    140f,
                    26f,
                    null,
                    null,
                    0.18f
                );
            }
            else
            {
                var color = GetUniverseColor(normalized);
                var baseColor = Color.Lerp(color, new Color(0.09f, 0.10f, 0.14f), 0.56f);
                mat = CreateAnalogMaterial(
                    GetVortonStoneTexture(),
                    baseColor,
                    new Vector2(1.4f, 1.4f),
                    0.002f,
                    0.28f,
                    0.22f,
                    140f,
                    26f,
                    null,
                    color * 0.18f,
                    0.26f
                );
            }

            TileBaseCache[normalized] = mat;
            return mat;
        }

        public static Material GetSharedTileRimMaterial(string universeId, int highlightState)
        {
            var normalized = universeId ?? string.Empty;
            var key = highlightState != 0 ? "HL_" + highlightState : "REST_" + normalized;
            if (TileRimCache.TryGetValue(key, out var cached) && cached != null)
            {
                return cached;
            }

            Color rimColor;
            float emission;
            switch (highlightState)
            {
                case 3: // TributeSelected
                    rimColor = new Color(0.88f, 0.24f, 0.22f);
                    emission = 1.35f;
                    break;
                case 4: // FieldSelected
                    rimColor = new Color(0.32f, 0.88f, 0.96f);
                    emission = 1.05f;
                    break;
                case 2: // ValidTarget
                    rimColor = new Color(0.42f, 0.94f, 0.86f);
                    emission = 0.88f;
                    break;
                case 1: // Hover
                    rimColor = new Color(0.92f, 0.64f, 0.24f);
                    emission = 0.72f;
                    break;
                default:
                    rimColor = string.IsNullOrEmpty(normalized)
                        ? new Color(0.11f, 0.12f, 0.16f)
                        : GetUniverseColor(normalized);
                    emission = string.IsNullOrEmpty(normalized) ? 0f : 0.26f;
                    break;
            }

            var mat = CreateInkedMaterial(
                rimColor,
                0.002f,
                0.20f,
                emission > 0f ? (Color?)(rimColor * emission) : null,
                0.35f
            );
            TileRimCache[key] = mat;
            return mat;
        }

        public static Material GetSharedTranslucentStudMaterial(
            Color glowColor,
            float emissionIntensity = 2.1f
        )
        {
            var key = new ColorIntensityKey(glowColor, emissionIntensity);
            if (TranslucentStudCache.TryGetValue(key, out var cached) && cached != null)
            {
                return cached;
            }

            var mat = CreateTranslucentStudMaterial(glowColor, emissionIntensity);
            TranslucentStudCache[key] = mat;
            return mat;
        }

        public static Material GetSharedEmissiveMaterial(Color color, float intensity = 1.6f)
        {
            var key = new ColorIntensityKey(color, intensity);
            if (EmissiveCache.TryGetValue(key, out var cached) && cached != null)
            {
                return cached;
            }

            var mat = CreateEmissiveMaterial(color, intensity);
            EmissiveCache[key] = mat;
            return mat;
        }

        public static Material CreateTranslucentStudMaterial(
            Color glowColor,
            float emissionIntensity = 2.1f
        )
        {
            var lit = GetUrpLitShader();
            if (lit != null && lit.isSupported)
            {
                var mat = new Material(lit);
                mat.enableInstancing = true;
                mat.SetFloat(SurfaceId, 1f);
                mat.SetFloat(BlendId, 0f);
                mat.SetFloat(ZWriteId, 0f);
                mat.SetInt(SrcBlendId, (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
                mat.SetInt(DstBlendId, (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                mat.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
                var translucent = new Color(glowColor.r, glowColor.g, glowColor.b, 0.72f);
                mat.SetColor(BaseColorId, translucent);
                mat.SetFloat(SmoothnessId, 0.85f);
                mat.EnableKeyword("_EMISSION");
                mat.SetColor(EmissionColorId, glowColor * emissionIntensity);
                return mat;
            }

            return CreateTranslucentBeamMaterial(
                new Color(glowColor.r, glowColor.g, glowColor.b, 0.80f)
            );
        }

        public static Material CreateTranslucentBeamMaterial(Color color)
        {
            var unlit = GetUrpUnlitShader();
            if (unlit != null && unlit.isSupported)
            {
                var mat = new Material(unlit);
                mat.enableInstancing = true;
                mat.SetFloat(SurfaceId, 1f);
                mat.SetFloat(BlendId, 0f);
                mat.SetFloat(ZWriteId, 0f);
                mat.SetInt(SrcBlendId, (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
                mat.SetInt(DstBlendId, (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                mat.SetInt(CullId, (int)UnityEngine.Rendering.CullMode.Off);
                mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                mat.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
                mat.SetColor(BaseColorId, color);
                return mat;
            }

            return CreateEmissiveMaterial(color, 1.0f);
        }

        public static Material CreateEmissiveMaterial(Color color, float intensity = 1.6f)
        {
            var unlit = GetUrpUnlitShader();
            if (unlit != null && unlit.isSupported)
            {
                var mat = new Material(unlit);
                mat.enableInstancing = true;
                var hdr = color * intensity;
                hdr.a = color.a;
                mat.SetColor(BaseColorId, hdr);
                return mat;
            }

            return CreateInkedMaterial(color, 0f, 0f, color * intensity);
        }

        public static Color GetUniverseColor(string universeId)
        {
            switch (universeId)
            {
                case "vanguard_prime":
                    return new Color(0.28f, 0.78f, 0.88f, 1f); // pale cyan
                case "noir_citadel":
                    return new Color(0.56f, 0.38f, 0.86f, 1f); // astral violet
                case "toon_rift":
                    return new Color(0.84f, 0.58f, 0.22f, 1f); // tarnished amber
                case "abyssal_forge":
                    return new Color(0.68f, 0.22f, 0.22f, 1f); // bruised crimson
                default:
                    return new Color(0.36f, 0.36f, 0.38f, 1f);
            }
        }

        private static Texture2D CreateFallbackNoiseTexture(
            Color baseColor,
            float variance,
            int seed
        )
        {
            const int size = 64;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            var pixels = new Color32[size * size];
            for (var y = 0; y < size; y++)
            {
                for (var x = 0; x < size; x++)
                {
                    var n = Mathf.PerlinNoise((x + seed) * 0.18f, (y + seed) * 0.18f) - 0.5f;
                    var c = new Color(
                        Mathf.Clamp01(baseColor.r + n * variance),
                        Mathf.Clamp01(baseColor.g + n * variance),
                        Mathf.Clamp01(baseColor.b + n * variance),
                        1f
                    );
                    pixels[y * size + x] = c;
                }
            }

            tex.SetPixels32(pixels);
            tex.wrapMode = TextureWrapMode.Repeat;
            tex.Apply(false, true);
            return tex;
        }
    }
}
