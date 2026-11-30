using System;
using System.Collections.Generic;

namespace PawnStories
{
    public interface IParameterReader
    {
        bool TryRead(string id, out float value);
    }

    // A source can describe an individual, a group, or an explicitly configured intersection.
    public interface IParameterSource
    {
        bool TryDescribe(string id, out ParameterDefinition parameter, out ParameterDistribution distribution);
    }
}
