namespace CompanyCore
{
    public readonly struct TrainingStepCompletedEvent : IEvent
    {
        public int ModuleId { get; }

        public int StepId { get; }

        public float Duration { get; }

        public float Score { get; }

        public bool IsSkipped { get; }

        public TrainingStepCompletedEvent(
            int moduleId,
            int stepId,
            float duration,
            float score,
            bool isSkipped)
        {
            ModuleId = moduleId;
            StepId = stepId;
            Duration = isSkipped ? 0f : duration;
            Score = score;
            IsSkipped = isSkipped;
        }
    }
}