using System;
using PawnStories.Simulation;

namespace PawnStories.Player
{
    public sealed class ObserverPlayer : IPlayerModule, IPlayerObservation
    {
        public IPlayerObservation Observation => this;

        public void Register(ISimulationRegistration registration) => throw new NotImplementedException();

        public bool CanObserve(SimObjectId subject) => throw new NotImplementedException();
    }
}
