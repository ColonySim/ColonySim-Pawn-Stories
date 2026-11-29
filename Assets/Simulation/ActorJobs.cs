using System;

namespace PawnStories
{
    // A published request is shared by its issuer and all potential executors.
    public sealed class JobOrder
    {
        public IJobIssuer Issuer { get; }
        public ActivityDefinition Activity { get; }
        public int Priority { get; }
        public int Remaining { get; private set; }
        public int Total { get; }

        public JobOrder(IJobIssuer issuer, ActivityDefinition activity, int amount, int priority)
        {
            Issuer = issuer ?? throw new ArgumentNullException(nameof(issuer));
            Activity = activity ?? throw new ArgumentNullException(nameof(activity));
            if (amount <= 0 || priority < 0) throw new ArgumentOutOfRangeException();
            Total = Remaining = amount;
            Priority = priority;
        }

        internal int Apply(int amount)
        {
            int actual = Math.Min(amount, Remaining);
            Remaining -= actual;
            return actual;
        }
    }
}
