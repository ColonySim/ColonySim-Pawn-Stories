using System.Collections.Generic;
using PawnStories.Simulation;

namespace PawnStories.Pawns
{
    public interface IDecisionOption
    {
        string Id { get; }
        int Priority { get; }
    }

    public interface IDecisionContext
    {
        SimObjectId Subject { get; }

        // The provider interprets what is available for this subject.
        IReadOnlyList<IDecisionOption> Options { get; }
    }

    public interface IDecisionStrategy
    {
        // A successful choice is one of the options supplied in the context.
        bool TryChoose(IDecisionContext context, out IDecisionOption choice);
    }

    public static class PawnExtensions
    {
        public const string ModuleId = "pawnstories.pawns";
        public static readonly ExtensionPoint<IDecisionStrategy> Decision =
            new ExtensionPoint<IDecisionStrategy>(ModuleId, "decision");
    }
}
