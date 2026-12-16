using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using UnityEngine;

namespace VRCore.Dashboard
{
    public sealed class ReportFilter
    {
        public string Trainee;          // null = all trainees
        public string ModuleId;         // null = all modules
        public DateTime? From;          // inclusive
        public DateTime? To;            // inclusive, whole day
    }

    public sealed class DateRangeOption
    {
        public string Label;
        public DateTime? From;
        public DateTime? To;
    }

    public struct ChartPoint
    {
        public string Label;
        public string SubLabel;
        public float Value;
    }

    public sealed class ModulePerformance
    {
        public TrainingModuleData Module;
        public int ModuleIndex;
        public int ScorePercent;
    }

    public sealed class AttemptRow
    {
        public TrainingModuleData Module;
        public int ModuleIndex;
        public string ModuleTitle;
        public DateTime Time;
        public int ScorePercent;
        public int DurationMinutes;
        public bool Passed;
    }

    public sealed class ReportSnapshot
    {
        public int? AverageScore;
        public int TotalMinutes;
        public int ModulesCompleted;
        public int ModulesTotal;
        public int? SafetyPercent;
        public readonly List<ChartPoint> Sessions = new List<ChartPoint>();
        public readonly List<ModulePerformance> Modules = new List<ModulePerformance>();
        public readonly List<AttemptRow> Attempts = new List<AttemptRow>();   // newest first
    }

    /// <summary>Applies the page filters to <see cref="ReportConfig"/> and derives every number shown on the Reports page.</summary>
    public static class ReportBuilder
    {
        private const int MaxChartSessions = 8;

        public static List<string> GetTrainees(ReportConfig report) =>
            report.attempts.Where(a => !string.IsNullOrWhiteSpace(a.trainee))
                .Select(a => a.trainee).Distinct().OrderBy(n => n, StringComparer.OrdinalIgnoreCase).ToList();

        /// <summary>"All time" plus one entry per calendar month that has attempts, newest first.</summary>
        public static List<DateRangeOption> GetDateRanges(ReportConfig report)
        {
            var options = new List<DateRangeOption> { new DateRangeOption { Label = "All time" } };
            var months = new SortedSet<DateTime>();
            foreach (var attempt in report.attempts)
                if (attempt.TryGetTime(out var time)) months.Add(new DateTime(time.Year, time.Month, 1));

            foreach (var first in months.Reverse())
            {
                var last = first.AddMonths(1).AddDays(-1);
                options.Add(new DateRangeOption { Label = FormatRange(first, last), From = first, To = last });
            }
            return options;
        }

        /// <summary>Y-axis range shared by the on-screen chart and the PDF: top is 100, bottom sits two gridlines under the lowest score.</summary>
        public static void GetChartRange(IReadOnlyList<ChartPoint> points, out float low, out float high)
        {
            high = 100f;
            if (points == null || points.Count == 0) { low = 50f; return; }
            float min = points.Min(p => p.Value);
            low = Mathf.Clamp(Mathf.Floor(min / 10f) * 10f - 20f, 0f, 80f);
        }

        public static string FormatRange(DateTime from, DateTime to) =>
            from.ToString("MMM d, yyyy", CultureInfo.InvariantCulture) + " - " + to.ToString("MMM d, yyyy", CultureInfo.InvariantCulture);

        public static string FormatDuration(int minutes)
        {
            if (minutes < 60) return minutes + "m";
            return (minutes / 60) + "h " + (minutes % 60).ToString("00") + "m";
        }

        public static ReportSnapshot Build(ReportConfig report, DashboardConfig dashboard, ReportFilter filter)
        {
            var snapshot = new ReportSnapshot();
            var modules = dashboard.modules ?? new List<TrainingModuleData>();

            var filtered = new List<(TrainingAttemptData data, DateTime time)>();
            foreach (var attempt in report.attempts)
            {
                if (!attempt.TryGetTime(out var time)) continue;
                if (filter.Trainee != null && attempt.trainee != filter.Trainee) continue;
                if (filter.ModuleId != null && attempt.moduleId != filter.ModuleId) continue;
                if (filter.From.HasValue && time.Date < filter.From.Value.Date) continue;
                if (filter.To.HasValue && time.Date > filter.To.Value.Date) continue;
                filtered.Add((attempt, time));
            }
            filtered.Sort((a, b) => a.time.CompareTo(b.time));

            if (filtered.Count > 0)
                snapshot.AverageScore = Mathf.RoundToInt((float)filtered.Average(a => a.data.scorePercent));
            snapshot.TotalMinutes = filtered.Sum(a => a.data.durationMinutes);

            int checksTotal = filtered.Sum(a => a.data.safetyChecksTotal);
            if (checksTotal > 0)
                snapshot.SafetyPercent = Mathf.RoundToInt(100f * filtered.Sum(a => a.data.safetyChecksPassed) / checksTotal);

            snapshot.ModulesCompleted = filtered.Where(a => a.data.passed).Select(a => a.data.moduleId).Distinct().Count();
            snapshot.ModulesTotal = filter.ModuleId != null ? 1 : modules.Count;

            int first = Mathf.Max(0, filtered.Count - MaxChartSessions);
            for (int i = first; i < filtered.Count; i++)
            {
                snapshot.Sessions.Add(new ChartPoint
                {
                    Label = "Session " + (i + 1),
                    SubLabel = filtered[i].time.ToString("MMM d", CultureInfo.InvariantCulture),
                    Value = filtered[i].data.scorePercent
                });
            }

            for (int i = 0; i < modules.Count; i++)
            {
                if (filter.ModuleId != null && modules[i].id != filter.ModuleId) continue;
                int best = 0;
                foreach (var a in filtered)
                    if (a.data.moduleId == modules[i].id) best = Mathf.Max(best, a.data.scorePercent);
                snapshot.Modules.Add(new ModulePerformance { Module = modules[i], ModuleIndex = i, ScorePercent = best });
            }

            for (int i = filtered.Count - 1; i >= 0; i--)
            {
                var data = filtered[i].data;
                int index = modules.FindIndex(m => m.id == data.moduleId);
                snapshot.Attempts.Add(new AttemptRow
                {
                    Module = index >= 0 ? modules[index] : null,
                    ModuleIndex = index,
                    ModuleTitle = index >= 0 ? modules[index].title : data.moduleId,
                    Time = filtered[i].time,
                    ScorePercent = data.scorePercent,
                    DurationMinutes = data.durationMinutes,
                    Passed = data.passed
                });
            }

            return snapshot;
        }
    }
}
