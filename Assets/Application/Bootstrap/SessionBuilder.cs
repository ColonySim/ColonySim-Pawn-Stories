using System;
using PawnStories.Application;

namespace PawnStories.Bootstrap
{
    public sealed class SessionBuilder : ISessionBuilder
    {
        public SessionBuilder(IPackageCatalog catalog) => Catalog = catalog;

        private IPackageCatalog Catalog { get; }

        public ISimulationSession Build(ISimulationConfiguration configuration) =>
            throw new NotImplementedException();
    }
}
