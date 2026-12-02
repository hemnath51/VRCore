using UnityEngine;

namespace CompanyCore.UI
{
    public abstract class UIScreenBase : MonoBehaviour, IUIScreen
    {
        [SerializeField]
        protected string screenId = "screen";

        protected CanvasGroup canvasGroup;

        protected bool isVisible;

        public string ScreenId => screenId;

        public bool IsVisible => isVisible;

        protected virtual void Awake()
        {
            canvasGroup = GetComponent<CanvasGroup>();

            if (canvasGroup == null)
            {
                canvasGroup = gameObject.AddComponent<CanvasGroup>();
            }

            isVisible = gameObject.activeSelf;
        }

        public virtual void Show()
        {
            if (isVisible)
                return;

            gameObject.SetActive(true);
            isVisible = true;

            OnScreenShown();
        }

        public virtual void Hide()
        {
            if (!isVisible)
                return;

            gameObject.SetActive(false);
            isVisible = false;

            OnScreenHidden();
        }

        public virtual void Close()
        {
            Hide();
            OnScreenClosed();
        }

        public virtual void OnScreenShown() { }

        public virtual void OnScreenHidden() { }

        public virtual void OnScreenClosed() { }
    }
}
