using System;

namespace PawnStories
{
    public sealed class WorkTicket
    {
        public int Id { get; }
        public string Title { get; }
        public ActivityDefinition Activity { get; }
        public int PublishedAt { get; }
        public int Priority { get; internal set; }
        public int Remaining { get; private set; }
        public int Total { get; }
        public bool Automatic { get; }
        public long Choices { get; internal set; }
        public long Contributions { get; internal set; }
        public int? CompletedAt { get; internal set; }
        internal TaskStatistics Statistics { get; }

        internal WorkTicket(int id, string title, ActivityDefinition activity, int work, int priority,
            int publishedAt, bool automatic, TaskStatistics statistics)
        {
            Id = id;
            Title = title;
            Activity = activity;
            Total = Remaining = work;
            Priority = priority;
            PublishedAt = publishedAt;
            Automatic = automatic;
            Statistics = statistics;
        }

        internal int Contribute(int amount)
        {
            if (amount < 0) throw new ArgumentOutOfRangeException(nameof(amount));
            int actual = Math.Min(Remaining, amount);
            Remaining -= actual;
            return actual;
        }
    }

    public sealed class TaskStatistics
    {
        public long Published { get; private set; }
        public long Automatic { get; private set; }
        public long Started { get; private set; }
        public long Completed { get; private set; }
        public long Withdrawn { get; private set; }
        public long Choices { get; private set; }
        public long Contributions { get; private set; }
        public long Work { get; private set; }
        long totalCompletionHours;

        public long Active => Published - Completed - Withdrawn;
        public double? MeanCompletionHours => Completed == 0 ? (double?)null : (double)totalCompletionHours / Completed;

        internal void Publish(bool automatic)
        {
            Published++;
            if (automatic) Automatic++;
        }

        internal void SetWithdrawn(bool value) => Withdrawn += value ? 1 : -1;
        internal void Choose() => Choices++;
        internal void Contribute(int amount, bool first, int? completionHours)
        {
            Contributions++;
            Work += amount;
            if (first) Started++;
            if (!completionHours.HasValue) return;
            Completed++;
            totalCompletionHours += completionHours.Value;
        }
    }
}
