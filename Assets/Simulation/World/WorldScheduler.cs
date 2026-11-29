using System;
using System.Collections.Generic;

namespace PawnStories
{
    public sealed class WorldScheduler
    {
        readonly SortedDictionary<long, Queue<Action>> tasks = new SortedDictionary<long, Queue<Action>>();
        public long Tick { get; private set; }

        public void Schedule(long atTick, Action operation)
        {
            if (atTick <= Tick) throw new ArgumentOutOfRangeException(nameof(atTick));
            if (operation == null) throw new ArgumentNullException(nameof(operation));
            if (!tasks.TryGetValue(atTick, out var queue))
                tasks.Add(atTick, queue = new Queue<Action>());
            queue.Enqueue(operation);
        }

        internal void Advance()
        {
            Tick = checked(Tick + 1);
            while (tasks.Count > 0)
            {
                long due;
                using (var first = tasks.Keys.GetEnumerator())
                {
                    first.MoveNext();
                    due = first.Current;
                }
                if (due > Tick) break;
                var queue = tasks[due];
                var operation = queue.Dequeue();
                if (queue.Count == 0) tasks.Remove(due);
                operation();
            }
        }
    }
}
