using System;
using System.Collections.Generic;
using UnityEngine;

namespace PawnStories
{
    [Serializable]
    public sealed class ScenarioParameter
    {
        public string name, id;
        [TextArea] public string description;
        public ParameterKind kind;
        public float minimum, maximum = 100;
        public bool variable;
        public float hourlyChange;
        [Tooltip("X — квантиль 0–1, Y — начальное значение. Кривая должна возрастать или оставаться постоянной.")]
        public AnimationCurve distribution;

        public ParameterDefinition Define() =>
            new ParameterDefinition(id, minimum, maximum, variable, name: name, kind: kind, hourlyChange: hourlyChange);

        public ParameterDistribution SampleCurve()
        {
            if (distribution == null || distribution.length == 0) throw new ArgumentException($"Укажите кривую для «{name}».");
            var values = new float[257];
            for (int i = 0; i < values.Length; i++)
            {
                values[i] = distribution.Evaluate(i / 256f);
                if (values[i] < minimum || values[i] > maximum)
                    throw new ArgumentException($"Кривая «{name}» выходит за диапазон.");
            }
            return new ParameterDistribution(values);
        }
    }

    [Serializable]
    public sealed class ScenarioValue
    {
        public string parameter;
        public float value;
    }

    [Serializable]
    public sealed class ScenarioPawn
    {
        public string name, subgroup;
        [Tooltip("Дополнительные группы в порядке предпочтения их кривых после основной группы.")]
        public string[] otherGroups = Array.Empty<string>();
        [Tooltip("Сгенерировать весь набор при старте. Если выключено, известны только перечисленные начальные значения.")]
        public bool fullyKnown;
        public ScenarioValue[] initialValues = Array.Empty<ScenarioValue>();
    }

    [Serializable]
    public sealed class ScenarioActivity
    {
        public string name, id;
        public bool task;
        public ActivityHours hours;
        public float baseScore, priorityWeight;
        [Min(1)] public int work = 1;
        public string workSkill;
        public ScenarioValue[] scores = Array.Empty<ScenarioValue>(), effects = Array.Empty<ScenarioValue>();

        public ActivityRules Rules() => new ActivityRules(task, hours, baseScore, priorityWeight, work,
            string.IsNullOrWhiteSpace(workSkill) ? null : workSkill, Terms(scores), Terms(effects));

        static ParameterTerm[] Terms(ScenarioValue[] entries) =>
            Array.ConvertAll(entries, e => new ParameterTerm(e.parameter, e.value));

        public static ScenarioActivity From(ActivityDefinition a)
        {
            var r = a.Rules;
            return new ScenarioActivity { id = a.Id, name = a.Name, task = r.Task, hours = r.Hours,
                work = r.Work, baseScore = r.BaseScore, priorityWeight = r.PriorityWeight, workSkill = r.WorkSkill,
                scores = Copy(r.Scores), effects = Copy(r.Effects) };
        }

        static ScenarioValue[] Copy(IReadOnlyList<ParameterTerm> terms)
        {
            var result = new ScenarioValue[terms.Count];
            for (int i = 0; i < result.Length; i++)
                result[i] = new ScenarioValue { parameter = terms[i].ParameterId, value = terms[i].Amount };
            return result;
        }
    }

    [Serializable]
    public sealed class ScenarioOrder
    {
        public string name, activity;
        [Min(1)] public int work = 1;
        [Range(1, 3)] public int priority = 2;
    }

    [Serializable]
    public sealed class GroupCurve
    {
        public string parameter;
        public AnimationCurve distribution = AnimationCurve.Linear(0, 0, 1, 1);
    }

    [Serializable]
    public sealed class ScenarioGroup
    {
        public string name;
        [Min(0)] public int background = 60;
        public GroupCurve[] overrides = Array.Empty<GroupCurve>();
    }

    public sealed class ObservedGroup
    {
        public DGroup Group { get; }
        public GroupProfile Profile { get; }
        public ParameterSchema SpecificCurves { get; } = new();

        public ObservedGroup(string name, int size)
        {
            Group = new DGroup(name);
            Profile = new GroupProfile(size);
        }

        public Pawn Reveal(StorySession session, string name = null, Action<ActorParameters> initialize = null, IParameterSource source = null)
        {
            if (Profile.BackgroundCount == 0) throw new InvalidOperationException("Все жители группы уже известны.");
            var pawn = session.Reveal(name, Group, source ?? Profile, initialize);
            Profile.RevealMember(pawn.Id);
            return pawn;
        }
    }

    [Serializable]
    public sealed class PopulationScenario
    {
        public string group = "Поселение";
        public int seed = 4271;
        public List<ScenarioGroup> groups = new();
        public List<ScenarioPawn> pawns = new();
        public List<ScenarioParameter> parameters = new();
        public List<ScenarioActivity> activities = new();
        public List<ScenarioOrder> orders = new();

        public static PopulationScenario Example()
        {
            var result = new PopulationScenario();
            var catalog = SimulationCatalog.Default();
            foreach (var p in catalog.Parameters)
            {
                var uses = new List<string>();
                foreach (var a in catalog.Activities)
                    foreach (var term in a.Rules.Scores)
                        if (term.ParameterId == p.Id) uses.Add(a.Name);
                result.parameters.Add(new ScenarioParameter { id = p.Id, name = p.Name, kind = p.Kind,
                    minimum = p.Min, maximum = p.Max, hourlyChange = p.HourlyChange, variable = p.Changes,
                    description = uses.Count == 0 ? p.Name : "Учитывается при выборе действий: " + string.Join(", ", uses) + ".",
                    distribution = AnimationCurve.Linear(0, p.Min, 1, p.Kind == ParameterKind.Trait ? p.Max : p.Max * .6f) });
            }
            foreach (var a in catalog.Activities)
            {
                result.activities.Add(ScenarioActivity.From(a));
                if (a.Rules.Task) result.orders.Add(new ScenarioOrder { name = a.Name, activity = a.Id, work = a.Rules.Work });
            }
            string[] names = { "Мастерские", "Экспедиция", "Поселковые службы" };
            string[] skills = { "repair", "survey", "care" };
            for (int i = 0; i < names.Length; i++)
                result.groups.Add(new ScenarioGroup { name = names[i], background = 60,
                    overrides = new[] { new GroupCurve { parameter = skills[i], distribution = AnimationCurve.Linear(0, 4, 1, 10) } } });
            for (int i = 0; i < 24; i++)
                result.pawns.Add(new ScenarioPawn { name = $"Пешка {i + 1}", subgroup = names[i % names.Length], fullyKnown = i < 12,
                    otherGroups = i % 6 == 0 ? new[] { names[1] } : Array.Empty<string>() });
            return result;
        }

        public StorySession Build() => Build(out _);

        public StorySession Build(out List<ObservedGroup> populationGroups)
        {
            var catalog = new SimulationCatalog();
            var curves = new Dictionary<string, ParameterDistribution>();
            foreach (var p in parameters)
            {
                var definition = p.Define();
                catalog.AddParameter(definition);
                curves.Add(definition.Id, p.SampleCurve());
            }
            foreach (var a in activities)
            {
                if (catalog.Activity(a.id?.Trim()) != null) throw new ArgumentException($"Повторяется действие «{a.id}».");
                catalog.SaveActivity(a.id, a.name, a.Rules(), true);
            }
            var session = new StorySession(seed, catalog);
            if (string.IsNullOrWhiteSpace(group)) throw new ArgumentException("Введите название поселения.");
            populationGroups = new List<ObservedGroup>();
            var byName = new Dictionary<string, ObservedGroup>();
            var definitions = groups.Count == 0 ? new List<ScenarioGroup> { new ScenarioGroup { name = group, background = 0 } } : groups;
            string Membership(ScenarioPawn p) => string.IsNullOrWhiteSpace(p.subgroup) ? definitions[0].name : p.subgroup;
            foreach (var entry in definitions)
            {
                if (entry.background < 0) throw new ArgumentException("Численность должна быть неотрицательной.");
                int size = checked(entry.background + pawns.FindAll(p => Membership(p) == entry.name || Array.IndexOf(p.otherGroups, entry.name) >= 0).Count);
                var cohort = new ObservedGroup(entry.name, size);
                byName.Add(entry.name, cohort);
                populationGroups.Add(cohort);
                var local = new Dictionary<string, ParameterDistribution>(curves);
                foreach (var rule in entry.overrides)
                {
                    var p = catalog.Parameter(rule.parameter) ?? throw new ArgumentException($"Неизвестный параметр: {rule.parameter}");
                    local[p.Id] = new ScenarioParameter { name = p.Name, minimum = p.Min, maximum = p.Max, distribution = rule.distribution }.SampleCurve();
                    cohort.SpecificCurves.Define(p, local[p.Id]);
                }
                foreach (var p in catalog.Parameters) cohort.Profile.Define(p, local[p.Id]);
            }
            foreach (var entry in pawns)
            {
                if (!byName.TryGetValue(Membership(entry), out var cohort))
                    throw new ArgumentException($"Неизвестная группа у пешки «{entry.name}».");
                var memberships = new HashSet<ObservedGroup> { cohort };
                var sources = new List<IParameterSource> { cohort.SpecificCurves };
                foreach (var name in entry.otherGroups)
                {
                    if (!byName.TryGetValue(name, out var other) || !memberships.Add(other))
                        throw new ArgumentException($"Проверьте дополнительную группу «{name}» у пешки «{entry.name}».");
                    sources.Add(other.SpecificCurves);
                }
                sources.Add(cohort.Profile);
                var pawn = cohort.Reveal(session, entry.name, values =>
                {
                    if (entry.fullyKnown)
                        foreach (var p in catalog.Parameters) values.TryResolve(p.Id, out _);
                    foreach (var v in entry.initialValues)
                        values.SetKnown(catalog.Parameter(v.parameter) ?? throw new ArgumentException($"Неизвестный параметр: {v.parameter}"), v.value);
                }, new ParameterProfiles(sources.ToArray()));
                foreach (var other in memberships)
                    if (other != cohort) other.Profile.RevealMember(pawn.Id);
            }
            foreach (var order in orders) session.Publish(order.name, order.activity, order.work, order.priority);
            return session;
        }
    }
}
