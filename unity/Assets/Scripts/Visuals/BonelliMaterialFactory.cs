using System.IO;
using UnityEngine;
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

        public static Color InkBlack
        {
            get { return new Color(0.05f, 0.05f, 0.07f, 1f); }
        }

        public static Color ComicPaperCream
        {
            get { return new Color(0.95f, 0.92f, 0.86f, 1f); }
        }

        public static Shader GetToonShader()
        {
            if (_cachedToonShader == null)
            {
                _cachedToonShader = Shader.Find("Realities/BonelliToon");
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

        public static Texture2D GetWoodTexture()
        {
            if (_woodTexture == null)
            {
                _woodTexture = LoadStreamingTexture("Textures/env_wood_grain.png", true, true)
                    ?? CreateFallbackNoiseTexture(new Color(0.26f, 0.17f, 0.11f), 0.08f, 11);
            }

            return _woodTexture;
        }

        public static Texture2D GetPlasterTexture()
        {
            if (_plasterTexture == null)
            {
                _plasterTexture = LoadStreamingTexture("Textures/env_plaster_wall.png", true, true)
                    ?? CreateFallbackNoiseTexture(new Color(0.30f, 0.25f, 0.22f), 0.06f, 23);
            }

            return _plasterTexture;
        }

        public static Texture2D GetFeltTexture()
        {
            if (_feltTexture == null)
            {
                _feltTexture = LoadStreamingTexture("Textures/env_playmat_felt.png", true, true)
                    ?? CreateFallbackNoiseTexture(new Color(0.11f, 0.20f, 0.22f), 0.04f, 37);
            }

            return _feltTexture;
        }

        public static Material CreateInkedMaterial(
            Color baseColor,
            float outlineWidth = 0.004f,
            float hatchStrength = 0.18f,
            Color? emission = null,
            float specSmoothness = 0.32f
        )
        {
            var shader = GetToonShader();
            if (shader != null && shader.isSupported)
            {
                var mat = new Material(shader);
                mat.SetColor("_BaseColor", baseColor);
                mat.SetColor("_MidColor", new Color(0.68f, 0.65f, 0.70f, 1f));
                mat.SetColor("_ShadowColor", new Color(0.17f, 0.18f, 0.26f, 1f));
                mat.SetColor("_OutlineColor", InkBlack);
                mat.SetFloat("_OutlineWidth", Mathf.Max(0f, outlineWidth));
                mat.SetFloat("_HatchStrength", Mathf.Clamp01(hatchStrength));
                mat.SetFloat("_HatchScale", 8.5f);
                mat.SetFloat("_SpecSmoothness", Mathf.Clamp(specSmoothness, 0.05f, 1f));
                if (emission.HasValue)
                {
                    mat.SetColor("_EmissionColor", emission.Value);
                }

                return mat;
            }

            var fallback = new Material(GetFallbackShader());
            if (fallback.HasProperty("_BaseColor"))
            {
                fallback.SetColor("_BaseColor", baseColor);
            }
            else
            {
                fallback.color = baseColor;
            }

            if (emission.HasValue && fallback.HasProperty("_EmissionColor"))
            {
                fallback.EnableKeyword("_EMISSION");
                fallback.SetColor("_EmissionColor", emission.Value);
            }

            return fallback;
        }

        public static Material CreateTexturedInkedMaterial(
            Texture2D texture,
            Color tint,
            Vector2 tiling,
            float outlineWidth = 0.003f,
            float hatchStrength = 0.14f,
            Color? emission = null,
            float specSmoothness = 0.28f
        )
        {
            var mat = CreateInkedMaterial(
                tint,
                outlineWidth,
                hatchStrength,
                emission,
                specSmoothness
            );
            if (texture != null)
            {
                if (mat.HasProperty("_BaseMap"))
                {
                    mat.SetTexture("_BaseMap", texture);
                    mat.SetTextureScale("_BaseMap", tiling);
                }
                else
                {
                    mat.mainTexture = texture;
                    mat.mainTextureScale = tiling;
                }
            }

            return mat;
        }

        public static Material CreateCardFaceMaterial(Texture2D texture)
        {
            // URP Lit with subtle self-illumination keeps cards vividly legible while catching warm lamp sheen.
            var lit = Shader.Find("Universal Render Pipeline/Lit");
            if (lit != null && lit.isSupported)
            {
                var mat = new Material(lit);
                mat.SetTexture("_BaseMap", texture);
                mat.SetColor("_BaseColor", Color.white);
                mat.SetFloat("_Smoothness", 0.42f);
                mat.SetFloat("_Metallic", 0.04f);
                mat.EnableKeyword("_EMISSION");
                mat.SetTexture("_EmissionMap", texture);
                mat.SetColor("_EmissionColor", new Color(0.56f, 0.54f, 0.52f, 1f));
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

            var fallback = CreateInkedMaterial(Color.white, 0f, 0f, new Color(0.18f, 0.17f, 0.16f));
            if (fallback.HasProperty("_BaseMap"))
            {
                fallback.SetTexture("_BaseMap", texture);
            }
            else
            {
                fallback.mainTexture = texture;
            }

            return fallback;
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
                    return new Color(0.24f, 0.56f, 0.96f, 1f);
                case "noir_citadel":
                    return new Color(0.42f, 0.49f, 0.64f, 1f);
                case "toon_rift":
                    return new Color(0.96f, 0.68f, 0.16f, 1f);
                case "abyssal_forge":
                    return new Color(0.92f, 0.28f, 0.22f, 1f);
                default:
                    return new Color(0.56f, 0.52f, 0.44f, 1f);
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
