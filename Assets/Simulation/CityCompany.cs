using System;

namespace PawnStories
{
    public sealed class CityCompany : IJobIssuer
    {
        readonly ActivityDefinition production, service;
        public int Id { get; }
        public JobOrder ShiftOrder { get; private set; }
        public int Staff { get; internal set; }
        public string Service => service.Name;

        internal CityCompany(int sector, string job, string alternate)
        {
            Id = -(sector+1);
            var rules = new ActivityRules(true,ActivityHours.Work,1,1,1,null,Array.Empty<ParameterTerm>(),Array.Empty<ParameterTerm>());
            production = new ActivityDefinition("produce-"+sector, job, rules);
            service = new ActivityDefinition("service-"+sector, alternate, rules);
        }

        public JobOrder Issue(ActivityDefinition activity,int work,int priority) => new JobOrder(this,activity,work,priority);

        internal void PlanHour(int sector, double foodDemand, double energyDemand, bool researching)
        {
            double demand = sector == 0 ? foodDemand / 3 : sector == 1 ? energyDemand / 3 :
                sector == 3 && !researching ? 0 : Staff;
            int hours = (int)Math.Ceiling(Math.Min(Staff, Math.Max(0,demand)));
            ShiftOrder = hours > 0 ? Issue(production,hours,1) : null;
        }

        internal bool TakeHour() => ShiftOrder != null && ShiftOrder.Apply(1) > 0;
    }
}
