using UnityEngine;
using UnityEngine.UIElements;

namespace VRCore.Authentication
{
    /// <summary>
    /// Build-safe references to the screens the auth flow creates at runtime. Lives in a Resources folder
    /// (Assets/Authentication/Resources/AuthenticationSettings.asset, created automatically by the Editor).
    /// </summary>
    public sealed class AuthenticationSettings : ScriptableObject
    {
        public const string ResourceName = "AuthenticationSettings";

        [SerializeField] private VisualTreeAsset m_registrationScreen;
        [SerializeField] private VisualTreeAsset m_mainScreen;

        public VisualTreeAsset RegistrationScreen { get => m_registrationScreen; set => m_registrationScreen = value; }
        public VisualTreeAsset MainScreen { get => m_mainScreen; set => m_mainScreen = value; }
    }
}
