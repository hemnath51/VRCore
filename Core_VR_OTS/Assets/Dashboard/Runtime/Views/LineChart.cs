using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace VRCore.Dashboard
{
    /// <summary>
    /// Score-over-time line chart drawn with Painter2D; axis, session and value text are child Labels so they use the
    /// normal UI font. Feed it with <see cref="SetData"/>. Use it from UXML as &lt;dash:LineChart/&gt;.
    /// </summary>
    [UxmlElement]
    public partial class LineChart : VisualElement
    {
        private const float PadLeft = 78f, PadRight = 28f, PadTop = 30f, PadBottom = 50f;
        private const float MinTickSpacing = 22f;      // vertical room one percentage label needs
        private const float TwoLineSlot = 72f;         // below this the "Session N" line is dropped
        private const float DateLabelWidth = 46f;      // below this only every n-th date is shown
        private static readonly float[] TickSteps = { 10f, 20f, 25f, 50f };

        private static readonly Color Line = new Color(0.13f, 0.83f, 0.93f, 1f);
        private static readonly Color Area = new Color(0.13f, 0.83f, 0.93f, 0.22f);
        private static readonly Color Grid = new Color(0.55f, 0.70f, 0.85f, 0.16f);
        private static readonly Color Axis = new Color(0.62f, 0.76f, 0.90f, 0.55f);
        private static readonly Color Fill = new Color(0.02f, 0.13f, 0.24f, 1f);

        private readonly List<ChartPoint> m_points = new List<ChartPoint>();
        private readonly List<(float value, Label label)> m_yLabels = new List<(float, Label)>();
        private readonly List<(Label session, Label value)> m_pointLabels = new List<(Label, Label)>();
        private readonly Label m_axisTitle = new Label("Training Score");
        private readonly Label m_empty = new Label("No sessions for the selected filters.");
        private float m_low, m_high = 100f;
        private float m_axisLow, m_step = 10f;         // axis bottom and gridline interval fitted to the plot height

        public LineChart()
        {
            generateVisualContent += OnGenerateVisualContent;
            RegisterCallback<GeometryChangedEvent>(_ => LayoutLabels());

            m_axisTitle.AddToClassList("chart-label");
            m_axisTitle.AddToClassList("chart-label--axis-title");
            m_empty.AddToClassList("chart-label");
            m_empty.AddToClassList("chart-label--empty");
            m_axisTitle.pickingMode = m_empty.pickingMode = PickingMode.Ignore;
            Add(m_axisTitle);
            Add(m_empty);
        }

        public void SetData(IReadOnlyList<ChartPoint> points)
        {
            m_points.Clear();
            m_points.AddRange(points);
            ReportBuilder.GetChartRange(m_points, out m_low, out m_high);

            foreach (var (session, value) in m_pointLabels) { session.RemoveFromHierarchy(); value.RemoveFromHierarchy(); }
            m_pointLabels.Clear();

            foreach (var point in m_points)
            {
                m_pointLabels.Add((
                    MakeLabel(point.Label + "\n" + point.SubLabel, "chart-label--x"),
                    MakeLabel(Mathf.RoundToInt(point.Value) + "%", "chart-label--value")));
            }

            m_empty.style.display = m_points.Count == 0 ? DisplayStyle.Flex : DisplayStyle.None;
            LayoutLabels();
            MarkDirtyRepaint();
        }

        private Label MakeLabel(string text, string modifier)
        {
            var label = new Label(text) { pickingMode = PickingMode.Ignore };
            label.AddToClassList("chart-label");
            label.AddToClassList(modifier);
            Add(label);
            return label;
        }

        /// <summary>Picks the finest gridline step whose labels do not collide, and rebuilds the axis labels if it changed.</summary>
        private void UpdateTicks(float plotHeight)
        {
            float step = TickSteps[TickSteps.Length - 1];
            foreach (float candidate in TickSteps)
            {
                float bottom = Mathf.Floor(m_low / candidate) * candidate;
                if (plotHeight * candidate / (m_high - bottom) >= MinTickSpacing) { step = candidate; break; }
            }
            float low = Mathf.Floor(m_low / step) * step;

            if (m_yLabels.Count > 0 && Mathf.Approximately(step, m_step) && Mathf.Approximately(low, m_axisLow)) return;
            m_step = step;
            m_axisLow = low;

            foreach (var (_, label) in m_yLabels) label.RemoveFromHierarchy();
            m_yLabels.Clear();
            for (float v = m_axisLow; v <= m_high + 0.01f; v += m_step)
                m_yLabels.Add((v, MakeLabel(Mathf.RoundToInt(v) + "%", "chart-label--y")));
        }

        private Rect PlotRect()
        {
            Rect r = contentRect;
            return new Rect(PadLeft, PadTop, Mathf.Max(1f, r.width - PadLeft - PadRight), Mathf.Max(1f, r.height - PadTop - PadBottom));
        }

        private Vector2 PointPosition(int index, Rect plot)
        {
            float x = plot.x + plot.width * (index + 0.5f) / Mathf.Max(1, m_points.Count);
            float t = Mathf.InverseLerp(m_axisLow, m_high, m_points[index].Value);
            return new Vector2(x, plot.yMax - t * plot.height);
        }

        private void LayoutLabels()
        {
            if (contentRect.height <= 0f || float.IsNaN(contentRect.height)) return; // not laid out yet
            Rect plot = PlotRect();
            UpdateTicks(plot.height);

            foreach (var (value, label) in m_yLabels)
            {
                float y = plot.yMax - Mathf.InverseLerp(m_axisLow, m_high, value) * plot.height;
                Place(label, 0f, y - 9f, PadLeft - 10f, 18f);
            }

            float slot = plot.width / Mathf.Max(1, m_pointLabels.Count);
            int dateEvery = Mathf.Max(1, Mathf.CeilToInt(DateLabelWidth / slot));
            for (int i = 0; i < m_pointLabels.Count; i++)
            {
                Vector2 p = PointPosition(i, plot);
                var session = m_pointLabels[i].session;
                session.text = slot >= TwoLineSlot ? m_points[i].Label + "\n" + m_points[i].SubLabel : m_points[i].SubLabel;
                // count from the newest session so it always keeps its date
                session.style.display = (m_pointLabels.Count - 1 - i) % dateEvery == 0 ? DisplayStyle.Flex : DisplayStyle.None;
                float width = Mathf.Min(100f, slot * dateEvery);
                Place(session, p.x - width * 0.5f, plot.yMax + 8f, width, 36f);
                Place(m_pointLabels[i].value, p.x - 30f, p.y - 30f, 60f, 20f);
            }

            Place(m_axisTitle, 14f - 55f, plot.center.y - 9f, 110f, 18f);
            m_axisTitle.style.rotate = new Rotate(-90f);
            Place(m_empty, plot.x, plot.center.y - 12f, plot.width, 24f);
        }

        private static void Place(VisualElement element, float x, float y, float width, float height)
        {
            element.style.position = Position.Absolute;
            element.style.left = x;
            element.style.top = y;
            element.style.width = width;
            element.style.height = height;
        }

        private void OnGenerateVisualContent(MeshGenerationContext mgc)
        {
            Rect plot = PlotRect();
            if (contentRect.width < 10f || contentRect.height < 10f) return;
            var painter = mgc.painter2D;

            painter.lineWidth = 1f;
            painter.strokeColor = Grid;
            for (float v = m_axisLow; v <= m_high + 0.01f; v += m_step)
            {
                float y = plot.yMax - Mathf.InverseLerp(m_axisLow, m_high, v) * plot.height;
                painter.BeginPath();
                painter.MoveTo(new Vector2(plot.x, y));
                painter.LineTo(new Vector2(plot.xMax, y));
                painter.Stroke();
            }

            int count = m_points.Count;
            for (int i = 0; i < count; i++)
            {
                float x = PointPosition(i, plot).x;
                painter.BeginPath();
                painter.MoveTo(new Vector2(x, plot.y));
                painter.LineTo(new Vector2(x, plot.yMax));
                painter.Stroke();
            }

            painter.strokeColor = Axis;
            painter.BeginPath();
            painter.MoveTo(new Vector2(plot.x, plot.y));
            painter.LineTo(new Vector2(plot.x, plot.yMax));
            painter.LineTo(new Vector2(plot.xMax, plot.yMax));
            painter.Stroke();

            if (count == 0) return;

            if (count > 1)
            {
                painter.fillColor = Area;
                painter.BeginPath();
                painter.MoveTo(new Vector2(PointPosition(0, plot).x, plot.yMax));
                for (int i = 0; i < count; i++) painter.LineTo(PointPosition(i, plot));
                painter.LineTo(new Vector2(PointPosition(count - 1, plot).x, plot.yMax));
                painter.ClosePath();
                painter.Fill();

                painter.lineWidth = 3.5f;
                painter.lineJoin = LineJoin.Round;
                painter.lineCap = LineCap.Round;
                painter.strokeColor = Line;
                painter.BeginPath();
                painter.MoveTo(PointPosition(0, plot));
                for (int i = 1; i < count; i++) painter.LineTo(PointPosition(i, plot));
                painter.Stroke();
            }

            painter.lineWidth = 3f;
            for (int i = 0; i < count; i++)
            {
                painter.fillColor = Fill;
                painter.strokeColor = Line;
                painter.BeginPath();
                painter.Arc(PointPosition(i, plot), 6f, 0f, 360f);
                painter.Fill();
                painter.Stroke();
            }
        }
    }
}
