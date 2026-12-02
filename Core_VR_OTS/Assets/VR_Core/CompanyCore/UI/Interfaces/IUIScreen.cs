namespace CompanyCore.UI
{
    public interface IUIScreen
    {
        string ScreenId { get; }

        bool IsVisible { get; }

        void Show();

        void Hide();

        void Close();

        void OnScreenShown();

        void OnScreenHidden();

        void OnScreenClosed();
    }
}
