using System.Collections.Generic;

namespace PawnStories
{
    public interface IAssignmentPolicy
    {
        JobOrder Choose(IJobDecisionMaker authority, IJobExecutor executor, IReadOnlyList<JobOrder> candidates, DailyPhase phase);
    }

    public sealed class AuthorityDecision : IAssignmentPolicy
    {
        public JobOrder Choose(IJobDecisionMaker authority, IJobExecutor executor, IReadOnlyList<JobOrder> candidates, DailyPhase phase) =>
            authority.Decide(candidates, phase);
    }

    // The issuer sets priorities; only open activities allowed in this phase are eligible.
    public sealed class HighestPriorityAssignment : IAssignmentPolicy
    {
        public JobOrder Choose(IJobDecisionMaker authority, IJobExecutor executor, IReadOnlyList<JobOrder> candidates, DailyPhase phase)
        {
            JobOrder best = null;
            foreach (var order in candidates)
            {
                if (!order.Activity.Enabled || order.Remaining == 0 || !order.Activity.Rules.Allows(phase)) continue;
                if (best == null || order.Priority > best.Priority) best = order;
            }
            return best;
        }
    }
}
