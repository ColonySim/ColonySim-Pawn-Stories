using System;
using System.Collections.Generic;

namespace PawnStories
{
    public interface ISceneEntity
    {
        int Id { get; }
    }

    public interface IJobIssuer : ISceneEntity
    {
        JobOrder Issue(ActivityDefinition activity, int work, int priority);
    }

    public interface IJobExecutor : ISceneEntity
    {
        IReadOnlyList<ActorJob> Plan { get; }
        ActorJob Assign(JobOrder order, ActorJob parent = null);
        int ExecuteTick();
    }

    public interface IJobDecisionMaker : ISceneEntity
    {
        JobOrder Decide(IReadOnlyList<JobOrder> candidates, DailyPhase phase);
    }

    public interface ISceneActor : IJobDecisionMaker, IJobExecutor { }
}
