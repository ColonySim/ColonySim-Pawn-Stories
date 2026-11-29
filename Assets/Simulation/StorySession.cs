using System;
using System.Collections.Generic;
using System.Diagnostics;

namespace PawnStories
{
    public sealed class StorySession
    {
        readonly List<Pawn> pawns = new List<Pawn>();
        readonly TaskBoard board = new TaskBoard();
        readonly List<ActivityDefinition> personal = new List<ActivityDefinition>();
        readonly List<ParameterTerm> hourlyChanges = new List<ParameterTerm>();
        IReadOnlyList<WorkTicket> candidates;
        int chosen, executed;
        long allocated;
        double taskMs, choiceMs, executionMs;

        public int Seed { get; }
        public int Turn { get; private set; }
        public int Hour => (8 + Turn) % 24;
        public int Day => (8 + Turn) / 24 + 1;
        public bool TicketsEnabled { get; private set; } = true;
        public IReadOnlyList<Pawn> Pawns { get; }
        public IReadOnlyList<WorkTicket> Tickets => board.Tickets;
        public SimulationCatalog Catalog { get; }
        public IDecisionPolicy DecisionPolicy { get; }
        public ITaskSource TaskSource { get; set; }
        public int ActiveTasks => board.ActiveCount;
        public TaskStatistics TaskTotals => board.Totals;
        public TaskStatistics StatisticsFor(string activity) => board.StatisticsFor(activity);
        public RunMetrics Metrics { get; } = new RunMetrics();
        public bool Stepping => candidates != null;

        public StorySession(int seed, SimulationCatalog catalog, IDecisionPolicy decisionPolicy = null)
        {
            Seed = seed;
            Catalog = catalog ?? throw new ArgumentNullException(nameof(catalog));
            DecisionPolicy = decisionPolicy ?? new WeightedDecisionPolicy();
            Pawns = pawns.AsReadOnly();
        }

        public void Activate(PopulationBatch batch, int firstRow, int count)
        {
            RequireIdle();
            if (firstRow < 0 || count < 0 || firstRow > batch.Count - count)
                throw new ArgumentOutOfRangeException(nameof(count));
            if (count == 0) return;
            if (pawns.Count > 0 && batch.FirstId + firstRow <= pawns[pawns.Count - 1].Id)
                throw new ArgumentException("Активация требует возрастающих уникальных ID.");
            for (int row = firstRow; row < firstRow + count; row++)
                pawns.Add(new Pawn(batch, row));
        }

        public Pawn Reveal(string name, DGroup group, IParameterSource source, Action<ActorParameters> initialize = null)
        {
            RequireIdle();
            int id = pawns.Count == 0 ? 0 : checked(pawns[pawns.Count - 1].Id + 1);
            var values = new ActorParameters(Seed, id, source, new StatisticalParameterGenerator());
            initialize?.Invoke(values);
            var pawn = new Pawn(id, name, group, values, Seed);
            pawns.Add(pawn);
            return pawn;
        }

        public double? Mean(string id)
        {
            double sum = 0;
            int count = 0;
            foreach (var pawn in pawns)
                if (pawn.TryRead(id, out float value))
                {
                    sum += value;
                    count++;
                }
            return count == 0 ? (double?)null : sum / count;
        }

        public void SetPriority(int id, int priority)
        {
            RequireIdle();
            board.SetPriority(id, priority);
        }

        public WorkTicket Publish(string title, string activityId, int? work = null, int priority = 1,
            bool automatic = false)
        {
            RequireIdle();
            var activity = Catalog.Activity(activityId);
            if (activity?.Enabled != true || !activity.Rules.Task)
                throw new ArgumentException("Выберите доступный тип задачи.");
            return board.Publish(title, activity, work ?? activity.Rules.Work, priority, Turn, automatic);
        }

        public void SetTicketsEnabled(bool enabled)
        {
            RequireIdle();
            TicketsEnabled = enabled;
        }

        public void ApplyActivities()
        {
            RequireIdle();
            board.WithdrawDisabled();
        }

        public void Step()
        {
            while (!StepSlice(4096)) { }
        }

        public bool StepSlice(int budget)
        {
            if (budget < 1) throw new ArgumentOutOfRangeException(nameof(budget));
            long startBytes = GC.GetAllocatedBytesForCurrentThread();
            long stamp = Stopwatch.GetTimestamp();
            if (!Stepping)
            {
                board.WithdrawDisabled();
                TaskSource?.Generate(this);
                candidates = board.Candidates(TicketsEnabled);
                personal.Clear();
                foreach (var activity in Catalog.Activities)
                    if (activity.Enabled && !activity.Rules.Task) personal.Add(activity);

                hourlyChanges.Clear();
                foreach (var parameter in Catalog.Parameters)
                    if (parameter.Enabled && parameter.HourlyChange != 0)
                        hourlyChanges.Add(new ParameterTerm(parameter.Id, parameter.HourlyChange));

                chosen = executed = 0;
                allocated = 0;
                taskMs = Elapsed(stamp);
                choiceMs = executionMs = 0;
                stamp = Stopwatch.GetTimestamp();
            }

            int choiceEnd = chosen + Math.Min(budget, pawns.Count - chosen);
            budget -= choiceEnd - chosen;
            while (chosen < choiceEnd)
            {
                var pawn = pawns[chosen++];
                pawn.Intention = DecisionPolicy.Choose(pawn, personal, candidates, Hour);
                if (pawn.Intention.Ticket != null) board.Choose(pawn.Intention.Ticket);
            }
            choiceMs += Elapsed(stamp);
            stamp = Stopwatch.GetTimestamp();

            int executionEnd = executed + Math.Min(budget, chosen == pawns.Count ? pawns.Count - executed : 0);
            while (executed < executionEnd)
            {
                int index = (int)(((long)executed++ + Turn) % pawns.Count);
                var pawn = pawns[index];
                int work = ActionExecutor.Execute(pawn, hourlyChanges);
                if (work > 0) board.RecordContribution(pawn.Intention.Ticket, work, Turn + 1);
            }
            executionMs += Elapsed(stamp);
            allocated += GC.GetAllocatedBytesForCurrentThread() - startBytes;
            if (executed < pawns.Count) return false;

            candidates = null;
            Turn++;
            Metrics.Record(taskMs, choiceMs, executionMs, allocated);
            return true;
        }

        void RequireIdle()
        {
            if (Stepping) throw new InvalidOperationException("Дождитесь завершения игрового часа.");
        }

        static double Elapsed(long stamp) => (Stopwatch.GetTimestamp() - stamp) * 1000d / Stopwatch.Frequency;
    }
}
