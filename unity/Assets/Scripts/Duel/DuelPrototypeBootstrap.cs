using UnityEngine;

namespace Realities.Unity.Duel
{
    public static class DuelPrototypeBootstrap
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void EnsurePrototypeExists()
        {
            if (Object.FindObjectOfType<DuelSessionController>() != null)
            {
                return;
            }

            var root = new GameObject("RealitiesDuelPrototype");
            root.AddComponent<DuelSessionController>();
            root.AddComponent<DuelPrototypeHud>();
        }
    }
}
