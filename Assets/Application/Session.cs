using PawnStories.Simulation;

namespace PawnStories.Application
{
    public interface ISimulationSession
    {
        SimulationTime Now { get; }
        void Step();
        bool CanObserve(SimObjectId subject);
    }

    public interface ISessionBuilder
    {
        ISimulationSession Build(ISimulationConfiguration configuration);
    }
}
