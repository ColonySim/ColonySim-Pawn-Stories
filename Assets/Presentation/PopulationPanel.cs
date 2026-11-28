using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace PawnStories
{
    internal sealed class PopulationPanel
    {
        readonly SimulationCatalog catalog;
        IReadOnlyList<ParameterDefinition> Definitions => catalog.Parameters;
        readonly DGroup[] groups = { new DGroup("Группа 1"), new DGroup("Группа 2") };
        readonly Dictionary<(DGroup, string), ParameterDistribution> models = new Dictionary<(DGroup, string), ParameterDistribution>();
        readonly List<PopulationBatch> batches = new List<PopulationBatch>();
        readonly IParameterGeneratorMod[] generatorMods = { new StatisticalParameterGenerator(), new UniformParameterGenerator() };
        int generatorIndex;
        readonly List<(int Turn, double Mean)> series = new List<(int, double)>();
        SimulationPlayback playback;
        PopulationBatch pending;
        PopulationStatistics snapshot;
        string size = "100", active = "50", seed = "4271";
        string first, second, weights;

        string rowId = "0";
        string notice;
        int definitionIndex, groupIndex, batchIndex, groupFilter, nextId, snapshotTurn, pendingActive, activated;
        int section;
        bool original, autoRefresh, cancelling;
        float nextRefresh;
        double generationMs, activationMs, statisticsMs, uiMs, medianMs, p95Ms;
        int observedSteps = -1;
        double nextMetrics;
        Vector2 panelScroll;
        DistributionKind kind;

        public bool Busy => pending != null;
        public int Generated => nextId;
        public bool IsExperiment { get; private set; }
        public double UiMs { set => uiMs = value; }

        public PopulationPanel(SimulationPlayback playback, SimulationCatalog catalog)
        {
            this.playback = playback;
            this.catalog = catalog;
            LoadModel();
        }

        ParameterDefinition Selected => Definitions[definitionIndex];
        DGroup SelectedGroup => groups[groupIndex];

        public StorySession CreateExample(int runSeed)
        {
            var session = new StorySession(runSeed, catalog);
            var batch = CreateBatch(0, 8, runSeed, groups[0], 0);
            batch.GenerateNext(8);
            session.Activate(batch, 0, 8);
            foreach (var activity in catalog.Activities)
                if (activity.Enabled && activity.Rules.Task)
                    session.Publish(activity.Name, activity.Id, priority: 2);
            batches.Add(batch);
            nextId = batch.Count;
            IsExperiment = true;
            Refresh(session);
            return session;
        }

        PopulationBatch CreateBatch(int firstId, int count, int runSeed, DGroup group, int mod)
        {
            var enabled = new List<ParameterDefinition>();
            foreach (var parameter in Definitions)
                if (parameter.Enabled) enabled.Add(parameter);
            return new PopulationBatch(firstId, count, runSeed, group, enabled,
                id => Distribution(group, catalog.Parameter(id)), generatorMods[mod]);
        }

        ParameterDistribution Distribution(DGroup group, ParameterDefinition parameter)
        {
            if (models.TryGetValue((group, parameter.Id), out var model)) return model;
            float min = parameter.Min, max = parameter.Max;
            if (parameter.CategoryCount > 0)
            {
                var equalWeights = new float[parameter.CategoryCount];
                for (int i = 0; i < equalWeights.Length; i++) equalWeights[i] = 1;
                return new ParameterDistribution(DistributionKind.Categories, 0, 0, equalWeights);
            }
            if (parameter.Kind == ParameterKind.Skill || parameter.Kind == ParameterKind.Need)
                return new ParameterDistribution(DistributionKind.Uniform, min, min + (max - min) * .6f);
            float midpoint = group == groups[0] ? .45f : .6f;
            return new ParameterDistribution(DistributionKind.Normal, min + (max - min) * midpoint, (max - min) * .12f);
        }

        public void Reset(SimulationPlayback newPlayback)
        {
            playback = newPlayback;
            batches.Clear();
            series.Clear();
            batchIndex = nextId = 0;
            snapshot = null;
            observedSteps = -1;
            generationMs = activationMs = statisticsMs = 0;
            IsExperiment = false;
        }

        public bool SnapshotDue => autoRefresh && IsExperiment && Time.unscaledTime >= nextRefresh;

        public void Update(StorySession session)
        {
            if (pending != null)
            {
                double start = Time.realtimeSinceStartupAsDouble;
                double deadline = start + .005;
                if (!cancelling && pending.Count < pending.Capacity)
                {
                    do { pending.GenerateNext(1024); }
                    while (pending.Count < pending.Capacity && Time.realtimeSinceStartupAsDouble < deadline);
                    generationMs += (Time.realtimeSinceStartupAsDouble - start) * 1000;
                    return;
                }

                if (!cancelling && activated < pendingActive)
                {
                    do
                    {
                        int chunk = Math.Min(256, pendingActive - activated);
                        int before = session.Pawns.Count;
                        try
                        {
                            session.Activate(pending, activated, chunk);
                            activated += chunk;
                        }
                        catch (OutOfMemoryException)
                        {
                            activated += session.Pawns.Count - before;
                            cancelling = true;
                            break;
                        }
                    } while (activated < pendingActive && Time.realtimeSinceStartupAsDouble < deadline);
                    activationMs += (Time.realtimeSinceStartupAsDouble - start) * 1000;
                    return;
                }

                if (pending.Count != 0)
                {
                    batches.Add(pending);
                    nextId += pending.Count;
                }
                notice = $"{(cancelling ? "Остановлено" : "Готово")} · создано {pending.Count:N0} · активно в партии {activated:N0}";
                pending = null;
                Refresh(session);
            }

            if (session.Stepping) return;
            if (SnapshotDue) Refresh(session);
            if (session.Metrics.Steps != observedSteps && Time.unscaledTime >= nextMetrics)
            {
                observedSteps = session.Metrics.Steps;
                nextMetrics = Time.unscaledTime + 1;
                medianMs = session.Metrics.Percentile(.50);
                p95Ms = session.Metrics.Percentile(.95);
            }
        }

        public void Draw(ref StorySession session)
        {
            section = GUILayout.Toolbar(section, new[] { "Создать пешек", "Распределения", "Нагрузка" });
            panelScroll = GUILayout.BeginScrollView(panelScroll, GUI.skin.box);
            GUILayout.Label($"Активно {session.Pawns.Count:N0} · записей параметров {Generated:N0} · ход {session.Turn:N0}");
            if (notice != null) GUILayout.Label(notice);
            if (Busy)
            {
                GUILayout.Label($"Генерация {pending.Count:N0} / {pending.Capacity:N0} · активация {activated:N0} / {pendingActive:N0}");
                if (GUILayout.Button("Остановить и сохранить созданное")) cancelling = true;
            }
            else if (section == 0) DrawGeneration(ref session);
            else if (section == 1) DrawStatistics(session);
            else DrawMetrics(session);
            GUILayout.EndScrollView();
        }

        void DrawGeneration(ref StorySession session)
        {
            GUILayout.Label("Активные пешки участвуют в ходах симуляции. Все созданные пешки попадают в статистику.");
            size = Field("Сколько пешек создать", size);
            GUILayout.BeginHorizontal();
            foreach (int count in new[] { 50, 100, 1000, 1000000 })
                if (GUILayout.Button(count.ToString("N0"))) size = count.ToString();
            GUILayout.EndHorizontal();
            active = Field("Сколько сделать активными", active);
            seed = Field("Seed", seed);
            int group = GUILayout.Toolbar(groupIndex, new[] { groups[0].Name, groups[1].Name });
            if (group != groupIndex)
            {
                groupIndex = group;
                LoadModel();
            }
            generatorIndex = GUILayout.Toolbar(generatorIndex, new[] { "По модели группы", "Равномерно по области" });
            DrawParameterPicker();
            using (new DisabledForm(generatorIndex != 0 || !Selected.Enabled))
            {
                if (Selected.CategoryCount == 0)
                {
                    kind = (DistributionKind)GUILayout.Toolbar((int)kind,
                        new[] { "Константа", "Равномерное", "Нормальное" });
                    first = Field(kind == DistributionKind.Normal ? "Среднее μ" : "Значение / нижняя граница", first);
                    if (kind != DistributionKind.Constant)
                        second = Field(kind == DistributionKind.Normal ? "Стандартное отклонение σ" : "Верхняя граница", second);
                    GUILayout.Label($"Область {Selected.Min:G}…{Selected.Max:G}. Значения за её пределами прижимаются к границам.");
                }
                else weights = Field("Веса категорий через ;", weights);
                if (GUILayout.Button("Применить распределение"))
                {
                    Try(() => { SaveModel(); notice = "Распределение применяется к следующим партиям."; });
                }
            }

            GUILayout.BeginHorizontal();
            bool replace = GUILayout.Button("Создать новую популяцию");
            bool append = GUILayout.Button("Добавить пешек к текущим");
            GUILayout.EndHorizontal();
            if (replace || append)
            {
                try
                {
                    int count = Integer(size), runSeed = Integer(seed), requested = Integer(active);
                    if (requested < 0 || requested > count)
                        throw new ArgumentException("Активное количество должно быть от 0 до размера партии.");
                    if (generatorIndex == 0 && Selected.Enabled) SaveModel();
                    bool restart = replace || !IsExperiment;
                    double start = Time.realtimeSinceStartupAsDouble;
                    var batch = CreateBatch(restart ? 0 : nextId, count, runSeed, SelectedGroup, generatorIndex);
                    if (restart)
                    {
                        var source = session.TaskSource;
                        Reset(playback);
                        session = new StorySession(runSeed, catalog, session.DecisionPolicy) { TaskSource = source };
                        playback.Reset();
                    }
                    playback.Running = false;
                    playback.SingleStep = false;
                    IsExperiment = true;
                    pending = batch;
                    pendingActive = requested;
                    activated = 0;
                    cancelling = false;
                    generationMs = (Time.realtimeSinceStartupAsDouble - start) * 1000;
                    activationMs = 0;
                    notice = null;
                }
                catch (Exception error) when (error is ArgumentException || error is FormatException || error is OverflowException || error is OutOfMemoryException)
                {
                    notice = error.Message;
                }
            }

        }

        void DrawParameterPicker()
        {
            int choice = Picker("Параметр", definitionIndex, Definitions.Count, i => Definitions[i].Enabled ? Definitions[i].Name : Definitions[i].Name + " (отключён)");
            if (choice == definitionIndex) return;
            definitionIndex = choice;
            LoadModel();
            snapshot = null;
            series.Clear();
        }

        void LoadModel()
        {
            var model = Distribution(SelectedGroup, Selected);
            kind = model.Kind;
            first = model.First.ToString("G", CultureInfo.InvariantCulture);
            second = model.Second.ToString("G", CultureInfo.InvariantCulture);
            var parts = new string[model.Weights.Count];
            for (int i = 0; i < parts.Length; i++) parts[i] = model.Weights[i].ToString("G", CultureInfo.InvariantCulture);
            weights = string.Join(";", parts);
        }

        void SaveModel()
        {
            var model = Selected.CategoryCount != 0
                ? new ParameterDistribution(DistributionKind.Categories, 0, 0, Array.ConvertAll(weights.Split(';'), Number))
                : new ParameterDistribution(kind, Number(first), kind == DistributionKind.Constant ? 0 : Number(second));
            if (Selected.CategoryCount != 0 && model.Weights.Count != Selected.CategoryCount)
                throw new ArgumentException($"Нужно {Selected.CategoryCount} веса.");
            models[(SelectedGroup, Selected.Id)] = model;
        }

        void DrawStatistics(StorySession session)
        {
            DrawParameterPicker();
            int newGroup = GUILayout.Toolbar(groupFilter, new[] { "Все группы", groups[0].Name, groups[1].Name });
            int newBatch = Picker("Запуск генерации", batchIndex, batches.Count + 1, i => i == 0 ? "Все" :
                $"#{i} · {batches[i - 1].Group.Name} · {batches[i - 1].Count:N0} · seed {batches[i - 1].Seed} · {batches[i - 1].Generator.Version}");
            bool newOriginal = GUILayout.Toggle(original, "Показывать исходные значения");
            if (newGroup != groupFilter || newBatch != batchIndex || newOriginal != original)
            {
                groupFilter = newGroup;
                batchIndex = newBatch;
                original = newOriginal;
                snapshot = null;
                series.Clear();
            }
            autoRefresh = GUILayout.Toggle(autoRefresh, "Обновлять снимок каждую секунду");
            if (GUILayout.Button("Снять статистику")) Refresh(session);

            if (snapshot != null)
            {
                GUILayout.Label($"Снимок на ходе {snapshotTurn} · значений {snapshot.Count:N0} · без значения {snapshot.Missing:N0}");
                if (snapshot.Count > 0)
                {
                    GUILayout.Label($"Среднее {snapshot.Mean:F2} · σ {snapshot.Deviation:F2} · диапазон {snapshot.Min:F2}…{snapshot.Max:F2}");
                    GUILayout.Label("Синий — значения пешек. Жёлтый — ожидаемые частоты при создании этих партий.");
                    DrawHistogram(snapshot);
                    if (series.Count > 1) DrawSeries();
                }
            }
            var model = Distribution(SelectedGroup, Selected);
            GUILayout.Label($"Настройка следующей генерации · {SelectedGroup.Name} · {(generatorIndex == 0 ? Describe(model) : "равномерно по области")}");
            rowId = Field("Посмотреть пешку по ID", rowId);
            if (int.TryParse(rowId, out int id))
            {
                var batch = batches.Find(item => id >= item.FirstId && id - item.FirstId < item.Count);
                var column = batch?.Find(Selected.Id);
                if (column != null)
                {
                    int row = id - batch.FirstId;
                    GUILayout.Label($"#{id} · {batch.Group.Name} · {Selected.Name}: {column.Read(row, true):G5} → {column.Read(row, false):G5}");
                }
            }
        }

        void Refresh(StorySession session)
        {
            double start = Time.realtimeSinceStartupAsDouble;
            var selected = new List<PopulationBatch>();
            for (int i = 0; i < batches.Count; i++)
                if ((batchIndex == 0 || batchIndex == i + 1) &&
                    (groupFilter == 0 || batches[i].Group == groups[groupFilter - 1]))
                    selected.Add(batches[i]);
            snapshot = new PopulationStatistics(Selected, selected, original);
            snapshotTurn = session.Turn;
            if (snapshot.Count > 0 && (series.Count == 0 || series[series.Count - 1].Turn != session.Turn))
            {
                if (series.Count >= 120) series.RemoveAt(0);
                series.Add((session.Turn, snapshot.Mean));
            }
            statisticsMs = (Time.realtimeSinceStartupAsDouble - start) * 1000;
            nextRefresh = Time.unscaledTime + 1;
        }

        void DrawSeries()
        {
            GUILayout.Label($"Среднее за последние {series.Count} снимков · ходы {series[0].Turn}–{series[series.Count - 1].Turn}");
            var rect = GUILayoutUtility.GetRect(100, 42, GUILayout.ExpandWidth(true));
            if (Event.current.type != EventType.Repaint) return;
            float width = rect.width / series.Count;
            for (int i = 0; i < series.Count; i++)
            {
                float height = (float)((series[i].Mean - Selected.Min) / ((double)Selected.Max - Selected.Min)) * rect.height;
                Paint(new Rect(rect.x + i * width, rect.yMax - height, Mathf.Max(1, width - 1), height), new Color(.3f, .75f, .65f));
            }
        }

        static void DrawHistogram(PopulationStatistics data)
        {
            var rect = GUILayoutUtility.GetRect(200, 125, GUILayout.ExpandWidth(true));
            if (Event.current.type == EventType.Repaint)
            {
                double max = 1;
                for (int i = 0; i < data.Observed.Length; i++)
                    max = Math.Max(max, Math.Max(data.Observed[i], data.Expected[i]));
                float width = rect.width / data.Observed.Length;
                for (int i = 0; i < data.Observed.Length; i++)
                {
                    float actual = (float)(data.Observed[i] / max) * rect.height;
                    float expected = (float)(data.Expected[i] / max) * rect.height;
                    Paint(new Rect(rect.x + i * width, rect.yMax - actual, width * .53f, actual), new Color(.29f, .61f, .95f));
                    Paint(new Rect(rect.x + (i + .54f) * width, rect.yMax - expected, width * .39f, expected), new Color(.95f, .75f, .3f));
                }
            }
            for (int i = 0; i < data.Observed.Length; i++)
                GUILayout.Label($"{data.Edges[i]:G4}…{data.Edges[i + 1]:G4}    {data.Observed[i]:N0} / {data.Expected[i]:F1}");
        }

        static void Paint(Rect rect, Color color)
        {
            Color previous = GUI.color;
            GUI.color = color;
            GUI.DrawTexture(rect, Texture2D.whiteTexture);
            GUI.color = previous;
        }

        void DrawMetrics(StorySession session)
        {
            var metrics = session.Metrics;
            long bytes = 0;
            foreach (var batch in batches) bytes += batch.ValueBytes;
            GUILayout.Label($"Среда: Unity {Application.unityVersion} · {SystemInfo.processorType} · {Application.platform}");
            GUILayout.Label($"Сценарий: {(session.Pawns.Count == 0 ? "генерация и статистика" : "индивидуальные ходы")} · seed {session.Seed}");
            GUILayout.Label($"Партии {batches.Count:N0} · активны {session.Pawns.Count:N0} · ходов {metrics.Steps:N0} · реальное время {playback.RealSeconds:F1} с");
            GUILayout.Label($"Последняя партия: генерация {generationMs:F2} мс · активация {activationMs:F2} мс · снимок {statisticsMs:F2} мс");
            GUILayout.Label($"Последний ход: задачи {metrics.TaskMs:F2} мс · выбор {metrics.ChoiceMs:F2} мс · исполнение {metrics.ExecutionMs:F2} мс");
            GUILayout.Label($"p50 {medianMs:F2} мс · p95 {p95Ms:F2} мс по последним 256 ходам · вычисления всего {metrics.TotalMs:F1} мс");
            GUILayout.Label($"Отрисовка команд IMGUI: {uiMs:F2} мс за Repaint");
            GUILayout.Label($"Память значений партий: {bytes / 1048576d:F2} МиБ · управляемая память процесса: {GC.GetTotalMemory(false) / 1048576d:F2} МиБ");
            GUILayout.Label($"Аллокации потока на последнем ходе: {metrics.AllocatedBytes:N0} Б · сборки GC: {GC.CollectionCount(0)}/{GC.CollectionCount(1)}/{GC.CollectionCount(2)}");
            GUILayout.Label($"Активные задачи {session.ActiveTasks:N0} · завершено {session.TaskTotals.Completed:N0}");
        }

        internal readonly struct DisabledForm : IDisposable
        {
            readonly bool previous;
            public DisabledForm(bool disabled)
            {
                previous = GUI.enabled;
                GUI.enabled = previous && !disabled;
            }
            public void Dispose() => GUI.enabled = previous;
        }

        static string Describe(ParameterDistribution model)
        {
            switch (model.Kind)
            {
                case DistributionKind.Constant: return $"константа {model.First:G}";
                case DistributionKind.Normal: return $"нормальное μ={model.First:G}, σ={model.Second:G}";
                case DistributionKind.Uniform: return $"равномерное {model.First:G}…{model.Second:G}";
                default: return "веса " + string.Join(", ", model.Weights);
            }
        }

        internal static int Picker(string label, int index, int count, Func<int, string> caption, float labelWidth = 155)
        {
            GUILayout.BeginHorizontal();
            if (labelWidth > 0) GUILayout.Label(label, GUILayout.Width(labelWidth));
            index = Mathf.Clamp(index, 0, Mathf.Max(0, count - 1));
            if (GUILayout.Button("◀", GUILayout.Width(35)) && count > 0) index = (index + count - 1) % count;
            GUILayout.Label(count == 0 ? "Нет вариантов" : caption(index), GUILayout.ExpandWidth(true));
            if (GUILayout.Button("▶", GUILayout.Width(35)) && count > 0) index = (index + 1) % count;
            GUILayout.EndHorizontal();
            return index;
        }

        internal static string Field(string label, string value)
        {
            GUILayout.BeginHorizontal();
            GUILayout.Label(label, GUILayout.Width(245));
            value = GUILayout.TextField(value);
            GUILayout.EndHorizontal();
            return value;
        }

        void Try(Action action)
        {
            try { action(); }
            catch (Exception error) when (error is ArgumentException || error is FormatException || error is OverflowException)
            { notice = error.Message; }
        }

        internal static int Integer(string value) => int.Parse(value, CultureInfo.InvariantCulture);
        internal static float Number(string value)
        {
            float result = float.Parse(value.Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture);
            if (float.IsNaN(result) || float.IsInfinity(result)) throw new FormatException("Введите конечное число.");
            return result;
        }
    }
}
