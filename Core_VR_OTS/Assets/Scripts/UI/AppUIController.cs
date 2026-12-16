using UnityEngine;
using UnityEngine.UIElements;
using VRCore.UI.Navigation;

namespace VRCore.UI
{
    [DefaultExecutionOrder(-101)]
    public class AppUIController : MonoBehaviour
    {
        private const string SCREEN_HOST = "screen-host";
        private const string LOGIN_SCREEN_NAME = "Login";
        private const string MAIN_SCREEN_NAME = "Main";

        [SerializeField] private UIDocument m_uiDocument;

        private ScreenNavigator m_navigator;
        private LoginScreenController m_loginScreenController;
        private MainScreenController m_mainScreenController;
        private VisualElement m_screenHost;
        private bool m_isInitialized;

        private void OnEnable()
        {
            if (m_isInitialized) return;

            if (m_uiDocument == null)
                m_uiDocument = GetComponent<UIDocument>();

            if (m_uiDocument == null)
            {
                Debug.LogError("[AppUIController] UIDocument not found!");
                return;
            }

            Initialize();
        }

        private void Initialize()
        {
            var root = m_uiDocument.rootVisualElement;
            if (root == null)
            {
                Debug.LogError("[AppUIController] UIDocument root not found!");
                return;
            }

            m_screenHost = root.Q<VisualElement>(SCREEN_HOST);
            if (m_screenHost == null)
            {
                Debug.LogError("[AppUIController] Screen host element not found!");
                return;
            }

            m_navigator = new ScreenNavigator(m_screenHost);

            SetupLoginScreen();
            SetupMainScreen();
            ShowInitialScreen();

            m_isInitialized = true;
            Debug.Log("[AppUIController] ✅ Initialized");
        }

        private void SetupLoginScreen()
        {
            var loginAsset = Resources.Load<VisualTreeAsset>("UI/Login/LoginScreen");
            if (loginAsset == null)
            {
                Debug.LogError("[AppUIController] LoginScreen not found in Resources/UI/Login/");
                return;
            }

            var loginElement = loginAsset.Instantiate();
            loginElement.name = "LoginScreen";

            m_loginScreenController = gameObject.AddComponent<LoginScreenController>();
            m_loginScreenController.OnLoginSuccess += OnLoginSuccess;

            m_navigator.RegisterScreen(LOGIN_SCREEN_NAME, m_loginScreenController, loginElement);
            Debug.Log("[AppUIController] ✅ Login Screen setup complete");
        }

        private void SetupMainScreen()
        {
            var mainAsset = Resources.Load<VisualTreeAsset>("UI/Main/MainScreen");
            if (mainAsset == null)
            {
                Debug.LogError("[AppUIController] MainScreen not found in Resources/UI/Main/");
                return;
            }

            var mainElement = mainAsset.Instantiate();
            mainElement.name = "MainScreen";

            m_mainScreenController = gameObject.AddComponent<MainScreenController>();
            m_mainScreenController.OnLogoutRequested += OnLogoutRequested;

            m_navigator.RegisterScreen(MAIN_SCREEN_NAME, m_mainScreenController, mainElement);
            Debug.Log("[AppUIController] ✅ Main Screen setup complete");
        }

        private void ShowInitialScreen()
        {
            m_navigator.NavigateTo(LOGIN_SCREEN_NAME);
        }

        private void OnLoginSuccess(string username)
        {
            Debug.Log($"[AppUIController] Login successful: {username}");
            m_navigator.NavigateTo(MAIN_SCREEN_NAME);
        }

        private void OnLogoutRequested()
        {
            Debug.Log("[AppUIController] Logout requested");
            m_navigator.NavigateTo(LOGIN_SCREEN_NAME);
        }

        private void OnDisable()
        {
            if (m_loginScreenController != null)
                m_loginScreenController.OnLoginSuccess -= OnLoginSuccess;
            if (m_mainScreenController != null)
                m_mainScreenController.OnLogoutRequested -= OnLogoutRequested;
        }
    }
}
