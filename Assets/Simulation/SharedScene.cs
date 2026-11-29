using System;
using System.Collections.Generic;

namespace PawnStories
{
    public sealed class SharedScene
    {
        readonly List<IJobExecutor> executors = new List<IJobExecutor>();
        readonly Dictionary<int, ISceneEntity> byId = new Dictionary<int, ISceneEntity>();
        bool stepping;

        public WorldScheduler Scheduler { get; } = new WorldScheduler();
        public SceneOrders Board { get; } = new SceneOrders();
        public JobDispatch Dispatch { get; } = new JobDispatch();
        public long Tick => Scheduler.Tick;
        public IReadOnlyList<JobOrder> Orders => Board.Open;

        public void Add(ISceneEntity actor)
        {
            if (actor == null) throw new ArgumentNullException(nameof(actor));
            byId.Add(actor.Id, actor);
            if (actor is IJobExecutor executor) executors.Add(executor);
        }

        public void Publish(JobOrder order) => Board.Publish(order);
        public void Schedule(long atTick, Action operation) => Scheduler.Schedule(atTick, operation);

        public JobOrder Offer(ISceneActor recipient, JobOrder order, DailyPhase phase) =>
            Offer(recipient, recipient, order, phase);

        public JobOrder Offer(IJobDecisionMaker authority, IJobExecutor executor, JobOrder order, DailyPhase phase)
        {
            RequireMember(authority);
            RequireMember(executor);
            return Dispatch.Offer(authority, executor, order, phase);
        }

        void RequireMember(ISceneEntity actor)
        {
            if (actor == null || !byId.TryGetValue(actor.Id, out var member) || !ReferenceEquals(member, actor))
                throw new ArgumentException("Unknown scene actor.");
        }

        public void Step()
        {
            if (stepping) throw new InvalidOperationException("Cannot advance the scene recursively.");
            stepping = true;
            try
            {
                Scheduler.Advance();
                for (int i = 0, count = executors.Count; i < count; i++) executors[i].ExecuteTick();
                Board.DiscardCompleted();
            }
            finally { stepping = false; }
        }
    }
}
