using System;
using System.Collections.Generic;

namespace PawnStories
{
    public sealed class ActorJob
    {
        public JobOrder Order { get; }
        public IJobExecutor Executor { get; }
        public ActorJob Parent { get; }
        public int WorkDone { get; private set; }

        internal ActorJob(JobOrder order, IJobExecutor executor, ActorJob parent)
        {
            Order = order;
            Executor = executor;
            Parent = parent;
        }

        internal void Advance(int amount)
        {
            if (amount < 0) throw new ArgumentOutOfRangeException(nameof(amount));
            WorkDone += Order.Apply(amount);
        }
    }
}
