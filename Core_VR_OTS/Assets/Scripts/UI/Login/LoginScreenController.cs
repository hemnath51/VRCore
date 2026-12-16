using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UIElements;
using VRCore.Authentication;
using VRCore.UI.Navigation;

namespace VRCore.UI
{
    public class LoginScreenController : MonoBehaviour, IScreenController
    {
        private VisualElement m_screenRoot;
        private TextField m_usernameInput;
        private TextField m_passwordInput;
        private Button m_submitButton;
        private Label m_errorMessage;
        private Label m_infoMessage;
        private Label m_signUpLink;
        private Label m_forgotLink;
        private VisualElement m_loadingSpinner;
        private readonly PasswordToggleBinding m_passwordToggle = new PasswordToggleBinding();
        private readonly LoginSlideshow m_slideshow = new LoginSlideshow();
        private Coroutine m_loginRoutine;
        private bool m_isSubmitting;
        private bool m_isBound;

        private string m_pendingUsername;
        private string m_pendingInfo;
        private string m_pendingError;

        public event Action<string> OnLoginSuccess;
        public event Action OnSignUpRequested;

        private AuthenticationService Auth => AuthenticationManager.Instance.Service;

        /// <summary>Pre-fills the username and shows messages the next time the screen is bound (or now, if bound).</summary>
        public void Prepare(string username, string info, string error)
        {
            m_pendingUsername = username;
            m_pendingInfo = info;
            m_pendingError = error;
            if (m_isBound) ApplyPending();
        }

        public void Bind(VisualElement screenRoot)
        {
            if (m_isBound) return;

            m_screenRoot = screenRoot;
            m_usernameInput = screenRoot.Q<TextField>("username-input");
            m_passwordInput = screenRoot.Q<TextField>("password-input");
            m_submitButton = screenRoot.Q<Button>("login-btn");
            m_errorMessage = screenRoot.Q<Label>("error-message");
            m_infoMessage = screenRoot.Q<Label>("info-message");
            m_loadingSpinner = screenRoot.Q<VisualElement>("loading-spinner");
            m_signUpLink = screenRoot.Q<Label>("signup-link");
            m_forgotLink = screenRoot.Q<Label>("forgot-password");

            if (m_usernameInput == null || m_passwordInput == null || m_submitButton == null)
            {
                Debug.LogError("[LoginScreenController] Required UI elements not found!");
                return;
            }

            m_usernameInput.textEdition.hidePlaceholderOnFocus = true;
            m_passwordInput.textEdition.hidePlaceholderOnFocus = true;
            m_usernameInput.value = string.Empty;
            m_passwordInput.value = string.Empty;
            HideError();
            HideInfo();
            HideLoading();
            m_isSubmitting = false;

            m_submitButton.RegisterCallback<ClickEvent>(OnSubmitClicked);
            m_usernameInput.RegisterCallback<KeyDownEvent>(OnKeyDown, TrickleDown.TrickleDown);
            m_passwordInput.RegisterCallback<KeyDownEvent>(OnKeyDown, TrickleDown.TrickleDown);
            m_signUpLink?.RegisterCallback<ClickEvent>(OnSignUpClicked);
            m_forgotLink?.RegisterCallback<ClickEvent>(OnForgotClicked);

            m_passwordToggle.Bind(m_passwordInput, screenRoot.Q<VisualElement>("password-toggle"));
            m_slideshow.Start(this, screenRoot);

            m_isBound = true;
            ApplyPending();
            (string.IsNullOrEmpty(m_usernameInput.value) ? m_usernameInput : m_passwordInput).Focus();
        }

        public void Unbind()
        {
            if (!m_isBound) return;

            if (m_loginRoutine != null)
            {
                StopCoroutine(m_loginRoutine);
                m_loginRoutine = null;
            }

            m_submitButton?.UnregisterCallback<ClickEvent>(OnSubmitClicked);
            m_usernameInput?.UnregisterCallback<KeyDownEvent>(OnKeyDown, TrickleDown.TrickleDown);
            m_passwordInput?.UnregisterCallback<KeyDownEvent>(OnKeyDown, TrickleDown.TrickleDown);
            m_signUpLink?.UnregisterCallback<ClickEvent>(OnSignUpClicked);
            m_forgotLink?.UnregisterCallback<ClickEvent>(OnForgotClicked);

            if (m_passwordInput != null) m_passwordInput.value = string.Empty;
            m_passwordToggle.Unbind();
            m_slideshow.Stop();

            m_screenRoot = null;
            m_isSubmitting = false;
            m_isBound = false;
        }

        public string GetScreenName() => "Login";

        private void OnDisable()
        {
            if (m_loginRoutine != null)
            {
                StopCoroutine(m_loginRoutine);
                m_loginRoutine = null;
                m_isSubmitting = false;
            }
        }

        private void ApplyPending()
        {
            if (!string.IsNullOrEmpty(m_pendingUsername)) m_usernameInput.value = m_pendingUsername;
            if (!string.IsNullOrEmpty(m_pendingInfo)) ShowInfo(m_pendingInfo);
            if (!string.IsNullOrEmpty(m_pendingError)) ShowError(m_pendingError);
            m_pendingUsername = m_pendingInfo = m_pendingError = null;
        }

        private void OnSubmitClicked(ClickEvent evt) => HandleSubmit();

        private void OnSignUpClicked(ClickEvent evt)
        {
            if (m_isSubmitting) return;
            OnSignUpRequested?.Invoke();
        }

        private void OnForgotClicked(ClickEvent evt)
        {
            HideInfo();
            ShowError("Passwords are reset by an administrator. Please contact your training administrator.");
        }

        private void OnKeyDown(KeyDownEvent evt)
        {
            if (evt.keyCode == KeyCode.Return || evt.keyCode == KeyCode.KeypadEnter)
            {
                evt.StopPropagation();
                HandleSubmit();
            }
        }

        private void HandleSubmit()
        {
            if (m_isSubmitting || !m_isBound) return;

            HideError();
            HideInfo();

            string username = m_usernameInput.value.Trim();
            string password = m_passwordInput.value;

            var validation = Auth.Validator.ValidateLogin(username, password);
            if (!validation.IsValid)
            {
                ShowError(validation.Message);
                (validation.Field == "username" ? m_usernameInput : m_passwordInput).Focus();
                return;
            }

            m_isSubmitting = true;
            m_submitButton.SetEnabled(false);
            ShowLoading();
            m_loginRoutine = StartCoroutine(LoginRoutine(username, password));
        }

        private IEnumerator LoginRoutine(string username, string password)
        {
            // One frame so the "Signing in..." state is drawn before the (CPU-heavy) hash runs.
            yield return null;

            AuthResult result;
            try
            {
                result = Auth.Login(username, password);
            }
            catch (Exception e)
            {
                Debug.LogError("[LoginScreenController] Login failed unexpectedly: " + e);
                result = AuthResult.Fail(AuthError.StorageError, "Something went wrong. Please try again.");
            }

            m_loginRoutine = null;
            if (!m_isBound) yield break;

            m_isSubmitting = false;
            m_submitButton.SetEnabled(true);
            HideLoading();
            m_passwordInput.value = string.Empty;

            if (result.Success)
            {
                OnLoginSuccess?.Invoke(result.User.username);
            }
            else
            {
                ShowError(result.Message);
                m_passwordInput.Focus();
            }
        }

        private void ShowError(string message) => SetMessage(m_errorMessage, message, true);
        private void HideError() => SetMessage(m_errorMessage, string.Empty, false);
        private void ShowInfo(string message) => SetMessage(m_infoMessage, message, true);
        private void HideInfo() => SetMessage(m_infoMessage, string.Empty, false);

        private static void SetMessage(Label label, string message, bool visible)
        {
            if (label == null) return;
            label.text = message;
            label.EnableInClassList("--visible", visible);
            label.EnableInClassList("--hidden", !visible);
        }

        private void ShowLoading()
        {
            m_loadingSpinner?.RemoveFromClassList("--hidden");
            m_loadingSpinner?.AddToClassList("--visible");
            if (m_submitButton != null) m_submitButton.style.display = DisplayStyle.None;
        }

        private void HideLoading()
        {
            m_loadingSpinner?.RemoveFromClassList("--visible");
            m_loadingSpinner?.AddToClassList("--hidden");
            if (m_submitButton != null) m_submitButton.style.display = DisplayStyle.Flex;
        }
    }
}
