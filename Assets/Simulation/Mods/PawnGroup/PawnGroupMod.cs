using System;
using System.Collections.Generic;
using PawnStories.Groups;
using PawnStories.Pawns;
using PawnStories.Simulation;

namespace PawnStories.Mods.PawnGroup
{
    public sealed class PawnGroupMod : ISimulationPackage
    {
        public void Register(ISimulationRegistration registration) => throw new NotImplementedException();
    }

    internal sealed class GroupDecisionContext : IDecisionContext
    {
        public GroupDecisionContext(SimObjectId subject, IGroupReader groups)
        {
            Subject = subject;
            Groups = groups;
        }

        public SimObjectId Subject { get; }
        public IReadOnlyList<IDecisionOption> Options => throw new NotImplementedException();

        private IGroupReader Groups { get; }
    }
}
