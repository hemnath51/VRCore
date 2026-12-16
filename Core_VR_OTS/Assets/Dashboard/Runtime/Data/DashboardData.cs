using System;
using System.Collections.Generic;
using UnityEngine;

namespace VRCore.Dashboard
{
    public enum ModuleStatus
    {
        Locked = 0,
        Available = 1,
        Completed = 2,
        InProgress = 3
    }

    public enum ModuleDifficulty
    {
        Beginner = 0,
        Intermediate = 1,
        Advanced = 2
    }

    public enum StepState
    {
        Upcoming = 0,
        Active = 1,
        Completed = 2
    }

    [Serializable]
    public sealed class TrainingModuleData
    {
        public string id;
        public int number;
        public string title;
        public ModuleStatus status;
        [Tooltip("Card image. Leave empty to show a placeholder.")]
        public Texture2D image;
        [TextArea(2, 4)] public string description;
        [Min(0)] public int durationMinutes;
        [Tooltip("Short learning objectives; the first two are shown on the card.")]
        public List<string> objectives = new List<string>();
        public ModuleDifficulty difficulty;
        [Tooltip("One-sentence learning outcome shown on the Modules page. Falls back to Description when empty.")]
        [TextArea(2, 4)] public string learningOutcomes;
    }

    [Serializable]
    public sealed class TrainingStepData
    {
        public string title;
        public StepState state;
    }
}
