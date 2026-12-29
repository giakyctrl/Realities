using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
#if REALITIES_HAS_URP
using UnityEngine.Rendering.Universal;
#endif

namespace Realities.Unity.Editor
{
    [InitializeOnLoad]
    public static class UrpAutoConfigurator
    {
        private const string SettingsFolder = "Assets/Settings";
        private const string RendererPath = "Assets/Settings/Realities_URP_Renderer.asset";
        private const string PipelineAssetPath = "Assets/Settings/Realities_URP_Asset.asset";

        static UrpAutoConfigurator()
        {
            EditorApplication.delayCall += EnsureUrpConfiguredQuietly;
        }

        private static void EnsureUrpConfiguredQuietly()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                return;
            }

            EnsureUrpConfigured(false);
        }

        [MenuItem("Realities/Rendering/Configura URP ora")]
        public static void ConfigureUrpFromMenu()
        {
            EnsureUrpConfigured(true);
        }

        public static void EnsureUrpConfigured(bool logWhenAlreadyConfigured)
        {
#if REALITIES_HAS_URP
            if (GraphicsSettings.defaultRenderPipeline is UniversalRenderPipelineAsset)
            {
                if (logWhenAlreadyConfigured)
                {
                    Debug.Log("Realities: URP è già configurato come render pipeline attiva.");
                }

                return;
            }

            EnsureFolder("Assets", "Settings");

            var rendererData = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(RendererPath);
            if (rendererData == null)
            {
                rendererData = ScriptableObject.CreateInstance<UniversalRendererData>();
                AssetDatabase.CreateAsset(rendererData, RendererPath);
            }

            var urpAsset = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(
                PipelineAssetPath
            );
            if (urpAsset == null)
            {
                urpAsset = UniversalRenderPipelineAsset.Create(rendererData);
                AssetDatabase.CreateAsset(urpAsset, PipelineAssetPath);
            }

            GraphicsSettings.defaultRenderPipeline = urpAsset;

            var previousQuality = QualitySettings.GetQualityLevel();
            for (var i = 0; i < QualitySettings.names.Length; i++)
            {
                QualitySettings.SetQualityLevel(i, false);
                QualitySettings.renderPipeline = urpAsset;
            }

            QualitySettings.SetQualityLevel(previousQuality, false);
            EditorUtility.SetDirty(rendererData);
            EditorUtility.SetDirty(urpAsset);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Debug.Log("Realities: URP configurato correttamente!");
#else
            if (logWhenAlreadyConfigured)
            {
                Debug.LogWarning(
                    "Realities: il pacchetto com.unity.render-pipelines.universal non è ancora risolto. Attendi il termine dell'import dei pacchetti."
                );
            }
#endif
        }

        private static void EnsureFolder(string parent, string folderName)
        {
            var fullPath = parent + "/" + folderName;
            if (!AssetDatabase.IsValidFolder(fullPath))
            {
                AssetDatabase.CreateFolder(parent, folderName);
            }
        }
    }
}
