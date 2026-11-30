using System;

namespace PawnStories
{
    public sealed class SkillBasedExecution : IJobExecution
    {
        public int WorkPerTick(SimulationActor actor, ActorJob job)
        {
            string skill = job.Order.Activity.Rules.WorkSkill;
            if (skill == null) return 1;
            if (!actor.Parameters.TryResolve(skill, out float value)) return 0;
            return 1 + (int)Math.Max(0, Math.Min(int.MaxValue - 1d, Math.Floor(value / 3d)));
        }
    }
}
