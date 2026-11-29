using System;
using System.Collections.Generic;
using UnityEngine;

namespace PawnStories
{
    [RequireComponent(typeof(PawnStoriesRoot))]
    public abstract class SceneModule : MonoBehaviour
    {
        public abstract void Install(SceneServices services);
        public virtual void Connect(SceneServices services) { }
    }

    public sealed class SceneServices
    {
        readonly Dictionary<Type, object> services = new Dictionary<Type, object>();

        public void Add<T>(T service) where T : class
        {
            if (service == null) throw new ArgumentNullException(nameof(service));
            if (services.ContainsKey(typeof(T)))
                throw new InvalidOperationException($"Два активных модуля предоставляют {typeof(T).Name}.");
            services.Add(typeof(T), service);
        }

        public T Get<T>() where T : class =>
            services.TryGetValue(typeof(T), out var service) ? (T)service : null;
    }
}
