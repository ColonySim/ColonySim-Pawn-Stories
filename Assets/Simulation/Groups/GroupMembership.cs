using System;
using System.Collections.Generic;

namespace PawnStories
{
    public sealed class GroupMembership
    {
        readonly HashSet<int> revealed = new HashSet<int>();
        readonly HashSet<int> simulated = new HashSet<int>();
        public int Count { get; private set; }
        public int BackgroundCount => Count - revealed.Count;
        public int AggregateWorkerCount => Count - simulated.Count;

        public GroupMembership(int count)
        {
            if (count < 0) throw new ArgumentOutOfRangeException(nameof(count));
            Count = count;
        }

        public bool IsKnown(int id) => revealed.Contains(id);

        // Learning a name does not transfer that member's work to individual simulation.
        public bool SetIndividualExecution(int id, bool individual)
        {
            if (!IsKnown(id)) throw new ArgumentException("Reveal membership before transferring work.");
            return individual ? simulated.Add(id) : simulated.Remove(id);
        }

        public bool RevealMember(int actorId)
        {
            if (revealed.Contains(actorId)) return false;
            if (BackgroundCount == 0) throw new InvalidOperationException("No background members remain.");
            return revealed.Add(actorId);
        }

        public bool Admit(int id)
        {
            if (revealed.Contains(id)) return false;
            int total = checked(Count + 1);
            revealed.Add(id);
            Count = total;
            return true;
        }

        public bool RemoveKnown(int id)
        {
            if (!revealed.Remove(id)) return false;
            simulated.Remove(id);
            Count--;
            return true;
        }
    }
}
