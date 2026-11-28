using System;
using System.Collections.Generic;
using UnityEngine;
using static PawnStories.PopulationPanel;

namespace PawnStories
{
    internal sealed class TaskPanel
    {
        readonly ActivityEditor rules = new ActivityEditor();
        readonly AutomaticTasksPanel automatic = new AutomaticTasksPanel();
        string title = "", priority = "2", work = "", notice, typeId;
        int page, boardPage, filter;
        Vector2 scroll;

        public void Draw(StorySession session, Pawn pawn)
        {
            page = GUILayout.Toolbar(page, new[] { "Доска", "Правила выбора", "Выполнение", "Автозадачи" });
            scroll = GUILayout.BeginScrollView(scroll, GUI.skin.box);

            switch (page)
            {
                case 0: DrawBoard(session); break;
                case 1:
                    GUILayout.Label("Пешка сравнивает доступные задачи и личные действия. При равных баллах выбирает личное действие.");
                    rules.Draw(session, true, pawn);
                    break;
                case 2: DrawStatistics(session); break;
                default: automatic.Draw(session); break;
            }
            GUILayout.EndScrollView();
        }

        void DrawBoard(StorySession session)
        {
            session.SetTicketsEnabled(GUILayout.Toggle(session.TicketsEnabled, "Пешки видят опубликованные задачи"));
            var types = EnabledTaskTypes(session.Catalog);
            int index = types.FindIndex(item => item.Id == typeId);
            int next = Picker("Тип новой задачи", Math.Max(0, index), types.Count, i => types[i].Name);
            if (types.Count > 0)
            {
                var type = types[next];
                if (typeId != type.Id)
                {
                    typeId = type.Id;
                    work = type.Rules.Work.ToString();
                }

                title = Field("Своё название (необязательно)", title);
                work = Field("Объём работы", work);
                priority = Field("Приоритет (1–3)", priority);
                GUILayout.BeginHorizontal();
                if (GUILayout.Button("Опубликовать задачу"))
                {
                    try
                    {
                        session.Publish(string.IsNullOrWhiteSpace(title) ? type.Name : title,
                            type.Id, Integer(work), Integer(priority));
                        title = "";
                        boardPage = filter = 0;
                        notice = null;
                    }
                    catch (Exception error) when (error is ArgumentException || error is FormatException || error is OverflowException)
                    { notice = error.Message; }
                }
                if (GUILayout.Button("Правило этого типа")) OpenRule(type);
                GUILayout.EndHorizontal();
            }
            else GUILayout.Label("Создайте или включите тип задачи во вкладке «Правила выбора».");
            if (notice != null) GUILayout.Label(notice);

            GUILayout.Space(8);
            int nextFilter = GUILayout.Toolbar(filter, new[] { "Активные", "Выполненные", "Снятые" });
            if (filter != nextFilter) boardPage = 0;
            filter = nextFilter;

            const int pageSize = 12;
            int count = 0;
            foreach (var ticket in session.Tickets) if (Matches(ticket)) count++;
            int pageCount = Math.Max(1, (count + pageSize - 1) / pageSize);
            boardPage = Picker($"Задач: {count:N0}", boardPage, pageCount, i => $"Страница {i + 1} из {pageCount}");
            if (count == 0) GUILayout.Label("В этом списке пока нет задач.");

            int position = 0;
            for (int i = session.Tickets.Count - 1; i >= 0; i--)
            {
                var ticket = session.Tickets[i];
                if (!Matches(ticket)) continue;
                int current = position++;
                if (current < boardPage * pageSize) continue;
                if (current >= (boardPage + 1) * pageSize) break;
                DrawTicket(session, ticket);
            }
        }

        bool Matches(WorkTicket ticket) => filter == 1 ? ticket.Remaining == 0 :
            ticket.Remaining > 0 && (filter == 0 ? ticket.Priority > 0 : ticket.Priority == 0);

        void DrawTicket(StorySession session, WorkTicket ticket)
        {
            GUILayout.BeginVertical(GUI.skin.box);
            GUILayout.Label($"#{ticket.Id} · {ticket.Title} · {(ticket.Automatic ? "автоматическая" : "ручная")}");
            string status = ticket.Remaining == 0 ? $"завершена на ходе {ticket.CompletedAt}" :
                ticket.Priority > 0 ? $"приоритет {ticket.Priority}" : "снята с доски";
            GUILayout.Label($"Работа {ticket.Total - ticket.Remaining:N0} из {ticket.Total:N0} · {status} · опубликована на ходе {ticket.PublishedAt}");
            GUILayout.Label($"Выборов: {ticket.Choices:N0} · вкладов: {ticket.Contributions:N0}");
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Правило выбора")) OpenRule(ticket.Activity, ticket);
            if (ticket.Remaining > 0 && ticket.Activity.Enabled)
            {
                for (int level = 1; level <= 3; level++)
                    if (GUILayout.Button(ticket.Priority == level ? $"[{level}]" : level.ToString(), GUILayout.Width(40)))
                        session.SetPriority(ticket.Id, level);
                if (ticket.Priority > 0 && GUILayout.Button("Снять", GUILayout.Width(70)))
                    session.SetPriority(ticket.Id, 0);
            }
            GUILayout.EndHorizontal();
            GUILayout.EndVertical();
        }

        void OpenRule(ActivityDefinition activity, WorkTicket ticket = null)
        {
            rules.Select(activity, ticket);
            page = 1;
            scroll = Vector2.zero;
        }

        static void DrawStatistics(StorySession session)
        {
            GUILayout.Label($"Статистика за текущий запуск · прошло {session.Turn:N0} игровых часов");
            GUILayout.Label("Выборов может быть больше вкладов: за тот же час задачу может завершить другая пешка.");
            DrawTotals("Все типы задач", session.TaskTotals);
            foreach (var activity in session.Catalog.Activities)
            {
                if (!activity.Rules.Task) continue;
                var stats = session.StatisticsFor(activity.Id);
                if (stats != null) DrawTotals(activity.Name, stats);
            }
        }

        static void DrawTotals(string title, TaskStatistics stats)
        {
            GUILayout.BeginVertical(GUI.skin.box);
            GUILayout.Label(title);
            GUILayout.Label($"Опубликовано {stats.Published:N0} (авто {stats.Automatic:N0}) · начато {stats.Started:N0} · активно {stats.Active:N0} · снято {stats.Withdrawn:N0}");
            string rate = stats.Published == 0 ? "—" : ((double)stats.Completed / stats.Published).ToString("P1");
            string duration = stats.MeanCompletionHours.HasValue ? $"{stats.MeanCompletionHours.Value:F1} игр. ч" : "—";
            GUILayout.Label($"Выполнено {stats.Completed:N0} · доля от опубликованных {rate} · среднее время от публикации {duration}");
            GUILayout.Label($"Выборов {stats.Choices:N0} · действий с вкладом {stats.Contributions:N0} · единиц работы {stats.Work:N0}");
            GUILayout.EndVertical();
        }

        internal static List<ActivityDefinition> EnabledTaskTypes(SimulationCatalog catalog)
        {
            var result = new List<ActivityDefinition>();
            foreach (var activity in catalog.Activities)
                if (activity.Enabled && activity.Rules.Task) result.Add(activity);
            return result;
        }
    }
}
