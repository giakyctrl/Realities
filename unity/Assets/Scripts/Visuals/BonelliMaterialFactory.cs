using UnityEngine;

namespace Realities.Unity.Visuals
{
    public static class BonelliMaterialFactory
    {
        private static Shader _cachedToonShader;
        private static Shader _cachedFallbackShader;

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

        public static Material CreateInkedMaterial(
            Color baseColor,
            float outlineWidth = 0.008f,
            float hatchStrength = 0.25f,
            Color? emission = null
        )
        {
            var shader = GetToonShader();
            if (shader != null && shader.isSupported)
            {
                var mat = new Material(shader);
                mat.SetColor("_BaseColor", baseColor);
                mat.SetColor("_MidColor", new Color(0.68f, 0.65f, 0.68f, 1f));
                mat.SetColor("_ShadowColor", new Color(0.18f, 0.18f, 0.24f, 1f));
                mat.SetColor("_OutlineColor", InkBlack);
                mat.SetFloat("_OutlineWidth", Mathf.Max(0f, outlineWidth));
                mat.SetFloat("_HatchStrength", Mathf.Clamp01(hatchStrength));
                mat.SetFloat("_HatchScale", 8.5f);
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

        public static Material CreateCardFaceMaterial(Texture2D texture)
        {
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
                    return new Color(0.36f, 0.42f, 0.54f, 1f);
                case "toon_rift":
                    return new Color(0.96f, 0.68f, 0.16f, 1f);
                case "abyssal_forge":
                    return new Color(0.92f, 0.28f, 0.22f, 1f);
                default:
                    return new Color(0.56f, 0.52f, 0.44f, 1f);
            }
        }
    }
}
