using UnityEngine.InputSystem;

namespace CompanyCore
{
    public interface IInputProvider : IInputReader
    {
        void Initialize(InputActionAsset actions);

        void EnableInput();

        void DisableInput();

        void Shutdown();
    }
}