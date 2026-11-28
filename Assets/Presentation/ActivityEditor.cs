using System;
using System.Collections.Generic;
using UnityEngine;
using static PawnStories.PopulationPanel;

namespace PawnStories
{
    internal sealed class ActivityEditor
    {
        static readonly string[] Hours = { "Рабочее время", "Пока бодрствует", "В часы сна", "В любое время" };
        readonly List<ParameterTerm> scores = new List<ParameterTerm>();
        readonly List<ParameterTerm> effects = new List<ParameterTerm>();
        string selectedId, editingId, id = "", name = "", baseScore = "0", priority = "7", work = "10";
        string scoreAmount = "1", effectAmount = "1", workSkill;
        int hours, scoreParameter, effectParameter;
        WorkTicket selectedTicket;
        bool enabled = true, editing;
        string notice;

        public void Select(ActivityDefinition activity, WorkTicket ticket = null)
        {
            selectedId = activity.Id;
            selectedTicket = ticket;
            editing = false;
            notice = null;
        }

        public void Draw(StorySession session, bool task, Pawn pawn)
        {
            var activities = new List<ActivityDefinition>();
            foreach (var activity in session.Catalog.Activities)
                if (activity.Rules.Task == task) activities.Add(activity);
            int index = activities.FindIndex(item => item.Id == selectedId);
            int choice = Picker(task ? "Тип задачи" : "Личное действие", Math.Max(0, index), activities.Count,
                i => activities[i].Enabled ? activities[i].Name : activities[i].Name + " (отключено)");
            if (activities.Count > 0 && (index != choice || selectedId == null))
                Select(activities[choice]);

            var current = session.Catalog.Activity(selectedId);
            GUILayout.BeginHorizontal();
            if (GUILayout.Button(task ? "Новый тип задачи" : "Новое личное действие"))
                Load(null, task);
            if (current != null && GUILayout.Button("Редактировать правило"))
                Load(current, task);
            GUILayout.EndHorizontal();

            if (editing) DrawForm(session, task);
            else if (current != null)
            {
                DrawRule(session.Catalog, current);
                if (pawn != null) DrawPawnScore(session, current, pawn, selectedTicket);
            }
            if (notice != null) GUILayout.Label(notice);
        }

        internal static void DrawRule(SimulationCatalog catalog, ActivityDefinition activity)
        {
            ActivityRules rules = activity.Rules;
            GUILayout.Label($"{activity.Name} · {Hours[(int)rules.Hours]}");
            GUILayout.Label("Оценка складывается из базовых баллов, вклада параметров и баллов за приоритет задачи.");
            GUILayout.Label($"Базовые баллы: {rules.BaseScore:G}");
            if (rules.Task)
            {
                GUILayout.Label($"Приоритет × {rules.PriorityWeight:G} · объём по умолчанию: {rules.Work}");
                string skill = catalog.Parameter(rules.WorkSkill)?.Name;
                GUILayout.Label(skill == null ? "Вклад за ход: 1 единица работы" :
                    $"Вклад за ход: 1 + целая часть ({skill} / 3)");
            }
            DrawTerms(catalog, rules.Scores, "Баллы за значение параметра", "×");
            DrawTerms(catalog, rules.Effects, "Изменение за выполненное действие", "на");
        }

        static void DrawTerms(SimulationCatalog catalog, IReadOnlyList<ParameterTerm> terms, string title, string operation)
        {
            if (terms.Count == 0) return;
            GUILayout.Label(title);
            foreach (var term in terms)
                GUILayout.Label($"    {catalog.Parameter(term.ParameterId)?.Name ?? term.ParameterId} {operation} {term.Amount:G}");
        }

        static void DrawPawnScore(StorySession session, ActivityDefinition activity, Pawn pawn, WorkTicket ticket)
        {
            var rules = activity.Rules;
            string prefix = $"Пешка #{pawn.Id}, сейчас";
            if (!activity.Enabled || !rules.Allows(pawn.Schedule.At(session.Hour)))
            {
                GUILayout.Label($"{prefix}: действие недоступно по расписанию или отключено.");
                return;
            }

            int previewPriority = rules.Task ? Math.Max(1, ticket?.Priority ?? 1) : 0;
            if (!WeightedDecisionPolicy.TryScore(pawn, rules, previewPriority, out double score))
            {
                GUILayout.Label($"{prefix}: у пешки отсутствуют параметры, нужные для правила.");
                return;
            }
            GUILayout.Label($"{prefix}: {score:F1} балла" + (rules.Task ? $" при приоритете {previewPriority}" : ""));
            foreach (var term in rules.Scores)
                if (pawn.TryRead(term.ParameterId, out float value))
                    GUILayout.Label($"    {session.Catalog.Parameter(term.ParameterId).Name}: {value:F1} × {term.Amount:G} = {(double)value * term.Amount:F1}");
        }

        void Load(ActivityDefinition activity, bool task)
        {
            var rules = activity?.Rules;
            editingId = activity?.Id;
            id = editingId ?? "";
            name = activity?.Name ?? "";
            enabled = activity?.Enabled ?? true;
            hours = (int)(rules?.Hours ?? (task ? ActivityHours.Work : ActivityHours.Awake));
            baseScore = (rules?.BaseScore ?? 0).ToString("G");
            priority = (rules?.PriorityWeight ?? 7).ToString("G");
            work = (rules?.Work ?? 10).ToString();
            workSkill = rules?.WorkSkill;
            scores.Clear();
            effects.Clear();
            if (rules != null)
            {
                scores.AddRange(rules.Scores);
                effects.AddRange(rules.Effects);
            }
            editing = true;
            notice = null;
        }

        void DrawForm(StorySession session, bool task)
        {
            bool existing = editingId != null;
            using (new DisabledForm(existing)) id = Field("Код активности", id);
            name = Field("Название", name);
            hours = Picker("Когда доступно", hours, Hours.Length, i => Hours[i]);
            baseScore = Field("Базовые баллы", baseScore);
            enabled = GUILayout.Toggle(enabled, "Доступно в симуляции");
            if (task)
            {
                priority = Field("Баллов за 1 уровень приоритета", priority);
                work = Field("Объём работы по умолчанию", work);
                var skills = Parameters(session.Catalog, p => p.Kind == ParameterKind.Skill);
                int index = skills.FindIndex(skill => skill.Id == workSkill) + 1;
                int next = Picker("Навык выработки", index, skills.Count + 1, i => i == 0 ? "Без навыка" : skills[i - 1].Name);
                if (index != next) workSkill = next == 0 ? null : skills[next - 1].Id;
                if (workSkill != null && index == 0 && GUILayout.Button("Убрать недоступный навык")) workSkill = null;
            }
            DrawList(session.Catalog, "Факторы выбора", scores, false, ref scoreParameter, ref scoreAmount);
            DrawList(session.Catalog, "Последствия действия", effects, true, ref effectParameter, ref effectAmount);

            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Сохранить правило"))
            {
                try
                {
                    if (!existing && session.Catalog.Activity(id.Trim()) != null)
                        throw new ArgumentException("Активность с таким кодом уже существует.");
                    var rules = new ActivityRules(task, (ActivityHours)hours, Number(baseScore),
                        task ? Number(priority) : 0, task ? Integer(work) : 1, task ? workSkill : null,
                        scores, effects);
                    var result = session.Catalog.SaveActivity(id, name, rules, enabled);
                    session.ApplyActivities();
                    Select(result);
                    notice = "Правило сохранено. Оно действует со следующего игрового часа.";
                }
                catch (Exception error) when (error is ArgumentException || error is FormatException || error is OverflowException)
                {
                    notice = error.Message;
                }
            }
            if (GUILayout.Button("Отменить редактирование"))
            {
                editing = false;
                notice = null;
            }
            GUILayout.EndHorizontal();
        }

        void DrawList(SimulationCatalog catalog, string title, List<ParameterTerm> terms, bool effect,
            ref int index, ref string amount)
        {
            GUILayout.Space(6);
            GUILayout.Label(title);
            int remove = -1;
            for (int i = 0; i < terms.Count; i++)
            {
                var term = terms[i];
                GUILayout.BeginHorizontal();
                GUILayout.Label($"{catalog.Parameter(term.ParameterId)?.Name ?? term.ParameterId}: {term.Amount:G}");
                if (GUILayout.Button("Убрать", GUILayout.Width(80))) remove = i;
                GUILayout.EndHorizontal();
            }
            if (remove >= 0) terms.RemoveAt(remove);
            var options = Parameters(catalog, item => item.CategoryCount == 0 && (!effect || item.Changes));
            index = Picker("Параметр", index, options.Count, i => options[i].Name);
            amount = Field(effect ? "Изменение значения" : "Баллов за единицу значения", amount);
            using (new DisabledForm(options.Count == 0))
            {
                if (GUILayout.Button("Добавить или обновить"))
                {
                    try
                    {
                        var entry = new ParameterTerm(options[index].Id, Number(amount));
                        int previous = terms.FindIndex(term => term.ParameterId == entry.ParameterId);
                        if (previous < 0) terms.Add(entry);
                        else terms[previous] = entry;
                        notice = null;
                    }
                    catch (Exception error) when (error is ArgumentException || error is FormatException || error is OverflowException)
                    {
                        notice = error.Message;
                    }
                }
            }
        }

        internal static List<ParameterDefinition> Parameters(SimulationCatalog catalog, Predicate<ParameterDefinition> predicate)
        {
            var result = new List<ParameterDefinition>();
            foreach (var parameter in catalog.Parameters)
                if (parameter.Enabled && predicate(parameter)) result.Add(parameter);
            return result;
        }
    }
}
