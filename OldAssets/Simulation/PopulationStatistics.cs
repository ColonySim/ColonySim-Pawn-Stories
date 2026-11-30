using System;
using System.Collections.Generic;

namespace PawnStories
{
    public sealed class PopulationStatistics
    {
        public int Count { get; private set; }
        public int Missing { get; private set; }
        public double Mean { get; private set; }
        public double Deviation => Count == 0 ? 0 : Math.Sqrt(Math.Max(0, squaredDeviation / Count));
        public float Min { get; private set; } = float.PositiveInfinity;
        public float Max { get; private set; } = float.NegativeInfinity;
        public int[] Observed { get; }
        public double[] Expected { get; }
        public double[] Edges { get; }
        double squaredDeviation;

        public PopulationStatistics(ParameterDefinition parameter, IEnumerable<PopulationBatch> batches, bool original)
        {
            int bins = parameter.CategoryCount == 0 ? 16 : parameter.CategoryCount;
            Observed = new int[bins];
            Expected = new double[bins];
            Edges = new double[bins + 1];
            for (int i = 0; i <= bins; i++)
                Edges[i] = parameter.CategoryCount == 0
                    ? parameter.Min + ((double)parameter.Max - parameter.Min) * i / bins : i;
            Edges[bins] = parameter.CategoryCount == 0 ? parameter.Max : bins;

            foreach (var batch in batches)
            {
                var column = batch.Find(parameter.Id);
                if (column == null)
                {
                    Missing += batch.Count;
                    continue;
                }

                for (int row = 0; row < batch.Count; row++)
                {
                    float value = column.Read(row, original);
                    int bin = parameter.CategoryCount == 0
                        ? (int)(((double)value - Edges[0]) * bins / (Edges[bins] - Edges[0]))
                        : (int)value;
                    Observed[Math.Max(0, Math.Min(bins - 1, bin))]++;
                    Count++;
                    double delta = value - Mean;
                    Mean += delta / Count;
                    squaredDeviation += delta * (value - Mean);
                    Min = Math.Min(Min, value);
                    Max = Math.Max(Max, value);
                }

                double preceding = 0;
                for (int i = 0; i < bins; i++)
                {
                    double cumulative = i + 1 == bins ? 1 :
                        batch.Generator.ProbabilityBelow(column.Definition, column.Distribution, Edges[i + 1]);
                    Expected[i] += (cumulative - preceding) * batch.Count;
                    preceding = cumulative;
                }
            }
        }
    }
}
