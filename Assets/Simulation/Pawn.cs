using System;

namespace PawnStories
{
    public sealed class Pawn
    {
        readonly PopulationBatch batch;
        readonly int row;
        public int Id { get; }
        public DGroup Group => batch.Group;
        public DailySchedule Schedule { get; }
        public Decision Intention { get; internal set; }

        internal Pawn(PopulationBatch batch, int row)
        {
            this.batch = batch;
            this.row = row;
            Id = batch.FirstId + row;
            var random = new Random(unchecked((batch.Seed ^ 0x5AAD34F7) + row * 397));
            Schedule = new DailySchedule(random.Next(5, 11));
        }

        public bool TryRead(string id, out float value)
        {
            var column = batch.Find(id);
            value = column?.Read(row, false) ?? 0;
            return column != null;
        }

        internal void Change(string id, double delta)
        {
            var column = batch.Find(id);
            if (column != null && column.Definition.Changes) column.Change(row, delta);
        }
    }
}
