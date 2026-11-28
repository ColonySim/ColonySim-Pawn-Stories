using System;
using System.Collections.Generic;

namespace PawnStories
{
    internal static class ActionExecutor
    {
        internal static int Execute(Pawn pawn, IReadOnlyList<ParameterTerm> hourlyChanges)
        {
            for (int i = 0; i < hourlyChanges.Count; i++)
                pawn.Change(hourlyChanges[i].ParameterId, hourlyChanges[i].Amount);

            var decision = pawn.Intention;
            if (decision.Activity == null || decision.Ticket?.Remaining == 0) return 0;

            var rules = decision.Rules;
            int contribution = 0;
            if (decision.Ticket != null)
            {
                int work = 1;
                if (rules.WorkSkill != null && pawn.TryRead(rules.WorkSkill, out float skill))
                    work += (int)Math.Max(0, Math.Min(int.MaxValue - 1d, Math.Floor(skill / 3d)));
                contribution = decision.Ticket.Contribute(work);
            }
            for (int i = 0; i < rules.Effects.Count; i++)
                pawn.Change(rules.Effects[i].ParameterId, rules.Effects[i].Amount);
            return contribution;
        }
    }
}
