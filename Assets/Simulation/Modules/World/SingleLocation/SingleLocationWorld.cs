using System;
using PawnStories.Simulation;

namespace PawnStories.World
{
    public sealed class SingleLocationWorld : IWorldModule, ILocationQuery
    {
        public void Register(ISimulationRegistration registration) => throw new NotImplementedException();

        public bool TryGetLocation(SimObjectId subject, out LocationId location) =>
            throw new NotImplementedException();
    }
}
