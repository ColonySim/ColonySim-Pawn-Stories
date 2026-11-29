using System;
using UnityEngine;

namespace PawnStories
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(StoryView))]
    [AddComponentMenu("Pawn Stories/Simulation Root")]
    public sealed class PawnStoriesRoot : MonoBehaviour
    {
        public SceneServices Current { get; private set; }
        public string ConfigurationError { get; private set; }

        void Start() => Rebuild();

        public SceneServices Compose()
        {
            var next = new SceneServices();
            var modules = GetComponents<SceneModule>();
            foreach (var module in modules)
                if (module.isActiveAndEnabled) module.Install(next);
            foreach (var module in modules)
                if (module.isActiveAndEnabled) module.Connect(next);
            return next;
        }

        [ContextMenu("Пересобрать симуляцию")]
        public void Rebuild()
        {
            if (!Application.isPlaying) return;
            try
            {
                Current = Compose();
                ConfigurationError = null;
            }
            catch (Exception ex)
            {
                ConfigurationError = ex.Message;
                Debug.LogException(ex, this);
            }
        }
    }
}
