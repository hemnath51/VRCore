using System;
using System.Collections.Generic;
using UnityEngine.UIElements;

namespace VRCore.Dashboard
{
    /// <summary>
    /// Header, sidebar and responsive-width behaviour shared by screens that reuse the Dashboard layout
    /// (NavItem instances named nav-*, header buttons, profile name and notification badge).
    /// </summary>
    public sealed class ScreenChrome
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
        private const string CompactClass = "dashboard--compact";
        private const float CompactWidth = 1100f;

        public event Action<string> OnNavigationRequested;
        public event Action OnLogoutRequested;
        public event Action OnSettingsRequested;
        public event Action OnNotificationsRequested;
        public event Action OnProfileRequested;

        private readonly VisualElement m_root;
        private readonly VisualElement m_screen;
        private readonly List<(Button button, Action handler)> m_hooks = new List<(Button, Action)>();
        private readonly Dictionary<string, Button> m_navButtons = new Dictionary<string, Button>();

        private readonly string m_stackedClass;
        private readonly float m_stackedWidth;

        /// <param name="stackedClass">Optional page-specific class toggled when the host is narrower than <paramref name="stackedWidth"/>.</param>
        public ScreenChrome(VisualElement root, VisualElement screen, string stackedClass = null, float stackedWidth = 0f)
        {
            m_root = root;
            m_screen = screen;
            m_stackedClass = stackedClass;
            m_stackedWidth = stackedWidth;
        }

        public void Bind(string selectedId, string userName, int notificationCount)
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
                else Hook(button, () => OnNavigationRequested?.Invoke(id));
            }

            Hook(m_root.Q<Button>("settings-btn"), () => OnSettingsRequested?.Invoke());
            Hook(m_root.Q<Button>("notification-btn"), () => OnNotificationsRequested?.Invoke());
            Hook(m_root.Q<Button>("profile-btn"), () => OnProfileRequested?.Invoke());

            m_root.Q<Label>("profile-name").text = string.IsNullOrWhiteSpace(userName) ? "User" : userName;
            var badge = m_root.Q<Label>("notification-badge");
            badge.text = notificationCount > 99 ? "99+" : notificationCount.ToString();
            badge.style.display = notificationCount > 0 ? DisplayStyle.Flex : DisplayStyle.None;

            SelectNav(selectedId);
            m_root.RegisterCallback<GeometryChangedEvent>(OnGeometryChanged);
        }

        public void Unbind()
        {
            foreach (var hook in m_hooks) hook.button.clicked -= hook.handler;
            m_hooks.Clear();
            m_navButtons.Clear();
            m_root.UnregisterCallback<GeometryChangedEvent>(OnGeometryChanged);
        }

        public void SelectNav(string id)
        {
            foreach (var pair in m_navButtons)
                pair.Value.EnableInClassList(SelectedNavClass, pair.Key == id);
        }

        private void Hook(Button button, Action handler)
        {
            if (button == null) return;
            button.clicked += handler;
            m_hooks.Add((button, handler));
        }

        private void OnGeometryChanged(GeometryChangedEvent evt)
        {
            m_screen.EnableInClassList(CompactClass, evt.newRect.width < CompactWidth);
            if (!string.IsNullOrEmpty(m_stackedClass))
                m_screen.EnableInClassList(m_stackedClass, evt.newRect.width < m_stackedWidth);
        }
    }
}
