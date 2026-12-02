using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace CompanyCore
{
    /// <summary>
    /// Event Bus tests in two separate groups.
    ///
    /// Functional tests (RunAllTests): every test uses its own new EventBus. The scene's
    /// EventBusService is only read (service lookup and subscriber counts).
    ///
    /// Scene integration tests (RunSceneTests, Play Mode only): toggles the scene's test
    /// subscriber GameObjects and publishes through the scene service, then restores each
    /// subscriber's original active and subscribed state.
    /// </summary>
    public sealed class EventBusValidationTest : MonoBehaviour
    {
        private readonly struct TestEvent : IEvent
        {
            public int Value { get; }

            public string Label { get; }

            public TestEvent(int value, string label = null)
            {
                Value = value;
                Label = label;
            }
        }

        private readonly struct OtherEvent : IEvent
        {
        }

        private const int ToggleCycles = 3;

        [SerializeField]
        private EventBusService eventBusService;

        [SerializeField]
        private EventPublisherTest publisher;

        [SerializeField]
        private EventSubscriberTest[] subscribers;

        private readonly List<string> results = new();

        private readonly List<string> sceneResults = new();

        public IReadOnlyList<string> Results => results;

        public IReadOnlyList<string> SceneResults => sceneResults;

        public int Passed { get; private set; }

        public int Failed { get; private set; }

        public int ScenePassed { get; private set; }

        public int SceneFailed { get; private set; }

        // ==================================================
        // FUNCTIONAL TESTS (isolated EventBus instances)
        // ==================================================

        [ContextMenu("Run All Tests")]
        public void RunAllTests()
        {
            results.Clear();

            int[] sceneCountsBefore = SceneCounts();

            Run(results, "Single subscriber", () =>
            {
                var bus = new EventBus();
                int count = 0;

                bus.Subscribe<TestEvent>(_ => count++);
                bus.Publish(new TestEvent(10));

                Expect(count == 1, $"calls={count}, expected 1");
            });

            Run(results, "Multiple subscribers", () =>
            {
                var bus = new EventBus();
                int first = 0, second = 0, third = 0;

                bus.Subscribe<TestEvent>(_ => first++);
                bus.Subscribe<TestEvent>(_ => second++);
                bus.Subscribe<TestEvent>(_ => third++);
                bus.Publish(new TestEvent(10));

                Expect(first == 1 && second == 1 && third == 1,
                    $"calls={first}/{second}/{third}, expected 1/1/1");
            });

            Run(results, "Payload verification", () =>
            {
                var bus = new EventBus();
                TestEvent received = default;
                PlayerHealthChangedEvent health = default;

                bus.Subscribe<TestEvent>(e => received = e);
                bus.Subscribe<PlayerHealthChangedEvent>(e => health = e);
                bus.Publish(new TestEvent(100, "payload"));
                bus.Publish(new PlayerHealthChangedEvent(80f, 55f, 100f));

                Expect(received.Value == 100 && received.Label == "payload",
                    $"value={received.Value}, label={received.Label}");

                Expect(health.PreviousHealth == 80f &&
                       health.CurrentHealth == 55f &&
                       health.MaxHealth == 100f &&
                       health.HealthChange == -25f,
                    $"health={health.PreviousHealth}->{health.CurrentHealth}/{health.MaxHealth}");
            });

            Run(results, "Event type isolation", () =>
            {
                var bus = new EventBus();
                int testCalls = 0, otherCalls = 0;

                bus.Subscribe<TestEvent>(_ => testCalls++);
                bus.Subscribe<OtherEvent>(_ => otherCalls++);
                bus.Publish(new OtherEvent());

                Expect(testCalls == 0 && otherCalls == 1,
                    $"after OtherEvent: test={testCalls}, other={otherCalls}");

                bus.Publish(new TestEvent(1));

                Expect(testCalls == 1 && otherCalls == 1,
                    $"after TestEvent: test={testCalls}, other={otherCalls}");
            });

            Run(results, "Duplicate subscription rejection", () =>
            {
                var bus = new EventBus();
                int count = 0;
                Action<TestEvent> handler = _ => count++;
                bool rejected = false;

                bus.Subscribe(handler);

                try
                {
                    bus.Subscribe(handler);
                }
                catch (InvalidOperationException)
                {
                    rejected = true;
                }

                bus.Publish(new TestEvent(10));

                Expect(rejected, "second Subscribe did not throw");
                Expect(bus.GetSubscriberCount<TestEvent>() == 1 && count == 1,
                    $"subscribers={bus.GetSubscriberCount<TestEvent>()}, calls={count}");
            });

            Run(results, "Dispose subscription", () =>
            {
                var bus = new EventBus();
                int disposed = 0, kept = 0;

                IDisposable token = bus.Subscribe<TestEvent>(_ => disposed++);
                bus.Subscribe<TestEvent>(_ => kept++);
                token.Dispose();
                bus.Publish(new TestEvent(10));

                Expect(disposed == 0 && kept == 1 &&
                       bus.GetSubscriberCount<TestEvent>() == 1,
                    $"disposed={disposed}, kept={kept}, " +
                    $"subscribers={bus.GetSubscriberCount<TestEvent>()}");
            });

            Run(results, "Repeated disposal", () =>
            {
                int cleanups = 0;
                var token = new EventSubscription(() => cleanups++);

                token.Dispose();
                token.Dispose();

                Expect(cleanups == 1 && token.IsDisposed,
                    $"cleanup calls={cleanups}, disposed={token.IsDisposed}");

                var bus = new EventBus();
                int count = 0;
                Action<TestEvent> handler = _ => count++;

                IDisposable oldToken = bus.Subscribe(handler);
                oldToken.Dispose();
                bus.Subscribe(handler);
                oldToken.Dispose(); // must not remove the new subscription
                bus.Publish(new TestEvent(10));

                Expect(count == 1 && bus.GetSubscriberCount<TestEvent>() == 1,
                    $"after stale Dispose: calls={count}, " +
                    $"subscribers={bus.GetSubscriberCount<TestEvent>()}");
            });

            Run(results, "Direct unsubscribe", () =>
            {
                var bus = new EventBus();
                int removed = 0, kept = 0;
                Action<TestEvent> handler = _ => removed++;

                bus.Subscribe(handler);
                bus.Subscribe<TestEvent>(_ => kept++);
                bus.Unsubscribe(handler);
                bus.Unsubscribe(handler); // unknown handler is ignored
                bus.Publish(new TestEvent(10));

                Expect(removed == 0 && kept == 1 &&
                       bus.GetSubscriberCount<TestEvent>() == 1,
                    $"removed={removed}, kept={kept}, " +
                    $"subscribers={bus.GetSubscriberCount<TestEvent>()}");
            });

            Run(results, "Unsubscribe during publishing", () =>
            {
                var bus = new EventBus();
                int self = 0, victim = 0, last = 0;
                IDisposable selfToken = null, victimToken = null;

                selfToken = bus.Subscribe<TestEvent>(_ =>
                {
                    self++;
                    selfToken.Dispose();
                    victimToken.Dispose();
                });
                victimToken = bus.Subscribe<TestEvent>(_ => victim++);
                bus.Subscribe<TestEvent>(_ => last++);

                bus.Publish(new TestEvent(10));
                bus.Publish(new TestEvent(20));

                Expect(self == 1 && victim == 0 && last == 2,
                    $"self={self} (1), removed before its turn={victim} (0), " +
                    $"remaining={last} (2)");
                Expect(bus.GetSubscriberCount<TestEvent>() == 1,
                    $"subscribers={bus.GetSubscriberCount<TestEvent>()}");
            });

            Run(results, "Clearing subscriptions", () =>
            {
                var bus = new EventBus();
                int testCalls = 0, otherCalls = 0;
                Action<TestEvent> handler = _ => testCalls++;

                IDisposable token = bus.Subscribe(handler);
                bus.Subscribe<OtherEvent>(_ => otherCalls++);
                bus.Clear();
                bus.Publish(new TestEvent(10));
                bus.Publish(new OtherEvent());

                Expect(testCalls == 0 && otherCalls == 0 &&
                       bus.GetSubscriberCount<TestEvent>() == 0 &&
                       bus.GetSubscriberCount<OtherEvent>() == 0,
                    $"calls={testCalls}/{otherCalls}");

                bus.Subscribe(handler);
                token.Dispose(); // token from before Clear must be harmless
                bus.Publish(new TestEvent(10));

                Expect(testCalls == 1, $"calls after resubscribe={testCalls}");
            });

            Run(results, "Publishing without subscribers", () =>
            {
                var bus = new EventBus();
                int otherCalls = 0;

                bus.Publish(new TestEvent(10)); // empty bus

                bus.Subscribe<OtherEvent>(_ => otherCalls++);
                bus.Publish(new TestEvent(20)); // no subscriber for this type

                Expect(bus.GetSubscriberCount<TestEvent>() == 0 && otherCalls == 0,
                    $"subscribers={bus.GetSubscriberCount<TestEvent>()}, " +
                    $"other calls={otherCalls}");
            });

            Run(results, "CoreManager service lookup", () =>
            {
                Expect(CoreManager.Instance != null,
                    "CoreManager.Instance is null (enter Play Mode)");
                Expect(CoreManager.Instance.TryGetService<IEventBus>(out var found),
                    "IEventBus is not registered");
                Expect(found is EventBusService service && service.IsInitialized,
                    "registered IEventBus is not an initialized EventBusService");
                Expect(eventBusService != null &&
                       ReferenceEquals(found, eventBusService),
                    "looked-up service is not the assigned EventBusService");
                Expect(ReferenceEquals(
                        CoreManager.Instance.GetService<EventBusService>(), found),
                    "GetService and TryGetService returned different instances");
            });

            Run(results, "Scene service subscriptions untouched by these tests", () =>
            {
                Expect(eventBusService != null, "EventBusService not assigned");

                int[] after = SceneCounts();

                Expect(sceneCountsBefore.SequenceEqual(after),
                    $"before={string.Join("/", sceneCountsBefore)}, " +
                    $"after={string.Join("/", after)}");
            });

            Passed = results.Count(r => r.StartsWith("PASS"));
            Failed = results.Count - Passed;

            Debug.Log(
                $"[EventBus Tests] Passed: {Passed}, Failed: {Failed}\n" +
                string.Join("\n", results), this);
        }

        // ==================================================
        // SCENE INTEGRATION TESTS (scene service and subscribers)
        // ==================================================

        [ContextMenu("Run Scene Integration Tests")]
        public void RunSceneTests()
        {
            sceneResults.Clear();
            ScenePassed = SceneFailed = 0;

            if (!Application.isPlaying)
            {
                Debug.LogWarning(
                    "[EventBus Tests] Scene tests require Play Mode.", this);
                return;
            }

            if (eventBusService == null || publisher == null ||
                subscribers == null || subscribers.Length == 0 ||
                subscribers.Any(s => s == null))
            {
                sceneResults.Add(
                    "FAIL - Scene references: service, publisher or subscribers not assigned");
                SceneFailed = 1;
                Debug.LogError("[EventBus Tests] " + sceneResults[0], this);
                return;
            }

            // Remember the state so it can be restored afterwards.
            bool[] wasActive = subscribers.Select(s => s.gameObject.activeSelf).ToArray();
            bool[] wasSubscribed = subscribers.Select(s => s.IsSubscribed).ToArray();

            try
            {
                foreach (EventSubscriberTest subscriber in subscribers)
                {
                    subscriber.gameObject.SetActive(true);
                    subscriber.Subscribe();
                }

                Run(sceneResults, "Publisher event reaches every subscriber exactly once", () =>
                {
                    int[] before = subscribers.Select(s => s.TrainingEvents).ToArray();

                    publisher.PublishTrainingStep();

                    for (int i = 0; i < subscribers.Length; i++)
                    {
                        int received = subscribers[i].TrainingEvents - before[i];

                        Expect(received == 1,
                            $"{subscribers[i].SubscriberName} received {received}");
                    }
                });

                foreach (EventSubscriberTest subscriber in subscribers)
                {
                    EventSubscriberTest target = subscriber;

                    Run(sceneResults,
                        $"{target.SubscriberName}: disable removes and enable restores " +
                        $"subscriptions (x{ToggleCycles})",
                        () => VerifyToggle(target));
                }
            }
            finally
            {
                for (int i = 0; i < subscribers.Length; i++)
                {
                    EventSubscriberTest subscriber = subscribers[i];

                    subscriber.gameObject.SetActive(wasActive[i]);

                    if (wasSubscribed[i])
                        subscriber.Subscribe();
                    else
                        subscriber.Unsubscribe();
                }
            }

            ScenePassed = sceneResults.Count(r => r.StartsWith("PASS"));
            SceneFailed = sceneResults.Count - ScenePassed;

            Debug.Log(
                $"[EventBus Scene Tests] Passed: {ScenePassed}, Failed: {SceneFailed}\n" +
                string.Join("\n", sceneResults), this);
        }

        private void VerifyToggle(EventSubscriberTest target)
        {
            for (int cycle = 1; cycle <= ToggleCycles; cycle++)
            {
                int[] enabledCounts = SceneCounts();

                target.gameObject.SetActive(false);

                int[] disabledCounts = SceneCounts();
                int received = target.HealthEvents;

                eventBusService.Publish(
                    new PlayerHealthChangedEvent(100f, 90f, 100f));

                Expect(!target.IsSubscribed,
                    $"cycle {cycle}: still marked subscribed while disabled");
                Expect(disabledCounts.SequenceEqual(enabledCounts.Select(c => c - 1)),
                    $"cycle {cycle}: counts {string.Join("/", enabledCounts)} -> " +
                    $"{string.Join("/", disabledCounts)}, expected one less of each");
                Expect(target.HealthEvents == received,
                    $"cycle {cycle}: disabled subscriber received an event");

                target.gameObject.SetActive(true);

                int[] restoredCounts = SceneCounts();

                eventBusService.Publish(
                    new PlayerHealthChangedEvent(90f, 100f, 100f));

                Expect(target.IsSubscribed,
                    $"cycle {cycle}: not subscribed after enable");
                Expect(restoredCounts.SequenceEqual(enabledCounts),
                    $"cycle {cycle}: restored counts {string.Join("/", restoredCounts)}, " +
                    $"expected {string.Join("/", enabledCounts)}");
                Expect(target.HealthEvents == received + 1,
                    $"cycle {cycle}: received {target.HealthEvents - received} after enable, expected 1");
            }
        }

        // ==================================================
        // HELPERS
        // ==================================================

        // Scene service subscriber counts: health / death / training.
        private int[] SceneCounts()
        {
            if (eventBusService == null)
                return Array.Empty<int>();

            return new[]
            {
                eventBusService.GetSubscriberCount<PlayerHealthChangedEvent>(),
                eventBusService.GetSubscriberCount<PlayerDiedEvent>(),
                eventBusService.GetSubscriberCount<TrainingStepCompletedEvent>()
            };
        }

        private static void Expect(bool condition, string detail)
        {
            if (!condition)
                throw new InvalidOperationException(detail);
        }

        // A test passes only when its body completes without a failed expectation or exception.
        private static void Run(List<string> target, string testName, Action test)
        {
            try
            {
                test.Invoke();

                target.Add($"PASS - {testName}");
            }
            catch (Exception exception)
            {
                target.Add($"FAIL - {testName}: {exception.Message}");
            }
        }
    }
}
