using System;

namespace PawnStories
{
    public sealed class Pawn : IParameterReader
    {
        readonly PopulationBatch batch;
        readonly int row;
        readonly ActorParameters parameters;
        public int Id { get; }
        public DGroup Group { get; }
        public string Name { get; }
        public bool Request(string id, out float value) => parameters != null ? parameters.TryResolve(id, out value) : TryRead(id, out value);

        internal Pawn(int id, string name, DGroup group, ActorParameters parameters, int seed)
        {
            Id = id;
            Name = name;
            Group = group;
            this.parameters = parameters;
            Schedule = new DailySchedule(new Random(unchecked(seed + id * 397)).Next(5, 11));
        }
        public DailySchedule Schedule { get; }
        public Decision Intention { get; internal set; }

        internal Pawn(PopulationBatch batch, int row)
        {
            this.batch = batch;
            Group = batch.Group;
            this.row = row;
            Id = batch.FirstId + row;
            var random = new Random(unchecked((batch.Seed ^ 0x5AAD34F7) + row * 397));
            Schedule = new DailySchedule(random.Next(5, 11));
        }

        public bool TryRead(string id, out float value)
        {
            if (parameters != null) return parameters.TryRead(id, out value);
            var column = batch.Find(id);
            value = column?.Read(row, false) ?? 0;
            return column != null;
        }

        internal void Change(string id, double delta)
        {
            if (parameters != null)
            {
                if (parameters.TryRead(id, out _)) parameters.Change(id, (float)delta);
                return;
            }
            var column = batch.Find(id);
            if (column != null && column.Definition.Changes) column.Change(row, delta);
        }
    }
}
