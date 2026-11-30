using System;
using System.Collections.Generic;

namespace PawnStories
{
    public enum ParameterKind { Trait, Skill, Need }
    public enum ActivityHours { Work, Awake, Sleep, Any }

    public readonly struct ParameterTerm
    {
        public string ParameterId { get; }
        public float Amount { get; }

        public ParameterTerm(string parameterId, float amount)
        {
            if (string.IsNullOrWhiteSpace(parameterId) || !ParameterDistribution.Finite(amount))
                throw new ArgumentException("Укажите параметр и конечный коэффициент.");
            ParameterId = parameterId;
            Amount = amount;
        }
    }

    public sealed class ActivityRules
    {
        public bool Task { get; }
        public ActivityHours Hours { get; }
        public float BaseScore { get; }
        public float PriorityWeight { get; }
        public int Work { get; }
        public string WorkSkill { get; }
        public IReadOnlyList<ParameterTerm> Scores { get; }
        public IReadOnlyList<ParameterTerm> Effects { get; }

        public ActivityRules(bool task, ActivityHours hours, float baseScore, float priorityWeight, int work,
            string workSkill, IEnumerable<ParameterTerm> scores, IEnumerable<ParameterTerm> effects)
        {
            if (!Enum.IsDefined(typeof(ActivityHours), hours) || !ParameterDistribution.Finite(baseScore) ||
                !ParameterDistribution.Finite(priorityWeight) || work < 1)
                throw new ArgumentException("Проверьте часы, веса и объём работы.");
            Task = task;
            Hours = hours;
            BaseScore = baseScore;
            PriorityWeight = priorityWeight;
            Work = work;
            WorkSkill = workSkill;
            Scores = new List<ParameterTerm>(scores).AsReadOnly();
            Effects = new List<ParameterTerm>(effects).AsReadOnly();
        }

        public bool Allows(DailyPhase phase) =>
            Hours == ActivityHours.Any ||
            Hours == ActivityHours.Work && phase == DailyPhase.Work ||
            Hours == ActivityHours.Awake && phase != DailyPhase.Sleep ||
            Hours == ActivityHours.Sleep && phase == DailyPhase.Sleep;
    }

    public sealed class ActivityDefinition
    {
        public string Id { get; }
        public string Name { get; private set; }
        public bool Enabled { get; internal set; } = true;
        public ActivityRules Rules { get; private set; }
        internal ActivityDefinition(string id, string name, ActivityRules rules)
        {
            Id = id;
            Update(name, rules);
        }

        internal void Update(string name, ActivityRules rules)
        {
            if (string.IsNullOrWhiteSpace(name)) throw new ArgumentException("Укажите название активности.");
            Name = name.Trim();
            Rules = rules;
        }
    }

    public sealed class SimulationCatalog
    {
        public const string Sociability = "sociability", Persistence = "persistence", Boldness = "boldness";
        public const string Hunger = "hunger", Fatigue = "fatigue";

        readonly List<ParameterDefinition> parameters = new List<ParameterDefinition>();
        readonly Dictionary<string, ParameterDefinition> parameterById = new Dictionary<string, ParameterDefinition>();
        readonly List<ActivityDefinition> activities = new List<ActivityDefinition>();
        readonly Dictionary<string, ActivityDefinition> activityById = new Dictionary<string, ActivityDefinition>();

        public IReadOnlyList<ParameterDefinition> Parameters { get; }
        public IReadOnlyList<ActivityDefinition> Activities { get; }

        public SimulationCatalog()
        {
            Parameters = parameters.AsReadOnly();
            Activities = activities.AsReadOnly();
        }

        public ParameterDefinition Parameter(string id) =>
            id != null && parameterById.TryGetValue(id, out var result) ? result : null;

        public ActivityDefinition Activity(string id) =>
            id != null && activityById.TryGetValue(id, out var result) ? result : null;

        public void AddParameter(ParameterDefinition definition)
        {
            if (Parameter(definition.Id) != null) throw new ArgumentException("Такой ID параметра уже есть.");
            parameterById.Add(definition.Id, definition);
            parameters.Add(definition);
        }

        public void EditParameter(string id, string name, float hourlyChange, bool enabled)
        {
            var parameter = Parameter(id) ?? throw new ArgumentException("Параметр не найден.");
            if (!enabled)
            {
                foreach (var activity in activities)
                    if (activity.Enabled && Uses(activity.Rules, id))
                        throw new ArgumentException($"Сначала уберите параметр из правила «{activity.Name}» или отключите активность.");
            }
            parameter.Configure(name, hourlyChange);
            parameter.Enabled = enabled;
        }

        public ActivityDefinition SaveActivity(string id, string name, ActivityRules rules, bool enabled)
        {
            if (string.IsNullOrWhiteSpace(id)) throw new ArgumentException("Укажите ID активности.");
            id = id.Trim();
            var existing = Activity(id);
            if (existing != null && existing.Rules.Task != rules.Task)
                throw new ArgumentException("Для другого типа создайте отдельную активность.");
            if (enabled)
            {
                ValidateTerms(rules.Scores, false);
                ValidateTerms(rules.Effects, true);
                if (rules.WorkSkill != null && (Parameter(rules.WorkSkill) is not ParameterDefinition skill ||
                    !skill.Enabled || skill.Kind != ParameterKind.Skill))
                    throw new ArgumentException("Для выработки выберите включённый навык.");
            }
            if (existing != null)
            {
                existing.Update(name, rules);
                existing.Enabled = enabled;
                return existing;
            }
            var added = new ActivityDefinition(id, name, rules) { Enabled = enabled };
            activityById.Add(id, added);
            activities.Add(added);
            return added;
        }

        void ValidateTerms(IReadOnlyList<ParameterTerm> terms, bool effect)
        {
            var used = new HashSet<string>();
            foreach (var term in terms)
            {
                var parameter = Parameter(term.ParameterId);
                if (parameter == null || !parameter.Enabled || parameter.CategoryCount != 0 ||
                    effect && !parameter.Changes || !used.Add(term.ParameterId))
                    throw new ArgumentException($"Проверьте параметр «{term.ParameterId}» в правиле.");
            }
        }

        static bool Uses(ActivityRules rules, string id)
        {
            if (rules.WorkSkill == id) return true;
            foreach (var term in rules.Scores) if (term.ParameterId == id) return true;
            foreach (var term in rules.Effects) if (term.ParameterId == id) return true;
            return false;
        }

        public static SimulationCatalog Default()
        {
            var catalog = new SimulationCatalog();
            catalog.AddParameter(new ParameterDefinition(Sociability, 0, 100, false, name: "Общительность"));
            catalog.AddParameter(new ParameterDefinition(Persistence, 0, 100, false, name: "Упорство"));
            catalog.AddParameter(new ParameterDefinition(Boldness, 0, 100, false, name: "Смелость"));
            catalog.AddParameter(new ParameterDefinition("social", 0, 10, true, name: "Переговоры", kind: ParameterKind.Skill));
            catalog.AddParameter(new ParameterDefinition("care", 0, 10, true, name: "Уход", kind: ParameterKind.Skill));
            catalog.AddParameter(new ParameterDefinition("survey", 0, 10, true, name: "Разведка", kind: ParameterKind.Skill));
            catalog.AddParameter(new ParameterDefinition("repair", 0, 10, true, name: "Ремонт", kind: ParameterKind.Skill));
            catalog.AddParameter(new ParameterDefinition(Hunger, 0, 100, true, name: "Голод", kind: ParameterKind.Need, hourlyChange: 5));
            catalog.AddParameter(new ParameterDefinition(Fatigue, 0, 100, true, name: "Усталость", kind: ParameterKind.Need, hourlyChange: 2));

            Add("eat", "Поесть", ActivityHours.Awake, -38, Hunger, 2, T(Hunger, -42));
            Add("rest", "Отдохнуть", ActivityHours.Awake, -86, Fatigue, 2, T(Fatigue, -25));
            Add("sleep", "Спать", ActivityHours.Sleep, 0, null, 0, T(Fatigue, -15));
            Add("talk", "Поговорить", ActivityHours.Awake, 20, Sociability, .25f, T(Fatigue, 4));
            Add("practice", "Поупражняться в ремесле", ActivityHours.Awake, 15, Persistence, .25f, T("repair", .1f), T(Fatigue, 7));

            Work("meal", "Подготовить общий ужин", "social", Sociability, 15);
            Work("clinic", "Обустроить лазарет", "care", Persistence, 18);
            Work("explore", "Разведать окрестности", "survey", Boldness, 16);
            Work("pump", "Починить водяной насос", "repair", Persistence, 20);
            return catalog;

            void Add(string id, string name, ActivityHours hours, float score, string parameter, float weight,
                params ParameterTerm[] effects) => catalog.SaveActivity(id, name,
                new ActivityRules(false, hours, score, 0, 1, null,
                    parameter == null ? Array.Empty<ParameterTerm>() : new[] { T(parameter, weight) }, effects), true);

            void Work(string id, string name, string skill, string trait, int units) =>
                catalog.SaveActivity(id, name, new ActivityRules(true, ActivityHours.Work, 18, 7, units, skill,
                    new[] { T(trait, .25f), T(skill, 2), T(Fatigue, -.4f) },
                    new[] { T(Fatigue, 16), T(skill, .05f) }), true);
        }

        static ParameterTerm T(string id, float amount) => new ParameterTerm(id, amount);
    }
}
