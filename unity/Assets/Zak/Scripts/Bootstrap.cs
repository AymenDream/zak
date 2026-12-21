using UnityEngine;

namespace Zak
{
    /// <summary>Si la scène ouverte ne contient pas encore le jeu, on l'ajoute au lancement (Play).</summary>
    public static class Bootstrap
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (Object.FindAnyObjectByType<ZakGame>() == null)
                new GameObject("Zak").AddComponent<ZakGame>();
        }
    }
}
