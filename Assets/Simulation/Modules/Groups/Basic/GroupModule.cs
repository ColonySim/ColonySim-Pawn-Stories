using System;
using PawnStories.Simulation;

namespace PawnStories.Groups
{
    public sealed class GroupModule : ISimulationPackage
    {
        public void Register(ISimulationRegistration registration) => throw new NotImplementedException();
    }

    internal sealed class GroupMembership : IGroupReader, IGroupMembership
    {
        public int MemberCount(SimObjectId group) => throw new NotImplementedException();

        public bool IsKnownMember(SimObjectId group, SimObjectId member) =>
            throw new NotImplementedException();

        public void RevealMember(SimObjectId group, SimObjectId member) =>
            throw new NotImplementedException();
    }
}
