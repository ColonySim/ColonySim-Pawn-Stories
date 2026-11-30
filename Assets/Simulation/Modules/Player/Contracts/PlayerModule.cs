using PawnStories.Simulation;

namespace PawnStories.Player
{
    public interface IPlayerModule : ISimulationPackage
    {
        IPlayerObservation Observation { get; }
    }

    public interface IPlayerObservation
    {
        bool CanObserve(SimObjectId subject);
    }
}
