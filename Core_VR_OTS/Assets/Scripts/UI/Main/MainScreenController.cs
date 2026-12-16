using UnityEngine;
using UnityEngine.UIElements;
using VRCore.Authentication;
using VRCore.UI.Navigation;
using System;
using System.Collections.Generic;

namespace VRCore.UI
{
    public class MainScreenController : MonoBehaviour, IScreenController
    {
        private static readonly (string Name, string Section)[] NavItems =
        {
            ("nav-btn-overview", "Overview"),
            ("nav-btn-modules", "Training Modules"),
            ("nav-btn-progress", "Progress"),
            ("nav-btn-reports", "Reports"),
            ("nav-btn-settings", "Settings"),
        };

        private VisualElement m_screenRoot;
        private Button m_logoutBtn;
        private Label m_userInfo;
        private Label m_panelTitle;
        private readonly Dictionary<Button, EventCallback<ClickEvent>> m_navHandlers = new Dictionary<Button, EventCallback<ClickEvent>>();
        private bool m_isBound;

        public event Action OnLogoutRequested;
        public event Action<string> OnNavigationRequested;

        public void Bind(VisualElement screenRoot)
        {
            if (m_isBound) return;

            m_screenRoot = screenRoot;

            m_logoutBtn = screenRoot.Q<Button>("logout-btn");
            m_userInfo = screenRoot.Q<Label>("user-info");
            m_panelTitle = screenRoot.Q<Label>("panel-title");

            if (m_logoutBtn == null)
            {
                Debug.LogError("[MainScreenController] Required UI elements not found!");
                return;
            }

            if (m_userInfo != null)
            {
                var user = AuthenticationManager.Instance.Session.CurrentUser;
                m_userInfo.text = user != null
                    ? $"Welcome, {(string.IsNullOrWhiteSpace(user.FullName) ? user.Username : user.FullName)}"
                    : "Welcome";
            }

            m_logoutBtn.RegisterCallback<ClickEvent>(OnLogoutClicked);

            foreach (var item in NavItems)
            {
                var button = screenRoot.Q<Button>(item.Name);
                if (button == null) continue;
                string section = item.Section;
                EventCallback<ClickEvent> handler = _ => OnNavButtonClicked(section);
                m_navHandlers[button] = handler;
                button.RegisterCallback(handler);
            }

            m_isBound = true;
        }

        public void Unbind()
        {
            if (!m_isBound) return;

            m_logoutBtn?.UnregisterCallback<ClickEvent>(OnLogoutClicked);

            foreach (var pair in m_navHandlers)
                pair.Key.UnregisterCallback(pair.Value);
            m_navHandlers.Clear();

            m_screenRoot = null;
            m_isBound = false;
        }

        public string GetScreenName() => "Main";

        private void OnLogoutClicked(ClickEvent evt)
        {
            OnLogoutRequested?.Invoke();
        }

        private void OnNavButtonClicked(string section)
        {
            // Subscribers (the auth flow) may end the session here; stop if so.
            OnNavigationRequested?.Invoke(section);
            if (!m_isBound) return;

            if (m_panelTitle != null)
                m_panelTitle.text = section;

            UpdateActiveNavButton(section);
        }

        private void UpdateActiveNavButton(string section)
        {
            foreach (var item in NavItems)
            {
                var button = m_screenRoot?.Q<Button>(item.Name);
                button?.EnableInClassList("main-screen__nav-btn--active", item.Section == section);
            }
        }
    }
}
