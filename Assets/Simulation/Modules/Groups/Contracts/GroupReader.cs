using PawnStories.Simulation;

namespace PawnStories.Groups
{
    public interface IGroupReader
    {
        int MemberCount(SimObjectId group);
        bool IsKnownMember(SimObjectId group, SimObjectId member);
    }

    public interface IGroupMembership
    {
        // Revealing membership preserves population size and the current execution model.
        void RevealMember(SimObjectId group, SimObjectId member);
    }

    public static class GroupExtensions
    {
        public const string ModuleId = "pawnstories.groups";
        public static readonly ExtensionPoint<IGroupReader> Reader =
            new ExtensionPoint<IGroupReader>(ModuleId, "reader");
    }
}
