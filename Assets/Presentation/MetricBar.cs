using UnityEngine;

namespace PawnStories
{
    internal sealed class MetricBar
    {
        public static readonly Color Teal = new(.23f, .77f, .69f);
        public static readonly Color Gold = new(.91f, .67f, .33f);
        public static readonly Color Blue = new(.43f, .66f, .94f);
        readonly GUIStyle label, number, tooltip;

        public MetricBar()
        {
            label = new GUIStyle(GUI.skin.label) { fontSize = 14, clipping = TextClipping.Clip };
            number = new GUIStyle(label) { alignment = TextAnchor.MiddleRight };
            tooltip = new GUIStyle(label) { wordWrap = true, padding = new RectOffset(12, 12, 8, 8) };
        }

        internal static void Paint(Rect rect, Color color)
        {
            var previous = GUI.color;
            GUI.color = color;
            GUI.DrawTexture(rect, Texture2D.whiteTexture);
            GUI.color = previous;
        }

        public void Draw(string title, float fraction, string value, string details, Color color)
        {
            var row = GUILayoutUtility.GetRect(1, 39, GUILayout.ExpandWidth(true));
            var line = new Rect(row.x, row.y, row.width, 24);
            GUI.Label(new Rect(line.x, line.y, line.width * .74f, line.height), title, label);
            GUI.Label(line, value, number);
            var track = new Rect(row.x, row.y + 26, row.width, 6);
            Paint(track, new Color(.17f, .22f, .27f));
            track.width *= Mathf.Clamp01(fraction);
            Paint(track, color);
            GUI.Label(row, new GUIContent("", details), GUIStyle.none);
        }

        public void DrawTooltip(float width, float height)
        {
            string tip = GUI.tooltip;
            if (string.IsNullOrEmpty(tip) || Event.current.type != EventType.Repaint) return;
            float w = Mathf.Min(350, width - 16);
            float h = tooltip.CalcHeight(new GUIContent(tip), w);
            var mouse = Event.current.mousePosition;
            var box = new Rect(Mathf.Clamp(mouse.x + 14, 8, width - w - 8),
                Mathf.Clamp(mouse.y + 18, 8, Mathf.Max(8,height - h - 8)), w, h);
            Paint(box, new Color(.11f,.16f,.21f));
            GUI.Label(box, tip, tooltip);
        }
    }
}
