using System;
using System.Collections.Generic;
using UnityEngine;
using static PawnStories.PopulationPanel;

namespace PawnStories
{
    internal sealed class ModelPanel
    {
        static readonly string[] Kinds = { "Характеристики", "Навыки", "Потребности" };
        readonly ActivityEditor activities = new ActivityEditor();
        string name = "", id = "", min = "0", max = "100", rate = "0", selectedId, editingId, notice;
        bool changes, categorical, enabled = true, editing;
        int page, kind;
        Vector2 scroll;

        public void Draw(StorySession session, Pawn pawn)
        {
            page = GUILayout.Toolbar(page, new[] { "Параметры пешек", "Личные действия" });
            scroll = GUILayout.BeginScrollView(scroll, GUI.skin.box);
            if (page == 0) DrawParameters(session.Catalog);
            else activities.Draw(session, false, pawn);
            GUILayout.EndScrollView();
        }

        void DrawParameters(SimulationCatalog catalog)
        {
            GUILayout.Label("Эти параметры используются в генерации, распределениях и правилах действий.");
            int nextKind = GUILayout.Toolbar(kind, Kinds);
            if (nextKind != kind)
            {
                kind = nextKind;
                editing = false;
                notice = null;
            }
            var options = new List<ParameterDefinition>();
            foreach (var parameter in catalog.Parameters)
                if ((int)parameter.Kind == kind) options.Add(parameter);
            int selected = options.FindIndex(parameter => parameter.Id == selectedId);
            selected = Picker("Параметр", Math.Max(0, selected), options.Count,
                i => options[i].Name + (options[i].Enabled ? "" : " (отключён)"));
            var parameterDefinition = options.Count > 0 ? options[selected] : null;
            selectedId = parameterDefinition?.Id;

            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Добавить параметр")) Load(null);
            if (parameterDefinition != null && GUILayout.Button("Редактировать параметр")) Load(parameterDefinition);
            GUILayout.EndHorizontal();
            if (editing) DrawForm(catalog);
            else if (parameterDefinition != null)
            {
                GUILayout.Label($"{parameterDefinition.Name} · код {parameterDefinition.Id}");
                GUILayout.Label($"Диапазон: {parameterDefinition.Min:G}…{parameterDefinition.Max:G} · " +
                    (parameterDefinition.Changes ? $"изменение за час: {parameterDefinition.HourlyChange:G}" : "постоянное значение"));
            }

            GUILayout.Space(8);
            GUILayout.Label("Новые параметры получают значения при генерации. Пересоздайте популяцию, чтобы заполнить их у всех пешек.");
            if (notice != null) GUILayout.Label(notice);
        }

        void Load(ParameterDefinition parameter)
        {
            editing = true;
            editingId = parameter?.Id;
            id = editingId ?? "";
            name = parameter?.Name ?? "";
            min = (parameter?.Min ?? 0).ToString("G");
            max = (parameter?.Max ?? (kind == (int)ParameterKind.Skill ? 10 : 100)).ToString("G");
            rate = (parameter?.HourlyChange ?? 0).ToString("G");
            changes = parameter?.Changes ?? kind != (int)ParameterKind.Trait;
            categorical = (parameter?.CategoryCount ?? 0) > 0;
            enabled = parameter?.Enabled ?? true;
            notice = null;
        }

        void DrawForm(SimulationCatalog catalog)
        {
            using (new DisabledForm(editingId != null)) id = Field("Код параметра", id);
            name = Field("Название в интерфейсе", name);
            if (editingId == null)
            {
                if (kind == (int)ParameterKind.Trait)
                    categorical = GUILayout.Toggle(categorical, "Три категории (0, 1, 2)");
                if (!categorical)
                {
                    min = Field("Минимум", min);
                    max = Field("Максимум", max);
                    if (kind != (int)ParameterKind.Need)
                        changes = GUILayout.Toggle(changes, "Значение может меняться");
                }
            }
            if (changes && !categorical) rate = Field("Изменение за игровой час", rate);
            if (editingId != null) enabled = GUILayout.Toggle(enabled, "Используется в симуляции и генерации");

            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Сохранить"))
            {
                try
                {
                    float rateValue = changes && !categorical ? Number(rate) : 0;
                    if (editingId == null)
                    {
                        var parameter = new ParameterDefinition(id, categorical ? 0 : Number(min),
                            categorical ? 2 : Number(max), changes && !categorical, categorical ? 3 : 0,
                            name, (ParameterKind)kind, rateValue);
                        catalog.AddParameter(parameter);
                        selectedId = parameter.Id;
                        notice = "Добавлено. Значения появятся в новых партиях.";
                    }
                    else
                    {
                        catalog.EditParameter(editingId, name, rateValue, enabled);
                        notice = "Изменения применены.";
                    }
                    editing = false;
                }
                catch (Exception error) when (error is ArgumentException || error is FormatException || error is OverflowException)
                { notice = error.Message; }
            }
            if (GUILayout.Button("Отмена")) editing = false;
            GUILayout.EndHorizontal();
        }
    }
}
