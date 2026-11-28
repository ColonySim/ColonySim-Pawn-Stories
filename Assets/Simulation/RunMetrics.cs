using System;

namespace PawnStories
{
    public sealed class RunMetrics
    {
        readonly double[] stepHistory = new double[256];
        public double TaskMs { get; private set; }
        public double ChoiceMs { get; private set; }
        public double ExecutionMs { get; private set; }
        public long AllocatedBytes { get; private set; }
        public int Steps { get; private set; }
        public double TotalMs { get; private set; }

        internal void Record(double tasks, double choice, double execution, long allocated)
        {
            TaskMs = tasks;
            ChoiceMs = choice;
            ExecutionMs = execution;
            AllocatedBytes = allocated;
            double total = tasks + choice + execution;
            TotalMs += total;
            stepHistory[Steps % stepHistory.Length] = total;
            Steps++;
        }

        public double Percentile(double fraction)
        {
            int count = Math.Min(Steps, stepHistory.Length);
            if (count == 0) return 0;
            var sample = new double[count];
            Array.Copy(stepHistory, sample, count);
            Array.Sort(sample);
            return sample[Math.Max(0, (int)Math.Ceiling(count * fraction) - 1)];
        }
    }
}
