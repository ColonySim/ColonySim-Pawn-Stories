using System;
using System.Collections.Generic;

namespace PawnStories
{
    public interface IJobEffects
    {
        IReadOnlyList<ParameterTerm> ForTick(SimulationActor actor, ActorJob job);
    }

    public sealed class ActivityJobEffects : IJobEffects
    {
        public IReadOnlyList<ParameterTerm> ForTick(SimulationActor actor, ActorJob job) =>
            job.Order.Activity.Rules.Effects;
    }

    internal static class JobExecution
    {
        internal static int Advance(SimulationActor actor, JobPlan plan)
        {
            plan.DiscardCompleted();
            var job = plan.Current;
            var productivity = actor.Behavior.Productivity.Active;
            if (job == null || productivity == null || !job.Order.Activity.Enabled) return 0;

            var effects = actor.Behavior.Effects.Active.ForTick(actor, job);
            foreach (var effect in effects)
                if (!actor.Parameters.TryResolve(effect.ParameterId, out _)) return 0;

            int before = job.WorkDone;
            job.Advance(productivity.WorkPerTick(actor, job));
            int applied = job.WorkDone - before;
            if (applied > 0)
                foreach (var effect in effects) actor.Parameters.Change(effect.ParameterId, effect.Amount);
            plan.DiscardCompleted();
            return applied;
        }
    }
}
