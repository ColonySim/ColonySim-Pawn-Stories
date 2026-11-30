namespace PawnStories.Simulation
{
    public readonly struct SimulationTime
    {
        public SimulationTime(long ticks) => Ticks = ticks;

        public long Ticks { get; }
    }

    public interface ISimulationSystem
    {
        void Update(SimulationTime now);
    }

    public interface ISimulation
    {
        SimulationTime Now { get; }
        long StepNumber { get; }
        void Step();
    }

    public interface IScheduledOperationData { }

    public interface IOperationHandler<T> where T : IScheduledOperationData
    {
        void Execute(T operation, SimulationTime now);
    }

    public interface ISimulationScheduler
    {
        void Schedule<T>(string operationId, SimulationTime due, T data)
            where T : IScheduledOperationData;
    }
}
