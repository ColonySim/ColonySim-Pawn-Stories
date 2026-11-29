using System;
using UnityEngine;

namespace PawnStories
{
    [DisallowMultipleComponent]
    public sealed class StoryView : MonoBehaviour
    {
        [SerializeField] PopulationScenario scenario;
        [SerializeField, HideInInspector] bool initialized;
        public PopulationScenario Scenario
        {
            get
            {
                if (!initialized) Reset();
                return scenario;
            }
        }

        readonly SimulationPlayback playback = new();
        readonly int[] bins = new int[5];
        StorySession session;
        MetricBar bar;
        GUIStyle title, section, text, muted, tab, activeTab;
        Vector2 scroll, roster;
        int page, selected, parameterIndex, sampledIndex = -1, sampledTurn = -1;
        int sampleCount, groupIndex, sampledGroup = -1;
        System.Collections.Generic.List<ObservedGroup> groups;
        readonly StatisticalParameterGenerator generator = new();
        string error;
        CityModule cityModule;
        CityDashboard dashboard;
        CitySimulation boundCity;
        string[] groupNames, parameterNames;
        static readonly string[] Pages = { "Популяция", "Пешки", "Работы" };

        void Reset() { scenario = PopulationScenario.Example(); initialized = true; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (FindAnyObjectByType<StoryView>(FindObjectsInactive.Include)) return;
            var obj = new GameObject("Pawn Stories");
            obj.AddComponent<PawnStoriesRoot>();
            obj.AddComponent<SharedWorldModule>();
            obj.AddComponent<PopulationGroupModule>().UseDefaultProfile();
            obj.AddComponent<PawnBehaviorModule>();
            obj.AddComponent<CityModule>();
        }

        void Start()
        {
            cityModule = GetComponent<CityModule>();
            if (cityModule && cityModule.isActiveAndEnabled) return;
            try
            {
                session = Scenario.Build(out groups);
                groupNames = groups.ConvertAll(g => g.Group.Name).ToArray();
                parameterNames = Scenario.parameters.ConvertAll(p => p.name).ToArray();
                playback.Running = true;
            }
            catch (Exception ex) { error = ex.Message; Debug.LogException(ex, this); }
        }

        void Update() { dashboard?.Update(Time.unscaledDeltaTime); if (session != null) playback.Update(session, true); }

        void Styles()
        {
            if (bar != null) return;
            bar = new MetricBar();
            text = new GUIStyle(GUI.skin.label) { fontSize = 15, wordWrap = true };
            muted = new GUIStyle(text);
            muted.normal.textColor = new Color(.70f,.76f,.80f);
            title = new GUIStyle(text) { fontSize = 25, fontStyle = FontStyle.Bold };
            section = new GUIStyle(text) { fontSize = 18, fontStyle = FontStyle.Bold };
            tab = new GUIStyle(text) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold };
            activeTab = new GUIStyle(tab);
            activeTab.normal.textColor = MetricBar.Teal;
        }

        void OnGUI()
        {
            if (cityModule && cityModule.isActiveAndEnabled)
            {
                var root = GetComponent<PawnStoriesRoot>();
                var city = root.Current?.Get<CitySimulation>();
                if (city != null)
                {
                    if (boundCity != city) { boundCity = city; dashboard = new CityDashboard(city); }
                    dashboard.Draw();
                }
                else GUILayout.Label(root.ConfigurationError ?? "Подготовка города…");
                return;
            }
            Styles();
            float scale = Mathf.Min(1, Screen.width / 560f);
            var previous = GUI.matrix;
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1));
            float w = Screen.width / scale, h = Screen.height / scale;
            MetricBar.Paint(new Rect(0, 0, w, h), new Color(.055f,.085f,.11f));
            float margin = Mathf.Max(16, (w - 1040) / 2);
            GUILayout.BeginArea(new Rect(margin, 12, w - margin * 2, h - 22));
            if (session == null) GUILayout.Label(error ?? "Подготовка популяции…", text);
            else
            {
                GUILayout.BeginHorizontal();
                GUILayout.Label(Scenario.group, title);
                GUILayout.FlexibleSpace();
                GUILayout.Label($"День {session.Day}  ·  {session.Hour:00}:00", text);
                if (GUILayout.Button(playback.Running ? "Пауза" : "Пуск", GUILayout.Width(70), GUILayout.Height(29)))
                    playback.Running = !playback.Running;
                if (GUILayout.Button("+1 час", GUILayout.Width(70), GUILayout.Height(29)))
                { playback.Running = false; playback.SingleStep = true; }
                GUILayout.EndHorizontal();
                GUILayout.Space(6);
                GUILayout.BeginHorizontal();
                for (int i = 0; i < Pages.Length; i++)
                {
                    var rect = GUILayoutUtility.GetRect(1, 36, GUILayout.ExpandWidth(true));
                    if (GUI.Button(rect, Pages[i], i == page ? activeTab : tab) && i != page)
                    { page = i; scroll = Vector2.zero; }
                    if (i == page) MetricBar.Paint(new Rect(rect.x, rect.yMax - 3, rect.width, 3), MetricBar.Teal);
                }
                GUILayout.EndHorizontal();
                GUILayout.Space(12);
                if (page == 1) DrawPawns();
                else
                {
                    scroll = GUILayout.BeginScrollView(scroll);
                    if (page == 0) DrawPopulation(); else DrawWork();
                    GUILayout.EndScrollView();
                }
            }
            GUILayout.EndArea();
            bar.DrawTooltip(w, h);
            GUI.matrix = previous;
        }

        void DrawPopulation()
        {
            int total = session.Pawns.Count;
            foreach (var item in groups) total += item.Profile.BackgroundCount;
            GUILayout.Label($"{total} жителей   ·   {session.Pawns.Count} известных пешек", section);
            GUILayout.Space(8);
            groupIndex = GUILayout.SelectionGrid(groupIndex, groupNames, Mathf.Min(3, groupNames.Length), GUILayout.MinHeight(30));
            var cohort = groups[groupIndex];
            GUILayout.Label($"В группе: {cohort.Profile.Count}   ·   Не уточнены: {cohort.Profile.BackgroundCount}", muted);
            using (new PopulationPanel.DisabledForm(cohort.Profile.BackgroundCount == 0 || session.Stepping))
                if (GUILayout.Button("Запросить жителя этой группы", GUILayout.Height(30)))
                {
                    cohort.Reveal(session);
                    selected = session.Pawns.Count - 1;
                    roster.y = selected * 35;
                    scroll = Vector2.zero;
                    sampledGroup = -1;
                    page = 1;
                }
            GUILayout.Space(10);
            GUILayout.Label("Распределение характеристики", section);
            var parameters = session.Catalog.Parameters;
            if (parameters.Count == 0) { GUILayout.Label("В сценарии нет параметров.", text); return; }
            GUILayout.Space(12);
            parameterIndex = GUILayout.SelectionGrid(parameterIndex, parameterNames, Mathf.Min(3, parameters.Count));
            var p = parameters[parameterIndex];
            if ((sampledTurn != session.Turn || sampledIndex != parameterIndex || sampledGroup != groupIndex) && !session.Stepping)
            {
                Array.Clear(bins, 0, bins.Length);
                sampleCount = 0;
                foreach (var pawn in session.Pawns)
                    if (cohort.Profile.Members.IsKnown(pawn.Id) && pawn.TryRead(p.Id, out float value))
                    {
                        bins[Mathf.Min(bins.Length - 1, (int)(Mathf.InverseLerp(p.Min, p.Max, value) * bins.Length))]++;
                        sampleCount++;
                    }
                sampledTurn = session.Turn;
                sampledIndex = parameterIndex;
                sampledGroup = groupIndex;
            }
            if (sampledIndex != parameterIndex || sampledGroup != groupIndex) return;
            GUILayout.Label(Scenario.parameters[parameterIndex].description, muted);
            GUILayout.Label("Модель группы  ·  ожидаемая доля жителей", section);
            for (int i = 0; i < bins.Length; i++)
            {
                float low = Mathf.Lerp(p.Min, p.Max, i / (float)bins.Length);
                float high = Mathf.Lerp(p.Min, p.Max, (i + 1) / (float)bins.Length);
                double upper = i == bins.Length - 1 ? 1 : cohort.Profile.ProbabilityBelow(p.Id, high, generator);
                float fraction = (float)(upper - cohort.Profile.ProbabilityBelow(p.Id, low, generator));
                bar.Draw($"{low:0.##} – {high:0.##}", fraction, $"{fraction:P1}", "Вероятность по кривой группы до индивидуальной генерации.", MetricBar.Teal);
            }
            GUILayout.Label($"Наблюдения  ·  измерено у {sampleCount} жителей", section);
            for (int i = 0; i < bins.Length; i++)
            {
                float low = Mathf.Lerp(p.Min,p.Max,i / (float)bins.Length);
                float high = Mathf.Lerp(p.Min,p.Max,(i+1) / (float)bins.Length);
                float ratio = sampleCount == 0 ? 0 : bins[i] / (float)sampleCount;
                bar.Draw($"{low:0.##} – {high:0.##}", ratio, $"{bins[i]}  ·  {ratio:P0}",
                    $"{p.Name}. От {low:0.##} включительно до {high:0.##} {(i == bins.Length-1 ? "включительно" : "исключительно")}. Пешек с измерением: {sampleCount}.", MetricBar.Blue);
            }
        }

        void DrawPawns()
        {
            if (session.Pawns.Count == 0) { GUILayout.Label("В сценарии нет пешек.", text); return; }
            GUILayout.BeginHorizontal();
            roster = GUILayout.BeginScrollView(roster, GUILayout.Width(156));
            for (int i = 0; i < session.Pawns.Count; i++)
                if (GUILayout.Button(PawnName(i), i == selected ? activeTab : tab, GUILayout.MinHeight(32)) && i != selected)
                { selected = i; scroll = Vector2.zero; }
            GUILayout.EndScrollView();
            GUILayout.Space(14);
            scroll = GUILayout.BeginScrollView(scroll);
            var pawn = session.Pawns[selected];
            GUILayout.Label(PawnName(selected), title);
            GUILayout.Label($"{Scenario.group}  /  Группы пешки", muted);
            foreach (var membership in groups)
                if (membership.Profile.Members.IsKnown(pawn.Id) && GUILayout.Button(membership.Group.Name))
                {
                    groupIndex = groups.IndexOf(membership);
                    scroll = Vector2.zero;
                    page = 0;
                }
            string action = pawn.Intention.Ticket?.Title ?? pawn.Intention.Activity?.Name;
            GUILayout.Label(action == null ? "Занятие пока не выбрано" : $"В {pawn.Intention.Hour:00}:00 выбрано · {action}", text);
            GUILayout.Label($"Рабочее время  {pawn.Schedule.WorkHour:00}:00–{pawn.Schedule.WorkEnd:00}:00", muted);
            DrawKind(pawn, ParameterKind.Trait, "Характеристики", MetricBar.Blue);
            DrawKind(pawn, ParameterKind.Skill, "Навыки", MetricBar.Teal);
            DrawKind(pawn, ParameterKind.Need, "Потребности", MetricBar.Gold);
            bool first = true;
            foreach (var p in session.Catalog.Parameters)
            {
                if (pawn.TryRead(p.Id, out _)) continue;
                if (first) { GUILayout.Space(12); GUILayout.Label("Запросить сведения", section); first = false; }
                if (GUILayout.Button($"Уточнить: {p.Name}") && !session.Stepping)
                {
                    pawn.Request(p.Id, out _);
                    sampledGroup = -1;
                }
            }
            GUILayout.EndScrollView();
            GUILayout.EndHorizontal();
        }

        string PawnName(int i) => string.IsNullOrWhiteSpace(session.Pawns[i].Name) ? $"Житель #{session.Pawns[i].Id + 1}" : session.Pawns[i].Name;

        void DrawKind(Pawn pawn, ParameterKind kind, string label, Color color)
        {
            bool first = true;
            for (int i = 0; i < session.Catalog.Parameters.Count; i++)
            {
                var p = session.Catalog.Parameters[i];
                if (p.Kind != kind || !pawn.TryRead(p.Id, out float v)) continue;
                if (first) { GUILayout.Space(10); GUILayout.Label(label, section); first = false; }
                string detail = $"{Scenario.parameters[i].description}\nДиапазон: {p.Min}–{p.Max}. Изменение за час: {p.HourlyChange:+0.##;-0.##;0}.";
                bar.Draw(p.Name, Mathf.InverseLerp(p.Min,p.Max,v), v.ToString("0.##"), detail, color);
            }
        }

        void DrawWork()
        {
            var stats = session.TaskTotals;
            GUILayout.Label("Выполнение работ", title);
            GUILayout.Label($"Открыто: {stats.Active}     Завершено: {stats.Completed}     Выработка: {stats.Work} ед.", text);
            if (stats.MeanCompletionHours.HasValue)
                GUILayout.Label($"Средний срок выполнения: {stats.MeanCompletionHours:0.#} ч", muted);
            if (stats.Published == 0) GUILayout.Label("В сценарии нет заказов.", muted);
            foreach (bool completed in new[] { false, true })
            {
                bool first = true;
                foreach (var ticket in session.Tickets)
                {
                    if ((ticket.Remaining == 0) != completed) continue;
                    if (first) { GUILayout.Space(12); GUILayout.Label(completed ? "Завершённые" : "В работе", section); first = false; }
                    int done = ticket.Total - ticket.Remaining;
                    bar.Draw(ticket.Title, done / (float)ticket.Total, $"{done} / {ticket.Total}",
                        $"{ticket.Activity.Name} · приоритет {ticket.Priority}\nВыбрано раз: {ticket.Choices}. Вкладов в выполнение: {ticket.Contributions}.", MetricBar.Teal);
                }
            }
        }
    }
}
