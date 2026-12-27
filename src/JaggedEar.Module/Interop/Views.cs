using System.Collections.Generic;
using Handelabra;
using Handelabra.SpiritIsland.View;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace JaggedEar.Module.Interop
{
    /// <summary>
    /// The game's live view controllers: each scene has one on a root object, and a modal (Options) adds
    /// its scene over the one beneath. Gathered when a scene loads or unloads, so a screen asks for its
    /// own every frame without searching.
    /// </summary>
    internal static class Views
    {
        private static readonly List<MonoBehaviour> _live = new List<MonoBehaviour>();

        public static void Start()
        {
            SceneManager.sceneLoaded += OnLoaded;
            SceneManager.sceneUnloaded += OnUnloaded;
            Gather();
        }

        public static void Stop()
        {
            SceneManager.sceneLoaded -= OnLoaded;
            SceneManager.sceneUnloaded -= OnUnloaded;
            _live.Clear();
        }

        /// <summary>The live controller of a type, or null.</summary>
        public static T Get<T>() where T : MonoBehaviour
        {
            foreach (var view in _live)
                if (view is T found && found != null && found.isActiveAndEnabled) return found;
            return null;
        }

        private static void OnLoaded(Scene scene, LoadSceneMode mode) => Gather();
        private static void OnUnloaded(Scene scene) => Gather();

        private static void Gather()
        {
            _live.Clear();
            for (int i = 0; i < SceneManager.sceneCount; i++)
            {
                var scene = SceneManager.GetSceneAt(i);
                if (!scene.isLoaded) continue;
                foreach (var root in scene.GetRootGameObjects())
                    {
                        _live.AddRange(root.GetComponentsInChildren<ViewController>(true));
                        _live.AddRange(root.GetComponentsInChildren<GameViewController>(true)); // the one with a base of its own
                    }
            }
        }
    }
}
