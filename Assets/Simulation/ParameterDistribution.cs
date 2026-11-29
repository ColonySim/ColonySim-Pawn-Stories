using System;
using System.Collections.Generic;

namespace PawnStories
{
    public enum DistributionKind { Constant, Uniform, Normal, Categories, Quantiles }

    public sealed class ParameterDistribution
    {
        public DistributionKind Kind { get; }
        public float First { get; }
        public float Second { get; }
        public IReadOnlyList<float> Weights { get; }
        readonly double weightTotal;
        readonly float[] quantiles;

        // Equally spaced probabilities, with linear interpolation between their values.
        public ParameterDistribution(float[] quantileValues)
        {
            if (quantileValues == null || quantileValues.Length < 2)
                throw new ArgumentException("Для кривой нужны хотя бы две точки.");
            quantiles = (float[])quantileValues.Clone();
            for (int i = 0; i < quantiles.Length; i++)
                if (!Finite(quantiles[i]) || i > 0 && quantiles[i] < quantiles[i - 1])
                    throw new ArgumentException("Квантильная кривая должна быть неубывающей.");
            Kind = DistributionKind.Quantiles;
            First = quantiles[0];
            Second = quantiles[quantiles.Length - 1];
            Weights = Array.Empty<float>();
        }

        public ParameterDistribution(DistributionKind kind, float first, float second = 0,
            params float[] weights)
        {
            if (!Enum.IsDefined(typeof(DistributionKind), kind) || kind == DistributionKind.Quantiles || !Finite(first) || !Finite(second))
                throw new ArgumentException("Некорректные параметры распределения.");
            if (kind == DistributionKind.Uniform && first >= second ||
                kind == DistributionKind.Normal && second <= 0)
                throw new ArgumentException("Проверьте границы или положительное значение σ.");

            Kind = kind;
            First = first;
            Second = second;
            Weights = Array.AsReadOnly((float[])weights.Clone());
            foreach (float weight in Weights)
            {
                if (!Finite(weight) || weight < 0) throw new ArgumentException("Вес должен быть конечным и неотрицательным.");
                weightTotal += weight;
            }
            if (kind == DistributionKind.Categories && weightTotal <= 0)
                throw new ArgumentException("Задайте хотя бы один положительный вес.");
        }

        internal static bool Finite(float value) => !float.IsNaN(value) && !float.IsInfinity(value);

        public double Draw(Random random)
        {
            switch (Kind)
            {
                case DistributionKind.Constant: return First;
                case DistributionKind.Quantiles:
                    double position = random.NextDouble() * (quantiles.Length - 1);
                    int lower = (int)position;
                    return quantiles[lower] + ((double)quantiles[lower + 1] - quantiles[lower]) * (position - lower);
                case DistributionKind.Uniform: return First + ((double)Second - First) * random.NextDouble();
                case DistributionKind.Normal:
                    double radius = Math.Sqrt(-2 * Math.Log(1 - random.NextDouble()));
                    return First + Second * radius * Math.Cos(2 * Math.PI * random.NextDouble());
                default:
                    double remaining = random.NextDouble() * weightTotal;
                    for (int i = 0; i < Weights.Count; i++)
                    {
                        remaining -= Weights[i];
                        if (remaining < 0) return i;
                    }
                    return Weights.Count - 1;
            }
        }

        // P(X < edge). Atoms on a boundary belong to the bin starting at that boundary.
        public double ProbabilityBelow(double edge) => Below(edge);

        internal double Below(double edge)
        {
            switch (Kind)
            {
                case DistributionKind.Constant: return First < edge ? 1 : 0;
                case DistributionKind.Quantiles:
                    if (edge <= First) return 0;
                    if (edge > Second) return 1;
                    int low = 0, high = quantiles.Length - 1;
                    while (high - low > 1)
                    {
                        int mid = low + (high - low) / 2;
                        if (quantiles[mid] < edge) low = mid;
                        else high = mid;
                    }
                    return (low + (edge - quantiles[low]) / ((double)quantiles[high] - quantiles[low])) / (quantiles.Length - 1);
                case DistributionKind.Uniform:
                    return Math.Max(0, Math.Min(1, (edge - First) / ((double)Second - First)));
                case DistributionKind.Normal:
                    double z = (edge - First) / Second;
                    double t = 1 / (1 + 0.2316419 * Math.Abs(z));
                    double tail = Math.Exp(-z * z / 2) * 0.3989422804014327 *
                        t * (0.319381530 + t * (-0.356563782 + t * (1.781477937 +
                        t * (-1.821255978 + t * 1.330274429))));
                    return z < 0 ? tail : 1 - tail;
                default:
                    double sum = 0;
                    for (int i = 0; i < Weights.Count && i < edge; i++) sum += Weights[i];
                    return sum / weightTotal;
            }
        }
    }
}
