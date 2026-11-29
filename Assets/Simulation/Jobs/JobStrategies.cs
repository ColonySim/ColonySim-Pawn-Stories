using System;
using System.Collections.Generic;

namespace PawnStories
{
    public interface IJobPolicy
    {
        JobOrder Choose(SimulationActor actor, IReadOnlyList<JobOrder> visibleOrders, DailyPhase phase);
    }

    public interface IJobExecution
    {
        int WorkPerTick(SimulationActor actor, ActorJob job);
    }
}
