using System;
using System.Collections.Generic;

namespace PawnStories
{
    public sealed class SceneOrders
    {
        readonly List<JobOrder> orders = new List<JobOrder>();
        public IReadOnlyList<JobOrder> Open { get; }

        public SceneOrders() => Open = orders.AsReadOnly();

        public void Publish(JobOrder order)
        {
            if (order == null || order.Remaining == 0) throw new ArgumentException("An open order is required.");
            if (!orders.Contains(order)) orders.Add(order);
        }

        internal void DiscardCompleted() => orders.RemoveAll(order => order.Remaining == 0);
    }
}
