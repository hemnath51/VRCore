using System;
using UnityEngine;

namespace CompanyCore
{
    [DisallowMultipleComponent]
    public sealed class EventBusService : MonoBehaviour,
        ICoreService,
        ICoreServicePriority,
        IEventBus
    {
        [Header("Service Settings")]
        [SerializeField]
        private int initializationPriority = -100;

        [Header("Debug Settings")]
        [SerializeField]
        private bool enableDebugLogs = false;

        private EventBus eventBus;

        public bool IsInitialized { get; private set; }

        public int InitializationPriority =>
            initializationPriority;

        // CoreManager Initialization
        public void Initialize(CoreManager core)
        {
            if (IsInitialized)
                return;

            if (core == null)
                throw new ArgumentNullException(nameof(core));

            eventBus = new EventBus();

            IsInitialized = true;

            Log("Event Bus initialized.");
        }

        // Subscribe
        public IDisposable Subscribe<T>(Action<T> handler)
            where T : IEvent
        {
            EnsureInitialized();

            return eventBus.Subscribe(handler);
        }

        // Unsubscribe
        public void Unsubscribe<T>(Action<T> handler)
            where T : IEvent
        {
            if (!IsInitialized)
                return;

            eventBus.Unsubscribe(handler);
        }

        // Publish
        public void Publish<T>(T eventData)
            where T : IEvent
        {
            EnsureInitialized();

            eventBus.Publish(eventData);
        }

        // Subscriber Count
        public int GetSubscriberCount<T>()
            where T : IEvent
        {
            if (!IsInitialized)
                return 0;

            return eventBus.GetSubscriberCount<T>();
        }

        // Initialization Validation
        private void EnsureInitialized()
        {
            if (!IsInitialized || eventBus == null)
            {
                throw new InvalidOperationException(
                    "[EventBusService] Service is not initialized.");
            }
        }

        // CoreManager Shutdown
        public void Shutdown()
        {
            if (!IsInitialized)
                return;

            IsInitialized = false;

            eventBus?.Clear();

            eventBus = null;

            Log("Event Bus shutdown completed.");
        }

        private void OnDestroy()
        {
            Shutdown();
        }

        private void Log(string message)
        {
            if (enableDebugLogs)
            {
                Debug.Log($"[EventBusService] {message}", this);
            }
        }
    }
}