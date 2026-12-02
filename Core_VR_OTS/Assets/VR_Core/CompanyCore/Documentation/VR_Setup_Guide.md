# CompanyCore VR Setup Guide (Phase 07)

Unity 6000.3.24f1 · Input System 1.20.0 · XR Interaction Toolkit 3.2.1 · OpenXR 1.14.3 · XR Management 4.5.1 · XR Core Utilities 2.5.1

## 1. What is controlled by whom

| Concern | Owner |
|---|---|
| Move (left thumbstick), Look/turn (right thumbstick), Interact, Jump, Pause events | CompanyCore `InputManager` (VR actions asset, `Gameplay` map) |
| Continuous move + snap/smooth turn | XRI providers, fed by `VRLocomotionAdapter` via XRI's `bypass` readers |
| Gravity, ground detection, CharacterController body | XRI `GravityProvider` / `XRBodyTransformer` (independent of CompanyCore input) |
| Headset and controller pose tracking | XRI `TrackedPoseDriver` (independent) |
| Grab / select / activate / ray / poke / teleport / XR UI | XRI Default Input Actions via `InputActionManager` (independent) |
| Physical jump | Disabled by default (`VRLocomotionAdapter.enablePhysicalJump`) |

When `InputManager.DisableInput()` is called: movement/turning go to zero, Interact/Jump/Pause events stop.
Tracking, rendering, gravity and XRI interaction/UI continue.

## 2. Project XR configuration (manual one-time steps)

These are project-wide settings and were NOT changed automatically.

1. **Edit > Project Settings > XR Plug-in Management**
   - **PC, Mac & Linux Standalone** tab: enable **OpenXR** (Quest Link / PC VR).
   - **Android** tab: enable **OpenXR** (standalone Quest).
2. **XR Plug-in Management > OpenXR**
   - Add **Meta Quest Touch Pro Controller Profile** and/or **Oculus Touch Controller Profile** under *Enabled Interaction Profiles* (both platforms).
   - Android: enable the **Meta Quest Support** feature group.
3. **Project Validation** (same window, *Project Validation*): click **Fix All**.
4. Input System: `Active Input Handling` is already *Input System Package (New)*. Keep it.
5. Enabling XR Plug-in Management with the desktop scenes: Desktop scenes keep working; OpenXR only starts when a VR headset/runtime is active.

## 3. Quest Link (PC) testing

1. Install the Meta Quest app (Windows), connect Quest 2/3 by USB-C or Air Link, enable Link.
2. In the Meta Quest desktop app: Settings > General > set **Meta Quest Link** as the active OpenXR runtime.
3. Unity: PC standalone OpenXR enabled (step 2.1). Open `VRInputTestScene`, press Play.
4. In the scene click **-> VR** in the *Platform Switch Test* panel (or run the scene with `startInVR`), put on the headset.

## 4. Standalone Android APK

1. Install Android Build Support (Unity Hub > Installs > Add modules: Android SDK/NDK, OpenJDK).
2. File > Build Profiles > Android > Switch Platform. Player Settings: Minimum API 29+, Scripting Backend **IL2CPP**, ARM64 only, Graphics API **Vulkan** or OpenGLES3.
3. Add `VRInputTestScene` to the build list. XR Plug-in Management > Android > OpenXR + Meta Quest feature.
4. Enable Developer Mode on the headset (Meta Horizon phone app), connect USB, accept the debug prompt.
5. Tick **Development Build**. The test scripts (`CompanyCore.Input.Tests` assembly) are compiled only in the Editor and in development builds; in a release build the test scene components are missing.
6. Build And Run. No special Android permissions are required for controller input.

## 5. Without a headset

Enable `XR Device Simulator (enable for headset-less testing)` in `VRInputTestScene`, press Play, then
switch to VR. Results obtained this way are **simulator results**, not headset results.

## 6. Switching platforms

`InputManager.SwitchPlatform(...)` switches the *input provider only*. It does not start/stop the OpenXR runtime
or activate rigs/cameras/AudioListeners. `InputPlatformSwitchTest` toggles two rigs in the test scene only;
a production `PlayerPlatformController` is a proposal pending approval (see the Phase 07 report).
