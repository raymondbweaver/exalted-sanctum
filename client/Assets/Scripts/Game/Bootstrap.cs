using UnityEngine;

namespace ExaltedSanctum.Game
{
    public static class Bootstrap
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Start()
        {
            if (Object.FindAnyObjectByType<GameClient>() != null) return;
            var go = new GameObject("GameClient");
            go.AddComponent<GameClient>();
            Object.DontDestroyOnLoad(go);
        }
    }
}
// Last modified by raymond at 9:47 PM EST December 6th, 2026
