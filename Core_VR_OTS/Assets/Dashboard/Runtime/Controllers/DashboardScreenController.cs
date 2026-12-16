using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;
using VRCore.Authentication;
using VRCore.UI.Navigation;

namespace VRCore.Dashboard
{
    /// <summary>
    /// Drives DashboardScreen.uxml: fills it from a <see cref="DashboardConfig"/>, handles clicks and raises
    /// events so real screens can be plugged in later. Registered with ScreenNavigator as "Main".
    /// </summary>
    public sealed class DashboardScreenController : MonoBehaviour, IScreenController
    {
        private struct NavDef
        {
            public string Id, Label, IconClass, ElementName;
            public NavDef(string id, string label, string iconClass, string elementName)
            { Id = id; Label = label; IconClass = iconClass; ElementName = elementName; }
        }

        private static readonly NavDef[] NavItems =
        {
            new NavDef("Home", "Home", "icon--home", "nav-home"),
            new NavDef("Modules", "Modules", "icon--modules", "nav-modules"),
            new NavDef("Reports", "Reports", "icon--reports", "nav-reports"),
            new NavDef("Certificates", "Certificates", "icon--certificate", "nav-certificates"),
            new NavDef("Help", "Help", "icon--help", "nav-help"),
            new NavDef("Logout", "Logout", "icon--logout", "nav-logout"),
        };

        private const string SelectedNavClass = "nav-item--selected";
        private const string MenuOpenClass = "menu--open";
        private const float CompactWidth = 1100f;

        // ---- integration points (subscribe from the code that owns the real screens) ----
        public event Action<string> OnNavigationRequested;        // "Home", "Modules", "Reports", "Certificates", "Help"
        public event Action OnLogoutRequested;
        public event Action OnStartTrainingRequested;
        public event Action OnStartNowRequested;                  // certificate promo button
        public event Action<TrainingModuleData> OnModuleRequested;
        public event Action OnSettingsRequested;
        public event Action OnNotificationsRequested;
        public event Action OnProfileRequested;

        [Tooltip("Optional. Leave empty to use Resources/DashboardConfig, then built-in defaults.")]
        [SerializeField] private DashboardConfig m_config;

        private readonly List<(Button button, Action handler)> m_hooks = new List<(Button, Action)>();
        private readonly Dictionary<string, Button> m_navButtons = new Dictionary<string, Button>();
        private readonly TrainingModuleData[] m_moduleData = new TrainingModuleData[4];
        private DashboardConfig m_activeConfig;
        private VisualElement m_root;
        private VisualElement m_dashboard;
        private VisualElement m_profileMenu;
        private Button m_profileButton;
        private Label m_notificationBadge;
        private bool m_isBound;

        public string GetScreenName() => "Main";

        // ------------------------------------------------------------------ binding

        public void Bind(VisualElement root)
        {
            if (m_isBound) return;

            // Defense in depth: never render the dashboard without an authenticated session.
            if (!AuthenticationManager.Instance.Session.IsAuthenticated)
            {
                Debug.LogWarning("[Dashboard] Blocked: no authenticated session.");
                root.style.display = DisplayStyle.None;
                return;
            }
            root.style.display = DisplayStyle.Flex;

            m_root = root;
            m_dashboard = root.Q("dashboard-screen") ?? root;
            m_profileMenu = root.Q("profile-menu");
            m_profileButton = root.Q<Button>("profile-btn");
            m_notificationBadge = root.Q<Label>("notification-badge");

            m_activeConfig = m_config != null ? m_config : Resources.Load<DashboardConfig>(DashboardConfig.ResourceName);
            if (m_activeConfig == null) m_activeConfig = DashboardConfig.CreateDefault();

            BindNavigation();
            BindHeader();
            BindActions();

            root.RegisterCallback<GeometryChangedEvent>(OnGeometryChanged);
            root.RegisterCallback<PointerDownEvent>(OnRootPointerDown, TrickleDown.TrickleDown);
            root.RegisterCallback<KeyDownEvent>(OnRootKeyDown, TrickleDown.TrickleDown);

            Refresh(m_activeConfig);
            SelectNav("Home");
            m_isBound = true;
        }

        public void Unbind()
        {
            if (!m_isBound) return;

            foreach (var hook in m_hooks)
                hook.button.clicked -= hook.handler;
            m_hooks.Clear();
            m_navButtons.Clear();

            m_root.UnregisterCallback<GeometryChangedEvent>(OnGeometryChanged);
            m_root.UnregisterCallback<PointerDownEvent>(OnRootPointerDown, TrickleDown.TrickleDown);
            m_root.UnregisterCallback<KeyDownEvent>(OnRootKeyDown, TrickleDown.TrickleDown);

            CloseProfileMenu();
            m_root = null;
            m_dashboard = null;
            m_isBound = false;
        }

        private void Hook(Button button, Action handler)
        {
            if (button == null) return;
            button.clicked += handler;   // also fires for keyboard Enter/Space on a focused button
            m_hooks.Add((button, handler));
        }

        private void BindNavigation()
        {
            foreach (var def in NavItems)
            {
                var container = m_root.Q(def.ElementName);
                var button = container?.Q<Button>();
                if (button == null) continue;

                container.Q<Label>("nav-label").text = def.Label;
                container.Q("nav-icon").AddToClassList(def.IconClass);
                m_navButtons[def.Id] = button;

                string id = def.Id;
                if (id == "Logout") Hook(button, () => OnLogoutRequested?.Invoke());
                else Hook(button, () => HandleNavigation(id));
            }
        }

        private void BindHeader()
        {
            Hook(m_root.Q<Button>("settings-btn"), () => { Debug.Log("[Dashboard] Settings requested (placeholder)."); OnSettingsRequested?.Invoke(); });
            Hook(m_root.Q<Button>("notification-btn"), () => { Debug.Log("[Dashboard] Notifications requested (placeholder)."); OnNotificationsRequested?.Invoke(); });
            Hook(m_profileButton, ToggleProfileMenu);
            Hook(m_root.Q<Button>("menu-profile"), () => { CloseProfileMenu(); Debug.Log("[Dashboard] Profile requested (placeholder)."); OnProfileRequested?.Invoke(); });
            Hook(m_root.Q<Button>("menu-settings"), () => { CloseProfileMenu(); OnSettingsRequested?.Invoke(); });
            Hook(m_root.Q<Button>("menu-logout"), () => { CloseProfileMenu(); OnLogoutRequested?.Invoke(); });
        }

        private void BindActions()
        {
            Hook(m_root.Q<Button>("start-training-btn"), () => { Debug.Log("[Dashboard] Start Training requested (placeholder)."); OnStartTrainingRequested?.Invoke(); });
            Hook(m_root.Q<Button>("start-now-btn"), () => { Debug.Log("[Dashboard] Start Now requested (placeholder)."); OnStartNowRequested?.Invoke(); });

            for (int i = 0; i < m_moduleData.Length; i++)
            {
                int index = i;
                Hook(m_root.Q("module-card-" + (i + 1))?.Q<Button>("module-button"), () => HandleModuleClicked(index));
            }
        }

        private void HandleNavigation(string id)
        {
            SelectNav(id);
            Debug.Log($"[Dashboard] Navigation requested: {id} (placeholder).");
            OnNavigationRequested?.Invoke(id);
        }

        // ------------------------------------------------------------------ public update API

        public void SelectNav(string id)
        {
            foreach (var pair in m_navButtons)
                pair.Value.EnableInClassList(SelectedNavClass, pair.Key == id);
        }

        public void SetNotificationCount(int count)
        {
            if (m_notificationBadge == null) return;
            m_notificationBadge.text = count > 99 ? "99+" : count.ToString();
            m_notificationBadge.style.display = count > 0 ? DisplayStyle.Flex : DisplayStyle.None;
        }

        public void SetUserName(string name)
        {
            var label = m_root?.Q<Label>("profile-name");
            if (label != null) label.text = string.IsNullOrWhiteSpace(name) ? "User" : name;
        }

        public void SetCompetency(int percent)
        {
            percent = Mathf.Clamp(percent, 0, 100);
            m_root.Q<Label>("competency-value").text = percent + "%";
            m_root.Q("competency-fill").style.width = Length.Percent(percent);
        }

        public void SetOverallProgress(int percent, int completedModules, int totalModules, int score, int maxScore)
        {
            percent = Mathf.Clamp(percent, 0, 100);
            m_root.Q<ProgressRing>("overall-ring").Value = percent / 100f;
            m_root.Q<Label>("overall-percent").text = percent + "%";
            m_root.Q<Label>("completed-value").text = $"{completedModules} / {totalModules} Modules";
            m_root.Q<Label>("score-value").text = $"{score} / {maxScore}";
        }

        public void SetSteps(IReadOnlyList<TrainingStepData> steps)
        {
            for (int i = 0; i < 4; i++)
            {
                var slot = m_root.Q("step-" + (i + 1));
                if (slot == null) continue;

                bool has = steps != null && i < steps.Count;
                slot.style.display = has ? DisplayStyle.Flex : DisplayStyle.None;
                var connector = m_root.Q("connector-" + i);
                if (connector != null) connector.style.display = has ? DisplayStyle.Flex : DisplayStyle.None;
                if (!has) continue;

                var data = steps[i];
                var step = slot.Q(className: "step");
                step.EnableInClassList("step--completed", data.state == StepState.Completed);
                step.EnableInClassList("step--active", data.state == StepState.Active);
                step.EnableInClassList("step--upcoming", data.state == StepState.Upcoming);

                slot.Q<Label>("step-number").text = (i + 1).ToString();
                slot.Q<Label>("step-title").text = data.title;
                slot.Q<Label>("step-state").text =
                    data.state == StepState.Completed ? "Completed" :
                    data.state == StepState.Active ? "In progress" : "Upcoming";

                // The connector before step i is "done" once the previous step is completed.
                var before = m_root.Q("connector-" + i);
                if (before != null)
                    before.EnableInClassList("connector--done", steps[i - 1].state == StepState.Completed);
            }
        }

        public void SetModules(IReadOnlyList<TrainingModuleData> modules)
        {
            for (int i = 0; i < 4; i++)
            {
                var slot = m_root.Q("module-card-" + (i + 1));
                if (slot == null) continue;

                bool has = modules != null && i < modules.Count;
                slot.style.display = has ? DisplayStyle.Flex : DisplayStyle.None;
                if (has) BindModule(i, slot, modules[i]);
                else m_moduleData[i] = null;
            }
        }

        public void Refresh(DashboardConfig config)
        {
            if (config == null || m_root == null) return;
            m_activeConfig = config;

            string userName = config.userName;
            if (config.useSignedInUserName)
            {
                var session = AuthenticationManager.Instance.Session.CurrentUser;
                if (session != null && !string.IsNullOrWhiteSpace(session.FullName)) userName = session.FullName;
            }
            SetUserName(userName);
            SetNotificationCount(config.notificationCount);

            m_root.Q<Label>("training-area").text = config.trainingArea;
            m_root.Q<Label>("assessment-badge").text = config.assessmentBadge;
            SetCompetency(config.competencyPercent);
            SetSteps(config.steps);

            SetOverallProgress(config.overallCompletionPercent, config.completedModules, config.totalModules, config.score, config.maxScore);
            SetModules(config.modules);
        }

        // ------------------------------------------------------------------ modules

        private void BindModule(int index, VisualElement slot, TrainingModuleData data)
        {
            m_moduleData[index] = data;
            slot.Q<Label>("module-number").text = "Module " + data.number;
            slot.Q<Label>("module-title").text = data.title;

            slot.Q<Label>("module-description").text = data.description ?? string.Empty;
            slot.Q<Label>("module-duration").text = data.durationMinutes > 0 ? $"{data.durationMinutes} min" : string.Empty;
            for (int o = 0; o < 2; o++)
            {
                var objective = slot.Q<Label>("module-objective-" + (o + 1));
                bool has = data.objectives != null && o < data.objectives.Count && !string.IsNullOrWhiteSpace(data.objectives[o]);
                objective.text = has ? "• " + data.objectives[o] : string.Empty;
                objective.style.display = has ? DisplayStyle.Flex : DisplayStyle.None;
            }

            var image = slot.Q("module-image");
            var placeholder = slot.Q("module-placeholder");
            if (data.image != null)
            {
                image.style.backgroundImage = new StyleBackground(data.image);
                placeholder.style.display = DisplayStyle.None;
            }
            else
            {
                image.style.backgroundImage = StyleKeyword.Null;
                placeholder.style.display = DisplayStyle.Flex;
            }

            var button = slot.Q<Button>("module-button");
            var icon = slot.Q("module-btn-icon");
            var label = slot.Q<Label>("module-btn-label");

            button.EnableInClassList("module-btn--completed", data.status == ModuleStatus.Completed);
            button.EnableInClassList("module-btn--start", data.status == ModuleStatus.Available || data.status == ModuleStatus.InProgress);
            button.EnableInClassList("module-btn--locked", data.status == ModuleStatus.Locked);
            icon.EnableInClassList("icon--check", data.status == ModuleStatus.Completed);
            icon.EnableInClassList("icon--lock", data.status == ModuleStatus.Locked);
            label.text = data.status == ModuleStatus.Completed ? "Completed" :
                         data.status == ModuleStatus.InProgress ? "Continue" :
                         data.status == ModuleStatus.Available ? "Start" : "Locked";

        }

        private void HandleModuleClicked(int index)
        {
            var data = m_moduleData[index];
            if (data == null || data.status == ModuleStatus.Locked) return;
            Debug.Log($"[Dashboard] Module requested: {data.title} (placeholder).");
            OnModuleRequested?.Invoke(data);
        }

        // ------------------------------------------------------------------ profile menu, layout

        private void ToggleProfileMenu()
        {
            if (m_profileMenu == null) return;
            m_profileMenu.ToggleInClassList(MenuOpenClass);
        }

        private void CloseProfileMenu() => m_profileMenu?.RemoveFromClassList(MenuOpenClass);

        private void OnRootPointerDown(PointerDownEvent evt)
        {
            if (m_profileMenu == null || !m_profileMenu.ClassListContains(MenuOpenClass)) return;
            var target = evt.target as VisualElement;
            if (target != null && (m_profileMenu.Contains(target) || (m_profileButton != null && m_profileButton.Contains(target))))
                return;
            CloseProfileMenu();
        }

        private void OnRootKeyDown(KeyDownEvent evt)
        {
            if (evt.keyCode == KeyCode.Escape) CloseProfileMenu();
        }

        private void OnGeometryChanged(GeometryChangedEvent evt)
        {
            m_dashboard?.EnableInClassList("dashboard--compact", evt.newRect.width < CompactWidth);
        }
    }
}
