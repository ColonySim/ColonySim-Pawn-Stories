using System;

namespace PawnStories
{
    // One aggregate executor represents the members whose work is still simulated in bulk.
    public sealed class BackgroundWorkCapacity : IJobExecution
    {
        readonly GroupProfile group;
        readonly IParameterGeneratorMod generator;
        readonly float qualification;
        readonly int unitsPerWorker;

        public BackgroundWorkCapacity(GroupProfile group, IParameterGeneratorMod generator,
            float qualification, int unitsPerWorker)
        {
            this.group = group ?? throw new ArgumentNullException(nameof(group));
            this.generator = generator ?? throw new ArgumentNullException(nameof(generator));
            if (!ParameterDistribution.Finite(qualification)) throw new ArgumentOutOfRangeException(nameof(qualification));
            if (unitsPerWorker < 1) throw new ArgumentOutOfRangeException(nameof(unitsPerWorker));
            this.qualification = qualification;
            this.unitsPerWorker = unitsPerWorker;
        }

        public int WorkPerTick(SimulationActor actor, ActorJob job)
        {
            string skill = job.Order.Activity.Rules.WorkSkill;
            double workers = group.Members.AggregateWorkerCount;
            if (skill != null)
            {
                if (!group.TryDescribe(skill, out _, out _)) return 0;
                workers *= 1 - group.ProbabilityBelow(skill, qualification, generator);
            }
            return (int)Math.Min(int.MaxValue, Math.Floor(Math.Max(0, workers) * unitsPerWorker));
        }
    }
}
