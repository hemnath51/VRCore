using System;
using UnityEngine;

namespace CompanyCore
{
    public sealed class EventSubscriberTest : MonoBehaviour
    {
        [SerializeField]
        private string subscriberName = "Subscriber";

        private IEventBus eventBus;

        private IDisposable healthSubscription;
        private IDisposable deathSubscription;
        private IDisposable trainingSubscription;

        public string SubscriberName => subscriberName;

        public bool IsSubscribed { get; private set; }

        public int HealthEvents { get; private set; }

        public int DeathEvents { get; private set; }

        public int TrainingEvents { get; private set; }

        public string LastMessage { get; private set; } = "--";

        private bool hasStarted;

        private void Start()
        {
            hasStarted = true;

            Subscribe();
        }

        private void OnEnable()
        {
            if (hasStarted)
                Subscribe();
        }

        public void Subscribe()
        {
            if (IsSubscribed || !isActiveAndEnabled)
                return;

            if (CoreManager.Instance == null ||
                !CoreManager.Instance.TryGetService<IEventBus>(
                    out eventBus))
            {
                Debug.LogError("[Subscriber] EventBus not found.");
                return;
            }

            try
            {
                healthSubscription =
                    eventBus.Subscribe<PlayerHealthChangedEvent>(
                        OnHealthChanged);

                deathSubscription =
                    eventBus.Subscribe<PlayerDiedEvent>(
                        OnPlayerDied);

                trainingSubscription =
                    eventBus.Subscribe<TrainingStepCompletedEvent>(
                        OnTrainingStepCompleted);

                IsSubscribed = true;
            }
            catch
            {
                Unsubscribe();
                throw;
            }
        }

        /// <summary>Clears the received-event counters; subscriptions are not changed.</summary>
        public void ResetCounters()
        {
            HealthEvents = 0;
            DeathEvents = 0;
            TrainingEvents = 0;
            LastMessage = "--";
        }

        private void OnHealthChanged(
            PlayerHealthChangedEvent data)
        {
            HealthEvents++;

            LastMessage =
                $"Health: {data.PreviousHealth} -> " +
                $"{data.CurrentHealth}";

            Debug.Log($"[{subscriberName}] {LastMessage}");
        }

        private void OnPlayerDied(PlayerDiedEvent data)
        {
            DeathEvents++;

            LastMessage = "Player died.";

            Debug.Log($"[{subscriberName}] {LastMessage}");
        }

        private void OnTrainingStepCompleted(
            TrainingStepCompletedEvent data)
        {
            TrainingEvents++;

            LastMessage =
                $"Module: {data.ModuleId}, " +
                $"Step: {data.StepId}, " +
                $"Duration: {data.Duration}, " +
                $"Score: {data.Score}";

            Debug.Log($"[{subscriberName}] {LastMessage}");
        }

        public void Unsubscribe()
        {
            healthSubscription?.Dispose();
            deathSubscription?.Dispose();
            trainingSubscription?.Dispose();

            healthSubscription = null;
            deathSubscription = null;
            trainingSubscription = null;

            eventBus = null;

            IsSubscribed = false;
        }

        private void OnDisable()
        {
            Unsubscribe();
        }

        private void OnDestroy()
        {
            Unsubscribe();
        }
    }
}