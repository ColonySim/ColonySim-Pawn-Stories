using System;
using PawnStories.Simulation;

namespace PawnStories.Pawns
{
    public sealed class PawnModule : ISimulationPackage
    {
        public void Register(ISimulationRegistration registration) => throw new NotImplementedException();
    }

    internal sealed class BasicDecisionStrategy : IDecisionStrategy
    {
        public bool TryChoose(IDecisionContext context, out IDecisionOption choice) =>
            throw new NotImplementedException();
    }
}
