using System;
using System.Collections.Generic;

namespace PawnStories
{
    public sealed class ParameterDefinition
    {
        public string Id { get; }
        public string Name { get; private set; }
        public ParameterKind Kind { get; }
        public float HourlyChange { get; private set; }
        public bool Enabled { get; internal set; } = true;
        public float Min { get; }
        public float Max { get; }
        public bool Changes { get; }
        public int CategoryCount { get; }

        public ParameterDefinition(string id, float min, float max, bool changes, int categories = 0,
            string name = null, ParameterKind kind = ParameterKind.Trait, float hourlyChange = 0)
        {
            if (string.IsNullOrWhiteSpace(id) || !ParameterDistribution.Finite(min) ||
                !ParameterDistribution.Finite(max) || min >= max || categories < 0 ||
                (categories != 0 && (categories < 2 || min != 0 || max != categories - 1 || changes)))
                throw new ArgumentException("Некорректное описание параметра.");
            if (!Enum.IsDefined(typeof(ParameterKind), kind) ||
                (kind == ParameterKind.Need && (!changes || categories != 0)) ||
                (kind == ParameterKind.Skill && categories != 0))
                throw new ArgumentException("Потребность должна быть изменяемой, а навыки и потребности — числовыми.");
            Id = id.Trim();
            Kind = kind;
            Min = min;
            Max = max;
            Changes = changes;
            CategoryCount = categories;
            Configure(name ?? Id, hourlyChange);
        }

        internal void Configure(string name, float hourlyChange)
        {
            if (string.IsNullOrWhiteSpace(name) || !ParameterDistribution.Finite(hourlyChange) ||
                (!Changes && hourlyChange != 0))
                throw new ArgumentException("Проверьте название и изменение за час.");
            Name = name.Trim();
            HourlyChange = hourlyChange;
        }

        internal float Bound(double value) => (float)Math.Max(Min, Math.Min(Max, value));
    }

    public sealed class DGroup
    {
        public string Name { get; }
        public DGroup(string name)
        {
            if (string.IsNullOrWhiteSpace(name)) throw new ArgumentException("Задайте название группы.");
            Name = name.Trim();
        }
    }

    public interface IParameterGeneratorMod
    {
        string Version { get; }
        float Generate(ParameterDefinition parameter, ParameterDistribution distribution, Random random);
        double ProbabilityBelow(ParameterDefinition parameter, ParameterDistribution distribution, double edge);
    }

    public sealed class StatisticalParameterGenerator : IParameterGeneratorMod
    {
        public string Version => "statistical/1";
        public float Generate(ParameterDefinition parameter, ParameterDistribution distribution, Random random) =>
            parameter.Bound(distribution.Draw(random));

        public double ProbabilityBelow(ParameterDefinition parameter, ParameterDistribution distribution, double edge) => distribution.Below(edge);
    }

    public sealed class UniformParameterGenerator : IParameterGeneratorMod
    {
        public string Version => "uniform/1";

        public float Generate(ParameterDefinition parameter, ParameterDistribution distribution, Random random) =>
            parameter.CategoryCount > 0 ? random.Next(parameter.CategoryCount) :
                parameter.Bound(parameter.Min + ((double)parameter.Max - parameter.Min) * random.NextDouble());

        public double ProbabilityBelow(ParameterDefinition parameter, ParameterDistribution distribution, double edge)
        {
            if (parameter.CategoryCount > 0)
                return Math.Max(0, Math.Min(1, Math.Ceiling(edge) / parameter.CategoryCount));
            return Math.Max(0, Math.Min(1, (edge - parameter.Min) / ((double)parameter.Max - parameter.Min)));
        }
    }

    public sealed class PopulationBatch
    {
        readonly Dictionary<string, ParameterColumn> columns = new Dictionary<string, ParameterColumn>();
        readonly ParameterColumn[] ordered;
        readonly Random random;

        public int FirstId { get; }
        public int Seed { get; }
        public DGroup Group { get; }
        public int Capacity { get; }
        public int Count { get; private set; }
        public IParameterGeneratorMod Generator { get; }
        public long ValueBytes { get; }

        public PopulationBatch(int firstId, int count, int seed, DGroup group,
            IEnumerable<ParameterDefinition> definitions, Func<string, ParameterDistribution> distribution,
            IParameterGeneratorMod generator)
        {
            if (firstId < 0 || count < 1 || (long)firstId + count > int.MaxValue)
                throw new ArgumentOutOfRangeException(nameof(count));
            FirstId = firstId;
            Seed = seed;
            Group = group ?? throw new ArgumentNullException(nameof(group));
            Generator = generator ?? throw new ArgumentNullException(nameof(generator));
            Capacity = count;
            random = new Random(seed);
            var schema = new List<(ParameterDefinition Definition, ParameterDistribution Distribution)>();
            var ids = new HashSet<string>();
            foreach (var definition in definitions)
            {
                if (!ids.Add(definition.Id)) throw new ArgumentException($"Повторяющийся ID {definition.Id}.");
                var model = distribution(definition.Id);
                if (model == null || (definition.CategoryCount == 0
                    ? model.Kind == DistributionKind.Categories
                    : model.Kind != DistributionKind.Categories || model.Weights.Count != definition.CategoryCount))
                    throw new ArgumentException($"Распределение не подходит параметру {definition.Id}.");
                schema.Add((definition, model));
            }
            ordered = new ParameterColumn[schema.Count];
            for (int i = 0; i < schema.Count; i++)
            {
                var entry = schema[i];
                ordered[i] = new ParameterColumn(entry.Definition, entry.Distribution, count);
                columns.Add(entry.Definition.Id, ordered[i]);
                ValueBytes += (long)count * sizeof(float) * (entry.Definition.Changes ? 2 : 1);
            }
        }

        public ParameterColumn Find(string id) => columns.TryGetValue(id, out var column) ? column : null;

        public void GenerateNext(int limit)
        {
            if (limit < 1) throw new ArgumentOutOfRangeException(nameof(limit));
            int end = Count + Math.Min(limit, Capacity - Count);
            while (Count < end)
            {
                foreach (var column in ordered)
                    column.SetInitial(Count, Generator.Generate(column.Definition, column.Distribution, random));
                Count++;
            }
        }

    }

    public sealed class ParameterColumn
    {
        readonly float[] initial;
        readonly float[] current;

        public ParameterDefinition Definition { get; }
        public ParameterDistribution Distribution { get; }

        internal ParameterColumn(ParameterDefinition definition, ParameterDistribution distribution, int count)
        {
            Definition = definition;
            Distribution = distribution;
            initial = new float[count];
            current = definition.Changes ? new float[count] : initial;
        }

        public float Read(int row, bool original) => original ? initial[row] : current[row];
        internal void SetInitial(int row, float value) => current[row] = initial[row] = value;
        internal void Change(int row, double delta) => current[row] = Definition.Bound((double)current[row] + delta);
    }
}
