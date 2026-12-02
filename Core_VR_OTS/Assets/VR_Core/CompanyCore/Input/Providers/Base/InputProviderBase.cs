using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace CompanyCore
{
    public abstract class InputProviderBase :
        MonoBehaviour,
        IInputProvider
    {
        protected InputActionAsset Actions
        {
            get;
            private set;
        }

        protected InputActionMap GameplayMap
        {
            get;
            private set;
        }

        private InputAction moveAction;
        private InputAction lookAction;
        private InputAction interactAction;
        private InputAction jumpAction;
        private InputAction pauseAction;

        private bool isInitialized;

        public bool IsInitialized =>
            isInitialized;

        public bool IsInputEnabled =>
            isInitialized &&
            GameplayMap != null &&
            GameplayMap.enabled;

        public Vector2 Move =>
            IsInputEnabled
                ? moveAction.ReadValue<Vector2>()
                : Vector2.zero;

        public Vector2 Look =>
            IsInputEnabled
                ? lookAction.ReadValue<Vector2>()
                : Vector2.zero;

        public event Action OnInteract;
        public event Action OnJump;
        public event Action OnPause;

        // Initialization

        public void Initialize(InputActionAsset actions)
        {
            if (isInitialized)
                Shutdown();

            if (actions == null)
            {
                throw new ArgumentNullException(
                    nameof(actions)
                );
            }

            Actions = actions;

            try
            {
                GameplayMap = Actions.FindActionMap(
                    "Gameplay",
                    throwIfNotFound: true
                );

                GameplayMap.Disable();

                CacheActions();

                SubscribeActions();

                OnProviderInitialized();

                isInitialized = true;
            }
            catch
            {
                Shutdown();
                throw;
            }
        }

        // Cache required actions

        private void CacheActions()
        {
            moveAction = GameplayMap.FindAction(
                "Move", true
            );

            lookAction = GameplayMap.FindAction(
                "Look", true
            );

            interactAction = GameplayMap.FindAction(
                "Interact", true
            );

            jumpAction = GameplayMap.FindAction(
                "Jump", true
            );

            pauseAction = GameplayMap.FindAction(
                "Pause", true
            );
        }

        // Subscribe input callbacks

        private void SubscribeActions()
        {
            interactAction.performed += HandleInteract;

            jumpAction.performed += HandleJump;

            pauseAction.performed += HandlePause;
        }

        private void UnsubscribeActions()
        {
            if (interactAction != null)
            {
                interactAction.performed -=
                    HandleInteract;
            }

            if (jumpAction != null)
            {
                jumpAction.performed -=
                    HandleJump;
            }

            if (pauseAction != null)
            {
                pauseAction.performed -=
                    HandlePause;
            }
        }

        // Input callbacks

        private void HandleInteract(
            InputAction.CallbackContext context)
        {
            if (IsInputEnabled)
                OnInteract?.Invoke();
        }

        private void HandleJump(
            InputAction.CallbackContext context)
        {
            if (IsInputEnabled)
                OnJump?.Invoke();
        }

        private void HandlePause(
            InputAction.CallbackContext context)
        {
            if (IsInputEnabled)
                OnPause?.Invoke();
        }

        // Enable input

        public void EnableInput()
        {
            if (!isInitialized || IsInputEnabled)
                return;

            GameplayMap.Enable();

            OnInputEnabled();
        }

        // Disable input

        public void DisableInput()
        {
            if (GameplayMap == null ||
                !GameplayMap.enabled)
            {
                return;
            }

            GameplayMap.Disable();

            OnInputDisabled();
        }

        // Shutdown and cleanup

        public void Shutdown()
        {
            bool hadResources = Actions != null;

            isInitialized = false;

            try
            {
                DisableInput();
            }
            finally
            {
                UnsubscribeActions();

                try
                {
                    if (hadResources)
                        OnProviderShutdown();
                }
                finally
                {
                    moveAction = null;
                    lookAction = null;
                    interactAction = null;
                    jumpAction = null;
                    pauseAction = null;

                    GameplayMap = null;
                    Actions = null;

                    OnInteract = null;
                    OnJump = null;
                    OnPause = null;
                }
            }
        }

        // Extension hooks for child classes

        protected virtual void OnProviderInitialized()
        {
        }

        protected virtual void OnInputEnabled()
        {
        }

        protected virtual void OnInputDisabled()
        {
        }

        protected virtual void OnProviderShutdown()
        {
        }

        protected virtual void OnDestroy()
        {
            Shutdown();
        }
    }
}