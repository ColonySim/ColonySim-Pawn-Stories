namespace PawnStories
{
    public readonly struct Decision
    {
        public ActivityDefinition Activity { get; }
        public ActivityRules Rules { get; }
        public WorkTicket Ticket { get; }
        public double Score { get; }
        public ActivityDefinition Alternative { get; }
        public WorkTicket AlternativeTicket { get; }
        public double AlternativeScore { get; }
        public int Hour { get; }

        public Decision(ActivityDefinition activity, WorkTicket ticket, double score,
            ActivityDefinition alternative, WorkTicket alternativeTicket, double alternativeScore,
            int hour)
        {
            Activity = activity;
            Rules = activity?.Rules;
            Ticket = ticket;
            Score = score;
            Alternative = alternative;
            AlternativeTicket = alternativeTicket;
            AlternativeScore = alternativeScore;
            Hour = hour;
        }
    }
}
