using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace CompanyCore
{
    public sealed class InputManager :
        MonoBehaviour,
        ICoreService,
        IInputReader
    {
        [Header("Configuration")]
        [SerializeField]
        private InputSettings settings;

        [Header("Input Providers")]
        [SerializeField]
        private MonoBehaviour desktopProvider;

        [SerializeField]
        private MonoBehaviour vrProvider;

        private IInputProvider activeProvider;

        private InputActionAsset runtimeActions;

        private bool isInitialized;

        private bool isSwitching;

        private bool inputRequested;

        public bool IsInitialized => isInitialized;

        public InputPlatform CurrentPlatform
        {
            get;
            private set;
        }

        public bool IsInputEnabled =>
            isInitialized &&
            activeProvider != null &&
            activeProvider.IsInputEnabled;

        public Vector2 Move =>
            IsInputEnabled
                ? activeProvider.Move
                : Vector2.zero;

        public Vector2 Look =>
            IsInputEnabled
                ? activeProvider.Look
                : Vector2.zero;

        // Public input events

        public event Action OnInteract;

        public event Action OnJump;

        public event Action OnPause;

        public event Action<InputPlatform>
            OnPlatformChanged;

        // Core service initialization

        public void Initialize(CoreManager core)
        {
            if (isInitialized)
                return;

            if (settings == null)
            {
                throw new InvalidOperationException(
                    "[InputManager] InputSettings is missing."
                );
            }

            inputRequested =
                settings.EnableInputOnInitialize;

            if (!ActivateProvider(
                settings.DefaultPlatform))
            {
                throw new InvalidOperationException(
                    "[InputManager] Initialization failed."
                );
            }

            isInitialized = true;

            Log("Initialized successfully.");
        }

        // Runtime platform switching

        public bool SwitchPlatform(
            InputPlatform platform)
        {
            if (!isInitialized || isSwitching)
                return false;

            if (CurrentPlatform == platform)
                return true;

            if (!settings.AllowRuntimePlatformSwitch)
            {
                Debug.LogWarning(
                    "[InputManager] Platform switching is disabled."
                );

                return false;
            }

            bool success = ActivateProvider(platform);

            if (success)
            {
                OnPlatformChanged?.Invoke(platform);
            }

            return success;
        }

        // Provider selection

        private IInputProvider GetProvider(
            InputPlatform platform)
        {
            return platform switch
            {
                InputPlatform.Desktop =>
                    desktopProvider as IInputProvider,

                InputPlatform.VR =>
                    vrProvider as IInputProvider,

                _ => null
            };
        }

        // Provider activation

        private bool ActivateProvider(
            InputPlatform platform)
        {
            if (isSwitching)
                return false;

            IInputProvider nextProvider =
                GetProvider(platform);

            if (nextProvider == null)
            {
                Debug.LogError(
                    $"[InputManager] Provider missing or invalid: {platform}"
                );

                return false;
            }

            InputActionAsset sourceActions =
                settings.GetInputActions(platform);

            if (sourceActions == null)
            {
                Debug.LogError(
                    $"[InputManager] Input Actions missing: {platform}"
                );

                return false;
            }

            // Each provider must be a separate instance.

            if (ReferenceEquals(
                nextProvider, activeProvider))
            {
                Debug.LogError(
                    "[InputManager] Providers must be separate instances."
                );

                return false;
            }

            isSwitching = true;

            IInputProvider previousProvider =
                activeProvider;

            InputActionAsset previousActions =
                runtimeActions;

            InputActionAsset nextActions = null;

            try
            {
                // Clone the original configuration asset.

                nextActions = Instantiate(sourceActions);

                nextActions.Disable();

                // Prepare the new provider.

                nextProvider.Initialize(nextActions);

                nextProvider.DisableInput();

                // Stop the previous provider.

                if (previousProvider != null)
                {
                    UnsubscribeEvents(previousProvider);

                    previousProvider.DisableInput();
                }

                // Enable the new provider if requested.

                if (inputRequested)
                {
                    nextProvider.EnableInput();
                }

                SubscribeEvents(nextProvider);
            }
            catch (Exception exception)
            {
                Debug.LogException(exception, this);

                UnsubscribeEvents(nextProvider);

                ReleaseProvider(
                    nextProvider,
                    nextActions
                );

                // Restore the previous provider.

                if (previousProvider != null)
                {
                    UnsubscribeEvents(previousProvider);

                    SubscribeEvents(previousProvider);

                    try
                    {
                        if (inputRequested)
                            previousProvider.EnableInput();
                        else
                            previousProvider.DisableInput();
                    }
                    catch (Exception restoreException)
                    {
                        Debug.LogException(
                            restoreException, this
                        );

                        inputRequested = false;

                        ReleaseActiveProvider();

                        isInitialized = false;
                    }
                }

                return false;
            }
            finally
            {
                isSwitching = false;
            }

            // Commit the successful provider change.

            activeProvider = nextProvider;

            runtimeActions = nextActions;

            CurrentPlatform = platform;

            // Release the previous provider and asset.

            ReleaseProvider(
                previousProvider,
                previousActions
            );

            Log($"Active platform: {platform}");

            return true;
        }

        // Enable and disable input

        public void EnableInput()
        {
            if (!isInitialized || isSwitching)
                return;

            activeProvider.EnableInput();

            inputRequested = true;

            Log("Input enabled.");
        }

        public void DisableInput()
        {
            if (!isInitialized || isSwitching)
                return;

            inputRequested = false;

            activeProvider.DisableInput();

            Log("Input disabled.");
        }

        // Event subscriptions

        private void SubscribeEvents(
            IInputProvider provider)
        {
            provider.OnInteract += HandleInteract;

            provider.OnJump += HandleJump;

            provider.OnPause += HandlePause;
        }

        private void UnsubscribeEvents(
            IInputProvider provider)
        {
            provider.OnInteract -= HandleInteract;

            provider.OnJump -= HandleJump;

            provider.OnPause -= HandlePause;
        }

        // Event forwarding

        private void HandleInteract()
        {
            if (IsInputEnabled && !isSwitching)
                OnInteract?.Invoke();
        }

        private void HandleJump()
        {
            if (IsInputEnabled && !isSwitching)
                OnJump?.Invoke();
        }

        private void HandlePause()
        {
            if (IsInputEnabled && !isSwitching)
                OnPause?.Invoke();
        }

        // Provider cleanup

        private void ReleaseProvider(
            IInputProvider provider,
            InputActionAsset actions)
        {
            try
            {
                provider?.DisableInput();
            }
            catch (Exception exception)
            {
                Debug.LogException(exception, this);
            }

            try
            {
                provider?.Shutdown();
            }
            catch (Exception exception)
            {
                Debug.LogException(exception, this);
            }

            if (actions != null)
            {
                actions.Disable();

                Destroy(actions);
            }
        }

        private void ReleaseActiveProvider()
        {
            if (activeProvider != null)
            {
                UnsubscribeEvents(activeProvider);
            }

            ReleaseProvider(
                activeProvider,
                runtimeActions
            );

            activeProvider = null;

            runtimeActions = null;
        }

        // Core service shutdown

        public void Shutdown()
        {
            isInitialized = false;

            inputRequested = false;

            ReleaseActiveProvider();

            OnInteract = null;

            OnJump = null;

            OnPause = null;

            OnPlatformChanged = null;

            Log("Shutdown completed.");
        }

        private void OnDestroy()
        {
            Shutdown();
        }

        // Debug logging

        private void Log(string message)
        {
            if (settings != null &&
                settings.EnableDebugLogs)
            {
                Debug.Log(
                    $"[InputManager] {message}",
                    this
                );
            }
        }
    }
}