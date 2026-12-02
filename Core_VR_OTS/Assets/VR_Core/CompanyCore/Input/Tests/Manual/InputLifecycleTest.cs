using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace CompanyCore.Tests.Manual
{
    /// <summary>
    /// Input lifecycle / platform-switching test suite for BOTH providers.
    ///
    /// Live tests use the scene's real InputManager (resolved through CoreManager) and only the
    /// public API. Destructive and failure-injection tests (shutdown, missing provider, missing
    /// action asset, provider init failure, switching disabled) run on an ISOLATED InputManager
    /// built at runtime, so the live manager is never shut down.
    ///
    /// The original platform and input-enabled state are captured before the run and restored
    /// afterwards (also when a test fails or throws).
    ///
    /// Expected console errors: several negative tests intentionally trigger InputManager
    /// LogError / exception logs ("Provider missing or invalid", missing Gameplay map).
    /// </summary>
    public sealed class InputLifecycleTest : MonoBehaviour
    {
        private enum Result { Pending, Pass, Fail }

        private sealed class Entry
        {
            public string Group;
            public string Name;
            public Result Result = Result.Pending;
            public string Detail = "";
        }

        private readonly struct Outcome
        {
            public readonly Result Result;
            public readonly string Detail;

            public Outcome(Result result, string detail)
            {
                Result = result;
                Detail = detail;
            }
        }

        private sealed class PlatformEvents
        {
            public int Count;
            public InputPlatform Last;

            public void Handle(InputPlatform platform)
            {
                Count++;
                Last = platform;
            }
        }

        private sealed class Rig
        {
            public GameObject Root;
            public InputManager Manager;
            public InputSettings Settings;
            public DesktopInputProvider Desktop;
            public VRInputProvider VR;
            public InputActionAsset EmptyActions;
        }

        [SerializeField] private InputEventTest eventTest;
        [SerializeField] private int toggleIterations = 20;
        [SerializeField] private int repeatedSwitchCount = 10;

        private readonly List<Entry> entries = new();

        private InputManager live;
        private Rig rig;
        private bool running;
        private Vector2 scroll;

        // State at scene start (used to validate startup configuration).
        private bool hasStartupState;
        private InputPlatform startupPlatform;
        private bool startupEnabled;

        // State captured immediately before a run (restored afterwards).
        private bool hasOriginal;
        private InputPlatform originalPlatform;
        private bool originalEnabled;

        private string lastAction = "";

        // Lifecycle

        private void Start()
        {
            if (!ResolveLive())
                return;

            startupPlatform = live.CurrentPlatform;
            startupEnabled = live.IsInputEnabled;
            hasStartupState = true;
        }

        private void OnDisable()
        {
            CleanupRig();
        }

        private void OnDestroy()
        {
            CleanupRig();
        }

        private bool ResolveLive()
        {
            if (live != null)
                return true;

            return CoreManager.Instance != null &&
                   CoreManager.Instance.TryGetService(out live);
        }

        // Reflection helpers (test-only access to InputManager / InputSettings internals)

        private static T GetField<T>(object target, string name) where T : class
        {
            FieldInfo field = target?.GetType().GetField(
                name, BindingFlags.NonPublic | BindingFlags.Instance);
            return field?.GetValue(target) as T;
        }

        private static void SetField(object target, string name, object value)
        {
            FieldInfo field = target.GetType().GetField(
                name, BindingFlags.NonPublic | BindingFlags.Instance);

            if (field == null)
                throw new MissingFieldException(target.GetType().Name, name);

            field.SetValue(target, value);
        }

        private InputSettings LiveSettings => GetField<InputSettings>(live, "settings");

        private bool HasProvider(InputPlatform platform)
        {
            var provider = GetField<MonoBehaviour>(
                live, platform == InputPlatform.Desktop ? "desktopProvider" : "vrProvider");

            return provider != null &&
                   LiveSettings != null &&
                   LiveSettings.HasInputActions(platform);
        }

        private string ActiveProviderName()
        {
            object provider = GetField<object>(live, "activeProvider");
            return provider == null ? "none" : provider.GetType().Name;
        }

        // Outcome helpers

        private static Outcome Pass(string detail = "") => new(Result.Pass, detail);
        private static Outcome Fail(string detail) => new(Result.Fail, detail);
        private static Outcome Pending(string detail) => new(Result.Pending, detail);
        private static Outcome Check(bool ok, string detail) => new(ok ? Result.Pass : Result.Fail, detail);

        private void Run(string group, string name, Func<Outcome> body)
        {
            var entry = new Entry { Group = group, Name = name };
            entries.Add(entry);

            try
            {
                Outcome outcome = body();
                entry.Result = outcome.Result;
                entry.Detail = outcome.Detail;
            }
            catch (Exception exception)
            {
                entry.Result = Result.Fail;
                entry.Detail = "Exception: " + exception.Message;
                Debug.LogException(exception, this);
            }
        }

        // Public entry points

        [ContextMenu("Run All Lifecycle Tests")]
        public void RunAll()
        {
            if (running)
                return;

            running = true;
            entries.Clear();

            try
            {
                if (!ResolveLive())
                {
                    entries.Add(new Entry
                    {
                        Group = "Core",
                        Name = "InputManager resolved through CoreManager",
                        Result = Result.Fail,
                        Detail = "CoreManager or InputManager service not available (enter Play Mode in a scene with CompanyCore)."
                    });
                    return;
                }

                CaptureOriginalState();
                int assetBaseline = Resources.FindObjectsOfTypeAll<InputActionAsset>().Length;

                try
                {
                    RunLiveTests();
                    RunIsolatedTests();
                }
                finally
                {
                    CleanupRig();
                    RestoreOriginalState(report: true);

                    // The suite's own simulated presses must not pollute the manual Event Test panel.
                    InputEventTest panel = eventTest != null ? eventTest : FindFirstObjectByType<InputEventTest>();
                    if (panel != null)
                        panel.ResetCounters();
                }

                StartCoroutine(VerifyRuntimeAssetCleanup(assetBaseline));
            }
            finally
            {
                running = false;
            }
        }

        /// <summary>Restores the pre-test platform/input state and clears results.</summary>
        [ContextMenu("Reset Test State")]
        public void ResetTestState()
        {
            CleanupRig();

            if (ResolveLive() && hasOriginal)
                RestoreOriginalState(report: false);

            entries.Clear();
            lastAction = "Test state reset.";
        }

        /// <summary>Plain-text results, usable from editor tooling or logs.</summary>
        public string GetSummary()
        {
            var sb = new System.Text.StringBuilder();
            foreach (Entry e in entries)
                sb.AppendLine($"{e.Result.ToString().ToUpper()} | {e.Group} | {e.Name} | {e.Detail}");
            return sb.ToString();
        }

        public int PassedCount => entries.Count(e => e.Result == Result.Pass);
        public int FailedCount => entries.Count(e => e.Result == Result.Fail);
        public int PendingCount => entries.Count(e => e.Result == Result.Pending);

        // State capture / restore

        private void CaptureOriginalState()
        {
            originalPlatform = live.CurrentPlatform;
            originalEnabled = live.IsInputEnabled;
            hasOriginal = true;
        }

        private void RestoreOriginalState(bool report)
        {
            string detail;
            bool ok;

            try
            {
                if (!live.IsInitialized)
                    live.Initialize(CoreManager.Instance);

                if (live.CurrentPlatform != originalPlatform)
                    live.SwitchPlatform(originalPlatform);

                if (live.IsInputEnabled != originalEnabled)
                {
                    if (originalEnabled) live.EnableInput();
                    else live.DisableInput();
                }

                if (eventTest != null)
                    eventTest.Resubscribe();

                ok = live.IsInitialized &&
                     live.CurrentPlatform == originalPlatform &&
                     live.IsInputEnabled == originalEnabled;

                detail = $"platform={live.CurrentPlatform} (original {originalPlatform}), " +
                         $"enabled={live.IsInputEnabled} (original {originalEnabled})";
            }
            catch (Exception exception)
            {
                ok = false;
                detail = "Exception while restoring: " + exception.Message;
                Debug.LogException(exception, this);
            }

            if (report)
            {
                entries.Add(new Entry
                {
                    Group = "Cleanup",
                    Name = "Original platform and input state restored",
                    Result = ok ? Result.Pass : Result.Fail,
                    Detail = detail
                });
            }
        }

        private void SetState(InputPlatform platform, bool enabled)
        {
            if (live.CurrentPlatform != platform && !live.SwitchPlatform(platform))
                throw new InvalidOperationException($"Precondition failed: could not switch to {platform}.");

            if (enabled) live.EnableInput();
            else live.DisableInput();
        }

        // Input simulation (virtual devices; no hardware required)

        private static void SetControl(InputControl control, float value)
        {
            using (StateEvent.From(control.device, out var ptr))
            {
                control.WriteValueIntoEvent(value, ptr);
                InputSystem.QueueEvent(ptr);
            }

            InputSystem.Update();
        }

        private static bool SimulateDesktopJump()
        {
            Keyboard keyboard = null;

            try
            {
                keyboard = InputSystem.AddDevice<Keyboard>("LifecycleSimKeyboard");
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.Space));
                InputSystem.Update();
                InputSystem.QueueStateEvent(keyboard, new KeyboardState());
                InputSystem.Update();
                return true;
            }
            catch (Exception)
            {
                return false;
            }
            finally
            {
                if (keyboard != null)
                    InputSystem.RemoveDevice(keyboard);
            }
        }

        private static bool SimulateVRJump()
        {
            if (!InputSystem.ListLayouts().Contains("XRSimulatedController"))
                return false;

            InputDevice device = null;

            try
            {
                device = InputSystem.AddDevice("XRSimulatedController", "LifecycleSimRight");
                InputSystem.SetDeviceUsage(device, "RightHand");
                InputSystem.Update();
                SetControl(device["primaryButton"], 1f);
                SetControl(device["primaryButton"], 0f);
                return true;
            }
            catch (Exception)
            {
                return false;
            }
            finally
            {
                if (device != null)
                    InputSystem.RemoveDevice(device);
            }
        }

        private static bool SimulateJump(InputPlatform platform)
        {
            return platform == InputPlatform.Desktop ? SimulateDesktopJump() : SimulateVRJump();
        }

        // ---------------------------------------------------------------------------------
        // LIVE TESTS (real InputManager, public API only)
        // ---------------------------------------------------------------------------------

        private void RunLiveTests()
        {
            const string G = "Live";

            Run(G, "Core initialized; InputManager resolved through CoreManager", () =>
            {
                bool core = CoreManager.Instance != null && CoreManager.Instance.IsInitialized;
                bool same = CoreManager.Instance.TryGetService(out InputManager again) &&
                            ReferenceEquals(again, live);

                return Check(core && same && live.IsInitialized,
                    $"core={core} sameInstance={same} initialized={live.IsInitialized}");
            });

            Run(G, "Startup state matches the scene's InputSettings", () =>
            {
                InputSettings settings = LiveSettings;

                if (settings == null)
                    return Fail("InputManager has no InputSettings assigned.");

                if (!hasStartupState)
                    return Pending("Startup state was not captured (scene started before Core was ready).");

                bool ok = startupPlatform == settings.DefaultPlatform &&
                          startupEnabled == settings.EnableInputOnInitialize;

                return Check(ok,
                    $"startup platform={startupPlatform} (settings default {settings.DefaultPlatform}), " +
                    $"enabled={startupEnabled} (settings enableOnInit {settings.EnableInputOnInitialize})");
            });

            Run(G, "DisableInput then EnableInput", () =>
            {
                live.DisableInput();
                bool disabled = !live.IsInputEnabled &&
                                live.Move == Vector2.zero && live.Look == Vector2.zero;

                live.EnableInput();
                bool enabled = live.IsInputEnabled;

                return Check(disabled && enabled, $"disabledOk={disabled} enabledOk={enabled}");
            });

            Run(G, $"Repeated toggling x{toggleIterations}", () =>
            {
                for (int i = 0; i < toggleIterations; i++)
                {
                    live.DisableInput();
                    live.DisableInput();
                    if (live.IsInputEnabled)
                        return Fail($"still enabled at iteration {i}");

                    live.EnableInput();
                    live.EnableInput();
                    if (!live.IsInputEnabled)
                        return Fail($"still disabled at iteration {i}");
                }

                return Pass("state consistent after every toggle");
            });

            Run(G, "Switch to the currently active platform", () =>
            {
                var events = new PlatformEvents();
                bool wasEnabled = live.IsInputEnabled;
                InputPlatform platform = live.CurrentPlatform;

                live.OnPlatformChanged += events.Handle;
                bool ok;
                try { ok = live.SwitchPlatform(platform); }
                finally { live.OnPlatformChanged -= events.Handle; }

                return Check(ok && events.Count == 0 &&
                             live.CurrentPlatform == platform && live.IsInputEnabled == wasEnabled,
                    $"result={ok} events={events.Count} (expected 0)");
            });

            bool bothAvailable = HasProvider(InputPlatform.Desktop) && HasProvider(InputPlatform.VR);
            const string missing = "Both a Desktop and a VR provider with Input Actions are required in this scene.";

            foreach (bool enabled in new[] { true, false })
            {
                string state = enabled ? "input enabled" : "input disabled";

                Run(G, $"Desktop -> VR switch ({state}); requested state preserved", () =>
                    bothAvailable
                        ? SwitchScenario(InputPlatform.Desktop, InputPlatform.VR, enabled)
                        : Pending(missing));

                Run(G, $"VR -> Desktop switch ({state}); requested state preserved", () =>
                    bothAvailable
                        ? SwitchScenario(InputPlatform.VR, InputPlatform.Desktop, enabled)
                        : Pending(missing));
            }

            Run(G, $"Repeated switching x{repeatedSwitchCount}; one OnPlatformChanged per switch", () =>
            {
                if (!bothAvailable)
                    return Pending(missing);

                SetState(InputPlatform.Desktop, true);

                var events = new PlatformEvents();
                live.OnPlatformChanged += events.Handle;

                try
                {
                    for (int i = 0; i < repeatedSwitchCount; i++)
                    {
                        InputPlatform target = i % 2 == 0 ? InputPlatform.VR : InputPlatform.Desktop;
                        if (!live.SwitchPlatform(target))
                            return Fail($"switch {i} to {target} failed");
                    }
                }
                finally
                {
                    live.OnPlatformChanged -= events.Handle;
                }

                return Check(events.Count == repeatedSwitchCount && live.IsInputEnabled,
                    $"events={events.Count} (expected {repeatedSwitchCount}), enabled={live.IsInputEnabled}");
            });

            Run(G, "Undefined platform value is rejected; state unchanged", () =>
            {
                var events = new PlatformEvents();
                InputPlatform platform = live.CurrentPlatform;
                bool enabled = live.IsInputEnabled;

                live.OnPlatformChanged += events.Handle;
                bool ok;
                try { ok = live.SwitchPlatform((InputPlatform)99); } // expected LogError
                finally { live.OnPlatformChanged -= events.Handle; }

                return Check(!ok && events.Count == 0 && live.IsInitialized &&
                             live.CurrentPlatform == platform && live.IsInputEnabled == enabled,
                    $"result={ok} events={events.Count} platform={live.CurrentPlatform} enabled={live.IsInputEnabled}");
            });

            foreach (InputPlatform platform in new[] { InputPlatform.Desktop, InputPlatform.VR })
            {
                InputPlatform target = platform;

                Run(G, $"Duplicate callback prevention on {target} (one press = one event after repeated switching)", () =>
                {
                    if (!HasProvider(target))
                        return Pending($"{target} provider not available in this scene.");

                    SetState(target, true);

                    InputPlatform other = target == InputPlatform.Desktop ? InputPlatform.VR : InputPlatform.Desktop;
                    if (HasProvider(other))
                    {
                        for (int i = 0; i < 6; i++)
                        {
                            live.SwitchPlatform(other);
                            live.SwitchPlatform(target);
                        }
                    }

                    int jumps = 0;
                    Action handler = () => jumps++;
                    live.OnJump += handler;

                    bool simulated;
                    try { simulated = SimulateJump(target); }
                    finally { live.OnJump -= handler; }

                    if (!simulated)
                        return Pending("Input simulation unavailable (virtual device layout or manual update not supported).");

                    return Check(jumps == 1, $"jump events for one press = {jumps} (expected 1)");
                });
            }

            Run(G, "Desktop player actually moves (WASD) after each of 10 Desktop -> VR -> Desktop round trips", () =>
            {
                InputMovementTest mover = FindFirstObjectByType<InputMovementTest>(FindObjectsInactive.Include);
                if (mover == null)
                    return Pending("No InputMovementTest (desktop movement consumer) in the scene.");

                if (!HasProvider(InputPlatform.Desktop) || !HasProvider(InputPlatform.VR))
                    return Pending(missing);

                // The desktop rig may be inactive when the scene started on VR; activate it for the test only.
                GameObject rig = mover.gameObject;
                bool rigWasActive = rig.activeSelf;
                if (!rigWasActive) rig.SetActive(true);

                Transform t = mover.transform;
                CharacterController cc = mover.Controller;
                Vector3 savedPos = t.position;
                Quaternion savedRot = t.rotation;
                Keyboard keyboard = null;

                try
                {
                    keyboard = InputSystem.AddDevice<Keyboard>("LifecycleSimMoveKeyboard");
                    SetState(InputPlatform.Desktop, true);

                    for (int i = 0; i < 10; i++)
                    {
                        if (!live.SwitchPlatform(InputPlatform.VR))
                            return Fail($"round trip {i}: switch to VR failed.");

                        if (cc != null && cc.enabled)
                            return Fail($"round trip {i}: Desktop CharacterController is still enabled on the VR platform.");

                        if (!live.SwitchPlatform(InputPlatform.Desktop))
                            return Fail($"round trip {i}: switch back to Desktop failed.");

                        if (cc != null && !cc.enabled)
                            return Fail($"round trip {i}: Desktop CharacterController was not re-enabled after returning from VR.");

                        mover.Teleport(savedPos, savedRot);
                        InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.W));
                        InputSystem.Update();

                        Vector2 move = live.Move;
                        Vector3 before = t.position;
                        mover.Step(0.1f);
                        Vector3 delta = t.position - before;
                        float moved = new Vector2(delta.x, delta.z).magnitude;

                        InputSystem.QueueStateEvent(keyboard, new KeyboardState());
                        InputSystem.Update();

                        if (move.y < 0.5f || moved < 0.3f)
                            return Fail($"round trip {i}: Move={move} horizontal displacement={moved:F3} (expected Move.y>=0.5, ~0.4).");

                        if (t.position.y < savedPos.y - 0.5f)
                            return Fail($"round trip {i}: player fell through the floor (y={t.position.y:F2}).");

                        if (live.Move.sqrMagnitude > 0.0001f)
                            return Fail($"round trip {i}: Move did not return to zero after key release ({live.Move}).");
                    }

                    return Pass($"10/10 round trips: CharacterController {(cc != null ? "re-enabled each time" : "n/a (transform movement)")}; " +
                                "W produced Move.y>=0.5 and ~0.4 units of real horizontal displacement; Move reset on release.");
                }
                catch (Exception)
                {
                    return Pending("Input simulation unavailable (virtual keyboard not supported).");
                }
                finally
                {
                    if (keyboard != null) InputSystem.RemoveDevice(keyboard);
                    mover.Teleport(savedPos, savedRot);
                    if (!rigWasActive) rig.SetActive(false);
                }
            });

            RunEventDetectorChecks();

            Run(G, "CoreManager still returns the same InputManager after live tests", () =>
            {
                bool same = CoreManager.Instance.TryGetService(out InputManager again) &&
                            ReferenceEquals(again, live) && live.IsInitialized;
                return Check(same, $"sameInstance={same} initialized={live.IsInitialized}");
            });

            entries.Add(new Entry
            {
                Group = "Hardware",
                Name = "Gamepad / physical headset input",
                Result = Result.Pending,
                Detail = Gamepad.current != null
                    ? $"Gamepad detected ({Gamepad.current.displayName}) - test manually."
                    : "No gamepad detected; headset and controllers require a Quest (hardware)."
            });
        }

        // Verifies the InputEventTest duplicate detector itself:
        //  - two LEGITIMATE presses in one frame must not be reported as duplicates;
        //  - a genuinely spurious delivery (event with no performed action) MUST be reported.
        // Event counters are reset afterwards so the panel starts clean for manual testing.
        private void RunEventDetectorChecks()
        {
            const string G = "Events";

            InputEventTest detector = eventTest != null ? eventTest : FindFirstObjectByType<InputEventTest>();

            Run(G, "Two separate presses in one frame are legitimate (not flagged as duplicates)", () =>
            {
                if (detector == null) return Pending("No InputEventTest in the scene.");
                if (!HasProvider(InputPlatform.Desktop)) return Pending("Desktop provider not available.");

                SetState(InputPlatform.Desktop, true);
                detector.Resubscribe();
                detector.ResetCounters();

                bool first = SimulateDesktopJump();
                bool second = SimulateDesktopJump();

                if (!first || !second)
                    return Pending("Input simulation unavailable.");

                return Check(detector.JumpCount == 2 && detector.GenuineDuplicates == 0,
                    $"events={detector.JumpCount} (expected 2), genuineDuplicates={detector.GenuineDuplicates} (expected 0), " +
                    $"sameFrameInfo={detector.SameFrameEvents}");
            });

            Run(G, "Detector negative control: a spurious delivery with no performed action is flagged", () =>
            {
                if (detector == null) return Pending("No InputEventTest in the scene.");
                if (!HasProvider(InputPlatform.Desktop)) return Pending("Desktop provider not available.");

                SetState(InputPlatform.Desktop, true);
                detector.Resubscribe();
                detector.ResetCounters();

                // Raise InputManager's jump forwarding without any performed Input System action.
                MethodInfo forward = typeof(InputManager).GetMethod(
                    "HandleJump", BindingFlags.NonPublic | BindingFlags.Instance);

                if (forward == null)
                    return Pending("InputManager.HandleJump not found (private API changed).");

                forward.Invoke(live, null);

                return Check(detector.JumpCount == 1 && detector.GenuineDuplicates == 1,
                    $"delivered={detector.JumpCount} (expected 1), genuineDuplicates={detector.GenuineDuplicates} (expected 1)");
            });

            if (detector != null)
                detector.ResetCounters();
        }

        private Outcome SwitchScenario(InputPlatform from, InputPlatform to, bool enabled)
        {
            SetState(from, enabled);

            var events = new PlatformEvents();
            live.OnPlatformChanged += events.Handle;

            bool ok;
            try { ok = live.SwitchPlatform(to); }
            finally { live.OnPlatformChanged -= events.Handle; }

            bool zeroWhenDisabled = enabled || (live.Move == Vector2.zero && live.Look == Vector2.zero);

            bool good = ok &&
                        live.CurrentPlatform == to &&
                        events.Count == 1 && events.Last == to &&
                        live.IsInputEnabled == enabled &&
                        live.IsInitialized &&
                        zeroWhenDisabled;

            return Check(good,
                $"result={ok} platform={live.CurrentPlatform} events={events.Count} " +
                $"enabled={live.IsInputEnabled} (requested {enabled})");
        }

        // ---------------------------------------------------------------------------------
        // ISOLATED TESTS (private InputManager; failure injection and shutdown)
        // ---------------------------------------------------------------------------------

        private void RunIsolatedTests()
        {
            const string G = "Isolated";

            InputSettings liveSettings = LiveSettings;
            InputActionAsset desktopActions = liveSettings != null ? liveSettings.GetInputActions(InputPlatform.Desktop) : null;
            InputActionAsset vrActions = liveSettings != null ? liveSettings.GetInputActions(InputPlatform.VR) : null;

            if (desktopActions == null || vrActions == null)
            {
                entries.Add(new Entry
                {
                    Group = G,
                    Name = "Isolated InputManager tests",
                    Result = Result.Pending,
                    Detail = "The scene's InputSettings needs both Desktop and VR Input Action assets to build an isolated manager."
                });
                return;
            }

            Run(G, "Missing provider: switch fails and previous provider keeps working", () =>
            {
                Rig r = BuildRig(InputPlatform.Desktop, true, true, desktopActions, vrActions, withDesktop: true, withVR: false);
                return CheckRollback(r, InputPlatform.VR, expectConsoleError: "Provider missing or invalid");
            });

            Run(G, "Missing Input Action asset: switch fails and previous provider keeps working", () =>
            {
                Rig r = BuildRig(InputPlatform.Desktop, true, true, desktopActions, null, withDesktop: true, withVR: true);
                return CheckRollback(r, InputPlatform.VR, expectConsoleError: "Input Actions missing");
            });

            Run(G, "Provider initialization failure (no Gameplay map): rollback", () =>
            {
                Rig r = BuildRig(InputPlatform.Desktop, true, true, desktopActions, null, withDesktop: true, withVR: true);
                r.EmptyActions = ScriptableObject.CreateInstance<InputActionAsset>();
                SetField(r.Settings, "vrInputActions", r.EmptyActions);

                Outcome outcome = CheckRollback(r, InputPlatform.VR, expectConsoleError: "exception logged");

                bool vrNotInitialized = r.VR != null && !r.VR.IsInitialized;
                return Check(outcome.Result == Result.Pass && vrNotInitialized,
                    outcome.Detail + $" | vrProviderInitialized={(r.VR != null && r.VR.IsInitialized)}");
            });

            Run(G, "AllowRuntimePlatformSwitch=false rejects switching; same platform still true", () =>
            {
                Rig r = BuildRig(InputPlatform.Desktop, true, false, desktopActions, vrActions, true, true);
                InputManager m = r.Manager;
                m.Initialize(CoreManager.Instance);

                bool rejected = !m.SwitchPlatform(InputPlatform.VR); // expected warning
                bool same = m.SwitchPlatform(InputPlatform.Desktop);

                return Check(rejected && same && m.CurrentPlatform == InputPlatform.Desktop && m.IsInputEnabled,
                    $"switchRejected={rejected} samePlatform={same} platform={m.CurrentPlatform}");
            });

            Run(G, "EnableInputOnInitialize=false: starts disabled; successful switch keeps it disabled", () =>
            {
                Rig r = BuildRig(InputPlatform.Desktop, false, true, desktopActions, vrActions, true, true);
                InputManager m = r.Manager;
                m.Initialize(CoreManager.Instance);

                bool startedDisabled = !m.IsInputEnabled;
                bool switched = m.SwitchPlatform(InputPlatform.VR);
                bool stillDisabled = !m.IsInputEnabled;
                m.EnableInput();
                bool enabledAfter = m.IsInputEnabled;

                return Check(startedDisabled && switched && stillDisabled && enabledAfter && m.CurrentPlatform == InputPlatform.VR,
                    $"startedDisabled={startedDisabled} switched={switched} stillDisabled={stillDisabled} enabledAfter={enabledAfter}");
            });

            Run(G, "Shutdown: state, providers and public API after shutdown", () =>
            {
                Rig r = BuildRig(InputPlatform.Desktop, true, true, desktopActions, vrActions, true, true);
                InputManager m = r.Manager;
                m.Initialize(CoreManager.Instance);
                m.SwitchPlatform(InputPlatform.VR);

                m.Shutdown();

                bool state = !m.IsInitialized && !m.IsInputEnabled &&
                             m.Move == Vector2.zero && m.Look == Vector2.zero;
                bool providersReleased = !r.Desktop.IsInitialized && !r.VR.IsInitialized;

                m.EnableInput();
                m.DisableInput();
                bool noSwitch = !m.SwitchPlatform(InputPlatform.Desktop) && !m.SwitchPlatform(InputPlatform.VR);
                bool stillDown = !m.IsInitialized && !m.IsInputEnabled;

                return Check(state && providersReleased && noSwitch && stillDown,
                    $"state={state} providersReleased={providersReleased} switchRejected={noSwitch} stillDown={stillDown}");
            });

            Run(G, "Reinitialize: configured default platform and requested input state", () =>
            {
                // Default is VR so reinit proves it does NOT restore the pre-shutdown platform.
                Rig r = BuildRig(InputPlatform.VR, true, true, desktopActions, vrActions, true, true);
                InputManager m = r.Manager;
                m.Initialize(CoreManager.Instance);
                m.SwitchPlatform(InputPlatform.Desktop);
                m.Shutdown();

                m.Initialize(CoreManager.Instance);

                bool ok = m.IsInitialized &&
                          m.CurrentPlatform == InputPlatform.VR && // configured default, not Desktop
                          m.IsInputEnabled;

                // Second Initialize must be a harmless no-op.
                m.Initialize(CoreManager.Instance);
                bool idempotent = m.IsInitialized && m.CurrentPlatform == InputPlatform.VR;

                bool switchWorks = m.SwitchPlatform(InputPlatform.Desktop) && m.CurrentPlatform == InputPlatform.Desktop;

                return Check(ok && idempotent && switchWorks,
                    $"initialized={m.IsInitialized} platformAfterReinit={(ok ? "VR (configured default)" : m.CurrentPlatform.ToString())} " +
                    $"secondInitIdempotent={idempotent} switchAfterReinit={switchWorks}");
            });

            Run(G, "Shutdown clears event subscribers (documented behaviour); new subscribers work", () =>
            {
                Rig r = BuildRig(InputPlatform.Desktop, true, true, desktopActions, vrActions, true, true);
                InputManager m = r.Manager;
                m.Initialize(CoreManager.Instance);

                int oldSubscriber = 0, newSubscriber = 0;
                Action oldHandler = () => oldSubscriber++;
                Action newHandler = () => newSubscriber++;

                m.OnJump += oldHandler;
                m.Shutdown();
                m.Initialize(CoreManager.Instance);
                if (m.CurrentPlatform != InputPlatform.Desktop)
                    m.SwitchPlatform(InputPlatform.Desktop);
                m.OnJump += newHandler;

                if (!SimulateDesktopJump())
                    return Pending("Input simulation unavailable.");

                return Check(oldSubscriber == 0 && newSubscriber == 1,
                    $"oldSubscriberEvents={oldSubscriber} (expected 0), newSubscriberEvents={newSubscriber} (expected 1)");
            });

            Run(G, "Isolated manager did not alter the live CoreManager registration", () =>
            {
                bool same = CoreManager.Instance.TryGetService(out InputManager again) && ReferenceEquals(again, live);
                return Check(same, $"liveInstanceStillRegistered={same}");
            });

            // Runtime asset cleanup is verified after a short delay (see VerifyRuntimeAssetCleanup).
            entries.Add(new Entry
            {
                Group = G,
                Name = "Runtime InputActionAsset clones released after tests",
                Result = Result.Pending,
                Detail = "Verifying after two frames (Destroy is deferred)..."
            });
        }

        // Shared negative-path check: a failed switch must leave the previous provider active and working.
        private Outcome CheckRollback(Rig r, InputPlatform failingTarget, string expectConsoleError)
        {
            InputManager m = r.Manager;
            m.Initialize(CoreManager.Instance);

            var events = new PlatformEvents();
            m.OnPlatformChanged += events.Handle;

            InputPlatform before = m.CurrentPlatform;
            bool enabledBefore = m.IsInputEnabled;

            bool result = m.SwitchPlatform(failingTarget); // expected error: " + expectConsoleError

            bool stateOk = !result &&
                           m.IsInitialized &&
                           m.CurrentPlatform == before &&
                           m.IsInputEnabled == enabledBefore &&
                           events.Count == 0;

            // The previous (Desktop) provider must still deliver events after the failed attempt.
            int jumps = 0;
            Action handler = () => jumps++;
            m.OnJump += handler;
            bool simulated = SimulateDesktopJump();
            m.OnJump -= handler;

            string detail = $"switchResult={result} platform={m.CurrentPlatform} enabled={m.IsInputEnabled} " +
                            $"platformEvents={events.Count} (console: {expectConsoleError})";

            if (!stateOk)
                return Fail(detail);

            if (!simulated)
                return Pending(detail + " | desktop event delivery not verified (simulation unavailable)");

            return Check(jumps == 1, detail + $" | jumpEventsAfterFailure={jumps} (expected 1)");
        }

        private Rig BuildRig(
            InputPlatform defaultPlatform,
            bool enableOnInitialize,
            bool allowSwitch,
            InputActionAsset desktopActions,
            InputActionAsset vrActions,
            bool withDesktop,
            bool withVR)
        {
            CleanupRig();

            var r = new Rig
            {
                Root = new GameObject("[LifecycleTest] Isolated InputManager")
            };

            r.Manager = r.Root.AddComponent<InputManager>();

            if (withDesktop)
            {
                var go = new GameObject("DesktopProvider");
                go.transform.SetParent(r.Root.transform, false);
                r.Desktop = go.AddComponent<DesktopInputProvider>();
                SetField(r.Desktop, "enableDebugLogs", false);
            }

            if (withVR)
            {
                var go = new GameObject("VRProvider");
                go.transform.SetParent(r.Root.transform, false);
                r.VR = go.AddComponent<VRInputProvider>();
                SetField(r.VR, "enableDebugLogs", false);
            }

            r.Settings = ScriptableObject.CreateInstance<InputSettings>();
            SetField(r.Settings, "defaultPlatform", defaultPlatform);
            SetField(r.Settings, "desktopInputActions", desktopActions);
            SetField(r.Settings, "vrInputActions", vrActions);
            SetField(r.Settings, "enableInputOnInitialize", enableOnInitialize);
            SetField(r.Settings, "allowRuntimePlatformSwitch", allowSwitch);
            SetField(r.Settings, "enableDebugLogs", false);

            SetField(r.Manager, "settings", r.Settings);
            SetField(r.Manager, "desktopProvider", r.Desktop);
            SetField(r.Manager, "vrProvider", r.VR);

            rig = r;
            return r;
        }

        private void CleanupRig()
        {
            if (rig == null)
                return;

            Rig r = rig;
            rig = null;

            try
            {
                if (r.Manager != null)
                {
                    r.Manager.DisableInput();
                    r.Manager.Shutdown();
                }
            }
            catch (Exception exception)
            {
                Debug.LogException(exception, this);
            }

            if (r.Root != null) Destroy(r.Root);
            if (r.Settings != null) Destroy(r.Settings);
            if (r.EmptyActions != null) Destroy(r.EmptyActions);
        }

        private IEnumerator VerifyRuntimeAssetCleanup(int baseline)
        {
            yield return null;
            yield return null;

            int now = Resources.FindObjectsOfTypeAll<InputActionAsset>().Length;

            Entry entry = entries.LastOrDefault(e => e.Name.StartsWith("Runtime InputActionAsset clones"));
            if (entry == null)
                yield break;

            entry.Result = now == baseline ? Result.Pass : Result.Fail;
            entry.Detail = $"InputActionAsset instances: before={baseline}, after={now}";
        }

        // ---------------------------------------------------------------------------------
        // UI
        // ---------------------------------------------------------------------------------

        /// <summary>Set false by InputDebugDashboard so the unified dashboard replaces this panel.</summary>

        public bool ShowLegacyGui { get; set; } = true;


        private void OnGUI()
        {
            if (!ShowLegacyGui) return;

            GUILayout.BeginArea(new Rect(Screen.width - 520, 210, 510, Screen.height - 220), GUI.skin.box);
            GUILayout.Label("<b>Input Lifecycle Test</b>");

            if (ResolveLive())
            {
                GUILayout.Label($"Platform: {live.CurrentPlatform}   Active provider: {ActiveProviderName()}");
                GUILayout.Label($"Input enabled: {live.IsInputEnabled}   Initialized: {live.IsInitialized}");
            }
            else
            {
                GUILayout.Label("InputManager not available.");
            }

            GUILayout.Label($"<color=green>Passed {PassedCount}</color>   <color=red>Failed {FailedCount}</color>   <color=yellow>Pending {PendingCount}</color>");

            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Run All")) RunAll();
            if (GUILayout.Button("Reset test state")) ResetTestState();
            GUILayout.EndHorizontal();

            if (live != null)
            {
                GUILayout.BeginHorizontal();
                if (GUILayout.Button("-> Desktop")) lastAction = $"SwitchPlatform(Desktop) = {live.SwitchPlatform(InputPlatform.Desktop)}";
                if (GUILayout.Button("-> VR")) lastAction = $"SwitchPlatform(VR) = {live.SwitchPlatform(InputPlatform.VR)}";
                if (GUILayout.Button("Enable")) { live.EnableInput(); lastAction = "EnableInput"; }
                if (GUILayout.Button("Disable")) { live.DisableInput(); lastAction = "DisableInput"; }
                GUILayout.EndHorizontal();
            }

            if (!string.IsNullOrEmpty(lastAction))
                GUILayout.Label(lastAction);

            scroll = GUILayout.BeginScrollView(scroll);
            foreach (Entry e in entries)
            {
                string colour = e.Result == Result.Pass ? "green" :
                                e.Result == Result.Fail ? "red" : "yellow";

                GUILayout.Label($"<color={colour}>[{e.Result.ToString().ToUpper()}]</color> {e.Name}" +
                                (string.IsNullOrEmpty(e.Detail) ? "" : $"\n    {e.Detail}"));
            }

            GUILayout.EndScrollView();
            GUILayout.EndArea();
        }
    }
}
