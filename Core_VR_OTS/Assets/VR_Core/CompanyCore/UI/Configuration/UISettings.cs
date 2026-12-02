using UnityEngine;

namespace CompanyCore.UI
{
    [CreateAssetMenu(
        fileName = "UISettings",
        menuName = "CompanyCore/UI/UISettings")]
    public class UISettings : ScriptableObject
    {
        [Header("Screen Management")]
        [SerializeField]
        private bool useScreenTransitions = true;

        [SerializeField]
        private float transitionDurationSeconds = 0.3f;

        [Header("Input")]
        [SerializeField]
        private bool lockCursorWhenGameFocused = true;

        [SerializeField]
        private bool showCursorOnUI = true;

        [Header("Navigation")]
        [SerializeField]
        private bool enableBackNavigation = true;

        [SerializeField]
        private int maxNavigationStackSize = 20;

        public bool UseScreenTransitions =>
            useScreenTransitions;

        public float TransitionDurationSeconds =>
            transitionDurationSeconds;

        public bool LockCursorWhenGameFocused =>
            lockCursorWhenGameFocused;

        public bool ShowCursorOnUI =>
            showCursorOnUI;

        public bool EnableBackNavigation =>
            enableBackNavigation;

        public int MaxNavigationStackSize =>
            maxNavigationStackSize;
    }
}
