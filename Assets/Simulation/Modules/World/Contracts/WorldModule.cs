using PawnStories.Simulation;

namespace PawnStories.World
{
    public interface IWorldModule : ISimulationPackage { }

    public readonly struct LocationId
    {
        public LocationId(string value) => Value = value;

        public string Value { get; }
    }

    public interface ILocationQuery
    {
        // False means the object has no known location in this world.
        bool TryGetLocation(SimObjectId subject, out LocationId location);
    }

    public static class WorldExtensions
    {
        public static readonly ExtensionPoint<ILocationQuery> LocationQuery =
            new ExtensionPoint<ILocationQuery>("pawnstories.world", "location-query");
    }
}
