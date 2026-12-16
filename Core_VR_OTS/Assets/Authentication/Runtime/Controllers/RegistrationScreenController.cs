using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UIElements;
using VRCore.UI;
using VRCore.UI.Navigation;

namespace VRCore.Authentication
{
    public sealed class RegistrationScreenController : MonoBehaviour, IScreenController
    {
        private const float ReturnDelaySeconds = 1.6f;

        private TextField m_fullName;
        private TextField m_username;
        private TextField m_password;
        private TextField m_confirm;
        private Button m_registerButton;
        private Label m_errorMessage;
        private Label m_successMessage;
        private Label m_loginLink;
        private readonly PasswordToggleBinding m_passwordToggle = new PasswordToggleBinding();
        private readonly PasswordToggleBinding m_confirmToggle = new PasswordToggleBinding();
        private readonly LoginGlow m_glow = new LoginGlow();
        private Coroutine m_routine;
        private bool m_isBusy;
        private bool m_isBound;

        /// <summary>Raised after a successful registration with the new username.</summary>
        public event Action<string> OnRegistered;
        public event Action OnLoginRequested;

        private AuthenticationService Auth => AuthenticationManager.Instance.Service;

        public string GetScreenName() => "Register";

        public void Bind(VisualElement root)
        {
            if (m_isBound) return;

            m_fullName = root.Q<TextField>("fullname-input");
            m_username = root.Q<TextField>("username-input");
            m_password = root.Q<TextField>("password-input");
            m_confirm = root.Q<TextField>("confirm-input");
            m_registerButton = root.Q<Button>("register-btn");
            m_errorMessage = root.Q<Label>("error-message");
            m_successMessage = root.Q<Label>("success-message");
            m_loginLink = root.Q<Label>("login-link");

            if (m_fullName == null || m_username == null || m_password == null || m_confirm == null || m_registerButton == null)
            {
                Debug.LogError("[RegistrationScreenController] Required UI elements not found!");
                return;
            }

            foreach (var field in new[] { m_fullName, m_username, m_password, m_confirm })
                field.textEdition.hidePlaceholderOnFocus = true;

            ClearForm();
            m_glow.Apply(root);

            m_registerButton.RegisterCallback<ClickEvent>(OnRegisterClicked);
            m_loginLink?.RegisterCallback<ClickEvent>(OnLoginClicked);
            foreach (var field in new[] { m_fullName, m_username, m_password, m_confirm })
                field.RegisterCallback<KeyDownEvent>(OnKeyDown, TrickleDown.TrickleDown);

            m_passwordToggle.Bind(m_password, root.Q<VisualElement>("password-toggle"));
            m_confirmToggle.Bind(m_confirm, root.Q<VisualElement>("confirm-toggle"));

            m_isBound = true;
            m_fullName.Focus();
        }

        public void Unbind()
        {
            if (!m_isBound) return;

            if (m_routine != null)
            {
                StopCoroutine(m_routine);
                m_routine = null;
            }

            m_registerButton.UnregisterCallback<ClickEvent>(OnRegisterClicked);
            m_loginLink?.UnregisterCallback<ClickEvent>(OnLoginClicked);
            foreach (var field in new[] { m_fullName, m_username, m_password, m_confirm })
                field.UnregisterCallback<KeyDownEvent>(OnKeyDown, TrickleDown.TrickleDown);

            m_passwordToggle.Unbind();
            m_confirmToggle.Unbind();
            ClearForm();

            m_isBusy = false;
            m_isBound = false;
        }

        private void OnDisable()
        {
            if (m_routine != null)
            {
                StopCoroutine(m_routine);
                m_routine = null;
                m_isBusy = false;
            }
        }

        private void OnRegisterClicked(ClickEvent evt) => Submit();

        private void OnLoginClicked(ClickEvent evt)
        {
            if (m_isBusy) return;
            OnLoginRequested?.Invoke();
        }

        private void OnKeyDown(KeyDownEvent evt)
        {
            if (evt.keyCode == KeyCode.Return || evt.keyCode == KeyCode.KeypadEnter)
            {
                evt.StopPropagation();
                Submit();
            }
        }

        private void Submit()
        {
            if (m_isBusy || !m_isBound) return;

            SetMessage(m_errorMessage, string.Empty, false);
            SetMessage(m_successMessage, string.Empty, false);

            var validation = Auth.Validator.ValidateRegistration(m_fullName.value, m_username.value, m_password.value, m_confirm.value);
            if (!validation.IsValid)
            {
                ShowError(validation.Message, validation.Field);
                return;
            }

            m_isBusy = true;
            m_registerButton.SetEnabled(false);
            m_routine = StartCoroutine(RegisterRoutine(m_fullName.value, m_username.value, m_password.value, m_confirm.value));
        }

        private IEnumerator RegisterRoutine(string fullName, string username, string password, string confirm)
        {
            yield return null; // let the disabled button render before hashing

            AuthResult result;
            try
            {
                result = Auth.Register(fullName, username, password, confirm);
            }
            catch (Exception e)
            {
                Debug.LogError("[RegistrationScreenController] Registration failed unexpectedly: " + e);
                result = AuthResult.Fail(AuthError.StorageError, "Something went wrong. Please try again.");
            }

            if (!m_isBound) yield break;

            if (!result.Success)
            {
                m_isBusy = false;
                m_routine = null;
                m_registerButton.SetEnabled(true);
                ShowError(result.Message, result.Field);
                yield break;
            }

            string createdName = result.User.username;
            m_password.value = string.Empty;
            m_confirm.value = string.Empty;
            SetMessage(m_successMessage, "Account created successfully! Redirecting to login...", true);

            yield return new WaitForSecondsRealtime(ReturnDelaySeconds);

            m_routine = null;
            m_isBusy = false;
            if (m_isBound) OnRegistered?.Invoke(createdName);
        }

        private void ShowError(string message, string field)
        {
            SetMessage(m_errorMessage, message, true);
            switch (field)
            {
                case "fullName": m_fullName.Focus(); break;
                case "username": m_username.Focus(); break;
                case "confirm": m_confirm.Focus(); break;
                default: m_password.Focus(); break;
            }
        }

        private void ClearForm()
        {
            m_fullName.value = string.Empty;
            m_username.value = string.Empty;
            m_password.value = string.Empty;
            m_confirm.value = string.Empty;
            m_registerButton?.SetEnabled(true);
            SetMessage(m_errorMessage, string.Empty, false);
            SetMessage(m_successMessage, string.Empty, false);
            m_passwordToggle.Hide();
            m_confirmToggle.Hide();
        }

        private static void SetMessage(Label label, string message, bool visible)
        {
            if (label == null) return;
            label.text = message;
            label.EnableInClassList("--visible", visible);
        }
    }
}
