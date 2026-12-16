using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace VRCore.Dashboard
{
    [Serializable]
    public sealed class TrainingAttemptData
    {
        public const string TimeFormat = "yyyy-MM-dd HH:mm";

        public string trainee;
        [Tooltip("Matches TrainingModuleData.id in DashboardConfig.")]
        public string moduleId;
        [Tooltip("yyyy-MM-dd HH:mm")]
        public string timestamp;
        [Range(0, 100)] public int scorePercent;
        [Min(0)] public int durationMinutes;
        public bool passed;
        [Min(0)] public int safetyChecksPassed;
        [Min(0)] public int safetyChecksTotal;

        public bool TryGetTime(out DateTime time) =>
            DateTime.TryParseExact(timestamp, TimeFormat, CultureInfo.InvariantCulture, DateTimeStyles.None, out time);
    }

    /// <summary>
    /// Training attempt records behind the Reports page. Edit Assets/Dashboard/Resources/ReportConfig.asset,
    /// or replace the loader with a backend later; the page reads only this list.
    /// </summary>
    [CreateAssetMenu(fileName = "ReportConfig", menuName = "VR Training/Report Config")]
    public sealed class ReportConfig : ScriptableObject
    {
        public const string ResourceName = "ReportConfig";

        public List<TrainingAttemptData> attempts = new List<TrainingAttemptData>();

        public static ReportConfig CreateDefault()
        {
            var config = CreateInstance<ReportConfig>();
            config.ApplyDefaults();
            return config;
        }

        public void ApplyDefaults()
        {
            attempts = new List<TrainingAttemptData>
            {
                Attempt("Hemnath S", "module-1", "2025-01-05 09:30", 72, 20, true, 3, 4),
                Attempt("Hemnath S", "module-1", "2025-01-09 14:05", 78, 20, true, 4, 4),
                Attempt("Hemnath S", "module-3", "2025-01-14 11:02", 82, 25, true, 5, 5),
                Attempt("Hemnath S", "module-2", "2025-01-20 15:17", 68, 30, true, 3, 4),
                Attempt("Hemnath S", "module-1", "2025-01-26 10:24", 92, 20, true, 4, 4),
                Attempt("Priya N", "module-1", "2025-01-07 10:10", 85, 20, true, 4, 4),
                Attempt("Priya N", "module-2", "2025-01-15 13:40", 74, 30, true, 3, 4),
                Attempt("Priya N", "module-3", "2025-02-03 09:15", 58, 25, false, 3, 5),
            };
        }

        private static TrainingAttemptData Attempt(string trainee, string moduleId, string timestamp, int score,
            int minutes, bool passed, int checksPassed, int checksTotal) =>
            new TrainingAttemptData
            {
                trainee = trainee, moduleId = moduleId, timestamp = timestamp, scorePercent = score,
                durationMinutes = minutes, passed = passed, safetyChecksPassed = checksPassed, safetyChecksTotal = checksTotal
            };

        private void Reset() => ApplyDefaults();
    }
}
