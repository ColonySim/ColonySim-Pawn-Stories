using System;
using System.Collections.Generic;

namespace PawnStories
{
    public sealed class ParameterSchema : IParameterSource
    {
        readonly Dictionary<string, (ParameterDefinition, ParameterDistribution)> schema =
            new Dictionary<string, (ParameterDefinition, ParameterDistribution)>();
        public void Define(ParameterDefinition parameter, ParameterDistribution distribution)
        {
            if (parameter == null || distribution == null) throw new ArgumentNullException();
            if ((distribution.Kind == DistributionKind.Categories) != (parameter.CategoryCount > 0) ||
                parameter.CategoryCount > 0 && distribution.Weights.Count != parameter.CategoryCount)
                throw new ArgumentException("Distribution does not match the parameter.");
            schema.Add(parameter.Id, (parameter, distribution));
        }

        public bool TryDescribe(string id, out ParameterDefinition parameter, out ParameterDistribution distribution)
        {
            bool found = schema.TryGetValue(id, out var entry);
            (parameter, distribution) = entry;
            return found;
        }
    }
}
