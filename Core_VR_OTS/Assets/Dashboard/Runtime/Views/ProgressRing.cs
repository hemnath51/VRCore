using UnityEngine;
using UnityEngine.UIElements;

namespace VRCore.Dashboard
{
    /// <summary>Circular progress indicator drawn with Painter2D. Use it from UXML as &lt;dash:ProgressRing/&gt;.</summary>
    [UxmlElement]
    public partial class ProgressRing : VisualElement
    {
        private float m_value;
        private float m_thickness = 12f;
        private Color m_trackColor = new Color(0.17f, 0.30f, 0.45f, 0.55f);
        private Color m_fillColor = new Color(0.13f, 0.83f, 0.93f, 1f);

        /// <summary>0..1</summary>
        [UxmlAttribute]
        public float Value
        {
            get => m_value;
            set { m_value = Mathf.Clamp01(value); MarkDirtyRepaint(); }
        }

        [UxmlAttribute]
        public float Thickness
        {
            get => m_thickness;
            set { m_thickness = Mathf.Max(1f, value); MarkDirtyRepaint(); }
        }

        [UxmlAttribute]
        public Color TrackColor
        {
            get => m_trackColor;
            set { m_trackColor = value; MarkDirtyRepaint(); }
        }

        [UxmlAttribute]
        public Color FillColor
        {
            get => m_fillColor;
            set { m_fillColor = value; MarkDirtyRepaint(); }
        }

        public ProgressRing()
        {
            generateVisualContent += OnGenerateVisualContent;
        }

        private void OnGenerateVisualContent(MeshGenerationContext mgc)
        {
            Rect r = contentRect;
            if (r.width < 2f || r.height < 2f) return;

            float radius = Mathf.Min(r.width, r.height) * 0.5f - m_thickness * 0.5f;
            if (radius <= 0f) return;

            Vector2 center = r.center;
            var painter = mgc.painter2D;
            painter.lineWidth = m_thickness;
            painter.lineCap = LineCap.Round;

            painter.strokeColor = m_trackColor;
            painter.BeginPath();
            painter.Arc(center, radius, 0f, 360f);
            painter.Stroke();

            if (m_value <= 0f) return;

            painter.strokeColor = m_fillColor;
            painter.BeginPath();
            painter.Arc(center, radius, -90f, -90f + 360f * Mathf.Min(m_value, 0.999f));
            painter.Stroke();
        }
    }
}
