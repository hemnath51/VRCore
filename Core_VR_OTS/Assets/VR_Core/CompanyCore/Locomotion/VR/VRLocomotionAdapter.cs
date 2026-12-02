using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Inputs.Readers;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Jump;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Movement;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Turning;

namespace CompanyCore
{
    /// <summary>
    /// Thin bridge between CompanyCore input (IInputReader, resolved through CoreManager)
    /// and the XR Interaction Toolkit locomotion providers on the XR Origin.
    ///
    /// It does NOT move or rotate anything. It installs runtime "bypass" readers on the
    /// XRI providers so they take their thumbstick values from CompanyCore instead of
    /// the XRI default input actions (no duplicate processing, serialized XRI settings
    /// are untouched, and removing this component restores the original XRI behaviour).
    ///
    /// Controlled by InputManager: continuous move (Move) and turning (Look).
    /// Not controlled (independent XRI actions): tracking, grab/select/activate,
    /// ray/direct interaction, teleport and XR UI. Gravity keeps running while
    /// CompanyCore input is disabled.
    /// </summary>
    [DefaultExecutionOrder(-100)]
    [DisallowMultipleComponent]
    public sealed class VRLocomotionAdapter : MonoBehaviour
    {
        public enum TurnMode
        {
            Snap,
            Smooth,
            None
        }

        [Header("XRI Providers (on the XR Origin)")]
        [SerializeField] private ContinuousMoveProvider moveProvider;
        [SerializeField] private SnapTurnProvider snapTurnProvider;
        [SerializeField] private ContinuousTurnProvider smoothTurnProvider;
        [SerializeField] private JumpProvider jumpProvider;

        [Header("Movement")]
        [SerializeField, Min(0f)] private float moveSpeed = 2f;

        [Header("Turning")]
        [SerializeField] private TurnMode turnMode = TurnMode.Snap;
        [SerializeField, Range(5f, 180f)] private float snapTurnAngle = 45f;
        [SerializeField, Min(0f)] private float smoothTurnSpeed = 90f;

        [Header("Behaviour")]
        [Tooltip("Physical VR jumping is off by default. The Jump input event is still raised by InputManager.")]
        [SerializeField] private bool enablePhysicalJump = false;

        [Tooltip("Only drive XRI while InputManager reports the VR platform. Prevents desktop input moving the rig.")]
        [SerializeField] private bool requireVRPlatform = true;

        private IInputReader reader;
        private InputManager inputManager;

        private Vector2Bridge moveBridge;
        private Vector2Bridge turnBridge;
        private Vector2Bridge zeroBridge;

        private bool bridgesInstalled;

        public TurnMode CurrentTurnMode => turnMode;

        public bool IsBridgeActive => bridgesInstalled;

        private void Awake()
        {
            moveBridge = new Vector2Bridge(this, VectorSource.Move);
            turnBridge = new Vector2Bridge(this, VectorSource.Look);
            zeroBridge = new Vector2Bridge(this, VectorSource.Zero);
        }

        private void OnEnable()
        {
            ApplySettings();
            TryInstallBridges();
        }

        private void OnDisable()
        {
            RemoveBridges();
        }

        private void Update()
        {
            // Core may initialise after this component (or be re-initialised later).
            if (!bridgesInstalled)
                TryInstallBridges();
        }

        /// <summary>Change turning style at runtime (only one turn provider is ever active).</summary>
        public void SetTurnMode(TurnMode mode)
        {
            turnMode = mode;
            ApplyTurnMode();
        }

        private void OnValidate()
        {
            if (Application.isPlaying && isActiveAndEnabled)
                ApplySettings();
        }

        // Configuration

        private void ApplySettings()
        {
            if (moveProvider != null)
                moveProvider.moveSpeed = moveSpeed;

            if (snapTurnProvider != null)
                snapTurnProvider.turnAmount = snapTurnAngle;

            if (smoothTurnProvider != null)
                smoothTurnProvider.turnSpeed = smoothTurnSpeed;

            if (jumpProvider != null)
                jumpProvider.enabled = enablePhysicalJump;

            ApplyTurnMode();
        }

        private void ApplyTurnMode()
        {
            if (snapTurnProvider != null)
                snapTurnProvider.enabled = turnMode == TurnMode.Snap;

            if (smoothTurnProvider != null)
                smoothTurnProvider.enabled = turnMode == TurnMode.Smooth;
        }

        // Bridge installation

        private bool ResolveReader()
        {
            if (reader != null)
                return true;

            if (CoreManager.Instance == null ||
                !CoreManager.Instance.TryGetService(out inputManager))
                return false;

            reader = inputManager;
            return true;
        }

        private void TryInstallBridges()
        {
            if (bridgesInstalled || !ResolveReader())
                return;

            // Left hand: move. Right hand: turn. Opposite-hand readers are forced to zero
            // so the default XRI actions are never read alongside CompanyCore.
            if (moveProvider != null)
            {
                moveProvider.leftHandMoveInput.bypass = moveBridge;
                moveProvider.rightHandMoveInput.bypass = zeroBridge;
            }

            if (snapTurnProvider != null)
            {
                snapTurnProvider.leftHandTurnInput.bypass = zeroBridge;
                snapTurnProvider.rightHandTurnInput.bypass = turnBridge;
            }

            if (smoothTurnProvider != null)
            {
                smoothTurnProvider.leftHandTurnInput.bypass = zeroBridge;
                smoothTurnProvider.rightHandTurnInput.bypass = turnBridge;
            }

            bridgesInstalled = true;
        }

        private void RemoveBridges()
        {
            if (!bridgesInstalled)
                return;

            if (moveProvider != null)
            {
                moveProvider.leftHandMoveInput.bypass = null;
                moveProvider.rightHandMoveInput.bypass = null;
            }

            if (snapTurnProvider != null)
            {
                snapTurnProvider.leftHandTurnInput.bypass = null;
                snapTurnProvider.rightHandTurnInput.bypass = null;
            }

            if (smoothTurnProvider != null)
            {
                smoothTurnProvider.leftHandTurnInput.bypass = null;
                smoothTurnProvider.rightHandTurnInput.bypass = null;
            }

            bridgesInstalled = false;
            reader = null;
            inputManager = null;
        }

        // Value source (called by XRI providers every frame; allocation free)

        private bool IsDriving()
        {
            if (reader == null || !reader.IsInputEnabled)
                return false;

            if (requireVRPlatform &&
                inputManager != null &&
                inputManager.CurrentPlatform != InputPlatform.VR)
                return false;

            return true;
        }

        private Vector2 Read(VectorSource source)
        {
            if (source == VectorSource.Zero || !IsDriving())
                return Vector2.zero;

            return source == VectorSource.Move ? reader.Move : reader.Look;
        }

        private enum VectorSource
        {
            Zero,
            Move,
            Look
        }

        private sealed class Vector2Bridge : IXRInputValueReader<Vector2>
        {
            private readonly VRLocomotionAdapter owner;
            private readonly VectorSource source;

            public Vector2Bridge(VRLocomotionAdapter owner, VectorSource source)
            {
                this.owner = owner;
                this.source = source;
            }

            public Vector2 ReadValue()
            {
                return owner.Read(source);
            }

            public bool TryReadValue(out Vector2 value)
            {
                value = owner.Read(source);
                return value != Vector2.zero;
            }
        }
    }
}
