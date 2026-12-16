using UnityEngine.UIElements;

namespace VRCore.Authentication
{
    /// <summary>Wires an eye icon to a password TextField (reveal/hide). Bind/Unbind are symmetrical.</summary>
    public sealed class PasswordToggleBinding
    {
        private const string OffClass = "icon-eye--off";
        private TextField m_field;
        private VisualElement m_toggle;

        public void Bind(TextField field, VisualElement toggle)
        {
            Unbind();
            if (field == null || toggle == null) return;

            m_field = field;
            m_toggle = toggle;
            m_field.isPasswordField = true;
            m_toggle.AddToClassList(OffClass);
            m_toggle.RegisterCallback<ClickEvent>(OnClicked);
        }

        public void Unbind()
        {
            if (m_toggle != null)
                m_toggle.UnregisterCallback<ClickEvent>(OnClicked);
            m_field = null;
            m_toggle = null;
        }

        /// <summary>Re-hides the password (used when a screen is reset).</summary>
        public void Hide()
        {
            if (m_field == null) return;
            m_field.isPasswordField = true;
            m_toggle.AddToClassList(OffClass);
        }

        private void OnClicked(ClickEvent evt)
        {
            bool reveal = m_field.isPasswordField;
            m_field.isPasswordField = !reveal;
            m_toggle.EnableInClassList(OffClass, !reveal);
        }
    }
}
