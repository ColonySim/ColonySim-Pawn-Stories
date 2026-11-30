using System;
using System.Collections.Generic;

namespace PawnStories.Simulation.Runtime
{
    public sealed class SimulationEngine : ISimulation
    {
        public SimulationEngine(IReadOnlyList<ISimulationSystem> systems)
        {
            Systems = systems;
        }

        public SimulationTime Now { get; private set; }
        public long StepNumber { get; private set; }

        private IReadOnlyList<ISimulationSystem> Systems { get; }

        public void Step() => throw new NotImplementedException();
    }
}
