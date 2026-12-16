using System.Collections.Generic;
using UnityEngine;

namespace VRCore.Dashboard
{
    /// <summary>
    /// All text, numbers and images shown on the dashboard. Edit the asset at
    /// Assets/Dashboard/Resources/DashboardConfig.asset (or replace it with data from a backend later).
    /// </summary>
    [CreateAssetMenu(fileName = "DashboardConfig", menuName = "VR Training/Dashboard Config")]
    public sealed class DashboardConfig : ScriptableObject
    {
        public const string ResourceName = "DashboardConfig";

        [Header("User")]
        public string userName = "Hemnath S";
        [Tooltip("When on, the signed-in account's full name replaces User Name.")]
        public bool useSignedInUserName;
        [Min(0)] public int notificationCount = 3;

        [Header("Industrial training")]
        public string trainingArea = "Production Line Operations";
        public string assessmentBadge = "ASSESSMENT REQUIRED";
        [Range(0, 100)] public int competencyPercent = 68;
        public List<TrainingStepData> steps = new List<TrainingStepData>();

        [Header("Your progress")]
        [Range(0, 100)] public int overallCompletionPercent = 75;
        [Min(0)] public int completedModules = 3;
        [Min(1)] public int totalModules = 4;
        [Min(0)] public int score = 850;
        [Min(1)] public int maxScore = 1000;

        [Header("Training modules (the layout has room for four cards)")]
        public List<TrainingModuleData> modules = new List<TrainingModuleData>();

        /// <summary>In-memory fallback used when no asset exists (no images).</summary>
        public static DashboardConfig CreateDefault()
        {
            var config = CreateInstance<DashboardConfig>();
            config.ApplyDefaults();
            return config;
        }

        public void ApplyDefaults()
        {
            steps = new List<TrainingStepData>
            {
                new TrainingStepData { title = "Safety Induction", state = StepState.Completed },
                new TrainingStepData { title = "Equipment Setup", state = StepState.Completed },
                new TrainingStepData { title = "Process Operation", state = StepState.Active },
                new TrainingStepData { title = "Quality Check", state = StepState.Upcoming },
            };

            modules = new List<TrainingModuleData>
            {
                new TrainingModuleData { id = "module-1", number = 1, title = "Machine Overview", status = ModuleStatus.Completed, difficulty = ModuleDifficulty.Beginner },
                new TrainingModuleData { id = "module-2", number = 2, title = "Operation Process", status = ModuleStatus.InProgress, difficulty = ModuleDifficulty.Intermediate },
                new TrainingModuleData { id = "module-3", number = 3, title = "Safety Guidelines", status = ModuleStatus.Available, difficulty = ModuleDifficulty.Beginner },
                new TrainingModuleData { id = "module-4", number = 4, title = "Advanced Controls", status = ModuleStatus.Locked, difficulty = ModuleDifficulty.Advanced },
            };
            FillMissingModuleDetails();
        }

        /// <summary>Adds description, duration and objectives to modules that do not have them yet. Never overwrites edits.</summary>
        [ContextMenu("Fill Missing Module Details")]
        public bool FillMissingModuleDetails()
        {
            var defaults = new (string description, int minutes, string[] objectives)[]
            {
                ("Learn the machine's main parts and layout.", 20,
                    new[] { "Identify key components", "Read the machine layout" }),
                ("Follow the standard operating procedure step by step.", 30,
                    new[] { "Run the start-up sequence", "Monitor process values" }),
                ("Learn lock-out, PPE and emergency procedures.", 25,
                    new[] { "Apply lock-out / tag-out", "Respond to alarms" }),
                ("Fine-tune settings and handle fault conditions.", 35,
                    new[] { "Adjust process settings", "Diagnose common faults" }),
            };

            // Longer wording shipped earlier; replaced by the short text so cards fit. Edited text is left alone.
            var previous = new[]
            {
                "Get familiar with the main machine, its key components and how they work together on the line.",
                "Follow the standard operating procedure from setup to production start-up with guided steps.",
                "Learn lock-out, PPE and emergency procedures required before working on the line.",
                "Fine-tune settings and handle fault conditions using the advanced control panel.",
            };

            var outcomes = new[]
            {
                "Identify machine parts and explain component functions.",
                "Follow the operating procedure and monitor key parameters.",
                "Apply lock-out, PPE, and emergency procedures.",
                "Adjust machine settings and handle fault conditions.",
            };

            bool changed = false;
            for (int i = 0; i < modules.Count && i < defaults.Length; i++)
            {
                var m = modules[i];
                if (string.IsNullOrWhiteSpace(m.learningOutcomes)) { m.learningOutcomes = outcomes[i]; changed = true; }
                bool oldDefault = m.description == previous[i];
                if (string.IsNullOrWhiteSpace(m.description) || oldDefault)
                {
                    m.description = defaults[i].description;
                    changed = true;
                    if (oldDefault) m.objectives = null; // objectives came from the same old defaults
                }
                if (m.durationMinutes <= 0) { m.durationMinutes = defaults[i].minutes; changed = true; }
                if (m.objectives == null || m.objectives.Count == 0) { m.objectives = new List<string>(defaults[i].objectives); changed = true; }
            }
            return changed;
        }

        private void Reset() => ApplyDefaults();
    }
}
