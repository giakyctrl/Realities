using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;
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
        private const string InputPromptShownKey = "Realities.InputSystemPromptShownThisSession";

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
            EnsureInputSystemEnabled(false);
        }

        [MenuItem("Realities/Rendering/Configura URP ora")]
        public static void ConfigureUrpFromMenu()
        {
            EnsureUrpConfigured(true);
        }

        [MenuItem("Realities/Input/Attiva Input System (Disattiva Legacy)")]
        public static void ConfigureInputSystemFromMenu()
        {
            EnsureInputSystemEnabled(true);
        }

        [MenuItem("Realities/Input/Riavvia Unity ora per applicare Input System")]
        public static void RestartUnityForInputSystem()
        {
            AssetDatabase.SaveAssets();
            EditorApplication.OpenProject(Directory.GetCurrentDirectory());
        }

        public static void EnsureUrpConfigured(bool logWhenAlreadyConfigured)
        {
#if REALITIES_HAS_URP
            var changed = false;
            EnsureFolder("Assets", "Settings");

            var rendererData = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(RendererPath);
            if (rendererData == null)
            {
                rendererData = ScriptableObject.CreateInstance<UniversalRendererData>();
                AssetDatabase.CreateAsset(rendererData, RendererPath);
                changed = true;
            }

            if (rendererData.postProcessData == null)
            {
                var ppGuids = AssetDatabase.FindAssets("t:PostProcessData");
                for (var i = 0; i < ppGuids.Length; i++)
                {
                    var ppPath = AssetDatabase.GUIDToAssetPath(ppGuids[i]);
                    var ppData = AssetDatabase.LoadAssetAtPath<PostProcessData>(ppPath);
                    if (ppData != null)
                    {
                        rendererData.postProcessData = ppData;
                        EditorUtility.SetDirty(rendererData);
                        changed = true;
                        break;
                    }
                }
            }

            var urpAsset = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(
                PipelineAssetPath
            );
            if (urpAsset == null)
            {
                urpAsset = UniversalRenderPipelineAsset.Create(rendererData);
                AssetDatabase.CreateAsset(urpAsset, PipelineAssetPath);
                changed = true;
            }

            if (!urpAsset.supportsHDR)
            {
                urpAsset.supportsHDR = true;
                EditorUtility.SetDirty(urpAsset);
                changed = true;
            }

            if (urpAsset.msaaSampleCount != 1)
            {
                urpAsset.msaaSampleCount = 1;
                EditorUtility.SetDirty(urpAsset);
                changed = true;
            }

            if (!Mathf.Approximately(urpAsset.renderScale, 0.68f))
            {
                urpAsset.renderScale = 0.68f;
                EditorUtility.SetDirty(urpAsset);
                changed = true;
            }

            if (!Mathf.Approximately(urpAsset.shadowDistance, 24f))
            {
                urpAsset.shadowDistance = 24f;
                EditorUtility.SetDirty(urpAsset);
                changed = true;
            }

            if (GraphicsSettings.defaultRenderPipeline != urpAsset)
            {
                GraphicsSettings.defaultRenderPipeline = urpAsset;
                changed = true;
            }

            var previousQuality = QualitySettings.GetQualityLevel();
            for (var i = 0; i < QualitySettings.names.Length; i++)
            {
                QualitySettings.SetQualityLevel(i, false);
                if (QualitySettings.renderPipeline != urpAsset)
                {
                    QualitySettings.renderPipeline = urpAsset;
                    changed = true;
                }
            }

            QualitySettings.SetQualityLevel(previousQuality, false);

            if (changed)
            {
                EditorUtility.SetDirty(rendererData);
                EditorUtility.SetDirty(urpAsset);
                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh();
                Debug.Log(
                    "Realities: URP 17 configurato per Vorton Analog Horror (HDR, MSAA off, renderScale 0.68, ombre 24m)!"
                );
            }
            else if (logWhenAlreadyConfigured)
            {
                Debug.Log(
                    "Realities: URP è già configurato come render pipeline attiva con Post-Processing."
                );
            }
#else
            if (logWhenAlreadyConfigured)
            {
                Debug.LogWarning(
                    "Realities: il pacchetto com.unity.render-pipelines.universal non è ancora risolto. Attendi il termine dell'import dei pacchetti."
                );
            }
#endif
        }

        public static void EnsureInputSystemEnabled(bool isManualMenuCall)
        {
            var settingsAssets = AssetDatabase.LoadAllAssetsAtPath(
                "ProjectSettings/ProjectSettings.asset"
            );
            if (settingsAssets == null || settingsAssets.Length == 0)
            {
                return;
            }

            var playerSettings = new SerializedObject(settingsAssets[0]);
            var activeInputProp = playerSettings.FindProperty("activeInputHandler");
            if (activeInputProp == null)
            {
                return;
            }

            if (activeInputProp.intValue == 1)
            {
#if !ENABLE_INPUT_SYSTEM
                Debug.LogWarning(
                    "Realities: activeInputHandler è già impostato su Input System (1), ma Unity non è ancora stato riavviato dopo il cambio. Chiudi e riapri Unity (oppure usa Realities > Input > Riavvia Unity ora) per attivare mouse e tastiera."
                );
#else
                if (isManualMenuCall)
                {
                    Debug.Log(
                        "Realities: Input System è già attivo e pronto (activeInputHandler=1)."
                    );
                }
#endif
                return;
            }

            if (Application.isBatchMode)
            {
                return;
            }

            if (!isManualMenuCall && SessionState.GetBool(InputPromptShownKey, false))
            {
                return;
            }

            SessionState.SetBool(InputPromptShownKey, true);
            var shouldRestart = EditorUtility.DisplayDialog(
                "Realities — Attiva Input System",
                "Per evitare errori di input tra vecchio e nuovo sistema, Unity deve essere riavviato dopo aver attivato l'Input System (activeInputHandler = 1).\n\nVuoi attivarlo e riavviare Unity ora?",
                "Riavvia Unity ora (Consigliato)",
                "Più tardi"
            );

            if (!shouldRestart)
            {
                return;
            }

            activeInputProp.intValue = 1;
            playerSettings.ApplyModifiedProperties();
            AssetDatabase.SaveAssets();
            EditorApplication.OpenProject(Directory.GetCurrentDirectory());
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
