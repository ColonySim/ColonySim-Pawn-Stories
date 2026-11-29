using System;
using System.Collections.Generic;

namespace PawnStories
{
    public interface IJobOpportunities
    {
        IReadOnlyList<JobOrder> Collect(IJobExecutor executor, JobOrder offer);
    }

    public sealed class LocalJobOpportunities : IJobOpportunities
    {
        public IReadOnlyList<JobOrder> Collect(IJobExecutor executor, JobOrder offer)
        {
            var candidates = new List<JobOrder>();
            foreach (var job in executor.Plan)
                if (job.Order.Remaining > 0) candidates.Add(job.Order);
            if (offer.Remaining > 0 && !candidates.Contains(offer)) candidates.Add(offer);
            return candidates;
        }
    }

    public sealed class JobDispatch
    {
        public StrategySlot<IJobOpportunities> Opportunities { get; } =
            new StrategySlot<IJobOpportunities>(new LocalJobOpportunities());
        public StrategySlot<IAssignmentPolicy> Assignment { get; } =
            new StrategySlot<IAssignmentPolicy>(new AuthorityDecision());

        // A collective may decide for an executor that has no decision policy of its own.
        public JobOrder Offer(IJobDecisionMaker authority, IJobExecutor executor, JobOrder offer, DailyPhase phase)
        {
            if (authority == null || executor == null || offer == null) throw new ArgumentNullException();
            var candidates = Opportunities.Active.Collect(executor, offer);
            var selected = Assignment.Active.Choose(authority, executor, candidates, phase);
            if (selected == null) return null;

            for (int i = 0; i < candidates.Count; i++)
            {
                if (candidates[i] != selected) continue;
                executor.Assign(selected);
                return selected;
            }
            throw new InvalidOperationException("The decision selected an unavailable order.");
        }
    }
}
