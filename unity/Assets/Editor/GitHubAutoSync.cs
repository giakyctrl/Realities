using System;
using System.Diagnostics;
using System.IO;
using UnityEditor;
using UnityEngine;
using Debug = UnityEngine.Debug;

namespace Realities.Unity.Editor
{
    [InitializeOnLoad]
    public static class GitHubAutoSync
    {
        private const string EnabledPrefKey = "Realities.GitHubAutoSyncEnabled";
        private const string SessionCheckedKey = "Realities.GitHubAutoSyncCheckedThisSession";
        private const string ToggleMenuPath =
            "Realities/GitHub/Sincronizzazione Automatica all'Avvio";

        static GitHubAutoSync()
        {
            EditorApplication.delayCall += TryAutoSyncOnStartup;
        }

        private static bool IsEnabled
        {
            get { return EditorPrefs.GetBool(EnabledPrefKey, true); }
            set { EditorPrefs.SetBool(EnabledPrefKey, value); }
        }

        private static void TryAutoSyncOnStartup()
        {
            if (
                !IsEnabled
                || Application.isBatchMode
                || EditorApplication.isPlayingOrWillChangePlaymode
                || SessionState.GetBool(SessionCheckedKey, false)
            )
            {
                return;
            }

            SessionState.SetBool(SessionCheckedKey, true);
            SyncFromGitHub(false);
        }

        [MenuItem("Realities/GitHub/Sincronizza da GitHub ora (git pull)")]
        public static void SyncFromGitHubMenu()
        {
            SyncFromGitHub(true);
        }

        [MenuItem(ToggleMenuPath)]
        public static void ToggleAutoSync()
        {
            IsEnabled = !IsEnabled;
            Menu.SetChecked(ToggleMenuPath, IsEnabled);
            Debug.Log("Realities GitHub Auto-Sync " + (IsEnabled ? "ATTIVATO." : "DISATTIVATO."));
        }

        [MenuItem(ToggleMenuPath, true)]
        public static bool ToggleAutoSyncValidate()
        {
            Menu.SetChecked(ToggleMenuPath, IsEnabled);
            return true;
        }

        public static void SyncFromGitHub(bool isManual)
        {
            var repoRoot = FindRepoRoot();
            if (string.IsNullOrEmpty(repoRoot))
            {
                if (isManual)
                {
                    Debug.LogWarning(
                        "Realities GitHub Sync: cartella .git non trovata sopra il progetto Unity."
                    );
                }

                return;
            }

            if (!RunGit(repoRoot, "fetch origin", out _, out var fetchErr))
            {
                if (isManual)
                {
                    Debug.LogWarning("Realities GitHub Sync (fetch fallito): " + fetchErr);
                }

                return;
            }

            if (
                !RunGit(repoRoot, "rev-list --count HEAD..@{u}", out var behindOut, out _)
                || !int.TryParse(behindOut.Trim(), out var behindCount)
            )
            {
                if (isManual)
                {
                    Debug.Log(
                        "Realities GitHub Sync: nessun branch upstream configurato sul branch locale corrente."
                    );
                }

                return;
            }

            if (behindCount <= 0)
            {
                if (isManual)
                {
                    Debug.Log("Realities GitHub Sync: il progetto è già aggiornato con GitHub!");
                }

                return;
            }

            if (!isManual && RunGit(repoRoot, "status --porcelain", out var statusOut, out _))
            {
                if (!string.IsNullOrWhiteSpace(statusOut))
                {
                    Debug.LogWarning(
                        "Realities GitHub Sync: ci sono "
                            + behindCount
                            + " nuovi commit su GitHub, ma hai modifiche locali non salvate. Usa 'Realities > GitHub > Sincronizza da GitHub ora' quando vuoi fare pull."
                    );
                    return;
                }
            }

            if (RunGit(repoRoot, "pull --ff-only", out var pullOut, out var pullErr))
            {
                AssetDatabase.Refresh();
                Debug.Log(
                    "Realities GitHub Sync: scaricati "
                        + behindCount
                        + " nuovi commit da GitHub e aggiornato Unity!\n"
                        + pullOut.Trim()
                );
            }
            else
            {
                Debug.LogWarning(
                    "Realities GitHub Sync (git pull --ff-only non riuscito): " + pullErr.Trim()
                );
            }
        }

        private static string FindRepoRoot()
        {
            var directory = Directory.GetParent(Application.dataPath);
            while (directory != null)
            {
                if (Directory.Exists(Path.Combine(directory.FullName, ".git")))
                {
                    return directory.FullName;
                }

                directory = directory.Parent;
            }

            return string.Empty;
        }

        private static bool RunGit(
            string workingDirectory,
            string arguments,
            out string stdout,
            out string stderr
        )
        {
            stdout = string.Empty;
            stderr = string.Empty;

            try
            {
                var startInfo = new ProcessStartInfo
                {
                    FileName = "git",
                    Arguments = arguments,
                    WorkingDirectory = workingDirectory,
                    UseShellExecute = false,
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                    CreateNoWindow = true,
                };

                using (var process = Process.Start(startInfo))
                {
                    if (process == null)
                    {
                        return false;
                    }

                    stdout = process.StandardOutput.ReadToEnd();
                    stderr = process.StandardError.ReadToEnd();
                    process.WaitForExit(15000);
                    return process.HasExited && process.ExitCode == 0;
                }
            }
            catch (Exception ex)
            {
                stderr = ex.Message;
                return false;
            }
        }
    }
}
