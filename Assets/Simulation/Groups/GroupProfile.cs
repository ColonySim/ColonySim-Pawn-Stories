using System;
using System.Collections.Generic;

namespace PawnStories
{
    public sealed class GroupProfile : IParameterSource
    {
        public GroupMembership Members { get; }
        public ParameterSchema Schema { get; } = new ParameterSchema();
        public int Count => Members.Count;
        public int BackgroundCount => Members.BackgroundCount;

        public GroupProfile(int count) => Members = new GroupMembership(count);

        public void Define(ParameterDefinition parameter, ParameterDistribution distribution) =>
            Schema.Define(parameter, distribution);

        public bool TryDescribe(string id, out ParameterDefinition parameter, out ParameterDistribution distribution) =>
            Schema.TryDescribe(id, out parameter, out distribution);

        public bool RevealMember(int actorId) => Members.RevealMember(actorId);

        // Expected count among the still anonymous members under this profile.
        public double EstimateBackgroundBelow(string id, double edge, IParameterGeneratorMod generator)
            => BackgroundCount * ProbabilityBelow(id, edge, generator);

        public double ProbabilityBelow(string id, double edge, IParameterGeneratorMod generator)
        {
            if (generator == null) throw new ArgumentNullException(nameof(generator));
            if (double.IsNaN(edge)) throw new ArgumentOutOfRangeException(nameof(edge));
            if (!TryDescribe(id, out var parameter, out var distribution)) throw new KeyNotFoundException(id);
            if (edge <= parameter.Min) return 0;
            if (edge > parameter.Max) return 1;
            double result = generator.ProbabilityBelow(parameter, distribution, edge);
            if (!(result >= 0 && result <= 1)) throw new InvalidOperationException("Invalid group probability.");
            return result;
        }
    }
}
