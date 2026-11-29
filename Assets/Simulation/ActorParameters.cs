using System;
using System.Collections.Generic;

namespace PawnStories
{
    public sealed class ActorParameters : IParameterReader
    {
        readonly Dictionary<string, (ParameterDefinition Definition, float Value)> known =
            new Dictionary<string, (ParameterDefinition, float)>();
        public ParameterResolver Resolver { get; }

        public ActorParameters(int worldSeed, int actorId, IParameterSource source, IParameterGeneratorMod generator)
        {
            Resolver = new ParameterResolver(worldSeed, actorId, source, generator);
        }

        public bool TryRead(string id, out float value)
        {
            bool found = known.TryGetValue(id, out var entry);
            value = entry.Value;
            return found;
        }

        public bool TryResolve(string id, out float value)
        {
            if (TryRead(id, out value)) return true;
            if (!Resolver.TryGenerate(id, out var definition, out value)) return false;
            SetKnown(definition, value);
            return true;
        }

        public void SetKnown(ParameterDefinition definition, float value)
        {
            if (definition == null) throw new ArgumentNullException(nameof(definition));
            if (!ParameterDistribution.Finite(value) || value < definition.Min || value > definition.Max ||
                definition.CategoryCount > 0 && value != Math.Floor(value))
                throw new ArgumentOutOfRangeException(nameof(value));
            known[definition.Id] = (definition, value);
        }

        public void Change(string id, float delta)
        {
            if (!ParameterDistribution.Finite(delta)) throw new ArgumentOutOfRangeException(nameof(delta));
            if (!TryResolve(id, out float value)) throw new KeyNotFoundException(id);
            var definition = known[id].Definition;
            if (definition.Changes) known[id] = (definition, definition.Bound((double)value + delta));
        }
    }
}
