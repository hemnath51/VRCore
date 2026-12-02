using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace CompanyCore
{
    /// <summary>
    /// Advanced Event Bus tests: token invalidation, dispatch re-entrancy, publish depth,
    /// exception isolation, service lifecycle and scene cleanup.
    ///
    /// All synchronous tests use their own EventBus or their own unregistered
    /// EventBusService. The scene lifecycle tests (Play Mode) add temporary subscribers
    /// to the scene's service and remove them again; it is never cleared or destroyed.
    ///
    /// Error logs are captured while a test runs. A test must declare the errors it
    /// provokes; any other error, or a missing expected error, fails the test.
    /// </summary>
    public sealed class EventBusAdvancedTest : MonoBehaviour
    {
        private readonly struct Ping : IEvent
        {
            public int Value { get; }

            public Ping(int value)
            {
                Value = value;
            }
        }

        private readonly struct Pong : IEvent
        {
        }

        private sealed class SkipTest : Exception
        {
            public SkipTest(string reason) : base(reason)
            {
            }
        }

        private sealed class Expectation
        {
            public string Text;
            public int Remaining;
        }

        private const int MaxDepth = 32;
        private const int CycleCount = 1000;

        [SerializeField]
        private EventBusService eventBusService;

        private readonly List<string> results = new();
        private readonly List<string> unexpectedErrors = new();
        private readonly List<Expectation> expectations = new();
        private readonly List<string> capturedErrors = new();
        private readonly List<GameObject> temporaryObjects = new();

        private bool capturing;

        public IReadOnlyList<string> Results => results;

        public IReadOnlyList<string> UnexpectedErrors => unexpectedErrors;

        public bool IsRunning { get; private set; }

        public int Passed => results.Count(r => r.StartsWith("PASS"));

        public int Failed => results.Count(r => r.StartsWith("FAIL"));

        public int Skipped => results.Count(r => r.StartsWith("SKIP"));

        public int ExpectedErrorLogs { get; private set; }

        public int ExpectedExceptions { get; private set; }

        private void OnDisable()
        {
            StopAllCoroutines();
            StopCapture();
            DestroyTemporaryObjects();
            IsRunning = false;
        }

        [ContextMenu("Run Advanced Tests")]
        public void RunAdvancedTests()
        {
            if (IsRunning)
                return;

            IsRunning = true;
            results.Clear();
            unexpectedErrors.Clear();
            ExpectedErrorLogs = 0;
            ExpectedExceptions = 0;

            Debug.Log(
                "[EventBus Advanced] Starting. Several tests provoke '[EventBus] Handler " +
                "failed' errors and exceptions on purpose; the summary lists any unexpected ones.",
                this);

            int[] sceneCountsBefore = SceneCounts();

            RunTokenTests();
            RunDispatchTests();
            RunDepthAndExceptionTests();
            RunServiceTests();
            RunPerformanceGuards();

            Run("Scene service untouched by isolated tests", () =>
            {
                if (eventBusService == null || !eventBusService.IsInitialized)
                    throw new SkipTest("no initialized scene EventBusService");

                Expect(sceneCountsBefore.SequenceEqual(SceneCounts()),
                    $"before={string.Join("/", sceneCountsBefore)}, " +
                    $"after={string.Join("/", SceneCounts())}");
            });

            DestroyTemporaryObjects();

            if (Application.isPlaying && isActiveAndEnabled)
            {
                StartCoroutine(RunSceneLifecycleTests());
                return;
            }

            results.Add("SKIP - Scene lifecycle cleanup tests: require Play Mode");
            Finish();
        }

        // ==================================================
        // TOKENS
        // ==================================================

        private void RunTokenTests()
        {
            Run("Token invalidated by direct Unsubscribe", () =>
            {
                var bus = new EventBus();
                Action<Ping> removed = _ => { };
                IDisposable removedToken = bus.Subscribe(removed);
                IDisposable keptToken = bus.Subscribe<Ping>(_ => { });

                bus.Unsubscribe(removed);

                Expect(IsDisposed(removedToken), "removed token is still active");
                Expect(!IsDisposed(keptToken), "unrelated token was invalidated");
            });

            Run("Tokens invalidated by Clear", () =>
            {
                var bus = new EventBus();
                IDisposable first = bus.Subscribe<Ping>(_ => { });
                IDisposable second = bus.Subscribe<Ping>(_ => { });
                IDisposable other = bus.Subscribe<Pong>(_ => { });

                bus.Clear();

                Expect(IsDisposed(first) && IsDisposed(second) && IsDisposed(other),
                    "a token survived Clear");
            });

            Run("Stale token cannot remove a newer registration", () =>
            {
                var bus = new EventBus();
                int calls = 0;
                Action<Ping> handler = _ => calls++;

                IDisposable afterDispose = bus.Subscribe(handler);
                afterDispose.Dispose();

                IDisposable afterUnsubscribe = bus.Subscribe(handler);
                bus.Unsubscribe(handler);

                IDisposable afterClear = bus.Subscribe(handler);
                bus.Clear();

                IDisposable current = bus.Subscribe(handler);

                afterDispose.Dispose();
                afterUnsubscribe.Dispose();
                afterClear.Dispose();
                bus.Publish(new Ping(1));

                Expect(calls == 1 && bus.GetSubscriberCount<Ping>() == 1 && !IsDisposed(current),
                    $"calls={calls}, subscribers={bus.GetSubscriberCount<Ping>()}");
            });

            Run("Disposal is idempotent after every removal path", () =>
            {
                var bus = new EventBus();
                Action<Ping> handler = _ => { };
                var tokens = new List<IDisposable>();

                tokens.Add(bus.Subscribe(handler));
                tokens[0].Dispose();
                tokens.Add(bus.Subscribe(handler));
                bus.Unsubscribe(handler);
                tokens.Add(bus.Subscribe(handler));
                bus.Clear();

                foreach (IDisposable token in tokens)
                {
                    token.Dispose();
                    token.Dispose();
                    Expect(IsDisposed(token), "token not marked disposed");
                }

                Expect(bus.GetSubscriberCount<Ping>() == 0,
                    $"subscribers={bus.GetSubscriberCount<Ping>()}");
            });
        }

        // ==================================================
        // DISPATCH
        // ==================================================

        private void RunDispatchTests()
        {
            Run("Subscribe during dispatch applies from the next publish", () =>
            {
                var bus = new EventBus();
                int added = 0;
                bool subscribed = false;
                Action<Ping> late = _ => added++;

                bus.Subscribe<Ping>(_ =>
                {
                    if (subscribed)
                        return;

                    subscribed = true;
                    bus.Subscribe(late);
                });

                bus.Publish(new Ping(1));
                Expect(added == 0, $"new handler ran during the same publish ({added})");

                bus.Publish(new Ping(2));
                Expect(added == 1 && bus.GetSubscriberCount<Ping>() == 2,
                    $"calls={added}, subscribers={bus.GetSubscriberCount<Ping>()}");
            });

            Run("Resubscribe during dispatch does not call the handler twice", () =>
            {
                var bus = new EventBus();
                int calls = 0;
                Action<Ping> handler = null;

                handler = _ =>
                {
                    calls++;
                    bus.Unsubscribe(handler);
                    bus.Subscribe(handler);
                };

                bus.Subscribe(handler);
                bus.Publish(new Ping(1));
                Expect(calls == 1, $"calls after first publish={calls}");

                bus.Publish(new Ping(2));
                Expect(calls == 2 && bus.GetSubscriberCount<Ping>() == 1,
                    $"calls={calls}, subscribers={bus.GetSubscriberCount<Ping>()}");
            });

            Run("Removal during dispatch: self, earlier and later handlers", () =>
            {
                var bus = new EventBus();
                int early = 0, remover = 0, later = 0, last = 0;
                IDisposable earlyToken = null, removerToken = null;
                Action<Ping> laterHandler = _ => later++;

                earlyToken = bus.Subscribe<Ping>(_ => early++);
                removerToken = bus.Subscribe<Ping>(_ =>
                {
                    remover++;
                    earlyToken.Dispose();
                    bus.Unsubscribe(laterHandler);
                    removerToken.Dispose();
                });
                bus.Subscribe(laterHandler);
                bus.Subscribe<Ping>(_ => last++);

                bus.Publish(new Ping(1));
                bus.Publish(new Ping(2));

                Expect(early == 1 && remover == 1 && later == 0 && last == 2,
                    $"early={early} (1), remover={remover} (1), later={later} (0), last={last} (2)");
                Expect(bus.GetSubscriberCount<Ping>() == 1,
                    $"subscribers={bus.GetSubscriberCount<Ping>()}");
            });

            Run("Clear during dispatch skips the remaining handlers", () =>
            {
                var bus = new EventBus();
                int later = 0, resubscribed = 0;
                IDisposable laterToken = null;

                bus.Subscribe<Ping>(_ =>
                {
                    bus.Clear();
                    bus.Subscribe<Ping>(__ => resubscribed++);
                });
                laterToken = bus.Subscribe<Ping>(_ => later++);

                bus.Publish(new Ping(1));
                Expect(later == 0 && resubscribed == 0 && IsDisposed(laterToken),
                    $"later={later}, resubscribed={resubscribed}");

                bus.Publish(new Ping(2));
                Expect(resubscribed == 1 && bus.GetSubscriberCount<Ping>() == 1,
                    $"resubscribed={resubscribed}, subscribers={bus.GetSubscriberCount<Ping>()}");
            });

            Run("Nested publish of another event type runs synchronously in order", () =>
            {
                var bus = new EventBus();
                var order = new List<string>();

                bus.Subscribe<Ping>(_ =>
                {
                    order.Add("A-begin");
                    bus.Publish(new Pong());
                    order.Add("A-end");
                });
                bus.Subscribe<Ping>(_ => order.Add("B"));
                bus.Subscribe<Pong>(_ => order.Add("Pong"));

                bus.Publish(new Ping(1));

                string actual = string.Join(",", order);
                Expect(actual == "A-begin,Pong,A-end,B", actual);
            });

            Run("Nested publish of the same event type keeps payloads", () =>
            {
                var bus = new EventBus();
                var order = new List<string>();

                bus.Subscribe<Ping>(e =>
                {
                    order.Add("A" + e.Value);

                    if (e.Value < 3)
                        bus.Publish(new Ping(e.Value + 1));
                });
                bus.Subscribe<Ping>(e => order.Add("B" + e.Value));

                bus.Publish(new Ping(1));

                string actual = string.Join(",", order);
                Expect(actual == "A1,A2,A3,B3,B2,B1", actual);
            });
        }

        // ==================================================
        // PUBLISH DEPTH AND EXCEPTIONS
        // ==================================================

        private void RunDepthAndExceptionTests()
        {
            Run($"Nesting of exactly {MaxDepth} levels is allowed", () =>
            {
                var bus = new EventBus();
                int calls = 0;

                bus.Subscribe<Ping>(e =>
                {
                    calls++;

                    if (e.Value < MaxDepth)
                        bus.Publish(new Ping(e.Value + 1));
                });

                bus.Publish(new Ping(1));

                Expect(calls == MaxDepth, $"calls={calls}");
            });

            Run($"Recursion beyond {MaxDepth} is blocked, logged and the depth restored", () =>
            {
                ExpectLog("[EventBus] Handler failed: Ping", 2);
                ExpectLog("Maximum publish depth exceeded", 2);

                var bus = new EventBus();
                int calls = 0;

                bus.Subscribe<Ping>(e =>
                {
                    calls++;
                    bus.Publish(e);
                });

                bus.Publish(new Ping(1));
                Expect(calls == MaxDepth, $"first publish calls={calls}");

                bus.Publish(new Ping(1));
                Expect(calls == MaxDepth * 2, $"second publish calls={calls - MaxDepth}");
            });

            Run("Depth limit spans different event types", () =>
            {
                ExpectLog("[EventBus] Handler failed:", 1);
                ExpectLog("Maximum publish depth exceeded", 1);

                var bus = new EventBus();
                int pings = 0, pongs = 0;

                bus.Subscribe<Ping>(_ => { pings++; bus.Publish(new Pong()); });
                bus.Subscribe<Pong>(_ => { pongs++; bus.Publish(new Ping(0)); });

                bus.Publish(new Ping(0));

                Expect(pings + pongs == MaxDepth, $"ping={pings}, pong={pongs}");
            });

            Run("Depth counter restored after repeated handler exceptions", () =>
            {
                const int failures = MaxDepth * 3;
                ExpectLog("[EventBus] Handler failed: Pong", failures);
                ExpectLog("intentional-repeat", failures);

                var bus = new EventBus();
                int calls = 0;

                bus.Subscribe<Pong>(_ => throw new InvalidOperationException("intentional-repeat"));
                bus.Subscribe<Ping>(e =>
                {
                    calls++;

                    if (e.Value < MaxDepth)
                        bus.Publish(new Ping(e.Value + 1));
                });

                for (int i = 0; i < failures; i++)
                    bus.Publish(new Pong());

                bus.Publish(new Ping(1));

                Expect(calls == MaxDepth, $"nested calls after failures={calls}");
            });

            Run("Exception isolation: other handlers still run", () =>
            {
                ExpectLog("[EventBus] Handler failed: Ping", 2);
                ExpectLog("intentional-first", 1);
                ExpectLog("intentional-middle", 1);

                var bus = new EventBus();
                int second = 0, fourth = 0;

                bus.Subscribe<Ping>(_ => throw new InvalidOperationException("intentional-first"));
                bus.Subscribe<Ping>(_ => second++);
                bus.Subscribe<Ping>(_ => throw new ArgumentException("intentional-middle"));
                bus.Subscribe<Ping>(_ => fourth++);

                bus.Publish(new Ping(1)); // must not throw to the publisher

                Expect(second == 1 && fourth == 1, $"second={second}, fourth={fourth}");
                Expect(bus.GetSubscriberCount<Ping>() == 4, "a failing handler was removed");
            });
        }

        // ==================================================
        // SERVICE LIFECYCLE (isolated, unregistered services)
        // ==================================================

        private void RunServiceTests()
        {
            Run("Service Shutdown invalidates tokens and rejects use", () =>
            {
                EventBusService service = CreateIsolatedService();
                Action<Ping> handler = _ => { };
                IDisposable token = service.Subscribe(handler);

                service.Shutdown();

                Expect(IsDisposed(token), "token survived Shutdown");
                Expect(!service.IsInitialized && service.GetSubscriberCount<Ping>() == 0,
                    "service still reports state");
                ExpectThrows<InvalidOperationException>(() => service.Publish(new Ping(1)), "Publish");
                ExpectThrows<InvalidOperationException>(() => service.Subscribe(handler), "Subscribe");

                service.Unsubscribe(handler); // ignored after shutdown
                service.Shutdown();           // second call is harmless
                token.Dispose();
            });

            Run("Service Shutdown during dispatch stops remaining handlers", () =>
            {
                EventBusService service = CreateIsolatedService();
                int later = 0;

                service.Subscribe<Ping>(_ => service.Shutdown());
                IDisposable laterToken = service.Subscribe<Ping>(_ => later++);

                service.Publish(new Ping(1));

                Expect(later == 0 && IsDisposed(laterToken) && !service.IsInitialized,
                    $"later={later}");
            });

            Run("Service reinitialization starts empty; old tokens are harmless", () =>
            {
                EventBusService service = CreateIsolatedService();
                int calls = 0;
                Action<Ping> handler = _ => calls++;
                IDisposable oldToken = service.Subscribe(handler);

                service.Shutdown();
                service.Initialize(CoreManager.Instance);

                Expect(service.IsInitialized && service.GetSubscriberCount<Ping>() == 0,
                    $"subscribers={service.GetSubscriberCount<Ping>()}");

                service.Subscribe(handler);
                service.Initialize(CoreManager.Instance); // no-op, keeps subscriptions
                oldToken.Dispose();
                service.Publish(new Ping(1));

                Expect(calls == 1 && service.GetSubscriberCount<Ping>() == 1,
                    $"calls={calls}, subscribers={service.GetSubscriberCount<Ping>()}");
            });

            Run($"{CycleCount} subscription cycles leave no subscribers", () =>
            {
                var bus = new EventBus();
                int calls = 0;
                Action<Ping> handler = _ => calls++;

                for (int i = 0; i < CycleCount; i++)
                {
                    IDisposable token = bus.Subscribe(handler);
                    bus.Publish(new Ping(i));

                    if (i % 3 == 0) token.Dispose();
                    else if (i % 3 == 1) bus.Unsubscribe(handler);
                    else bus.Clear();

                    bus.Publish(new Ping(i));

                    Expect(IsDisposed(token) && bus.GetSubscriberCount<Ping>() == 0,
                        $"cycle {i} left a subscription");
                }

                Expect(calls == CycleCount, $"calls={calls}, expected {CycleCount}");
            });
        }

        // ==================================================
        // ALLOCATION GUARD
        // ==================================================

        private void RunPerformanceGuards()
        {
            Run("Publish makes no GC allocations (measured)", () =>
            {
                if (!AllocationProbe.CountSupported)
                    throw new SkipTest("GC.Alloc recorder is not available in this build");

                var bus = new EventBus();
                int calls = 0;

                for (int i = 0; i < 10; i++)
                {
                    int perSubscriber = 1; // captured per iteration: ten distinct delegates
                    bus.Subscribe<Ping>(_ => calls += perSubscriber);
                }

                Action publish = () =>
                {
                    for (int i = 0; i < 1000; i++)
                        bus.Publish(new Ping(i));
                };

                publish(); // warm up
                int allocations = AllocationProbe.Count(publish);

                Expect(allocations == 0, $"{allocations} allocations in 1000 publishes");
                Expect(calls == 20000, $"calls={calls}");
            });
        }

        // ==================================================
        // SCENE LIFECYCLE CLEANUP (Play Mode)
        // ==================================================

        private IEnumerator RunSceneLifecycleTests()
        {
            // Destroying a service GameObject runs OnDestroy -> Shutdown.
            if (CoreManager.Instance != null)
            {
                EventBusService temporary = CreateIsolatedService();
                IDisposable token = temporary.Subscribe<Ping>(_ => { });
                StartCapture();
                Destroy(temporary.gameObject);
                yield return null;

                Complete("Destroying a service GameObject invalidates its tokens", () =>
                    Expect(IsDisposed(token), "token survived OnDestroy"));
            }
            else
            {
                results.Add("SKIP - Destroying a service GameObject: no CoreManager");
            }

            if (eventBusService == null || !eventBusService.IsInitialized)
            {
                results.Add("SKIP - Subscriber scene cleanup: no initialized scene EventBusService");
                Finish();
                yield break;
            }

            // Destroying a subscriber.
            int[] baseline = SceneCounts();
            StartCapture();
            EventSubscriberTest subscriber = CreateTemporarySubscriber();
            yield return null;
            yield return null;
            int[] added = SceneCounts();
            Destroy(subscriber.gameObject);
            yield return null;

            Complete("Destroying a subscriber removes its subscriptions", () =>
            {
                Expect(added.SequenceEqual(baseline.Select(c => c + 1)),
                    $"after create={string.Join("/", added)}, baseline={string.Join("/", baseline)}");
                Expect(SceneCounts().SequenceEqual(baseline),
                    $"after destroy={string.Join("/", SceneCounts())}");
            });

            // Unloading a whole scene that contains a subscriber.
            baseline = SceneCounts();
            StartCapture();
            Scene scene = SceneManager.CreateScene("EventBusLifecycleTemp_" + Time.frameCount);
            subscriber = CreateTemporarySubscriber();
            SceneManager.MoveGameObjectToScene(subscriber.gameObject, scene);
            yield return null;
            yield return null;
            added = SceneCounts();

            AsyncOperation unload = SceneManager.UnloadSceneAsync(scene);

            while (unload != null && !unload.isDone)
                yield return null;

            Complete("Unloading a scene removes its subscribers", () =>
            {
                Expect(unload != null, "scene unload did not start");
                Expect(added.SequenceEqual(baseline.Select(c => c + 1)),
                    $"after create={string.Join("/", added)}, baseline={string.Join("/", baseline)}");
                Expect(SceneCounts().SequenceEqual(baseline) && subscriber == null,
                    $"after unload={string.Join("/", SceneCounts())}");

                // Publishing afterwards must not reach destroyed objects or log errors.
                eventBusService.Publish(new PlayerDiedEvent());
            });

            Finish();
        }

        // ==================================================
        // RUNNER
        // ==================================================

        private void Run(string testName, Action test)
        {
            StartCapture();
            Complete(testName, test);
        }

        // Runs the assertions, then compares captured error logs with the expected ones.
        private void Complete(string testName, Action assertions)
        {
            string failure = null;
            string skip = null;

            try
            {
                assertions();
            }
            catch (SkipTest skipped)
            {
                skip = skipped.Message;
            }
            catch (Exception exception)
            {
                failure = exception.Message;
            }

            StopCapture();

            var unexpected = new List<string>();

            foreach (string log in capturedErrors)
            {
                Expectation match = expectations.FirstOrDefault(
                    e => e.Remaining > 0 && log.Contains(e.Text));

                if (match == null)
                {
                    unexpected.Add(log);
                    continue;
                }

                match.Remaining--;
                ExpectedErrorLogs++;
            }

            foreach (Expectation missing in expectations.Where(e => e.Remaining > 0))
                failure ??= $"expected {missing.Remaining} more log(s) containing '{missing.Text}'";

            if (unexpected.Count > 0)
            {
                unexpectedErrors.AddRange(unexpected.Select(u => $"{testName}: {u}"));
                failure ??= $"{unexpected.Count} unexpected error log(s)";
            }

            capturedErrors.Clear();
            expectations.Clear();

            if (failure != null)
                results.Add($"FAIL - {testName}: {failure}");
            else if (skip != null)
                results.Add($"SKIP - {testName}: {skip}");
            else
                results.Add($"PASS - {testName}");
        }

        private void Finish()
        {
            DestroyTemporaryObjects();
            IsRunning = false;

            Debug.Log(
                $"[EventBus Advanced] Passed: {Passed}, Failed: {Failed}, Skipped: {Skipped}, " +
                $"expected error logs: {ExpectedErrorLogs}, expected exceptions: {ExpectedExceptions}, " +
                $"unexpected errors: {unexpectedErrors.Count}\n" + string.Join("\n", results),
                this);
        }

        private void StartCapture()
        {
            if (capturing)
                return;

            capturedErrors.Clear();
            Application.logMessageReceived += CaptureLog;
            capturing = true;
        }

        private void StopCapture()
        {
            if (!capturing)
                return;

            Application.logMessageReceived -= CaptureLog;
            capturing = false;
        }

        private void CaptureLog(string condition, string stackTrace, LogType type)
        {
            if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert)
                capturedErrors.Add(condition);
        }

        private void ExpectLog(string text, int count)
        {
            expectations.Add(new Expectation { Text = text, Remaining = count });
        }

        private void ExpectThrows<TException>(Action action, string operation)
            where TException : Exception
        {
            try
            {
                action();
            }
            catch (TException)
            {
                ExpectedExceptions++;
                return;
            }

            throw new InvalidOperationException($"{operation} did not throw {typeof(TException).Name}");
        }

        private static void Expect(bool condition, string detail)
        {
            if (!condition)
                throw new InvalidOperationException(detail);
        }

        private static bool IsDisposed(IDisposable token) =>
            token is EventSubscription subscription && subscription.IsDisposed;

        private EventBusService CreateIsolatedService()
        {
            if (CoreManager.Instance == null)
                throw new SkipTest("requires CoreManager (enter Play Mode)");

            var go = new GameObject("[Test] Isolated EventBusService");
            temporaryObjects.Add(go);

            var service = go.AddComponent<EventBusService>();
            service.Initialize(CoreManager.Instance); // not registered with CoreManager
            return service;
        }

        private EventSubscriberTest CreateTemporarySubscriber()
        {
            var go = new GameObject("[Test] Temporary Subscriber");
            temporaryObjects.Add(go);

            return go.AddComponent<EventSubscriberTest>();
        }

        private void DestroyTemporaryObjects()
        {
            foreach (GameObject go in temporaryObjects)
            {
                if (go == null)
                    continue;

                if (Application.isPlaying)
                    Destroy(go);
                else
                    DestroyImmediate(go);
            }

            temporaryObjects.Clear();
        }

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
    }
}
