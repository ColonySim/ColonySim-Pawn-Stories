using System;
using System.Collections.Generic;

namespace PawnStories
{
    // Later providers override earlier ones. An explicit selection survives further installations.
    public sealed class StrategySlot<T> where T : class
    {
        readonly List<(string Id, T Implementation)> providers = new List<(string, T)>();
        string selected;
        T fallback;
        public string ActiveProvider => selected ?? (providers.Count == 0 ? null : providers[providers.Count - 1].Id);

        public StrategySlot(T fallback) => this.fallback = fallback;

        public T Active
        {
            get
            {
                if (selected != null) return providers[Find(selected)].Implementation;
                return providers.Count == 0 ? fallback : providers[providers.Count - 1].Implementation;
            }
        }

        public void Install(string id, T implementation)
        {
            if (string.IsNullOrWhiteSpace(id)) throw new ArgumentException("Missing provider ID.", nameof(id));
            if (implementation == null) throw new ArgumentNullException(nameof(implementation));
            int index = Find(id);
            if (index < 0) providers.Add((id, implementation));
            else providers[index] = (id, implementation);
        }

        public void Select(string id)
        {
            if (id != null && Find(id) < 0) throw new KeyNotFoundException(id);
            selected = id;
        }

        public void Move(string id, int priorityIndex)
        {
            int current = Find(id);
            if (current < 0) throw new KeyNotFoundException(id);
            if (priorityIndex < 0 || priorityIndex >= providers.Count)
                throw new ArgumentOutOfRangeException(nameof(priorityIndex));
            var provider = providers[current];
            providers.RemoveAt(current);
            providers.Insert(priorityIndex, provider);
        }

        public bool Remove(string id)
        {
            int index = Find(id);
            if (index < 0) return false;
            providers.RemoveAt(index);
            if (selected == id) selected = null;
            return true;
        }

        internal void Reset(T implementation)
        {
            providers.Clear();
            selected = null;
            fallback = implementation;
        }

        int Find(string id) => providers.FindIndex(provider => provider.Id == id);
    }
}
