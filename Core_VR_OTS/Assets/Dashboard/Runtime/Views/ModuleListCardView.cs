using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace VRCore.Dashboard
{
    /// <summary>Binds one <see cref="TrainingModuleData"/> to an instance of ModuleListCard.uxml.</summary>
    public sealed class ModuleListCardView : IDisposable
    {
        private readonly Button m_button;
        private readonly Action<TrainingModuleData> m_onAction;

        public TrainingModuleData Data { get; }
        public VisualElement Root { get; }

        public ModuleListCardView(VisualTreeAsset template, TrainingModuleData data, Action<TrainingModuleData> onAction)
        {
            Data = data;
            m_onAction = onAction;
            Root = template.Instantiate().Q("card-slot");

            Root.Q<Label>("card-number").text = data.number.ToString("00");
            Root.Q<Label>("card-title").text = data.title;
            Root.Q<Label>("card-outcomes").text = string.IsNullOrWhiteSpace(data.learningOutcomes) ? data.description : data.learningOutcomes;
            Root.Q<Label>("card-duration").text = data.durationMinutes > 0 ? $"{data.durationMinutes} min" : string.Empty;

            var difficulty = Root.Q<Label>("card-difficulty");
            difficulty.text = data.difficulty.ToString();
            difficulty.AddToClassList("mod-difficulty--" + data.difficulty.ToString().ToLowerInvariant());

            var image = Root.Q("card-image");
            var placeholder = Root.Q("card-placeholder");
            if (data.image != null)
            {
                image.style.backgroundImage = new StyleBackground(data.image);
                placeholder.style.display = DisplayStyle.None;
            }

            ApplyStatus(data.status);

            m_button = Root.Q<Button>("card-button");
            m_button.clicked += HandleClicked;
        }

        public bool IsLaunchable => Data.status == ModuleStatus.Available || Data.status == ModuleStatus.InProgress;

        public bool Matches(string query, ModuleFilter filter)
        {
            switch (filter)
            {
                case ModuleFilter.InProgress when Data.status != ModuleStatus.InProgress: return false;
                case ModuleFilter.Completed when Data.status != ModuleStatus.Completed: return false;
                case ModuleFilter.Locked when Data.status != ModuleStatus.Locked: return false;
            }

            if (string.IsNullOrWhiteSpace(query)) return true;
            query = query.Trim();
            return Contains(Data.title, query) || Contains(Data.description, query) || Contains(Data.learningOutcomes, query);
        }

        public void SetVisible(bool visible) => Root.style.display = visible ? DisplayStyle.Flex : DisplayStyle.None;

        public void Dispose() => m_button.clicked -= HandleClicked;

        private void HandleClicked()
        {
            if (IsLaunchable) m_onAction?.Invoke(Data);
        }

        private void ApplyStatus(ModuleStatus status)
        {
            string key;
            string statusText;
            string buttonText;
            switch (status)
            {
                case ModuleStatus.Completed: key = "completed"; statusText = "Completed"; buttonText = "Completed"; break;
                case ModuleStatus.InProgress: key = "in-progress"; statusText = "In Progress"; buttonText = "Continue"; break;
                case ModuleStatus.Locked: key = "locked"; statusText = "Locked"; buttonText = "Locked"; break;
                default: key = "available"; statusText = "Available"; buttonText = "Start Module"; break;
            }

            Root.Q("card").AddToClassList("mod-card--" + key);
            Root.Q("card-status").AddToClassList("mod-status--" + key);
            Root.Q<Label>("card-status-text").text = statusText;

            var button = Root.Q<Button>("card-button");
            button.EnableInClassList("module-btn--start", IsLaunchable);
            button.EnableInClassList("module-btn--completed", status == ModuleStatus.Completed);
            button.EnableInClassList("module-btn--locked", status == ModuleStatus.Locked);
            button.SetEnabled(IsLaunchable);

            Root.Q("card-button-icon").EnableInClassList("icon--check", status == ModuleStatus.Completed);
            Root.Q("card-button-icon").EnableInClassList("icon--lock", status == ModuleStatus.Locked);
            Root.Q<Label>("card-button-label").text = buttonText;
        }

        private static bool Contains(string text, string query) =>
            !string.IsNullOrEmpty(text) && text.IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0;
    }

    public enum ModuleFilter
    {
        All,
        InProgress,
        Completed,
        Locked
    }
}
