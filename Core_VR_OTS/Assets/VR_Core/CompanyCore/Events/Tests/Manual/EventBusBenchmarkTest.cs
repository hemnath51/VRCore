using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using UnityEngine;
using UnityEngine.Profiling;
using Debug = UnityEngine.Debug;

namespace CompanyCore
{
    /// <summary>
    /// Counts managed allocations on the current thread. Each metric is calibrated with a
    /// known allocation first and reported as unsupported if the runtime does not see it.
    /// </summary>
    internal static class AllocationProbe
    {
        private const int CalibrationObjects = 100;
        private const int CalibrationSize = 1024;

        private static object[] sink;

        private static readonly Action Calibration = () =>
        {
            sink = new object[CalibrationObjects];

            for (int i = 0; i < CalibrationObjects; i++)
                sink[i] = new byte[CalibrationSize];
        };

        private static readonly Action Nothing = () => { };

        private static bool? countSupported;
        private static bool? bytesSupported;

        public static bool CountSupported =>
            countSupported ??=
                Count(Nothing) == 0 && Count(Calibration) >= CalibrationObjects;

        public static bool BytesSupported =>
            bytesSupported ??=
                Bytes(Calibration) >= CalibrationObjects * CalibrationSize;

        /// <summary>Number of GC allocations made by the action (-1 if no recorder).</summary>
        public static int Count(Action action)
        {
            Recorder recorder = Recorder.Get("GC.Alloc");

            if (!recorder.isValid)
            {
                action();
                return -1;
            }

            recorder.FilterToCurrentThread();
            recorder.enabled = false;
            recorder.enabled = true;

            try
            {
                action();
            }
            finally
            {
                recorder.enabled = false;
                recorder.CollectFromAllThreads();
            }

            return recorder.sampleBlockCount;
        }

        /// <summary>Bytes allocated on this thread while the action ran.</summary>
        public static long Bytes(Action action)
        {
            long before = GC.GetAllocatedBytesForCurrentThread();
            action();
            return GC.GetAllocatedBytesForCurrentThread() - before;
        }
    }

    /// <summary>
    /// Publish benchmark on isolated EventBus instances. Runs synchronously and measures
    /// elapsed time, GC allocations (where supported), callbacks and subscriber counts.
    /// </summary>
    public sealed class EventBusBenchmarkTest : MonoBehaviour
    {
        private readonly struct BenchmarkEvent : IEvent
        {
            public int Value { get; }

            public BenchmarkEvent(int value)
            {
                Value = value;
            }
        }

        // One instance per subscriber so every delegate is distinct. No logging.
        private sealed class Counter
        {
            public long Calls;

            public void Handle(BenchmarkEvent data) => Calls++;
        }

        public sealed class Measurement
        {
            public int Subscribers;
            public int Publishes;
            public double MedianMs;
            public double MinMs;
            public double MaxMs;
            public long ExpectedCallbacks;
            public long ActualCallbacks;
            public int Allocations = -1;      // -1: not supported
            public long AllocatedBytes = -1;  // -1: not supported
            public int SubscribersBefore;
            public int SubscribersAfter;

            public double NanosecondsPerPublish => MedianMs * 1_000_000.0 / Publishes;

            /// <summary>Correctness only; timings and allocations are reported, not judged.</summary>
            public bool Passed =>
                ActualCallbacks == ExpectedCallbacks &&
                SubscribersBefore == Subscribers &&
                SubscribersAfter == 0;

            public override string ToString()
            {
                CultureInfo c = CultureInfo.InvariantCulture;

                return string.Format(c,
                    "{0} - {1} subscriber(s) x {2:N0} publishes\n" +
                    "    time: median {3:F3} ms (min {4:F3}, max {5:F3}), {6:F0} ns per publish\n" +
                    "    callbacks: {7:N0} of {8:N0}   subscribers: {9} before, {10} after\n" +
                    "    GC allocations: {11}   bytes: {12}",
                    Passed ? "PASS" : "FAIL", Subscribers, Publishes,
                    MedianMs, MinMs, MaxMs, NanosecondsPerPublish,
                    ActualCallbacks, ExpectedCallbacks, SubscribersBefore, SubscribersAfter,
                    Allocations < 0 ? "not supported" : Allocations.ToString(c),
                    AllocatedBytes < 0 ? "not supported" : AllocatedBytes.ToString("N0", c));
            }
        }

        public const int MaxPublishes = 100_000;

        private const int WarmupPublishes = 1_000;
        private const int TimedRuns = 5;

        [SerializeField]
        private int[] subscriberCounts = { 1, 10, 100 };

        [SerializeField]
        private int[] publishCounts = { 1_000, 10_000, 100_000 };

        private readonly List<Measurement> measurements = new();

        public IReadOnlyList<Measurement> Measurements => measurements;

        public string Environment { get; private set; } = "";

        public string Error { get; private set; } = "";

        [ContextMenu("Run Benchmark")]
        public void RunBenchmark()
        {
            measurements.Clear();
            Error = "";
            Environment = DescribeEnvironment();

            try
            {
                foreach (int subscribers in subscriberCounts)
                {
                    foreach (int publishes in publishCounts)
                    {
                        measurements.Add(Measure(
                            Mathf.Max(1, subscribers),
                            Mathf.Clamp(publishes, 1, MaxPublishes)));
                    }
                }
            }
            catch (Exception exception)
            {
                Error = exception.Message;
                Debug.LogException(exception, this);
            }

            Debug.Log(
                $"[EventBus Benchmark] {Environment}\n" +
                string.Join("\n", measurements), this);
        }

        private static Measurement Measure(int subscriberCount, int publishCount)
        {
            var bus = new EventBus();
            var counters = new Counter[subscriberCount];
            var tokens = new IDisposable[subscriberCount];

            for (int i = 0; i < subscriberCount; i++)
            {
                counters[i] = new Counter();
                tokens[i] = bus.Subscribe<BenchmarkEvent>(counters[i].Handle);
            }

            var measurement = new Measurement
            {
                Subscribers = subscriberCount,
                Publishes = publishCount,
                SubscribersBefore = bus.GetSubscriberCount<BenchmarkEvent>()
            };

            // Warm up (JIT, caches), then reset the counters.
            PublishMany(bus, WarmupPublishes);
            Action run = () => PublishMany(bus, publishCount);
            run();

            foreach (Counter counter in counters)
                counter.Calls = 0;

            GC.Collect();
            GC.WaitForPendingFinalizers();
            GC.Collect();

            var times = new double[TimedRuns];
            var stopwatch = new Stopwatch();

            for (int i = 0; i < TimedRuns; i++)
            {
                stopwatch.Restart();
                run();
                stopwatch.Stop();
                times[i] = stopwatch.Elapsed.TotalMilliseconds;
            }

            int measuredRuns = TimedRuns;

            // Allocations are measured in separate runs so they do not affect the timing.
            if (AllocationProbe.CountSupported)
            {
                measurement.Allocations = AllocationProbe.Count(run);
                measuredRuns++;
            }

            if (AllocationProbe.BytesSupported)
            {
                measurement.AllocatedBytes = AllocationProbe.Bytes(run);
                measuredRuns++;
            }

            Array.Sort(times);
            measurement.MinMs = times[0];
            measurement.MedianMs = times[TimedRuns / 2];
            measurement.MaxMs = times[TimedRuns - 1];

            measurement.ExpectedCallbacks =
                (long)subscriberCount * publishCount * measuredRuns;

            foreach (Counter counter in counters)
                measurement.ActualCallbacks += counter.Calls;

            foreach (IDisposable token in tokens)
                token.Dispose();

            measurement.SubscribersAfter = bus.GetSubscriberCount<BenchmarkEvent>();

            return measurement;
        }

        private static void PublishMany(EventBus bus, int count)
        {
            for (int i = 0; i < count; i++)
                bus.Publish(new BenchmarkEvent(i));
        }

        private static string DescribeEnvironment()
        {
#if ENABLE_IL2CPP
            const string backend = "IL2CPP";
#else
            const string backend = "Mono";
#endif
            string host = Application.isEditor ? "Editor" : "Player";

#if UNITY_EDITOR
            host += $" ({UnityEditor.Compilation.CompilationPipeline.codeOptimization} code optimization)";
#endif

            return $"Unity {Application.unityVersion}, {host}, {backend}, " +
                   $"{SystemInfo.processorType.Trim()}; median of {TimedRuns} timed runs";
        }
    }
}
