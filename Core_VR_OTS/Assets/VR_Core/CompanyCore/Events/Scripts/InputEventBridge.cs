using System;
using UnityEngine;

namespace CompanyCore
{
    [DisallowMultipleComponent]
    public sealed class InputEventBridge : MonoBehaviour,
        ICoreService,
        ICoreServiceDependencies
    {
        [SerializeField]
        private InputManager inputManager;

        private IEventBus eventBus;

        private bool isInitialized;

        private bool isSubscribed;

        public Type[] Dependencies =>
            new[] { typeof(InputManager), typeof(IEventBus) };

        public void Initialize(CoreManager core)
        {
            if (isInitialized)
                return;

            if (core == null)
                throw new ArgumentNullException(nameof(core));

            inputManager = core.GetService<InputManager>();

            if (inputManager == null)
                throw new InvalidOperationException(
                    "[InputEventBridge] InputManager not found in CoreManager.");

            if (!core.TryGetService<IEventBus>(out eventBus))
                throw new InvalidOperationException(
                    "[InputEventBridge] IEventBus not found in CoreManager.");

            SubscribeToInputEvents();

            isInitialized = true;

            Debug.Log("[InputEventBridge] Initialized successfully.");
        }

        private void SubscribeToInputEvents()
        {
            if (isSubscribed)
                return;

            if (inputManager == null || eventBus == null)
                return;

            inputManager.OnInteract += PublishInteractEvent;
            inputManager.OnJump += PublishJumpEvent;
            inputManager.OnPause += PublishPauseEvent;
            inputManager.OnPlatformChanged += PublishPlatformChangedEvent;

            isSubscribed = true;

            Debug.Log("[InputEventBridge] Subscribed to InputManager events.");
        }

        private void UnsubscribeFromInputEvents()
        {
            if (!isSubscribed)
                return;

            if (inputManager == null)
                return;

            inputManager.OnInteract -= PublishInteractEvent;
            inputManager.OnJump -= PublishJumpEvent;
            inputManager.OnPause -= PublishPauseEvent;
            inputManager.OnPlatformChanged -= PublishPlatformChangedEvent;

            isSubscribed = false;

            Debug.Log("[InputEventBridge] Unsubscribed from InputManager events.");
        }

        private void PublishInteractEvent()
        {
            if (!isInitialized || eventBus == null)
                return;

            try
            {
                eventBus.Publish(new InputInteractEvent());
            }
            catch (Exception exception)
            {
                Debug.LogException(exception, this);
            }
        }

        private void PublishJumpEvent()
        {
            if (!isInitialized || eventBus == null)
                return;

            try
            {
                eventBus.Publish(new InputJumpEvent());
            }
            catch (Exception exception)
            {
                Debug.LogException(exception, this);
            }
        }

        private void PublishPauseEvent()
        {
            if (!isInitialized || eventBus == null)
                return;

            try
            {
                eventBus.Publish(new InputPauseEvent());
            }
            catch (Exception exception)
            {
                Debug.LogException(exception, this);
            }
        }

        private void PublishPlatformChangedEvent(InputPlatform platform)
        {
            if (!isInitialized || eventBus == null)
                return;

            try
            {
                InputPlatform previousPlatform = platform switch
                {
                    InputPlatform.Desktop => InputPlatform.VR,
                    InputPlatform.VR => InputPlatform.Desktop,
                    _ => InputPlatform.Desktop
                };

                var platformEvent = new PlatformChangedEvent(
                    previousPlatform,
                    platform);

                eventBus.Publish(platformEvent);
            }
            catch (Exception exception)
            {
                Debug.LogException(exception, this);
            }
        }

        public void Shutdown()
        {
            if (!isInitialized)
                return;

            UnsubscribeFromInputEvents();

            isInitialized = false;

            Debug.Log("[InputEventBridge] Shutdown completed.");
        }

        private void OnDestroy()
        {
            Shutdown();
        }
    }
}
