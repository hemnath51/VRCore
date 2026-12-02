using UnityEngine.UIElements;

namespace VRCore.UI.Navigation
{
    public interface IScreenController
    {
        void Bind(VisualElement screenRoot);
        void Unbind();
        string GetScreenName();
    }
}
