using System.Collections;
using UnityEngine;
using UnityEngine.UIElements;
using VRCore.Dashboard;
using VRCore.UI;
using VRCore.UI.Navigation;

namespace VRCore.Authentication
{
    /// <summary>
    /// Coordinates Login / Register / Main on the UIDocument that shows the login UXML. Attaches itself
    /// automatically, so no scene changes are required. No scene loads: screens are swapped through
    /// the existing <see cref="ScreenNavigator"/>.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class AuthFlowController : MonoBehaviour
    {
        private const string LoginUxmlName = "LoginScreen";

        private ScreenNavigator m_navigator;
        private LoginScreenController m_login;
        private RegistrationScreenController m_register;
        private DashboardScreenController m_main;
        private ModulesScreenController m_modules;
        private ReportsScreenController m_reports;
        private AuthenticationManager m_auth;
        private bool m_started;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void AttachToLoginDocuments()
        {
            foreach (var doc in FindObjectsByType<UIDocument>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (doc.visualTreeAsset != null && doc.visualTreeAsset.name == LoginUxmlName &&
                    doc.GetComponent<AuthFlowController>() == null)
                    doc.gameObject.AddComponent<AuthFlowController>();
            }
        }

        private void OnEnable()
        {
            StartCoroutine(StartWhenReady());
        }

        private void OnDisable()
        {
            StopAllCoroutines();
            if (!m_started) return;

            m_login.OnLoginSuccess -= HandleLoginSuccess;
            m_login.OnSignUpRequested -= HandleSignUpRequested;
            m_register.OnRegistered -= HandleRegistered;
            m_register.OnLoginRequested -= HandleLoginRequested;
            m_main.OnLogoutRequested -= HandleLogoutRequested;
            m_main.OnNavigationRequested -= HandleMainNavigation;
            m_main.OnStartTrainingRequested -= HandleMainAction;
            m_main.OnStartNowRequested -= HandleMainAction;
            m_main.OnSettingsRequested -= HandleMainAction;
            m_main.OnNotificationsRequested -= HandleMainAction;
            m_main.OnProfileRequested -= HandleMainAction;
            m_main.OnModuleRequested -= HandleModuleAction;
            m_modules.OnNavigationRequested -= HandleModulesNavigation;
            m_modules.OnLogoutRequested -= HandleLogoutRequested;
            m_modules.OnModuleLaunchRequested -= HandleModuleAction;
            m_modules.OnSettingsRequested -= HandleMainAction;
            m_modules.OnNotificationsRequested -= HandleMainAction;
            m_modules.OnProfileRequested -= HandleMainAction;
            m_reports.OnNavigationRequested -= HandleSectionNavigation;
            m_reports.OnLogoutRequested -= HandleLogoutRequested;
            m_reports.OnSettingsRequested -= HandleMainAction;
            m_reports.OnNotificationsRequested -= HandleMainAction;
            m_reports.OnProfileRequested -= HandleMainAction;
            m_auth.Session.SessionEnded -= HandleSessionEnded;

            // Unbind whichever screen is showing and detach our controllers.
            m_login.Unbind();
            m_register.Unbind();
            m_main.Unbind();
            m_modules.Unbind();
            m_reports.Unbind();
            m_started = false;
        }

        private IEnumerator StartWhenReady()
        {
            var doc = GetComponent<UIDocument>();
            for (int i = 0; i < 60; i++)
            {
                if (doc != null && doc.rootVisualElement != null && doc.rootVisualElement.Q("login-screen") != null)
                {
                    Initialize(doc.rootVisualElement);
                    yield break;
                }
                yield return null;
            }
            Debug.LogWarning("[AuthFlow] Login screen was not found on the UIDocument.");
        }

        private void Initialize(VisualElement root)
        {
            var settings = LoadSettings();
            VisualTreeAsset registerAsset = settings != null ? settings.RegistrationScreen : null;
            VisualTreeAsset mainAsset = settings != null ? settings.MainScreen : null;
#if UNITY_EDITOR
            if (registerAsset == null)
                registerAsset = UnityEditor.AssetDatabase.LoadAssetAtPath<VisualTreeAsset>("Assets/Authentication/UI/UXML/RegistrationScreen.uxml");
            if (mainAsset == null)
                mainAsset = UnityEditor.AssetDatabase.LoadAssetAtPath<VisualTreeAsset>("Assets/Dashboard/UI/UXML/DashboardScreen.uxml");
#endif
            if (registerAsset == null || mainAsset == null)
            {
                Debug.LogError("[AuthFlow] Missing Registration/Main screen assets. Run 'Project Manager > Authentication > Create Settings Asset'.");
                return;
            }

            VisualTreeAsset modulesAsset = ModulesScreenController.LoadScreenAsset();
            if (modulesAsset == null)
            {
                Debug.LogError("[AuthFlow] Missing Resources/Modules/ModulesScreen.uxml.");
                return;
            }

            VisualTreeAsset reportsAsset = ReportsScreenController.LoadScreenAsset();
            if (reportsAsset == null)
            {
                Debug.LogError("[AuthFlow] Missing Resources/Reports/ReportsScreen.uxml.");
                return;
            }

            // The slideshow driver must not double-start the login screen.
            var driver = GetComponent<LoginSlideshowDriver>();
            if (driver != null) Destroy(driver);

            m_auth = AuthenticationManager.Instance;

            var loginElement = root.Q("login-screen");
            var registerElement = Instantiate(registerAsset);
            var mainElement = Instantiate(mainAsset);
            var modulesElement = Instantiate(modulesAsset);
            var reportsElement = Instantiate(reportsAsset);

            m_login = GetOrAdd<LoginScreenController>();
            m_register = GetOrAdd<RegistrationScreenController>();
            m_main = GetOrAdd<DashboardScreenController>();
            m_modules = GetOrAdd<ModulesScreenController>();
            m_reports = GetOrAdd<ReportsScreenController>();

            m_navigator = new ScreenNavigator(root);
            m_navigator.RegisterScreen("Login", m_login, loginElement);
            m_navigator.RegisterScreen("Register", m_register, registerElement);
            m_navigator.RegisterScreen("Main", m_main, mainElement);
            m_navigator.RegisterScreen(ModulesScreenController.ScreenName, m_modules, modulesElement);
            m_navigator.RegisterScreen(ReportsScreenController.ScreenName, m_reports, reportsElement);

            m_login.OnLoginSuccess += HandleLoginSuccess;
            m_login.OnSignUpRequested += HandleSignUpRequested;
            m_register.OnRegistered += HandleRegistered;
            m_register.OnLoginRequested += HandleLoginRequested;
            m_main.OnLogoutRequested += HandleLogoutRequested;
            m_main.OnNavigationRequested += HandleMainNavigation;
            m_main.OnStartTrainingRequested += HandleMainAction;
            m_main.OnStartNowRequested += HandleMainAction;
            m_main.OnSettingsRequested += HandleMainAction;
            m_main.OnNotificationsRequested += HandleMainAction;
            m_main.OnProfileRequested += HandleMainAction;
            m_main.OnModuleRequested += HandleModuleAction;
            m_modules.OnNavigationRequested += HandleModulesNavigation;
            m_modules.OnLogoutRequested += HandleLogoutRequested;
            m_modules.OnModuleLaunchRequested += HandleModuleAction;
            m_modules.OnSettingsRequested += HandleMainAction;
            m_modules.OnNotificationsRequested += HandleMainAction;
            m_modules.OnProfileRequested += HandleMainAction;
            m_reports.OnNavigationRequested += HandleSectionNavigation;
            m_reports.OnLogoutRequested += HandleLogoutRequested;
            m_reports.OnSettingsRequested += HandleMainAction;
            m_reports.OnNotificationsRequested += HandleMainAction;
            m_reports.OnProfileRequested += HandleMainAction;
            m_auth.Session.SessionEnded += HandleSessionEnded;
            m_started = true;

            if (!string.IsNullOrEmpty(m_auth.Repository.LastWarning))
                Debug.LogWarning("[AuthFlow] " + m_auth.Repository.LastWarning);

            // Always start at Login: sessions are in-memory only.
            m_auth.Service.Logout();
            m_navigator.NavigateTo("Login");
        }

        private static VisualElement Instantiate(VisualTreeAsset asset)
        {
            var element = asset.Instantiate();
            element.style.flexGrow = 1;
            element.style.width = Length.Percent(100);
            element.style.height = Length.Percent(100);
            return element;
        }

        private T GetOrAdd<T>() where T : Component
        {
            var existing = GetComponent<T>();
            return existing != null ? existing : gameObject.AddComponent<T>();
        }

        private static AuthenticationSettings LoadSettings() =>
            Resources.Load<AuthenticationSettings>(AuthenticationSettings.ResourceName);

        // ---------------------------------------------------------------- navigation handlers

        private void HandleLoginSuccess(string username) => NavigateToMain();

        /// <summary>The only path to the dashboard: requires a valid, active session.</summary>
        private void NavigateToMain()
        {
            if (!m_auth.Service.ValidateSession(out string reason))
            {
                GoToLogin(null, null, reason);
                return;
            }
            m_navigator.NavigateTo("Main"); // removes the Login screen from the host
        }

        // Every dashboard action re-checks the session.
        private void HandleMainAction() => HandleMainNavigation(null);
        private void HandleModuleAction(TrainingModuleData module) => HandleMainNavigation(null);

        private void HandleSignUpRequested() => m_navigator.NavigateTo("Register");

        private void HandleLoginRequested() => GoToLogin(null, null, null);

        private void HandleRegistered(string username) =>
            GoToLogin(username, "Account created. Please log in.", null);

        private void HandleLogoutRequested() => m_auth.Service.Logout(); // SessionEnded routes to Login

        private void HandleSessionEnded()
        {
            string current = m_navigator?.GetCurrentScreenName();
            if (current == "Main" || current == ModulesScreenController.ScreenName || current == ReportsScreenController.ScreenName)
                GoToLogin(null, null, null);
        }

        private void HandleMainNavigation(string section)
        {
            // Re-check the session on every action: the account may have been disabled or deleted meanwhile.
            if (!m_auth.Service.ValidateSession(out string reason))
            {
                GoToLogin(null, null, reason);
                return;
            }

            if (section == ModulesScreenController.ScreenName || section == ReportsScreenController.ScreenName)
                m_navigator.NavigateTo(section);
        }

        // Home, Modules and Reports share one sidebar; sections without a screen yet are ignored after the session check.
        private void HandleModulesNavigation(string section) => HandleSectionNavigation(section);

        private void HandleSectionNavigation(string section)
        {
            if (!m_auth.Service.ValidateSession(out string reason))
            {
                GoToLogin(null, null, reason);
                return;
            }

            switch (section)
            {
                case "Home": m_navigator.NavigateTo("Main"); break;
                case ModulesScreenController.ScreenName:
                case ReportsScreenController.ScreenName: m_navigator.NavigateTo(section); break;
            }
        }

        private void GoToLogin(string username, string info, string error)
        {
            // Applied immediately if Login is showing, otherwise when it binds.
            m_login.Prepare(username, info, error);
            if (m_navigator.GetCurrentScreenName() != "Login")
                m_navigator.NavigateTo("Login");
        }
    }
}
