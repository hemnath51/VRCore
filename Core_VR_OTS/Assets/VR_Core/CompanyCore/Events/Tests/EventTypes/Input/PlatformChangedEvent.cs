namespace CompanyCore
{
    public readonly struct PlatformChangedEvent : IEvent
    {
        public InputPlatform PreviousPlatform { get; }

        public InputPlatform CurrentPlatform { get; }

        public PlatformChangedEvent(
            InputPlatform previousPlatform,
            InputPlatform currentPlatform)
        {
            PreviousPlatform = previousPlatform;
            CurrentPlatform = currentPlatform;
        }
    }
}