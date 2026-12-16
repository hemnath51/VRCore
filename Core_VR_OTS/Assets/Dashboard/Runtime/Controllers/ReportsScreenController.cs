using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using UnityEngine;
using UnityEngine.UIElements;
using VRCore.Authentication;
using VRCore.UI.Navigation;
using Debug = UnityEngine.Debug;

namespace VRCore.Dashboard
{
    /// <summary>
    /// Drives ReportsScreen.uxml: KPI cards, score chart, per-module bars and the attempts table, all derived by
    /// <see cref="ReportBuilder"/> from <see cref="ReportConfig"/> and the date/module/trainee filters. Registered with
    /// ScreenNavigator as "Reports". Admins can report on any trainee; regular users only see their own records.
    /// </summary>
    public sealed class ReportsScreenController : MonoBehaviour, IScreenController
    {
        public const string ScreenName = "Reports";
        private const string ScreenResource = "Reports/ReportsScreen";
        private const string PerfRowResource = "Reports/ModulePerfRow";
        private const string AttemptRowResource = "Reports/AttemptRow";
        private const string PopupStyleResource = "Reports/ReportsDropdown";

        private const string AllModules = "All Modules";
        private const string AllTrainees = "All Trainees";
        private const float StackedWidth = 1500f;
        private const long ToastMillis = 7000;

        // Row icons by module position; modules beyond the list fall back to the generic Modules icon.
        private static readonly string[] ModuleIconClasses =
            { "icon--settings", "rep-icon--play-circle", "rep-icon--helmet", "rep-icon--sliders" };

        // ---- integration points (subscribe from the code that owns the real screens) ----
        public event Action<string> OnNavigationRequested;        // "Home", "Modules", "Certificates", "Help"
        public event Action OnLogoutRequested;
        public event Action OnSettingsRequested;
        public event Action OnNotificationsRequested;
        public event Action OnProfileRequested;

        [Tooltip("Optional. Leave empty to use Resources/DashboardConfig, then built-in defaults.")]
        [SerializeField] private DashboardConfig m_dashboardConfig;
        [Tooltip("Optional. Leave empty to use Resources/ReportConfig, then built-in defaults.")]
        [SerializeField] private ReportConfig m_reportConfig;

        private readonly List<(Button button, Action handler)> m_hooks = new List<(Button, Action)>();
        private readonly List<VisualElement> m_dynamicRows = new List<VisualElement>();
        private ScreenChrome m_chrome;
        private VisualElement m_root;
        private VisualElement m_popupHost;
        private StyleSheet m_popupStyle;
        private VisualTreeAsset m_perfRowTemplate;
        private VisualTreeAsset m_attemptRowTemplate;

        private DashboardConfig m_dashboard;
        private ReportConfig m_report;
        private ReportSnapshot m_snapshot;
        private List<DateRangeOption> m_dateRanges;
        private List<TrainingModuleData> m_moduleChoices;
        private string m_lockedTrainee;
        private IVisualElementScheduledItem m_toastTimer;

        private DropdownField m_dateField, m_moduleField, m_traineeField;
        private LineChart m_chart;
        private VisualElement m_modulePerformance, m_attemptRows;
        private Label m_attemptsEmpty, m_toast;
        private Label m_kpiScore, m_kpiTime, m_kpiCompleted, m_kpiSafety;
        private bool m_isBound;

        public string GetScreenName() => ScreenName;

        public static VisualTreeAsset LoadScreenAsset() => Resources.Load<VisualTreeAsset>(ScreenResource);

        // ------------------------------------------------------------------ binding

        public void Bind(VisualElement root)
        {
            if (m_isBound) return;

            // Defense in depth: never render training data without an authenticated session.
            var session = AuthenticationManager.Instance.Session;
            if (!session.IsAuthenticated)
            {
                Debug.LogWarning("[Reports] Blocked: no authenticated session.");
                root.style.display = DisplayStyle.None;
                return;
            }

            m_perfRowTemplate = Resources.Load<VisualTreeAsset>(PerfRowResource);
            m_attemptRowTemplate = Resources.Load<VisualTreeAsset>(AttemptRowResource);
            if (m_perfRowTemplate == null || m_attemptRowTemplate == null)
            {
                Debug.LogError($"[Reports] Row templates not found in Resources/Reports ({PerfRowResource}, {AttemptRowResource}).");
                root.style.display = DisplayStyle.None;
                return;
            }
            root.style.display = DisplayStyle.Flex;

            m_root = root;
            m_dashboard = m_dashboardConfig != null ? m_dashboardConfig : Resources.Load<DashboardConfig>(DashboardConfig.ResourceName);
            if (m_dashboard == null) m_dashboard = DashboardConfig.CreateDefault();
            m_report = m_reportConfig != null ? m_reportConfig : Resources.Load<ReportConfig>(ReportConfig.ResourceName);
            if (m_report == null) m_report = ReportConfig.CreateDefault();

            var user = session.CurrentUser;
            string userName = m_dashboard.userName;
            if (m_dashboard.useSignedInUserName && user != null && !string.IsNullOrWhiteSpace(user.FullName))
                userName = user.FullName;

            m_lockedTrainee = user != null && user.Role != UserRole.Admin ? user.FullName : null;

            m_chart = root.Q<LineChart>("performance-chart");
            m_modulePerformance = root.Q("module-performance");
            m_attemptRows = root.Q("attempt-rows");
            m_attemptsEmpty = root.Q<Label>("attempts-empty");
            m_toast = root.Q<Label>("report-toast");
            m_kpiScore = root.Q<Label>("kpi-score");
            m_kpiTime = root.Q<Label>("kpi-time");
            m_kpiCompleted = root.Q<Label>("kpi-completed");
            m_kpiSafety = root.Q<Label>("kpi-safety");
            m_dateField = root.Q<DropdownField>("filter-date");
            m_moduleField = root.Q<DropdownField>("filter-module");
            m_traineeField = root.Q<DropdownField>("filter-trainee");

            m_chrome = new ScreenChrome(root, root.Q("reports-screen") ?? root, "reports-page--stacked", StackedWidth);
            m_chrome.OnNavigationRequested += RequestNavigation;
            m_chrome.OnLogoutRequested += RaiseLogout;
            m_chrome.OnSettingsRequested += RaiseSettings;
            m_chrome.OnNotificationsRequested += RaiseNotifications;
            m_chrome.OnProfileRequested += RaiseProfile;
            m_chrome.Bind(ScreenName, userName, m_dashboard.notificationCount);

            BindFilters();
            AttachPopupStyle();
            Hook(root.Q<Button>("export-btn"), ExportPdf);
            Hook(root.Q<Button>("print-btn"), PrintReport);

            m_isBound = true;
            Refresh();
        }

        public void Unbind()
        {
            if (!m_isBound) return;

            foreach (var hook in m_hooks) hook.button.clicked -= hook.handler;
            m_hooks.Clear();

            m_dateField.UnregisterValueChangedCallback(OnFilterChanged);
            m_moduleField.UnregisterValueChangedCallback(OnFilterChanged);
            m_traineeField.UnregisterValueChangedCallback(OnFilterChanged);

            m_chrome.OnNavigationRequested -= RequestNavigation;
            m_chrome.OnLogoutRequested -= RaiseLogout;
            m_chrome.OnSettingsRequested -= RaiseSettings;
            m_chrome.OnNotificationsRequested -= RaiseNotifications;
            m_chrome.OnProfileRequested -= RaiseProfile;
            m_chrome.Unbind();
            m_chrome = null;

            m_toastTimer?.Pause();
            m_toastTimer = null;
            m_toast.style.display = DisplayStyle.None;
            ClearRows();
            DetachPopupStyle();

            m_root = null;
            m_snapshot = null;
            m_isBound = false;
        }

        // Dropdown menus are added to the panel root, where the screen's own stylesheets don't reach.
        private void AttachPopupStyle()
        {
            m_popupStyle = Resources.Load<StyleSheet>(PopupStyleResource);
            m_popupHost = m_root.panel?.visualTree;
            if (m_popupStyle != null && m_popupHost != null && !m_popupHost.styleSheets.Contains(m_popupStyle))
                m_popupHost.styleSheets.Add(m_popupStyle);
        }

        private void DetachPopupStyle()
        {
            if (m_popupStyle != null && m_popupHost != null && m_popupHost.styleSheets.Contains(m_popupStyle))
                m_popupHost.styleSheets.Remove(m_popupStyle);
            m_popupHost = null;
        }

        private void Hook(Button button, Action handler)
        {
            if (button == null) return;
            button.clicked += handler;
            m_hooks.Add((button, handler));
        }

        private void BindFilters()
        {
            m_dateRanges = ReportBuilder.GetDateRanges(m_report);
            m_dateField.choices = m_dateRanges.ConvertAll(d => d.Label);
            m_dateField.SetValueWithoutNotify(m_dateRanges[0].Label);

            m_moduleChoices = new List<TrainingModuleData>();
            var moduleLabels = new List<string> { AllModules };
            foreach (var module in m_dashboard.modules)
            {
                if (module == null) continue;
                m_moduleChoices.Add(module);
                moduleLabels.Add(module.title);
            }
            m_moduleField.choices = moduleLabels;
            m_moduleField.SetValueWithoutNotify(AllModules);

            var traineeLabels = new List<string>();
            if (m_lockedTrainee != null)
            {
                traineeLabels.Add(m_lockedTrainee);
            }
            else
            {
                traineeLabels.Add(AllTrainees);
                traineeLabels.AddRange(ReportBuilder.GetTrainees(m_report));
            }
            m_traineeField.choices = traineeLabels;
            m_traineeField.SetValueWithoutNotify(traineeLabels[0]);
            m_traineeField.SetEnabled(m_lockedTrainee == null);

            m_dateField.RegisterValueChangedCallback(OnFilterChanged);
            m_moduleField.RegisterValueChangedCallback(OnFilterChanged);
            m_traineeField.RegisterValueChangedCallback(OnFilterChanged);
        }

        // ------------------------------------------------------------------ data

        private void OnFilterChanged(ChangeEvent<string> evt) => Refresh();

        private ReportFilter CurrentFilter()
        {
            var filter = new ReportFilter();

            int dateIndex = Mathf.Max(0, m_dateField.index);
            filter.From = m_dateRanges[dateIndex].From;
            filter.To = m_dateRanges[dateIndex].To;

            int moduleIndex = m_moduleField.index;
            if (moduleIndex > 0 && moduleIndex <= m_moduleChoices.Count)
                filter.ModuleId = m_moduleChoices[moduleIndex - 1].id;

            if (m_lockedTrainee != null) filter.Trainee = m_lockedTrainee;
            else if (m_traineeField.index > 0) filter.Trainee = m_traineeField.value;

            return filter;
        }

        private void Refresh()
        {
            m_snapshot = ReportBuilder.Build(m_report, m_dashboard, CurrentFilter());
            var s = m_snapshot;

            m_kpiScore.text = s.AverageScore.HasValue ? s.AverageScore + "%" : "--";
            m_kpiTime.text = s.Attempts.Count == 0 ? "--" : ReportBuilder.FormatDuration(s.TotalMinutes);
            m_kpiCompleted.text = s.ModulesCompleted + "/" + s.ModulesTotal;
            m_kpiSafety.text = s.SafetyPercent.HasValue ? s.SafetyPercent + "%" : "--";

            m_chart.SetData(s.Sessions);

            ClearRows();
            foreach (var module in s.Modules) AddPerformanceRow(module);
            foreach (var attempt in s.Attempts) AddAttemptRow(attempt);
            m_attemptsEmpty.style.display = s.Attempts.Count == 0 ? DisplayStyle.Flex : DisplayStyle.None;
        }

        private void ClearRows()
        {
            foreach (var row in m_dynamicRows) row.RemoveFromHierarchy();
            m_dynamicRows.Clear();
        }

        private static string IconClassFor(int moduleIndex) =>
            moduleIndex >= 0 && moduleIndex < ModuleIconClasses.Length ? ModuleIconClasses[moduleIndex] : "icon--modules";

        private void AddPerformanceRow(ModulePerformance performance)
        {
            var row = m_perfRowTemplate.Instantiate().Q("perf-row");
            string iconClass = IconClassFor(performance.ModuleIndex);
            row.Q("perf-icon").AddToClassList(iconClass);
            row.EnableInClassList("rep-perf--helmet", iconClass == "rep-icon--helmet");
            row.EnableInClassList("rep-perf--mid", performance.ScorePercent > 0 && performance.ScorePercent < 75);
            row.Q<Label>("perf-name").text = performance.Module.title;
            row.Q("perf-fill").style.width = Length.Percent(performance.ScorePercent);
            row.Q<Label>("perf-value").text = performance.ScorePercent + "%";

            m_modulePerformance.Add(row);
            m_dynamicRows.Add(row);
        }

        private void AddAttemptRow(AttemptRow attempt)
        {
            var row = m_attemptRowTemplate.Instantiate().Q("attempt-row");
            string iconClass = IconClassFor(attempt.ModuleIndex);
            row.Q("attempt-icon").AddToClassList(iconClass);
            row.EnableInClassList("rep-row--helmet", iconClass == "rep-icon--helmet");
            row.Q<Label>("attempt-module").text = attempt.ModuleTitle;
            row.Q<Label>("attempt-date").text = attempt.Time.ToString("MMM d, yyyy   h:mm tt", CultureInfo.InvariantCulture);
            row.Q<Label>("attempt-score").text = attempt.ScorePercent + "%";
            row.Q<Label>("attempt-duration").text = attempt.DurationMinutes + " min";
            row.Q("attempt-result").EnableInClassList("rep-result--failed", !attempt.Passed);
            row.Q("attempt-result-icon").AddToClassList(attempt.Passed ? "icon--check" : "icon--lock");
            row.Q<Label>("attempt-result-text").text = attempt.Passed ? "Passed" : "Failed";

            m_attemptRows.Add(row);
            m_dynamicRows.Add(row);
        }

        // ------------------------------------------------------------------ actions

        private bool TryWritePdf(out string path)
        {
            path = null;
            if (m_snapshot == null) return false;

            try
            {
                string folder = Path.Combine(Application.persistentDataPath, "Reports");
                path = Path.Combine(folder, "VR-Training-Report-" + DateTime.Now.ToString("yyyyMMdd-HHmmss", CultureInfo.InvariantCulture) + ".pdf");
                var lines = new List<string>
                {
                    "Date range: " + m_dateField.value,
                    "Module: " + m_moduleField.value + "     Trainee: " + m_traineeField.value
                };
                ReportPdfWriter.Write(path, m_snapshot, "VR Training - Training Report", lines);
                return true;
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
            {
                Debug.LogError("[Reports] Could not write the PDF: " + ex.Message);
                ShowToast("Could not save the PDF: " + ex.Message, true);
                path = null;
                return false;
            }
        }

        private void ExportPdf()
        {
            if (!TryWritePdf(out string path)) return;
            Debug.Log("[Reports] Exported " + path);
            ShowToast("PDF saved to " + path, false);
        }

        private void PrintReport()
        {
            if (!TryWritePdf(out string path)) return;

            // Unity has no printing API. On Windows the PDF is sent to the default printer through the shell's
            // "print" verb; elsewhere (or if no PDF handler supports it) it opens in the system viewer to print from.
#if UNITY_EDITOR_WIN || UNITY_STANDALONE_WIN
            try
            {
                Process.Start(new ProcessStartInfo(path) { Verb = "print", UseShellExecute = true, CreateNoWindow = true });
                ShowToast("Sent to the default printer: " + path, false);
                return;
            }
            catch (Exception ex) when (ex is System.ComponentModel.Win32Exception || ex is InvalidOperationException)
            {
                Debug.LogWarning("[Reports] Shell print failed (" + ex.Message + "); opening the PDF instead.");
            }
#endif
            Application.OpenURL("file:///" + path.Replace('\\', '/'));
            ShowToast("Opened the PDF to print: " + path, false);
        }

        private void ShowToast(string message, bool isError)
        {
            m_toast.text = message;
            m_toast.EnableInClassList("rep-toast--error", isError);
            m_toast.style.display = DisplayStyle.Flex;
            m_toastTimer?.Pause();
            m_toastTimer = m_toast.schedule.Execute(() => m_toast.style.display = DisplayStyle.None);
            m_toastTimer.ExecuteLater(ToastMillis);
        }

        // ------------------------------------------------------------------ chrome events

        private void RequestNavigation(string id)
        {
            if (id == ScreenName) return;
            Debug.Log($"[Reports] Navigation requested: {id}.");
            OnNavigationRequested?.Invoke(id);
        }

        private void RaiseLogout() => OnLogoutRequested?.Invoke();
        private void RaiseSettings() => OnSettingsRequested?.Invoke();
        private void RaiseNotifications() => OnNotificationsRequested?.Invoke();
        private void RaiseProfile() => OnProfileRequested?.Invoke();
    }
}
