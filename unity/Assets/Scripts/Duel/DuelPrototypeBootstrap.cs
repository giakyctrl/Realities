using Realities.Unity.World;
using UnityEngine;

namespace Realities.Unity.Duel
{
    public static class DuelPrototypeBootstrap
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void EnsurePrototypeExists()
        {
            var existingTable = Object.FindAnyObjectByType<DuelTable3DController>();
            if (existingTable != null)
            {
                return;
            }

            var session = Object.FindAnyObjectByType<DuelSessionController>();
            GameObject root;
            if (session == null)
            {
                root = new GameObject("RealitiesDuelPrototype");
                session = root.AddComponent<DuelSessionController>();
            }
            else
            {
                root = session.gameObject;
            }

            var hideout = root.GetComponent<SecretHideoutBuilder>();
            if (hideout == null)
            {
                hideout = root.AddComponent<SecretHideoutBuilder>();
            }

            hideout.BuildHideoutIfNeeded();

            var camController = root.GetComponent<HideoutCameraAndPlayerController>();
            if (camController == null)
            {
                camController = root.AddComponent<HideoutCameraAndPlayerController>();
            }

            camController.Initialize(hideout);

            var animator = root.GetComponent<DuelAnimationDirector>();
            if (animator == null)
            {
                animator = root.AddComponent<DuelAnimationDirector>();
            }

            animator.Initialize(camController);

            var table = root.GetComponent<DuelTable3DController>();
            if (table == null)
            {
                table = root.AddComponent<DuelTable3DController>();
            }

            table.Initialize(session, hideout, camController, animator);

            var hud = root.GetComponent<DuelTableHud>();
            if (hud == null)
            {
                hud = root.AddComponent<DuelTableHud>();
            }

            hud.Initialize(session, table, camController, hideout);
            table.SetHud(hud);
            camController.SetHud(hud);
        }
    }
}
