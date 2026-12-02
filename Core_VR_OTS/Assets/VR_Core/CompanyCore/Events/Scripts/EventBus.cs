using System;
using System.Collections.Generic;
using UnityEngine;

namespace CompanyCore
{
    /// <summary>
    /// Synchronous event bus. Unity main thread only: there is no locking.
    ///
    /// Subscriber arrays are copy-on-write: Subscribe and removal replace the array,
    /// so Publish iterates the array it started with without copying it. A handler
    /// added during a publish is first called by the next publish; a handler removed
    /// during a publish is skipped. Handler exceptions are logged and do not stop
    /// the remaining handlers. Nested publishing is limited to 32 levels.
    /// </summary>
    public sealed class EventBus : IEventBus
    {
        private sealed class Subscriber
        {
            public Delegate Handler;
            public EventSubscription Token;
            public bool IsActive = true;
        }

        private readonly Dictionary<Type, Subscriber[]>
            subscribers = new();

        private const int MaxPublishDepth = 32;

        private int publishDepth;

        // Subscribe
        public IDisposable Subscribe<T>(Action<T> handler)
            where T : IEvent
        {
            if (handler == null)
                throw new ArgumentNullException(nameof(handler));

            Type eventType = typeof(T);

            if (!subscribers.TryGetValue(
                eventType, out var handlers))
            {
                handlers = Array.Empty<Subscriber>();
            }

            // Prevent duplicate subscriptions
            foreach (Subscriber existing in handlers)
            {
                if (existing.IsActive &&
                    existing.Handler.Equals(handler))
                {
                    throw new InvalidOperationException(
                        $"Handler already subscribed to " +
                        $"{eventType.Name}");
                }
            }

            Subscriber subscriber = new Subscriber
            {
                Handler = handler
            };

            subscriber.Token = new EventSubscription(
                () => RemoveSubscriber(eventType, subscriber));

            // Copy-on-write
            Subscriber[] updated =
                new Subscriber[handlers.Length + 1];

            Array.Copy(
                handlers, updated, handlers.Length);

            updated[handlers.Length] = subscriber;

            subscribers[eventType] = updated;

            return subscriber.Token;
        }

        // Unsubscribe
        public void Unsubscribe<T>(Action<T> handler)
            where T : IEvent
        {
            if (handler == null)
                return;

            Type eventType = typeof(T);

            if (!subscribers.TryGetValue(
                eventType, out var handlers))
                return;

            foreach (Subscriber subscriber in handlers)
            {
                if (subscriber.IsActive &&
                    subscriber.Handler.Equals(handler))
                {
                    RemoveSubscriber(
                        eventType, subscriber);

                    return;
                }
            }
        }

        // Publish
        public void Publish<T>(T eventData)
            where T : IEvent
        {
            if (eventData is null)
                throw new ArgumentNullException(
                    nameof(eventData));

            Type eventType = typeof(T);

            if (!subscribers.TryGetValue(
                eventType, out var snapshot))
                return;

            // Protect against recursive event loops
            if (publishDepth >= MaxPublishDepth)
            {
                throw new InvalidOperationException(
                    "[EventBus] Maximum publish depth exceeded.");
            }

            publishDepth++;

            try
            {
                // No ToArray allocation during Publish
                foreach (Subscriber subscriber in snapshot)
                {
                    if (!subscriber.IsActive)
                        continue;

                    try
                    {
                        if (subscriber.Handler
                            is Action<T> callback)
                        {
                            callback.Invoke(eventData);
                        }
                    }
                    catch (Exception exception)
                    {
                        Debug.LogError(
                            $"[EventBus] Handler failed: " +
                            $"{eventType.Name}");

                        Debug.LogException(exception);
                    }
                }
            }
            finally
            {
                publishDepth--;
            }
        }

        // Remove specific subscriber
        private void RemoveSubscriber(
            Type eventType,
            Subscriber subscriber)
        {
            if (!subscriber.IsActive)
                return;

            DeactivateSubscriber(subscriber);

            if (!subscribers.TryGetValue(
                eventType, out var handlers))
                return;

            int index = Array.IndexOf(
                handlers, subscriber);

            if (index < 0)
                return;

            if (handlers.Length == 1)
            {
                subscribers.Remove(eventType);
                return;
            }

            Subscriber[] updated =
                new Subscriber[handlers.Length - 1];

            if (index > 0)
            {
                Array.Copy(
                    handlers, 0,
                    updated, 0,
                    index);
            }

            int remaining =
                handlers.Length - index - 1;

            if (remaining > 0)
            {
                Array.Copy(
                    handlers, index + 1,
                    updated, index,
                    remaining);
            }

            subscribers[eventType] = updated;
        }

        private static void DeactivateSubscriber(
            Subscriber subscriber)
        {
            subscriber.IsActive = false;

            subscriber.Handler = null;

            subscriber.Token?.Invalidate();

            subscriber.Token = null;
        }

        // Get subscriber count
        public int GetSubscriberCount<T>()
            where T : IEvent
        {
            return subscribers.TryGetValue(
                typeof(T), out var handlers)
                ? handlers.Length
                : 0;
        }

        // Clear all subscriptions
        public void Clear()
        {
            foreach (var handlers in subscribers.Values)
            {
                foreach (Subscriber subscriber in handlers)
                {
                    DeactivateSubscriber(subscriber);
                }
            }

            subscribers.Clear();
        }
    }
}