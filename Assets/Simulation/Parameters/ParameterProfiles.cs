using System;
using System.Collections.Generic;

namespace PawnStories
{
    // Profiles are ordered from specific to general, e.g. a known intersection, then a population.
    public sealed class ParameterProfiles : IParameterSource
    {
        readonly IParameterSource[] sources;
        public ParameterProfiles(params IParameterSource[] sources)
        {
            this.sources = (IParameterSource[])sources.Clone();
            foreach (var source in this.sources)
                if (source == null) throw new ArgumentNullException(nameof(sources));
        }

        public bool TryDescribe(string id, out ParameterDefinition parameter, out ParameterDistribution distribution)
        {
            foreach (var source in sources)
                if (source.TryDescribe(id, out parameter, out distribution)) return true;
            parameter = null;
            distribution = null;
            return false;
        }
    }
}
