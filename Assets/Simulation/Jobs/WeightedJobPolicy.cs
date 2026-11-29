using System;
using System.Collections.Generic;

namespace PawnStories
{
    public interface IJobScore
    {
        bool TryEvaluate(IParameterReader actor, JobOrder order, out double score);
    }

    public sealed class RuleBasedJobScore : IJobScore
    {
        public bool TryEvaluate(IParameterReader actor, JobOrder order, out double score) =>
            WeightedDecisionPolicy.TryScore(actor, order.Activity.Rules, order.Priority, out score);
    }

    public sealed class WeightedJobPolicy : IJobPolicy
    {
        public StrategySlot<IJobScore> Scoring { get; } = new StrategySlot<IJobScore>(new RuleBasedJobScore());

        public JobOrder Choose(SimulationActor actor, IReadOnlyList<JobOrder> visibleOrders, DailyPhase phase)
        {
            JobOrder best = null;
            double bestScore = double.NegativeInfinity;
            foreach (var order in visibleOrders)
            {
                var activity = order.Activity;
                if (order.Remaining == 0 || !activity.Enabled || !activity.Rules.Allows(phase)) continue;
                if (!Scoring.Active.TryEvaluate(actor, order, out double score)) continue;
                if (score > bestScore || score == bestScore && actor.Current?.Order == order)
                {
                    best = order;
                    bestScore = score;
                }
            }
            return best;
        }
    }
}
