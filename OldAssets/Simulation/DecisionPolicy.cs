using System.Collections.Generic;

namespace PawnStories
{
    public interface IDecisionPolicy
    {
        Decision Choose(Pawn pawn, IReadOnlyList<ActivityDefinition> personal,
            IReadOnlyList<WorkTicket> available, int hour);
    }

    public sealed class WeightedDecisionPolicy : IDecisionPolicy
    {
        public Decision Choose(Pawn pawn, IReadOnlyList<ActivityDefinition> personal,
            IReadOnlyList<WorkTicket> available, int hour)
        {
            DailyPhase phase = pawn.Schedule.At(hour);
            ActivityDefinition bestPersonal = null;
            double personalScore = double.NegativeInfinity;
            for (int i = 0; i < personal.Count; i++)
            {
                var activity = personal[i];
                if (!activity.Rules.Allows(phase) || !TryScore(pawn, activity.Rules, 0, out double score)) continue;
                if (score <= personalScore) continue;
                bestPersonal = activity;
                personalScore = score;
            }

            WorkTicket bestTask = null;
            double taskScore = double.NegativeInfinity;
            for (int i = 0; i < available.Count; i++)
            {
                var ticket = available[i];
                var rules = ticket.Activity.Rules;
                if (!rules.Allows(phase) || !TryScore(pawn, rules, ticket.Priority, out double score)) continue;
                if (score <= taskScore) continue;
                bestTask = ticket;
                taskScore = score;
            }

            return bestTask != null && taskScore > personalScore
                ? new Decision(bestTask.Activity, bestTask, taskScore, bestPersonal, null, personalScore, hour)
                : new Decision(bestPersonal, null, personalScore, bestTask?.Activity, bestTask, taskScore, hour);
        }

        public static bool TryScore(Pawn pawn, ActivityRules rules, int priority, out double score)
            => TryScore((IParameterReader)pawn, rules, priority, out score);

        public static bool TryScore(IParameterReader pawn, ActivityRules rules, int priority, out double score)
        {
            score = rules.BaseScore + (double)priority * rules.PriorityWeight;
            for (int i = 0; i < rules.Scores.Count; i++)
            {
                var term = rules.Scores[i];
                if (!pawn.TryRead(term.ParameterId, out float value)) return false;
                score += (double)value * term.Amount;
            }

            if (rules.WorkSkill != null && !pawn.TryRead(rules.WorkSkill, out _)) return false;

            for (int i = 0; i < rules.Effects.Count; i++)
                if (!pawn.TryRead(rules.Effects[i].ParameterId, out _)) return false;
            return true;
        }
    }
}
