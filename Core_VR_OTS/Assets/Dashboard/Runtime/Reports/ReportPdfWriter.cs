using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;

namespace VRCore.Dashboard
{
    /// <summary>
    /// Writes the current <see cref="ReportSnapshot"/> as a self-contained A4 landscape PDF (vector text, bars and
    /// line chart). The project has no PDF package, so this emits the PDF 1.4 structure directly.
    /// </summary>
    public static class ReportPdfWriter
    {
        private const float PageW = 842f, PageH = 595f, Margin = 36f;
        private const float RowHeight = 18f;

        private static readonly float[] Ink = { 0.08f, 0.13f, 0.20f };
        private static readonly float[] Muted = { 0.40f, 0.45f, 0.52f };
        private static readonly float[] Teal = { 0.04f, 0.62f, 0.72f };
        private static readonly float[] Green = { 0.10f, 0.65f, 0.40f };
        private static readonly float[] Amber = { 0.95f, 0.62f, 0.08f };
        private static readonly float[] Red = { 0.82f, 0.22f, 0.22f };
        private static readonly float[] Panel = { 0.93f, 0.95f, 0.97f };
        private static readonly float[] Track = { 0.86f, 0.89f, 0.92f };

        public static void Write(string path, ReportSnapshot s, string title, IReadOnlyList<string> filterLines)
        {
            var pages = new List<Canvas>();
            var page = new Canvas();
            pages.Add(page);

            page.Text(Margin, 48, 20, true, title, Ink);
            float top = 66;
            foreach (var line in filterLines) { page.Text(Margin, top, 10, false, line, Muted); top += 13; }
            page.Text(Margin, top, 10, false, "Generated " + DateTime.Now.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture), Muted);

            DrawKpis(page, s, 108);
            DrawChart(page, s, 176);
            DrawModules(page, s, 176);

            page.Text(Margin, 384, 12, true, "Recent Attempts", Ink);
            float y = 392;
            DrawAttemptHeader(page, y);
            y += RowHeight;

            foreach (var row in s.Attempts)
            {
                if (y + RowHeight > PageH - Margin)
                {
                    page = new Canvas();
                    pages.Add(page);
                    y = Margin;
                    DrawAttemptHeader(page, y);
                    y += RowHeight;
                }
                DrawAttemptRow(page, row, y);
                y += RowHeight;
            }

            if (s.Attempts.Count == 0)
                page.Text(Margin + 6, y + 13, 10, false, "No attempts for the selected filters.", Muted);

            Save(path, pages);
        }

        private static void DrawKpis(Canvas c, ReportSnapshot s, float top)
        {
            var items = new[]
            {
                ("Average Score", s.AverageScore.HasValue ? s.AverageScore + "%" : "--"),
                ("Training Time", ReportBuilder.FormatDuration(s.TotalMinutes)),
                ("Modules Completed", s.ModulesCompleted + "/" + s.ModulesTotal),
                ("Safety Checks Passed", s.SafetyPercent.HasValue ? s.SafetyPercent + "%" : "--"),
            };
            float gap = 12f, w = (PageW - 2 * Margin - 3 * gap) / 4f;
            for (int i = 0; i < items.Length; i++)
            {
                float x = Margin + i * (w + gap);
                c.FillRect(x, top, w, 52, Panel);
                c.Text(x + 10, top + 18, 9, false, items[i].Item1, Muted);
                c.Text(x + 10, top + 42, 20, true, items[i].Item2, Ink);
            }
        }

        private static void DrawChart(Canvas c, ReportSnapshot s, float top)
        {
            const float w = 440f, h = 190f;
            c.FillRect(Margin, top, w, h, Panel);
            c.Text(Margin + 10, top + 18, 11, true, "Performance Over Time", Ink);

            float px = Margin + 40, pw = w - 56, pt = top + 40, ph = 100;
            ReportBuilder.GetChartRange(s.Sessions, out float lo, out float hi);
            for (float v = lo; v <= hi + 0.01f; v += 10f)
            {
                float gy = pt + ph - (v - lo) / (hi - lo) * ph;
                c.Line(px, gy, px + pw, gy, 0.5f, Track);
                c.Text(px - 28, gy + 3, 7, false, v.ToString("0", CultureInfo.InvariantCulture) + "%", Muted);
            }

            int n = s.Sessions.Count;
            if (n == 0) { c.Text(px + 10, pt + ph / 2, 9, false, "No sessions for the selected filters.", Muted); return; }

            var pts = new List<(float x, float y)>();
            for (int i = 0; i < n; i++)
            {
                float x = n == 1 ? px + pw / 2 : px + 14 + i * (pw - 28) / (n - 1);
                float y = pt + ph - (s.Sessions[i].Value - lo) / (hi - lo) * ph;
                pts.Add((x, y));
            }
            c.Polyline(pts, 1.8f, Teal);
            for (int i = 0; i < n; i++)
            {
                c.FillRect(pts[i].x - 2.5f, pts[i].y - 2.5f, 5, 5, Teal);
                c.Text(pts[i].x - 8, pts[i].y - 6, 7, true, s.Sessions[i].Value.ToString("0", CultureInfo.InvariantCulture) + "%", Ink);
                c.Text(pts[i].x - 14, pt + ph + 12, 7, false, s.Sessions[i].Label, Muted);
                c.Text(pts[i].x - 8, pt + ph + 21, 7, false, s.Sessions[i].SubLabel, Muted);
            }
        }

        private static void DrawModules(Canvas c, ReportSnapshot s, float top)
        {
            float x = 496, w = PageW - Margin - x;
            c.FillRect(x, top, w, 190, Panel);
            c.Text(x + 10, top + 18, 11, true, "Module Performance", Ink);

            float y = top + 48;
            foreach (var m in s.Modules)
            {
                c.Text(x + 10, y + 3, 9, false, m.Module.title, Ink);
                float bx = x + 126, bw = w - 126 - 44;
                c.FillRect(bx, y - 5, bw, 8, Track);
                if (m.ScorePercent > 0)
                    c.FillRect(bx, y - 5, bw * m.ScorePercent / 100f, 8, m.ScorePercent >= 75 ? Green : Amber);
                c.Text(bx + bw + 8, y + 3, 9, true, m.ScorePercent + "%", Ink);
                y += 30;
            }
        }

        private static void DrawAttemptHeader(Canvas c, float top)
        {
            c.FillRect(Margin, top, PageW - 2 * Margin, RowHeight, Panel);
            foreach (var (x, label) in Columns(new[] { "Module", "Date", "Score", "Duration", "Result" }))
                c.Text(x, top + 12, 9, true, label, Ink);
        }

        private static void DrawAttemptRow(Canvas c, AttemptRow row, float top)
        {
            var cells = new[]
            {
                row.ModuleTitle,
                row.Time.ToString("MMM d, yyyy  h:mm tt", CultureInfo.InvariantCulture),
                row.ScorePercent + "%",
                row.DurationMinutes + " min",
                row.Passed ? "Passed" : "Failed"
            };
            var columns = Columns(cells);
            for (int i = 0; i < columns.Count; i++)
                c.Text(columns[i].x, top + 12, 9, i == 4, columns[i].label, i == 4 ? (row.Passed ? Green : Red) : Ink);
            c.Line(Margin, top + RowHeight, PageW - Margin, top + RowHeight, 0.4f, Track);
        }

        private static List<(float x, string label)> Columns(string[] labels)
        {
            float[] xs = { Margin + 8, Margin + 240, Margin + 430, Margin + 520, Margin + 640 };
            var list = new List<(float, string)>();
            for (int i = 0; i < labels.Length; i++) list.Add((xs[i], labels[i]));
            return list;
        }

        // ------------------------------------------------------------------ PDF container

        private static void Save(string path, List<Canvas> pages)
        {
            var directory = Path.GetDirectoryName(path);
            if (!string.IsNullOrEmpty(directory)) Directory.CreateDirectory(directory);

            var objects = new List<string>
            {
                "<< /Type /Catalog /Pages 2 0 R >>",
                null, // pages tree, filled below
                "<< /Type /Font /Subtype /Type1 /BaseFont /Helvetica /Encoding /WinAnsiEncoding >>",
                "<< /Type /Font /Subtype /Type1 /BaseFont /Helvetica-Bold /Encoding /WinAnsiEncoding >>",
            };

            var kids = new StringBuilder();
            for (int i = 0; i < pages.Count; i++)
            {
                int pageObj = objects.Count + 1;
                int contentObj = pageObj + 1;
                kids.Append(pageObj).Append(" 0 R ");
                objects.Add($"<< /Type /Page /Parent 2 0 R /MediaBox [0 0 {PageW.ToString(CultureInfo.InvariantCulture)} {PageH.ToString(CultureInfo.InvariantCulture)}] " +
                            $"/Resources << /Font << /F1 3 0 R /F2 4 0 R >> >> /Contents {contentObj} 0 R >>");
                string content = pages[i].ToString();
                objects.Add($"<< /Length {content.Length} >>\nstream\n{content}\nendstream");
            }
            objects[1] = $"<< /Type /Pages /Kids [{kids.ToString().TrimEnd()}] /Count {pages.Count} >>";

            var output = new StringBuilder("%PDF-1.4\n");
            var offsets = new List<int>();
            for (int i = 0; i < objects.Count; i++)
            {
                offsets.Add(output.Length);
                output.Append(i + 1).Append(" 0 obj\n").Append(objects[i]).Append("\nendobj\n");
            }

            int xref = output.Length;
            output.Append("xref\n0 ").Append(objects.Count + 1).Append("\n0000000000 65535 f \n");
            foreach (int offset in offsets) output.Append(offset.ToString("D10")).Append(" 00000 n \n");
            output.Append("trailer\n<< /Size ").Append(objects.Count + 1).Append(" /Root 1 0 R >>\nstartxref\n").Append(xref).Append("\n%%EOF\n");

            File.WriteAllBytes(path, Encoding.ASCII.GetBytes(output.ToString()));
        }

        /// <summary>Content stream for one page. Coordinates are top-left based and converted to PDF's bottom-left origin.</summary>
        private sealed class Canvas
        {
            private readonly StringBuilder m_sb = new StringBuilder();

            public override string ToString() => m_sb.ToString();

            private static string F(float v) => v.ToString("0.##", CultureInfo.InvariantCulture);
            private static string Rgb(float[] c) => F(c[0]) + " " + F(c[1]) + " " + F(c[2]);

            public void FillRect(float x, float top, float w, float h, float[] color) =>
                m_sb.Append(Rgb(color)).Append(" rg ").Append(F(x)).Append(' ').Append(F(PageH - top - h)).Append(' ')
                    .Append(F(w)).Append(' ').Append(F(h)).Append(" re f\n");

            public void Line(float x1, float t1, float x2, float t2, float width, float[] color) =>
                m_sb.Append(Rgb(color)).Append(" RG ").Append(F(width)).Append(" w ").Append(F(x1)).Append(' ').Append(F(PageH - t1))
                    .Append(" m ").Append(F(x2)).Append(' ').Append(F(PageH - t2)).Append(" l S\n");

            public void Polyline(List<(float x, float y)> points, float width, float[] color)
            {
                if (points.Count < 2) return;
                m_sb.Append(Rgb(color)).Append(" RG ").Append(F(width)).Append(" w 1 J 1 j ");
                m_sb.Append(F(points[0].x)).Append(' ').Append(F(PageH - points[0].y)).Append(" m ");
                for (int i = 1; i < points.Count; i++)
                    m_sb.Append(F(points[i].x)).Append(' ').Append(F(PageH - points[i].y)).Append(" l ");
                m_sb.Append("S\n");
            }

            public void Text(float x, float baselineTop, float size, bool bold, string text, float[] color) =>
                m_sb.Append("BT ").Append(Rgb(color)).Append(" rg /").Append(bold ? "F2 " : "F1 ").Append(F(size)).Append(" Tf ")
                    .Append(F(x)).Append(' ').Append(F(PageH - baselineTop)).Append(" Td (").Append(Escape(text)).Append(") Tj ET\n");

            private static string Escape(string text)
            {
                var sb = new StringBuilder(text.Length);
                foreach (char ch in text)
                {
                    if (ch == '\\' || ch == '(' || ch == ')') sb.Append('\\').Append(ch);
                    else if (ch >= 32 && ch < 127) sb.Append(ch);
                    else sb.Append('?');
                }
                return sb.ToString();
            }
        }
    }
}
