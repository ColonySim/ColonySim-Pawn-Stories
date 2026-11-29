using System;
using System.Collections.Generic;

namespace PawnStories
{
    public sealed class SimulationActor : IParameterReader, IJobIssuer, ISceneActor
    {
        readonly JobPlan plan;
        public int Id { get; }
        public ActorParameters Parameters { get; }
        public ActorBehavior Behavior { get; }
        public IJobPolicy Policy { get => Behavior.Decision.Active; set => Behavior.Decision.Reset(value); }
        public IJobExecution Execution { get => Behavior.Productivity.Active; set => Behavior.Productivity.Reset(value); }
        public IReadOnlyList<ActorJob> Plan => plan.Jobs;
        public ActorJob Current => plan.Current;

        public SimulationActor(int id, ActorParameters parameters, IJobPolicy policy, IJobExecution execution)
            : this(id, parameters, new ActorBehavior(policy, execution)) { }

        public SimulationActor(int id, ActorParameters parameters, ActorBehavior behavior)
        {
            Id = id;
            Parameters = parameters ?? throw new ArgumentNullException(nameof(parameters));
            Behavior = behavior ?? throw new ArgumentNullException(nameof(behavior));
            plan = new JobPlan(this);
        }

        bool IParameterReader.TryRead(string id, out float value) => Parameters.TryResolve(id, out value);
        public JobOrder Issue(ActivityDefinition activity, int work, int priority) => new JobOrder(this, activity, work, priority);
        public ActorJob Assign(JobOrder order, ActorJob parent = null) => plan.Assign(order, parent);
        public JobOrder Decide(IReadOnlyList<JobOrder> visibleOrders, DailyPhase phase) => Policy?.Choose(this, visibleOrders, phase);
        public int ExecuteTick() => JobExecution.Advance(this, plan);
    }
}
