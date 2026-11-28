using System;
using System.Collections.Generic;

namespace PawnStories
{
    public interface ITaskSource
    {
        void Generate(StorySession session);
    }

    public sealed class AutomaticTasks : ITaskSource
    {
        readonly string activityId, condition;
        readonly int interval, limit, work, priority;
        readonly float threshold;

        public AutomaticTasks(string activityId, int interval, int limit, int work, int priority,
            string condition = null, float threshold = 0)
        {
            if (string.IsNullOrWhiteSpace(activityId) || interval < 1 || limit < 1 || work < 1 ||
                priority < 1 || priority > 3 || !ParameterDistribution.Finite(threshold))
                throw new ArgumentException("Проверьте тип, интервал, лимит, объём и приоритет (1–3).");
            this.activityId = activityId;
            this.interval = interval;
            this.limit = limit;
            this.work = work;
            this.priority = priority;
            this.condition = condition;
            this.threshold = threshold;
        }

        public void Generate(StorySession session)
        {
            if (session.Turn % interval != 0 || session.ActiveTasks >= limit) return;
            if (condition != null)
            {
                if (session.Catalog.Parameter(condition)?.Enabled != true) return;
                double? mean = session.Mean(condition);
                if (!mean.HasValue || mean.Value < threshold) return;
            }
            var activity = session.Catalog.Activity(activityId);
            if (activity?.Enabled == true) session.Publish(activity.Name, activityId, work, priority, true);
        }
    }

    internal sealed class TaskBoard
    {
        const int ArchiveLimit = 64;
        readonly List<WorkTicket> tickets = new List<WorkTicket>();
        readonly List<WorkTicket> available = new List<WorkTicket>();
        readonly Dictionary<int, WorkTicket> byId = new Dictionary<int, WorkTicket>();
        readonly Dictionary<string, TaskStatistics> byActivity = new Dictionary<string, TaskStatistics>();
        int lastId;

        internal IReadOnlyList<WorkTicket> Tickets { get; }
        internal int ActiveCount => available.Count;
        internal TaskStatistics Totals { get; } = new TaskStatistics();
        internal TaskStatistics StatisticsFor(string id) => byActivity.TryGetValue(id, out var result) ? result : null;

        internal TaskBoard() => Tickets = tickets.AsReadOnly();

        internal WorkTicket Publish(string title, ActivityDefinition activity, int work, int priority, int turn, bool automatic)
        {
            if (string.IsNullOrWhiteSpace(title) || work < 1 || priority < 1 || priority > 3)
                throw new ArgumentException("Проверьте название, объём работы и приоритет (1–3).");
            if (!byActivity.TryGetValue(activity.Id, out var statistics))
            {
                statistics = new TaskStatistics();
                byActivity.Add(activity.Id, statistics);
            }

            var ticket = new WorkTicket(++lastId, title.Trim(), activity, work, priority, turn, automatic, statistics);
            tickets.Add(ticket);
            byId.Add(ticket.Id, ticket);
            available.Add(ticket);
            statistics.Publish(automatic);
            Totals.Publish(automatic);
            return ticket;
        }

        internal void SetPriority(int id, int priority)
        {
            if (priority < 0 || priority > 3) throw new ArgumentOutOfRangeException(nameof(priority));
            if (!byId.TryGetValue(id, out var ticket) || ticket.Remaining == 0 || ticket.Priority == priority) return;
            if (priority == 0)
            {
                if (!available.Remove(ticket)) return;
                CountWithdrawal(ticket, true);
            }
            else if (ticket.Priority == 0)
            {
                if (!ticket.Activity.Enabled) return;
                int index = available.FindIndex(other => other.Id > id);
                available.Insert(index < 0 ? available.Count : index, ticket);
                CountWithdrawal(ticket, false);
            }
            ticket.Priority = priority;
            Trim();
        }

        void CountWithdrawal(WorkTicket ticket, bool withdrawn)
        {
            ticket.Statistics.SetWithdrawn(withdrawn);
            Totals.SetWithdrawn(withdrawn);
        }

        internal void WithdrawDisabled()
        {
            for (int i = available.Count - 1; i >= 0; i--)
            {
                var ticket = available[i];
                if (ticket.Activity.Enabled) continue;
                available.RemoveAt(i);
                ticket.Priority = 0;
                CountWithdrawal(ticket, true);
            }
            Trim();
        }

        internal IReadOnlyList<WorkTicket> Candidates(bool visible) =>
            visible ? (IReadOnlyList<WorkTicket>)available : Array.Empty<WorkTicket>();

        internal void Choose(WorkTicket ticket)
        {
            ticket.Choices++;
            ticket.Statistics.Choose();
            Totals.Choose();
        }

        internal void RecordContribution(WorkTicket ticket, int work, int turn)
        {
            ticket.Contributions++;
            bool first = ticket.Total - ticket.Remaining == work;
            int? duration = null;
            if (ticket.Remaining == 0)
            {
                ticket.CompletedAt = turn;
                duration = turn - ticket.PublishedAt;
                available.Remove(ticket);
            }

            ticket.Statistics.Contribute(work, first, duration);
            Totals.Contribute(work, first, duration);
            if (duration.HasValue) Trim();
        }

        void Trim()
        {
            if (tickets.Count <= available.Count + ArchiveLimit) return;
            int index = 0;
            while (tickets.Count > available.Count + ArchiveLimit && index < tickets.Count)
            {
                var ticket = tickets[index];
                if (ticket.Priority != 0 && ticket.Remaining > 0)
                {
                    index++;
                    continue;
                }
                byId.Remove(ticket.Id);
                tickets.RemoveAt(index);
            }
        }
    }
}
