using System;
using System.Collections.Generic;
using UnityEngine;

namespace CompanyCore.UI
{
    [DisallowMultipleComponent]
    public sealed class UIService : MonoBehaviour,
        ICoreService,
        IUIService
    {
        [Header("Configuration")]
        [SerializeField]
        private UISettings settings;

        private Dictionary<string, IUIScreen> registeredScreens;

        private List<IUIScreen> visibleScreens;

        private Stack<string> navigationStack;

        private List<Action<string, bool>> visibilityListeners;

        private bool isInitialized;

        public void Initialize(CoreManager core)
        {
            if (isInitialized)
                return;

            if (core == null)
                throw new ArgumentNullException(nameof(core));

            registeredScreens = new Dictionary<string, IUIScreen>();
            visibleScreens = new List<IUIScreen>();
            navigationStack = new Stack<string>();
            visibilityListeners = new List<Action<string, bool>>();

            if (settings == null)
            {
                settings = Resources.Load<UISettings>("UISettings");

                if (settings == null)
                {
                    Debug.LogWarning(
                        "[UIService] UISettings not found. Using defaults.");
                }
            }

            isInitialized = true;

            Debug.Log("[UIService] Initialized successfully.");
        }

        public void RegisterScreen(IUIScreen screen)
        {
            if (screen == null)
            {
                Debug.LogError("[UIService] Cannot register null screen.");
                return;
            }

            if (registeredScreens.ContainsKey(screen.ScreenId))
            {
                Debug.LogWarning(
                    $"[UIService] Screen already registered: {screen.ScreenId}");
                return;
            }

            registeredScreens[screen.ScreenId] = screen;

            Debug.Log($"[UIService] Screen registered: {screen.ScreenId}");
        }

        public void UnregisterScreen(string screenId)
        {
            if (string.IsNullOrEmpty(screenId))
                return;

            if (registeredScreens.Remove(screenId))
            {
                visibleScreens.RemoveAll(s => s.ScreenId == screenId);
                Debug.Log($"[UIService] Screen unregistered: {screenId}");
            }
        }

        public IUIScreen ShowScreen(string screenId)
        {
            if (string.IsNullOrEmpty(screenId))
                return null;

            if (!registeredScreens.TryGetValue(screenId, out IUIScreen screen))
            {
                Debug.LogError($"[UIService] Screen not found: {screenId}");
                return null;
            }

            screen.Show();

            if (!visibleScreens.Contains(screen))
            {
                visibleScreens.Add(screen);
            }

            if (settings != null && settings.EnableBackNavigation)
            {
                navigationStack.Push(screenId);
            }

            NotifyScreenVisibilityChanged(screenId, true);

            Debug.Log($"[UIService] Screen shown: {screenId}");

            return screen;
        }

        public void HideScreen(string screenId)
        {
            if (string.IsNullOrEmpty(screenId))
                return;

            if (!registeredScreens.TryGetValue(screenId, out IUIScreen screen))
                return;

            screen.Hide();

            visibleScreens.Remove(screen);

            NotifyScreenVisibilityChanged(screenId, false);

            Debug.Log($"[UIService] Screen hidden: {screenId}");
        }

        public void CloseScreen(string screenId)
        {
            if (string.IsNullOrEmpty(screenId))
                return;

            if (!registeredScreens.TryGetValue(screenId, out IUIScreen screen))
                return;

            screen.Close();

            visibleScreens.Remove(screen);

            NotifyScreenVisibilityChanged(screenId, false);

            Debug.Log($"[UIService] Screen closed: {screenId}");
        }

        public void CloseAllScreens()
        {
            List<IUIScreen> screensToClose = new(visibleScreens);

            foreach (IUIScreen screen in screensToClose)
            {
                CloseScreen(screen.ScreenId);
            }
        }

        public IUIScreen GetScreen(string screenId)
        {
            if (string.IsNullOrEmpty(screenId))
                return null;

            registeredScreens.TryGetValue(screenId, out IUIScreen screen);
            return screen;
        }

        public bool IsScreenVisible(string screenId)
        {
            if (string.IsNullOrEmpty(screenId))
                return false;

            if (!registeredScreens.TryGetValue(screenId, out IUIScreen screen))
                return false;

            return screen.IsVisible;
        }

        public void GoBack()
        {
            if (navigationStack.Count == 0)
                return;

            navigationStack.Pop();

            if (navigationStack.Count > 0)
            {
                string previousScreenId = navigationStack.Peek();
                ShowScreen(previousScreenId);
            }
        }

        public List<IUIScreen> GetVisibleScreens()
            => new List<IUIScreen>(visibleScreens);

        public void RegisterScreenVisibilityListener(Action<string, bool> listener)
        {
            if (listener != null && !visibilityListeners.Contains(listener))
            {
                visibilityListeners.Add(listener);
            }
        }

        public void UnregisterScreenVisibilityListener(Action<string, bool> listener)
        {
            if (listener != null)
            {
                visibilityListeners.Remove(listener);
            }
        }

        private void NotifyScreenVisibilityChanged(string screenId, bool isVisible)
        {
            foreach (Action<string, bool> listener in visibilityListeners)
            {
                try
                {
                    listener?.Invoke(screenId, isVisible);
                }
                catch (Exception exception)
                {
                    Debug.LogException(exception);
                }
            }
        }

        public void Shutdown()
        {
            if (!isInitialized)
                return;

            CloseAllScreens();

            registeredScreens.Clear();
            visibleScreens.Clear();
            navigationStack.Clear();
            visibilityListeners.Clear();

            isInitialized = false;

            Debug.Log("[UIService] Shutdown completed.");
        }

        private void OnDestroy()
        {
            Shutdown();
        }
    }
}
