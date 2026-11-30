using System;
using UnityEngine;

namespace PawnStories
{
    internal sealed class SimulationPlayback
    {
        public bool Running { get; set; }
        public bool SingleStep { get; set; }
        public int Speed { get; set; } = 1;
        public double StepsPerSecond { get; private set; }
        public float RealSeconds { get; private set; }

        float elapsed, credit;
        int steps;

        public void Reset()
        {
            Running = SingleStep = false;
            RealSeconds = elapsed = credit = 0;
            StepsPerSecond = steps = 0;
        }

        public void Update(StorySession session, bool yieldAtBoundary)
        {
            bool requested = Running || SingleStep || session.Stepping;
            if (!requested)
            {
                credit = elapsed = 0;
                steps = 0;
                StepsPerSecond = 0;
                return;
            }

            float frame = Time.unscaledDeltaTime;
            RealSeconds += frame;
            elapsed += frame;
            if (Running && Speed > 0) credit = Mathf.Min(8, credit + frame * Speed);
            double deadline = Time.realtimeSinceStartupAsDouble + .005;
            do
            {
                if (!session.Stepping && !SingleStep && (!Running || Speed > 0 && credit < 1)) break;
                bool wasStepping = session.Stepping;
                if (!wasStepping && !SingleStep && Speed > 0) credit -= 1;
                if (session.StepSlice(1024))
                {
                    steps++;
                    if (SingleStep)
                    {
                        SingleStep = false;
                        break;
                    }
                    if (wasStepping || yieldAtBoundary) break;
                }
            } while (Time.realtimeSinceStartupAsDouble < deadline);

            if (elapsed >= 1)
            {
                StepsPerSecond = steps / elapsed;
                elapsed = 0;
                steps = 0;
            }
        }
    }
}
