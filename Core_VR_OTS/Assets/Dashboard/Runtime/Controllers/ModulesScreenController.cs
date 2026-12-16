using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;
using VRCore.Authentication;
using VRCore.UI.Navigation;

namespace VRCore.Dashboard
{
    /// <summary>
    /// Drives ModulesScreen.uxml: a searchable, filterable grid of training modules read from
    /// <see cref="DashboardConfig"/>. Registered with ScreenNavigator as "Modules"; navigation and module launch
    /// are raised as events so the code that owns the real screens decides what happens next.
    /// </summary>
    public sealed class ModulesScreenController : MonoBehaviour, IScreenController
    {
        public const string ScreenName = "Modules";
        private const string ScreenResource = "Modules/ModulesScreen";
        private const string CardResource = "Modules/ModuleListCard";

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
        private const string ActiveFilterClass = "mod-filter--active";
        private const float CompactWidth = 1100f;
        private const float StackedWidth = 1500f;

        // ---- integration points (subscribe from the code that owns the real screens) ----
        public event Action<string> OnNavigationRequested;        // "Home", "Reports", "Certificates", "Help"
        public event Action OnLogoutRequested;
        public event Action<TrainingModuleData> OnModuleLaunchRequested;
        public event Action OnSettingsRequested;
        public event Action OnNotificationsRequested;
        public event Action OnProfileRequested;

        [Tooltip("Optional. Leave empty to use Resources/DashboardConfig, then built-in defaults.")]
        [SerializeField] private DashboardConfig m_config;
        [Tooltip("Optional. Leave empty to load Resources/Modules/ModuleListCard.")]
        [SerializeField] private VisualTreeAsset m_cardTemplate;

        private readonly List<(Button button, Action handler)> m_hooks = new List<(Button, Action)>();
        private readonly List<(Button button, ModuleFilter filter)> m_filterButtons = new List<(Button, ModuleFilter)>();
        private readonly List<ModuleListCardView> m_cards = new List<ModuleListCardView>();
        private readonly Dictionary<string, Button> m_navButtons = new Dictionary<string, Button>();
        private VisualElement m_root;
        private VisualElement m_screen;
        private VisualElement m_grid;
        private Label m_emptyState;
        private TextField m_search;
        private ModuleFilter m_filter = ModuleFilter.All;
        private bool m_isBound;

        public string GetScreenName() => ScreenName;

        public static VisualTreeAsset LoadScreenAsset() => Resources.Load<VisualTreeAsset>(ScreenResource);

        // ------------------------------------------------------------------ binding

        public void Bind(VisualElement root)
        {
            if (m_isBound) return;

            // Defense in depth: never render training content without an authenticated session.
            if (!AuthenticationManager.Instance.Session.IsAuthenticated)
            {
                Debug.LogWarning("[Modules] Blocked: no authenticated session.");
                root.style.display = DisplayStyle.None;
                return;
            }
            root.style.display = DisplayStyle.Flex;

            m_root = root;
            m_screen = root.Q("modules-screen") ?? root;
            m_grid = root.Q("module-grid");
            m_emptyState = root.Q<Label>("module-empty");
            m_search = root.Q<TextField>("module-search");

            var config = m_config != null ? m_config : Resources.Load<DashboardConfig>(DashboardConfig.ResourceName);
            if (config == null) config = DashboardConfig.CreateDefault();

            BindNavigation();
            BindHeader(config);
            BindFilters();
            BuildCards(config);

            m_search.RegisterValueChangedCallback(OnSearchChanged);
            root.RegisterCallback<GeometryChangedEvent>(OnGeometryChanged);

            m_filter = ModuleFilter.All;
            ApplyFilters();
            SelectNav(ScreenName);
            m_isBound = true;
        }

        public void Unbind()
        {
            if (!m_isBound) return;

            foreach (var hook in m_hooks)
                hook.button.clicked -= hook.handler;
            m_hooks.Clear();
            m_filterButtons.Clear();
            m_navButtons.Clear();

            foreach (var card in m_cards)
            {
                card.Dispose();
                card.Root.RemoveFromHierarchy();
            }
            m_cards.Clear();

            m_search.UnregisterValueChangedCallback(OnSearchChanged);
            m_search.SetValueWithoutNotify(string.Empty);
            m_root.UnregisterCallback<GeometryChangedEvent>(OnGeometryChanged);

            m_root = null;
            m_screen = null;
            m_isBound = false;
        }

        private void Hook(Button button, Action handler)
        {
            if (button == null) return;
            button.clicked += handler;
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
                else if (id == ScreenName) Hook(button, () => SelectNav(ScreenName));
                else Hook(button, () => RequestNavigation(id));
            }
        }

        private void BindHeader(DashboardConfig config)
        {
            Hook(m_root.Q<Button>("settings-btn"), () => OnSettingsRequested?.Invoke());
            Hook(m_root.Q<Button>("notification-btn"), () => OnNotificationsRequested?.Invoke());
            Hook(m_root.Q<Button>("profile-btn"), () => OnProfileRequested?.Invoke());

            string userName = config.userName;
            if (config.useSignedInUserName)
            {
                var user = AuthenticationManager.Instance.Session.CurrentUser;
                if (user != null && !string.IsNullOrWhiteSpace(user.FullName)) userName = user.FullName;
            }
            m_root.Q<Label>("profile-name").text = string.IsNullOrWhiteSpace(userName) ? "User" : userName;

            var badge = m_root.Q<Label>("notification-badge");
            badge.text = config.notificationCount > 99 ? "99+" : config.notificationCount.ToString();
            badge.style.display = config.notificationCount > 0 ? DisplayStyle.Flex : DisplayStyle.None;
        }

        private void BindFilters()
        {
            RegisterFilter("filter-all", ModuleFilter.All);
            RegisterFilter("filter-in-progress", ModuleFilter.InProgress);
            RegisterFilter("filter-completed", ModuleFilter.Completed);
            RegisterFilter("filter-locked", ModuleFilter.Locked);
        }

        private void RegisterFilter(string elementName, ModuleFilter filter)
        {
            var button = m_root.Q<Button>(elementName);
            if (button == null) return;

            m_filterButtons.Add((button, filter));
            Hook(button, () => { m_filter = filter; ApplyFilters(); });
        }

        private void BuildCards(DashboardConfig config)
        {
            var template = m_cardTemplate != null ? m_cardTemplate : Resources.Load<VisualTreeAsset>(CardResource);
            if (template == null)
            {
                Debug.LogError($"[Modules] Card template not found in Resources/{CardResource}.");
                return;
            }

            foreach (var module in config.modules)
            {
                if (module == null) continue;
                var card = new ModuleListCardView(template, module, HandleModuleAction);
                m_cards.Add(card);
                m_grid.Add(card.Root);
            }
        }

        // ------------------------------------------------------------------ behaviour

        public void SelectNav(string id)
        {
            foreach (var pair in m_navButtons)
                pair.Value.EnableInClassList(SelectedNavClass, pair.Key == id);
        }

        private void RequestNavigation(string id)
        {
            Debug.Log($"[Modules] Navigation requested: {id}.");
            OnNavigationRequested?.Invoke(id);
        }

        private void HandleModuleAction(TrainingModuleData module)
        {
            Debug.Log($"[Modules] Module launch requested: {module.title}.");
            OnModuleLaunchRequested?.Invoke(module);
        }

        private void OnSearchChanged(ChangeEvent<string> evt) => ApplyFilters();

        private void ApplyFilters()
        {
            foreach (var (button, filter) in m_filterButtons)
                button.EnableInClassList(ActiveFilterClass, filter == m_filter);

            int visible = 0;
            foreach (var card in m_cards)
            {
                bool show = card.Matches(m_search.value, m_filter);
                card.SetVisible(show);
                if (show) visible++;
            }

            m_emptyState.style.display = visible == 0 ? DisplayStyle.Flex : DisplayStyle.None;
        }

        private void OnGeometryChanged(GeometryChangedEvent evt)
        {
            float width = evt.newRect.width;
            m_screen?.EnableInClassList("dashboard--compact", width < CompactWidth);
            m_screen?.EnableInClassList("modules-page--stacked", width < StackedWidth);
        }
    }
}
