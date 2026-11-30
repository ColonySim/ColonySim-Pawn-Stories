using System;

namespace PawnStories.Simulation
{
    public interface ISimulationPackage
    {
        void Register(ISimulationRegistration registration);
    }

    public sealed class ExtensionPoint<T> where T : class
    {
        public ExtensionPoint(string ownerId, string name)
        {
            OwnerId = ownerId;
            Name = name;
        }

        public string OwnerId { get; }
        public string Name { get; }
    }

    public interface IExtensionResolver
    {
        T Resolve<T>(ExtensionPoint<T> point) where T : class;
    }

    public interface ISimulationRegistration
    {
        void Declare<T>(ExtensionPoint<T> point) where T : class;
        void Provide<T>(ExtensionPoint<T> point, Func<IExtensionResolver, T> create) where T : class;
        void AddSystem(Func<IExtensionResolver, ISimulationSystem> create);
        void AddOperationHandler<T>(string operationId, Func<IExtensionResolver, IOperationHandler<T>> create)
            where T : IScheduledOperationData;
    }
}
