using PawnStories.Application;
using UnityEngine;

namespace PawnStories.Presentation
{
    public sealed class SimulationView : MonoBehaviour
    {
        public ISimulationSession Session { get; private set; }

        public void Bind(ISimulationSession session) => Session = session;
    }
}
