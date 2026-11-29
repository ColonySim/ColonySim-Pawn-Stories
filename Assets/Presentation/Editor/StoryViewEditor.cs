using System;
using UnityEditor;
using UnityEngine;

namespace PawnStories.Editor
{
    [CustomEditor(typeof(StoryView))]
    internal sealed class StoryViewEditor : UnityEditor.Editor
    {
        static readonly string[] Tabs = { "Пешки", "Параметры", "Действия", "Заказы", "Группы" };
        static readonly string[] Fields = { "pawns", "parameters", "activities", "orders", "groups" };
        static readonly string[] Hints = {
            "Каждая строка — отдельная пешка. Начальные значения по ID переопределяют выборку из кривой.",
            "Опишите характеристику, навык или потребность. По горизонтали кривой — квантиль 0–1, по вертикали — значение.",
            "ID параметров связывают веса выбора, эффекты и навык работы. Task отмечает действие, для которого нужен заказ.",
            "Для каждого стартового заказа задайте ID рабочего действия, объём и приоритет.",
            "Фоновая численность добавляется к стартовым пешкам. Кривые группы переопределяют распределения указанных параметров."
        };
        int tab;
        string validation;
        bool valid, experiment;
        ShiftPanel shift;

        public override void OnInspectorGUI()
        {
            var view = (StoryView)target;
            if (view.TryGetComponent<CityModule>(out var city) && city.enabled)
            {
                EditorGUILayout.HelpBox("Городской сценарий активен. Численность, распределения и скорость обучения задаются в компоненте City Module на этом объекте.", MessageType.Info);
                return;
            }
            serializedObject.Update();
            if (!serializedObject.FindProperty("initialized").boolValue)
            {
                _ = view.Scenario;
                EditorUtility.SetDirty(view);
                serializedObject.Update();
            }
            var scenario = serializedObject.FindProperty("scenario");
            EditorGUILayout.LabelField("Стартовый сценарий", EditorStyles.boldLabel);
            using (new EditorGUI.DisabledScope(Application.isPlaying))
            {
                EditorGUI.BeginChangeCheck();
                EditorGUILayout.PropertyField(scenario.FindPropertyRelative("group"), new GUIContent("Поселение"));
                EditorGUILayout.PropertyField(scenario.FindPropertyRelative("seed"), new GUIContent("Зерно генерации"));
                tab = GUILayout.Toolbar(tab, Tabs);
                EditorGUILayout.HelpBox(Hints[tab], MessageType.None);
                EditorGUILayout.PropertyField(scenario.FindPropertyRelative(Fields[tab]), new GUIContent(Tabs[tab]), true);
                if (EditorGUI.EndChangeCheck()) validation = null;
                serializedObject.ApplyModifiedProperties();
                if (GUILayout.Button("Проверить сценарий"))
                {
                    try { var run = view.Scenario.Build(); validation = $"Пешек: {run.Pawns.Count}, заказов: {run.ActiveTasks}."; valid = true; }
                    catch (Exception ex) { validation = ex.Message; valid = false; }
                }
            }
            if (validation != null) EditorGUILayout.HelpBox(validation, valid ? MessageType.Info : MessageType.Error);
            if (!Application.isPlaying || !view.TryGetComponent<PawnStoriesRoot>(out var root)) return;
            experiment = EditorGUILayout.Foldout(experiment, "Отдельный эксперимент со сменой", true);
            if (experiment)
            {
                shift ??= new ShiftPanel(root);
                shift.Draw();
            }
        }
    }
}
