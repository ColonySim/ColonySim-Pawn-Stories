using System;
using UnityEngine;
using static PawnStories.PopulationPanel;

namespace PawnStories
{
    internal sealed class AutomaticTasksPanel
    {
        string interval = "3", limit = "12", work = "", priority = "2", threshold = "60", typeId;
        int condition;
        string notice;

        public void Draw(StorySession session)
        {
            GUILayout.Label(session.TaskSource == null ? "Автоматическая публикация выключена" : "Автоматическая публикация включена");
            var types = TaskPanel.EnabledTaskTypes(session.Catalog);
            int index = types.FindIndex(item => item.Id == typeId);
            int next = Picker("Тип задачи", Math.Max(0, index), types.Count, i => types[i].Name);
            if (types.Count > 0 && typeId != types[next].Id)
            {
                typeId = types[next].Id;
                work = types[next].Rules.Work.ToString();
            }
            interval = Field("Проверять каждые (игр. часы)", interval);
            limit = Field("Предел активных задач", limit);
            work = Field("Объём работы", work);
            priority = Field("Приоритет (1–3)", priority);
            var options = ActivityEditor.Parameters(session.Catalog, p => p.Kind == ParameterKind.Need);
            condition = Picker("Условие публикации", condition, options.Count + 1, i => i == 0 ?
                "Только по расписанию" : $"Среднее по активным: {options[i - 1].Name}");
            if (condition != 0) threshold = Field("Публиковать при значении от", threshold);
            GUILayout.BeginHorizontal();
            using (new DisabledForm(types.Count == 0))
            {
                if (GUILayout.Button("Включить с этими настройками"))
                {
                    try
                    {
                        session.TaskSource = new AutomaticTasks(typeId, Integer(interval), Integer(limit),
                            Integer(work), Integer(priority), condition == 0 ? null : options[condition - 1].Id,
                            condition == 0 ? 0 : Number(threshold));
                        notice = $"Включено: {types[next].Name}, проверка раз в {Integer(interval)} игр. ч";
                    }
                    catch (Exception error) when (error is ArgumentException || error is FormatException || error is OverflowException)
                    {
                        notice = error.Message;
                    }
                }
            }
            if (GUILayout.Button("Выключить"))
            {
                session.TaskSource = null;
                notice = null;
            }
            GUILayout.EndHorizontal();
            if (notice != null) GUILayout.Label(notice);
        }
    }
}
