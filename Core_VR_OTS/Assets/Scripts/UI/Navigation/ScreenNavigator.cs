using UnityEngine;
using UnityEngine.UIElements;
using System.Collections.Generic;

namespace VRCore.UI.Navigation
{
    public class ScreenNavigator
    {
        private VisualElement m_screenHost;
        private IScreenController m_currentScreen;
        private VisualElement m_currentScreenElement;
        private Dictionary<string, IScreenController> m_screenControllers = new();
        private Dictionary<string, VisualElement> m_screenElements = new();

        public ScreenNavigator(VisualElement screenHost)
        {
            m_screenHost = screenHost;
        }

        public void RegisterScreen(string screenName, IScreenController controller, VisualElement screenElement)
        {
            if (m_screenControllers.ContainsKey(screenName))
            {
                Debug.LogWarning($"[ScreenNavigator] Screen '{screenName}' already registered.");
                return;
            }

            m_screenControllers[screenName] = controller;
            m_screenElements[screenName] = screenElement;
            Debug.Log($"[ScreenNavigator] Registered: {screenName}");
        }

        public void NavigateTo(string screenName)
        {
            if (m_currentScreen?.GetScreenName() == screenName)
            {
                Debug.LogWarning($"[ScreenNavigator] Already on '{screenName}'.");
                return;
            }

            if (!m_screenControllers.ContainsKey(screenName))
            {
                Debug.LogError($"[ScreenNavigator] Screen '{screenName}' not registered!");
                return;
            }

            if (m_currentScreen != null)
            {
                m_currentScreen.Unbind();
                if (m_currentScreenElement != null && m_currentScreenElement.parent == m_screenHost)
                {
                    m_screenHost.Remove(m_currentScreenElement);
                }
            }

            m_currentScreen = m_screenControllers[screenName];
            m_currentScreenElement = m_screenElements[screenName];

            m_screenHost.Add(m_currentScreenElement);
            m_currentScreen.Bind(m_currentScreenElement);

            Debug.Log($"[ScreenNavigator] ✅ Navigated to: {screenName}");
        }

        public string GetCurrentScreenName() => m_currentScreen?.GetScreenName();
    }
}
