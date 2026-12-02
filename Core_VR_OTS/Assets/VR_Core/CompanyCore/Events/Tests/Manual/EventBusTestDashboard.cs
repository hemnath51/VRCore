using System;
using System.Collections.Generic;
using UnityEngine;

namespace CompanyCore
{
    /// <summary>
    /// The single OnGUI panel of the Event Bus test scene (Publisher, Subscribers,
    /// Validation, Advanced and Performance tabs). The other test components draw no
    /// UI of their own.
    /// </summary>
    public sealed class EventBusTestDashboard : MonoBehaviour
    {
        [SerializeField]
        private EventBusService eventBusService;

        [SerializeField]
        private EventPublisherTest publisher;

        [SerializeField]
        private EventSubscriberTest[] subscribers;

        [SerializeField]
        private EventBusValidationTest validation;

        [SerializeField]
        private EventBusAdvancedTest advanced;

        [SerializeField]
        private EventBusBenchmarkTest benchmark;

        private const float Margin = 12f;
        private const float MaxWidth = 620f;
        private const float MaxHeight = 700f;

        private int selectedTab;

        private Vector2 scrollPosition;

        // Button actions run in Update so the layout never changes in the middle of OnGUI.
        private Action pendingAction;

        private GUIStyle label;

        private readonly string[] tabs =
        {
            "Publisher",
            "Subscribers",
            "Validation",
            "Advanced",
            "Performance"
        };

        public void SelectTab(int tab)
        {
            tab = Mathf.Clamp(tab, 0, tabs.Length - 1);

            if (tab == selectedTab)
                return;

            selectedTab = tab;
            scrollPosition = Vector2.zero;
        }

        private void Update()
        {
            Action action = pendingAction;

            pendingAction = null;

            action?.Invoke();
        }

        private void OnGUI()
        {
            label ??= new GUIStyle(GUI.skin.label) { wordWrap = true };

            float width = Mathf.Min(MaxWidth, Screen.width - Margin * 2f);
            float height = Mathf.Min(MaxHeight, Screen.height - Margin * 2f);

            GUILayout.BeginArea(
                new Rect(Margin, Margin, width, height),
                GUI.skin.box);

            GUILayout.Label("COMPANYCORE - EVENT BUS TESTING", label);

            int tab = GUILayout.Toolbar(selectedTab, tabs);

            if (tab != selectedTab)
                pendingAction = () => SelectTab(tab);

            scrollPosition = GUILayout.BeginScrollView(scrollPosition);

            switch (selectedTab)
            {
                case 0:
                    DrawPublisher();
                    break;

                case 1:
                    DrawSubscribers();
                    break;

                case 2:
                    DrawValidation();
                    break;

                case 3:
                    DrawAdvanced();
                    break;

                case 4:
                    DrawPerformance();
                    break;
            }

            GUILayout.EndScrollView();

            GUILayout.EndArea();
        }

        private void DrawPublisher()
        {
            if (publisher == null)
            {
                GUILayout.Label("Publisher not assigned.", label);
                return;
            }

            GUILayout.Label(
                $"EventBus connected: {publisher.IsConnected}", label);

            GUILayout.Label(
                $"Health: {publisher.CurrentHealth}/100", label);

            GUILayout.Label(
                $"Published events: {publisher.PublishedCount}", label);

            GUILayout.Label($"Last action: {publisher.LastAction}", label);

            if (GUILayout.Button("Take Damage -25"))
                pendingAction = publisher.PublishDamage;

            if (GUILayout.Button("Publish Training Step"))
                pendingAction = publisher.PublishTrainingStep;

            if (GUILayout.Button("Reset Health"))
                pendingAction = publisher.ResetHealth;
        }

        private void DrawSubscribers()
        {
            if (eventBusService == null)
            {
                GUILayout.Label("EventBusService not assigned.", label);
            }
            else
            {
                GUILayout.Label(
                    "Service subscribers - " +
                    $"Health: {eventBusService.GetSubscriberCount<PlayerHealthChangedEvent>()}   " +
                    $"Death: {eventBusService.GetSubscriberCount<PlayerDiedEvent>()}   " +
                    $"Training: {eventBusService.GetSubscriberCount<TrainingStepCompletedEvent>()}",
                    label);
            }

            if (subscribers == null || subscribers.Length == 0)
            {
                GUILayout.Label("Subscribers not assigned.", label);
                return;
            }

            for (int i = 0; i < subscribers.Length; i++)
            {
                EventSubscriberTest subscriber = subscribers[i];

                if (subscriber == null)
                {
                    GUILayout.Label($"Subscriber {i + 1} not assigned.", label);
                    continue;
                }

                DrawSubscriber(subscriber);
            }
        }

        private void DrawSubscriber(EventSubscriberTest subscriber)
        {
            bool active = subscriber.gameObject.activeSelf;

            GUILayout.BeginVertical(GUI.skin.box);

            GUILayout.Label(
                $"{subscriber.SubscriberName}   " +
                $"Active: {active}   Subscribed: {subscriber.IsSubscribed}",
                label);

            GUILayout.Label(
                $"Received - Health: {subscriber.HealthEvents}   " +
                $"Death: {subscriber.DeathEvents}   " +
                $"Training: {subscriber.TrainingEvents}",
                label);

            GUILayout.Label($"Last: {subscriber.LastMessage}", label);

            GUILayout.BeginHorizontal();

            bool wasEnabled = GUI.enabled;

            GUI.enabled = wasEnabled && subscriber.isActiveAndEnabled;

            if (GUILayout.Button("Subscribe"))
                pendingAction = subscriber.Subscribe;

            if (GUILayout.Button("Unsubscribe"))
                pendingAction = subscriber.Unsubscribe;

            GUI.enabled = wasEnabled;

            if (GUILayout.Button(active ? "Disable Object" : "Enable Object"))
                pendingAction = () => subscriber.gameObject.SetActive(!active);

            if (GUILayout.Button("Reset Counts"))
                pendingAction = subscriber.ResetCounters;

            GUILayout.EndHorizontal();

            GUILayout.EndVertical();
        }

        private void DrawValidation()
        {
            if (validation == null)
            {
                GUILayout.Label("Validation not assigned.", label);
                return;
            }

            GUILayout.Label(
                "Functional tests (isolated EventBus instances)", label);

            if (GUILayout.Button("Run All Tests"))
                pendingAction = validation.RunAllTests;

            DrawResults(
                validation.Results, validation.Passed, validation.Failed);

            GUILayout.Space(10f);

            GUILayout.Label(
                "Scene integration tests (toggles the test subscribers, then restores them)",
                label);

            if (GUILayout.Button("Run Scene Integration Tests"))
                pendingAction = validation.RunSceneTests;

            DrawResults(
                validation.SceneResults,
                validation.ScenePassed,
                validation.SceneFailed);
        }

        private void DrawAdvanced()
        {
            if (advanced == null)
            {
                GUILayout.Label("Advanced tests not assigned.", label);
                return;
            }

            GUILayout.Label(
                "Lifecycle, re-entrancy and error handling. Red '[EventBus] Handler failed' " +
                "console errors are provoked on purpose.",
                label);

            bool wasEnabled = GUI.enabled;

            GUI.enabled = wasEnabled && !advanced.IsRunning;

            if (GUILayout.Button(advanced.IsRunning ? "Running..." : "Run Advanced Tests"))
                pendingAction = advanced.RunAdvancedTests;

            GUI.enabled = wasEnabled;

            if (advanced.Results.Count == 0)
            {
                GUILayout.Label("Not run yet.", label);
                return;
            }

            GUILayout.Label(
                $"Passed: {advanced.Passed}   Failed: {advanced.Failed}   " +
                $"Skipped: {advanced.Skipped}",
                label);

            GUILayout.Label(
                $"Expected error logs: {advanced.ExpectedErrorLogs}   " +
                $"Expected exceptions: {advanced.ExpectedExceptions}",
                label);

            Color previousColor = GUI.contentColor;

            GUI.contentColor =
                advanced.UnexpectedErrors.Count == 0 ? Color.green : Color.red;

            GUILayout.Label(
                $"Unexpected errors: {advanced.UnexpectedErrors.Count}", label);

            foreach (string error in advanced.UnexpectedErrors)
                GUILayout.Label(error, label);

            GUI.contentColor = previousColor;

            DrawLines(advanced.Results);
        }

        private void DrawPerformance()
        {
            if (benchmark == null)
            {
                GUILayout.Label("Benchmark not assigned.", label);
                return;
            }

            GUILayout.Label(
                "Publish benchmark on isolated EventBus instances. " +
                "The Editor pauses while it runs.",
                label);

            if (GUILayout.Button("Run Benchmark"))
                pendingAction = benchmark.RunBenchmark;

            if (!string.IsNullOrEmpty(benchmark.Error))
                GUILayout.Label($"Unexpected error: {benchmark.Error}", label);

            if (benchmark.Measurements.Count == 0)
            {
                GUILayout.Label("Not run yet.", label);
                return;
            }

            GUILayout.Label(benchmark.Environment, label);

            int passed = 0;

            foreach (var measurement in benchmark.Measurements)
            {
                if (measurement.Passed)
                    passed++;
            }

            GUILayout.Label(
                "Callback and cleanup checks - " +
                $"Passed: {passed}   Failed: {benchmark.Measurements.Count - passed}",
                label);

            foreach (var measurement in benchmark.Measurements)
            {
                GUILayout.BeginVertical(GUI.skin.box);
                GUILayout.Label(measurement.ToString(), label);
                GUILayout.EndVertical();
            }
        }

        private void DrawLines(IReadOnlyList<string> lines)
        {
            Color previousColor = GUI.contentColor;

            foreach (string line in lines)
            {
                GUI.contentColor =
                    line.StartsWith("PASS") ? Color.green :
                    line.StartsWith("SKIP") ? Color.yellow :
                    Color.red;

                GUILayout.Label(line, label);
            }

            GUI.contentColor = previousColor;
        }

        private void DrawResults(
            IReadOnlyList<string> results, int passed, int failed)
        {
            if (results.Count == 0)
            {
                GUILayout.Label("Not run yet.", label);
                return;
            }

            GUILayout.Label($"Passed: {passed}   Failed: {failed}", label);

            Color previousColor = GUI.contentColor;

            foreach (string result in results)
            {
                GUI.contentColor = result.StartsWith("PASS")
                    ? Color.green
                    : Color.red;

                GUILayout.Label(result, label);
            }

            GUI.contentColor = previousColor;
        }
    }
}
