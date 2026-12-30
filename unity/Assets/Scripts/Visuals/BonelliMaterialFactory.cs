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
        private static Shader _cachedToonShader = null;
        private static Shader _cachedFallbackShader = null;
        private static Texture2D _woodTexture = null;
        private static Texture2D _plasterTexture = null;
        private static Texture2D _feltTexture = null;
        private static Texture2D _toyPadSurfaceTexture = null;
        private static Texture2D _toyPadEmissionTexture = null;
        private static Texture2D _vortonStoneTexture = null;
        private static Texture2D _legoBrickTexture = null;
        private static Texture2D _agedParchmentTexture = null;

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

        private static Shader GetFallbackShader()
        {
            if (_cachedFallbackShader == null)
            {
                _cachedFallbackShader = Shader.Find("Universal Render Pipeline/Lit");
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
            bool trilinear = false
        )
        {
            var fullPath = Path.Combine(Application.streamingAssetsPath, relativePath);
            if (!File.Exists(fullPath))
            {
                return null;
            }

            var bytes = File.ReadAllBytes(fullPath);
            var tex = new Texture2D(2, 2, TextureFormat.RGBA32, trilinear);
            if (!ImageConversion.LoadImage(tex, bytes, false))
            {
                Object.Destroy(tex);
                return null;
            }

            tex.wrapMode = repeat ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
            tex.filterMode = trilinear ? FilterMode.Trilinear : FilterMode.Bilinear;
            tex.anisoLevel = 8;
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
                if (baseMap != null)
                {
                    mat.SetTexture("_BaseMap", baseMap);
                    mat.SetTextureScale("_BaseMap", tiling);
                }

                mat.SetColor("_BaseColor", baseColor);
                mat.SetColor("_MidColor", new Color(0.36f, 0.39f, 0.45f, 1f));
                mat.SetColor("_ShadowColor", new Color(0.04f, 0.05f, 0.08f, 1f));
                mat.SetColor("_OutlineColor", InkBlack);
                mat.SetFloat("_OutlineWidth", Mathf.Max(0f, outlineWidth));
                mat.SetFloat("_HatchStrength", Mathf.Clamp01(hatchStrength));
                mat.SetFloat("_HatchScale", 10.5f);
                if (mat.HasProperty("_DitherStrength"))
                {
                    mat.SetFloat("_DitherStrength", Mathf.Clamp01(ditherStrength));
                }

                if (mat.HasProperty("_ColorSteps"))
                {
                    mat.SetFloat("_ColorSteps", colorSteps);
                }

                if (mat.HasProperty("_VertexSnap"))
                {
                    mat.SetFloat("_VertexSnap", vertexSnap);
                }

                mat.SetFloat("_SpecSmoothness", Mathf.Clamp(specSmoothness, 0.05f, 1f));
                if (rimColor.HasValue)
                {
                    mat.SetColor("_RimColor", rimColor.Value);
                }

                if (emissionMap != null && mat.HasProperty("_EmissionMap"))
                {
                    mat.SetTexture("_EmissionMap", emissionMap);
                    mat.SetTextureScale("_EmissionMap", tiling);
                }

                if (emissionColor.HasValue)
                {
                    mat.SetColor("_EmissionColor", emissionColor.Value);
                }

                return mat;
            }

            var fallback = new Material(GetFallbackShader());
            if (baseMap != null)
            {
                if (fallback.HasProperty("_BaseMap"))
                {
                    fallback.SetTexture("_BaseMap", baseMap);
                    fallback.SetTextureScale("_BaseMap", tiling);
                }
                else
                {
                    fallback.mainTexture = baseMap;
                    fallback.mainTextureScale = tiling;
                }
            }

            if (fallback.HasProperty("_BaseColor"))
            {
                fallback.SetColor("_BaseColor", baseColor);
            }
            else
            {
                fallback.color = baseColor;
            }

            if (emissionColor.HasValue && fallback.HasProperty("_EmissionColor"))
            {
                fallback.EnableKeyword("_EMISSION");
                if (emissionMap != null && fallback.HasProperty("_EmissionMap"))
                {
                    fallback.SetTexture("_EmissionMap", emissionMap);
                    fallback.SetTextureScale("_EmissionMap", tiling);
                }

                fallback.SetColor("_EmissionColor", emissionColor.Value);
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
            var shader = GetToonShader();
            if (shader != null && shader.isSupported)
            {
                var mat = CreateAnalogMaterial(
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
                mat.SetColor("_MidColor", new Color(0.74f, 0.70f, 0.64f, 1f));
                mat.SetColor("_ShadowColor", new Color(0.28f, 0.26f, 0.26f, 1f));
                return mat;
            }

            var lit = Shader.Find("Universal Render Pipeline/Lit");
            if (lit != null && lit.isSupported)
            {
                var mat = new Material(lit);
                mat.SetTexture("_BaseMap", texture);
                mat.SetColor("_BaseColor", Color.white);
                mat.SetFloat("_Smoothness", 0.10f);
                mat.SetFloat("_Metallic", 0.02f);
                mat.EnableKeyword("_EMISSION");
                mat.SetTexture("_EmissionMap", texture);
                mat.SetColor("_EmissionColor", new Color(0.36f, 0.34f, 0.30f, 1f));
                return mat;
            }

            var unlit = Shader.Find("Universal Render Pipeline/Unlit");
            if (unlit != null && unlit.isSupported)
            {
                var mat = new Material(unlit);
                mat.SetTexture("_BaseMap", texture);
                mat.SetColor("_BaseColor", Color.white);
                return mat;
            }

            return CreateInkedMaterial(Color.white, 0f, 0f, new Color(0.18f, 0.16f, 0.14f));
        }

        public static Material CreateTranslucentStudMaterial(
            Color glowColor,
            float emissionIntensity = 2.1f
        )
        {
            var lit = Shader.Find("Universal Render Pipeline/Lit");
            if (lit != null && lit.isSupported)
            {
                var mat = new Material(lit);
                mat.SetFloat("_Surface", 1f);
                mat.SetFloat("_Blend", 0f);
                mat.SetFloat("_ZWrite", 0f);
                mat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
                mat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                mat.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
                var translucent = new Color(glowColor.r, glowColor.g, glowColor.b, 0.72f);
                mat.SetColor("_BaseColor", translucent);
                mat.SetFloat("_Smoothness", 0.85f);
                mat.EnableKeyword("_EMISSION");
                mat.SetColor("_EmissionColor", glowColor * emissionIntensity);
                return mat;
            }

            return CreateTranslucentBeamMaterial(
                new Color(glowColor.r, glowColor.g, glowColor.b, 0.80f)
            );
        }

        public static Material CreateTranslucentBeamMaterial(Color color)
        {
            var unlit = Shader.Find("Universal Render Pipeline/Unlit");
            if (unlit != null && unlit.isSupported)
            {
                var mat = new Material(unlit);
                mat.SetFloat("_Surface", 1f);
                mat.SetFloat("_Blend", 0f);
                mat.SetFloat("_ZWrite", 0f);
                mat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
                mat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                mat.SetInt("_Cull", (int)UnityEngine.Rendering.CullMode.Off);
                mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                mat.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
                mat.SetColor("_BaseColor", color);
                return mat;
            }

            return CreateEmissiveMaterial(color, 1.0f);
        }

        public static Material CreateEmissiveMaterial(Color color, float intensity = 1.6f)
        {
            var unlit = Shader.Find("Universal Render Pipeline/Unlit");
            if (unlit != null && unlit.isSupported)
            {
                var mat = new Material(unlit);
                var hdr = color * intensity;
                hdr.a = color.a;
                mat.SetColor("_BaseColor", hdr);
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
            tex.Apply(false, false);
            return tex;
        }
    }
}
