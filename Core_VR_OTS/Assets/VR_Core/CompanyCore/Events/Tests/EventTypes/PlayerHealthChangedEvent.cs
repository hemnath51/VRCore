namespace CompanyCore
{
    public readonly struct PlayerHealthChangedEvent : IEvent
    {
        public float PreviousHealth { get; }

        public float CurrentHealth { get; }

        public float MaxHealth { get; }

        public float HealthChange =>
            CurrentHealth - PreviousHealth;

        public float NormalizedHealth =>
            MaxHealth > 0f
                ? CurrentHealth / MaxHealth
                : 0f;

        public PlayerHealthChangedEvent(
            float previousHealth,
            float currentHealth,
            float maxHealth)
        {
            PreviousHealth = previousHealth;
            CurrentHealth = currentHealth;
            MaxHealth = maxHealth;
        }
    }
}