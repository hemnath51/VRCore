using UnityEngine;

namespace CompanyCore
{
    /// <summary>
    /// Manual test publisher. Publishes gameplay test events through the
    /// IEventBus service resolved from CoreManager.
    /// </summary>
    public sealed class EventPublisherTest : MonoBehaviour
    {
        private const float MaxHealth = 100f;
        private const float Damage = 25f;

        private IEventBus eventBus;

        private float currentHealth = MaxHealth;

        public float CurrentHealth => currentHealth;

        public int PublishedCount { get; private set; }

        public bool IsConnected => eventBus != null;

        public string LastAction { get; private set; } = "--";

        private void Start()
        {
            if (CoreManager.Instance == null ||
                !CoreManager.Instance.TryGetService<IEventBus>(
                    out eventBus))
            {
                Debug.LogError("[Publisher] EventBus not found.", this);
            }
        }

        public void PublishDamage()
        {
            if (eventBus == null)
            {
                LastAction = "EventBus not connected.";
                return;
            }

            if (currentHealth <= 0f)
            {
                LastAction = "Player is already dead. Reset health first.";
                return;
            }

            float previousHealth = currentHealth;

            currentHealth = Mathf.Max(0f, currentHealth - Damage);

            Publish(new PlayerHealthChangedEvent(
                previousHealth, currentHealth, MaxHealth));

            LastAction =
                $"Published health {previousHealth} -> {currentHealth}";

            if (currentHealth <= 0f)
            {
                Publish(new PlayerDiedEvent());

                LastAction += " and PlayerDied";
            }
        }

        public void PublishTrainingStep()
        {
            if (eventBus == null)
            {
                LastAction = "EventBus not connected.";
                return;
            }

            Publish(new TrainingStepCompletedEvent(
                moduleId: 1,
                stepId: 2,
                duration: 15f,
                score: 100f,
                isSkipped: false));

            LastAction = "Published TrainingStepCompleted (module 1, step 2)";
        }

        public void ResetHealth()
        {
            if (eventBus == null)
            {
                LastAction = "EventBus not connected.";
                return;
            }

            float previousHealth = currentHealth;

            currentHealth = MaxHealth;

            Publish(new PlayerHealthChangedEvent(
                previousHealth, currentHealth, MaxHealth));

            LastAction = $"Reset health {previousHealth} -> {currentHealth}";
        }

        private void Publish<T>(T eventData)
            where T : IEvent
        {
            eventBus.Publish(eventData);

            PublishedCount++;
        }
    }
}
