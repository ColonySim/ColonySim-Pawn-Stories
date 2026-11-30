using System;

namespace PawnStories.Simulation
{
    public readonly struct SimObjectId
    {
        public SimObjectId(Guid value) => Value = value;

        public Guid Value { get; }
    }

    public sealed class SimObject
    {
        public SimObject(SimObjectId id) => Id = id;

        public SimObjectId Id { get; }
    }

    public interface ISimComponent { }

    public interface IObjectReader
    {
        bool Contains(SimObjectId id);
        bool TryGetComponent<T>(SimObjectId id, out T component) where T : ISimComponent;
    }

    public interface IObjectStore : IObjectReader
    {
        SimObject Create();
        void Remove(SimObjectId id);
        void SetComponent<T>(SimObjectId id, T component) where T : ISimComponent;
        void RemoveComponent<T>(SimObjectId id) where T : ISimComponent;
    }
}
