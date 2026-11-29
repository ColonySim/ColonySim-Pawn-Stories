using System;
using System.Collections.Generic;

namespace PawnStories
{
    public sealed class ParameterResolver
    {
        readonly int actorSeed;
        readonly IParameterSource source;
        public StrategySlot<IParameterGeneratorMod> Generator { get; }

        public ParameterResolver(int worldSeed, int actorId, IParameterSource source, IParameterGeneratorMod generator)
        {
            actorSeed = unchecked(worldSeed * 397 ^ actorId);
            this.source = source;
            Generator = new StrategySlot<IParameterGeneratorMod>(generator ?? throw new ArgumentNullException(nameof(generator)));
        }

        internal bool TryGenerate(string id, out ParameterDefinition definition, out float value)
        {
            definition = null;
            value = default;
            if (source == null || !source.TryDescribe(id, out definition, out var distribution)) return false;
            int seed = actorSeed;
            foreach (char ch in id) seed = unchecked(seed * 16777619 ^ ch);
            value = Generator.Active.Generate(definition, distribution, new Random(seed));
            return true;
        }
    }
}
