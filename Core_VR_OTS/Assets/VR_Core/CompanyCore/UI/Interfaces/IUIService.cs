using System;
using System.Collections.Generic;

namespace CompanyCore.UI
{
    public interface IUIService
    {
        void RegisterScreen(IUIScreen screen);

        void UnregisterScreen(string screenId);

        IUIScreen ShowScreen(string screenId);

        void HideScreen(string screenId);

        void CloseScreen(string screenId);

        void CloseAllScreens();

        IUIScreen GetScreen(string screenId);

        bool IsScreenVisible(string screenId);

        void GoBack();

        List<IUIScreen> GetVisibleScreens();

        void RegisterScreenVisibilityListener(Action<string, bool> listener);

        void UnregisterScreenVisibilityListener(Action<string, bool> listener);
    }
}
