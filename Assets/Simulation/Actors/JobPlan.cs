using System;
using System.Collections.Generic;

namespace PawnStories
{
    public sealed class JobPlan
    {
        readonly List<ActorJob> plan = new List<ActorJob>();
        readonly IJobExecutor owner;

        public IReadOnlyList<ActorJob> Jobs { get; }
        public ActorJob Current => plan.Count == 0 ? null : plan[0];

        public JobPlan(IJobExecutor owner)
        {
            this.owner = owner ?? throw new ArgumentNullException(nameof(owner));
            Jobs = plan.AsReadOnly();
        }

        public ActorJob Assign(JobOrder order, ActorJob parent = null)
        {
            if (order == null || order.Remaining == 0) throw new ArgumentException("An open order is required.");
            if (parent != null && (!plan.Contains(parent) || parent.Order.Remaining == 0))
                throw new ArgumentException("Parent job must be active in this plan.");
            int index = plan.FindIndex(job => job.Order == order);
            ActorJob next;
            if (index >= 0)
            {
                next = plan[index];
                if (parent != null && next.Parent != parent) throw new ArgumentException("Conflicting parent.");
                plan.RemoveAt(index);
            }
            else next = new ActorJob(order, owner, parent);
            plan.Insert(0, next);
            return next;
        }

        internal void DiscardCompleted() =>
            plan.RemoveAll(job => job.Order.Remaining == 0 || HasCompletedAncestor(job));

        static bool HasCompletedAncestor(ActorJob job)
        {
            for (var ancestor = job.Parent; ancestor != null; ancestor = ancestor.Parent)
                if (ancestor.Order.Remaining == 0) return true;
            return false;
        }
    }
}
