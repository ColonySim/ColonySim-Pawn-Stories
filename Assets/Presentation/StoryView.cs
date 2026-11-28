using UnityEngine;
using static PawnStories.PopulationPanel;

namespace PawnStories
{
    public sealed class StoryView : MonoBehaviour
    {
        StorySession session;
        SimulationPlayback playback;
        PopulationPanel population;
        readonly TaskPanel tasks = new TaskPanel();
        readonly ModelPanel model = new ModelPanel();
        readonly int[] speeds = { 1, 4, 16, 0 };
        string seed = "4271", error;
        int page, pawnPage, selected;
        Vector2 listScroll, profileScroll;
        float uiMs;
        GUIStyle heading;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot() => new GameObject("Pawn Stories").AddComponent<StoryView>();

        void Awake()
        {
            playback = new SimulationPlayback();
            population = new PopulationPanel(playback, SimulationCatalog.Default());
            session = population.CreateExample(4271);
        }

        void Update()
        {
            if (!population.Busy) playback.Update(session, population.SnapshotDue);
            population.Update(session);
        }

        void OnGUI()
        {
            double started = Time.realtimeSinceStartupAsDouble;
            if (heading == null)
                heading = new GUIStyle(GUI.skin.label) { fontSize = 18, fontStyle = FontStyle.Bold };
            float scale = Mathf.Min(1f, Screen.width / 840f);
            Matrix4x4 previous = GUI.matrix;
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1));
            float width = Screen.width / scale;
            float height = Screen.height / scale;

            GUILayout.BeginArea(new Rect(12, 12, width - 24, height - 24), GUI.skin.box);
            DrawToolbar();
            page = GUILayout.Toolbar(page, new[] { "Пешки", "Популяция", "Задачи", "Модель" });
            if (session.Stepping) GUILayout.Label("Симуляция обрабатывает игровой час.");
            else if (page == 1)
            {
                var previousSession = session;
                population.UiMs = uiMs;
                population.Draw(ref session);
                if (session != previousSession) ResetSelection();
            }
            else if (population.Busy)
                GUILayout.Label("Пешки создаются. Ход операции можно посмотреть в разделе «Популяция».");
            else
            {
                Pawn pawn = session.Pawns.Count == 0 ? null : session.Pawns[Mathf.Min(selected, session.Pawns.Count - 1)];
                switch (page)
                {
                    case 0: DrawPawns(pawn); break;
                    case 2: tasks.Draw(session, pawn); break;
                    default: model.Draw(session, pawn); break;
                }
            }
            GUILayout.EndArea();
            GUI.matrix = previous;
            if (Event.current.type == EventType.Repaint)
                uiMs = (float)((Time.realtimeSinceStartupAsDouble - started) * 1000);
        }

        void DrawToolbar()
        {
            GUILayout.Label("Pawn Stories", heading);
            GUILayout.BeginHorizontal();
            using (new DisabledForm(population.Busy || session.Stepping))
            {
                GUILayout.Label("Seed", GUILayout.Width(36));
                seed = GUILayout.TextField(seed, 11, GUILayout.Width(88));
                if (GUILayout.Button("Пример на 8 пешках", GUILayout.Width(154)))
                {
                    if (int.TryParse(seed, out int runSeed))
                    {
                        playback.Reset();
                        population.Reset(playback);
                        session = population.CreateExample(runSeed);
                        ResetSelection();
                        error = null;
                    }
                    else error = "Seed должен быть целым числом.";
                }
            }
            using (new DisabledForm(population.Busy))
            {
                if (GUILayout.Button(playback.Running ? "Пауза" : "Пуск", GUILayout.Width(70)))
                    playback.Running = !playback.Running;
                if (GUILayout.Button("Промотать час", GUILayout.Width(104)))
                {
                    playback.Running = false;
                    playback.SingleStep = !session.Stepping;
                }
                int speed = System.Array.IndexOf(speeds, playback.Speed);
                playback.Speed = speeds[GUILayout.Toolbar(speed, new[] { "1×", "4×", "16×", "MAX" })];
            }
            GUILayout.EndHorizontal();

            GUILayout.Label($"День {session.Day}   {session.Hour:00}:00   ·   {session.Pawns.Count:N0} активных   ·   {playback.StepsPerSecond:F1} игр. ч/с");
            if (error != null) GUILayout.Label(error);
        }

        void DrawPawns(Pawn pawn)
        {
            if (pawn == null)
            {
                GUILayout.Label("Активных пешек пока нет. Задайте их количество при создании в разделе «Популяция».");
                return;
            }

            GUILayout.BeginHorizontal();
            listScroll = GUILayout.BeginScrollView(listScroll, GUI.skin.box, GUILayout.Width(225));
            const int perPage = 24;
            int pages = (session.Pawns.Count - 1) / perPage + 1;
            pawnPage = Picker("", pawnPage, pages, i => $"{i + 1}/{pages}", 0);
            int end = Mathf.Min(session.Pawns.Count, (pawnPage + 1) * perPage);
            for (int i = pawnPage * perPage; i < end; i++)
            {
                var listed = session.Pawns[i];
                if (GUILayout.Toggle(i == selected, $"#{listed.Id} · {PhaseLabel(listed.Schedule.At(session.Hour))}", GUI.skin.button))
                {
                    if (selected != i) profileScroll = Vector2.zero;
                    selected = i;
                    pawn = listed;
                }
            }
            GUILayout.EndScrollView();

            profileScroll = GUILayout.BeginScrollView(profileScroll, GUI.skin.box, GUILayout.ExpandWidth(true));
            GUILayout.Label($"Пешка #{pawn.Id} · {pawn.Group.Name}", heading);
            var schedule = pawn.Schedule;
            GUILayout.Label($"Сон {schedule.SleepHour:00}:00–{schedule.WakeHour:00}:00 · работа {schedule.WorkHour:00}:00–{schedule.WorkEnd:00}:00");
            if (session.Turn == 0)
                GUILayout.Label("Первого решения ещё нет.");
            else
            {
                var choice = pawn.Intention;
                string action = choice.Ticket?.Title ?? choice.Activity?.Name ?? "Нет доступного действия";
                GUILayout.Label($"Последнее решение ({choice.Hour:00}:00): {action}", heading);
                if (choice.Activity != null)
                    GUILayout.Label($"Оценка выбранного действия: {choice.Score:F1}");
                if (choice.Alternative != null)
                    GUILayout.Label($"Лучшая альтернатива: {choice.AlternativeTicket?.Title ?? choice.Alternative.Name} · {choice.AlternativeScore:F1}");
                if (choice.Activity != null)
                    GUILayout.Label("Формула и текущие значения доступны в правилах задачи или личного действия.");
            }

            DrawKind(pawn, ParameterKind.Need, "Потребности");
            DrawKind(pawn, ParameterKind.Skill, "Навыки");
            DrawKind(pawn, ParameterKind.Trait, "Характеристики");
            GUILayout.EndScrollView();
            GUILayout.EndHorizontal();
        }

        void DrawKind(Pawn pawn, ParameterKind kind, string label)
        {
            GUILayout.Space(8);
            GUILayout.Label(label, heading);
            foreach (var parameter in session.Catalog.Parameters)
            {
                if (!parameter.Enabled || parameter.Kind != kind) continue;
                GUILayout.BeginHorizontal();
                GUILayout.Label(parameter.Name, GUILayout.Width(155));
                if (pawn.TryRead(parameter.Id, out float value))
                {
                    var rect = GUILayoutUtility.GetRect(45, 12, GUILayout.ExpandWidth(true));
                    rect.y += 3;
                    rect.height = 8;
                    Color current = GUI.color;
                    GUI.color = new Color(.25f, .28f, .35f);
                    GUI.DrawTexture(rect, Texture2D.whiteTexture);
                    rect.width *= (float)(((double)value - parameter.Min) / ((double)parameter.Max - parameter.Min));
                    GUI.color = new Color(.31f, .73f, .65f);
                    GUI.DrawTexture(rect, Texture2D.whiteTexture);
                    GUI.color = current;
                    GUILayout.Label(value.ToString("0.##"), GUILayout.Width(60));
                }
                else GUILayout.Label("Нет значения в этой партии");
                GUILayout.EndHorizontal();
            }
        }

        void ResetSelection()
        {
            selected = pawnPage = 0;
            profileScroll = listScroll = Vector2.zero;
        }

        static string PhaseLabel(DailyPhase phase) =>
            phase == DailyPhase.Sleep ? "Сон" : phase == DailyPhase.Work ? "Рабочее время" : "Личное время";
    }
}
