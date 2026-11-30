namespace PawnStories
{
    public sealed class ActorBehavior
    {
        public StrategySlot<IJobPolicy> Decision { get; }
        public StrategySlot<IJobExecution> Productivity { get; }
        public StrategySlot<IJobEffects> Effects { get; }

        public ActorBehavior(IJobPolicy decision, IJobExecution productivity)
        {
            Decision = new StrategySlot<IJobPolicy>(decision);
            Productivity = new StrategySlot<IJobExecution>(productivity);
            Effects = new StrategySlot<IJobEffects>(new ActivityJobEffects());
        }
    }
}
