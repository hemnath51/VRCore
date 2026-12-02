# Manual Dashboard Integration Instructions

## Overview
The InputDebugDashboard has been created and an integration script is now in place. Follow these steps to integrate it into your actual test scenes.

## Files Ready for Integration

**Created:**
- `Assets/VR_Core/CompanyCore/Input/Tests/Manual/InputDebugDashboard.cs`
- `Assets/VR_Core/CompanyCore/Input/Tests/Editor/IntegrateDashboardToScene.cs` (menu items)
- `Assets/VR_Core/CompanyCore/Input/Tests/Manual/ImplementationVerifier.cs`

**Modified:**
- `Assets/VR_Core/CompanyCore/Input/Tests/Editor/VRInputTestSceneSetup.cs`
- `Assets/VR_Core/CompanyCore/Input/Tests/Editor/InputTestSceneSetup.cs`

## Step-by-Step Integration

### Step 1: Open Unity Editor
- Ensure your Unity project is loaded
- Wait for all scripts to compile (check console for any errors)

### Step 2: Integrate Desktop Scene Dashboard

**In Unity Editor Menu Bar:**
```
CompanyCore > Testing > Integrate Dashboard to Desktop Scene
```

**Expected Console Output:**
```
[IntegrateDashboard] Added InputDebugDashboard GameObject
[IntegrateDashboard] Added InputDebugDashboard component
[IntegrateDashboard] Wired eventTest
[IntegrateDashboard] Wired lifecycleTest
[IntegrateDashboard] Wired movementTest
[IntegrateDashboard] Wired lookTest
[IntegrateDashboard] Wired platformSwitchTest
[IntegrateDashboard] Dashboard fully configured for Desktop scene
[IntegrateDashboard] Desktop scene updated with unified dashboard.
```

**Verification:**
- Check scene file: `Assets/VR_Core/CompanyCore/Input/Tests/Scenes/InputTestScene.unity`
- In Hierarchy, you should see: `InputTests > InputDebugDashboard`

### Step 3: Integrate VR Scene Dashboard

**In Unity Editor Menu Bar:**
```
CompanyCore > Testing > Integrate Dashboard to VR Scene
```

**Expected Console Output:**
```
[IntegrateDashboard] Added InputEventTest component to VR scene
[IntegrateDashboard] Wired InputEventTest to InputLifecycleTest
[IntegrateDashboard] Added InputDebugDashboard GameObject
[IntegrateDashboard] Added InputDebugDashboard component
[IntegrateDashboard] Wired eventTest
[IntegrateDashboard] Wired lifecycleTest
[IntegrateDashboard] Wired vrInputTest
[IntegrateDashboard] Wired platformSwitchTest
[IntegrateDashboard] Dashboard fully configured for VR scene
[IntegrateDashboard] VR scene updated with unified dashboard.
```

**Verification:**
- Check scene file: `Assets/VR_Core/CompanyCore/Input/Tests/Scenes/VRInputTestScene.unity`
- In Hierarchy, you should see: `InputTests > InputEventTester` (NEW)
- In Hierarchy, you should see: `InputTests > InputDebugDashboard` (NEW)

### Step 4: Test Desktop Scene

1. **Open Scene:** `Assets/VR_Core/CompanyCore/Input/Tests/Scenes/InputTestScene.unity`
2. **Enter Play Mode:** Press Ctrl+P or click Play button
3. **Observe Dashboard:**
   - Should see unified panel at top-left with tabs
   - Tabs: [Desktop] [VR] [Lifecycle] [Events]
   - Green highlight on active tab
4. **Test Each Tab:**
   - **Desktop Tab:** Shows Movement, Look, Platform Switch controls
   - **VR Tab:** Shows "VRInputTest component not found" (expected for desktop)
   - **Lifecycle Tab:** Shows test counts, Run/Reset buttons
   - **Events Tab:** Shows event counters

**Expected Result:**
```
✓ Dashboard visible
✓ 4 tabs functional
✓ No overlapping panels
✓ Single unified UI
✓ Lifecycle tests show: Passed 26 / Failed 0 / Pending 2
```

### Step 5: Test VR Scene

1. **Open Scene:** `Assets/VR_Core/CompanyCore/Input/Tests/Scenes/VRInputTestScene.unity`
2. **Verify Scene Structure:**
   - Expand InputTests in Hierarchy
   - Confirm: `InputEventTester` exists (this was added)
   - Confirm: `InputDebugDashboard` exists (this was added)
3. **Enter Play Mode:** Press Ctrl+P
4. **Observe Dashboard:** Same as desktop - 4 tabs, no overlapping panels
5. **Click Lifecycle Tab:**
   - Click "Run All Tests"
   - Check results:
     - Should show: **Passed 24 / Failed 0 / Pending 2**
     - (Previously showed Pending 4 - now improved!)

**Expected Result:**
```
✓ Dashboard visible
✓ InputEventTester present in scene
✓ 4 tabs functional
✓ No overlapping panels
✓ Lifecycle tests show: Passed 24 / Failed 0 / Pending 2 (IMPROVED)
✓ Event detection working
```

### Step 6: Verify No Overlapping Panels

1. **Exit Play Mode:** Press Ctrl+P again
2. **Select Dashboard:** Click `InputTests > InputDebugDashboard` in Hierarchy
3. **Inspector:** Uncheck `Disable Component GUI`
4. **Enter Play Mode**
5. **Observe:** You should now see BOTH the unified dashboard AND individual test panels
   - This proves backward compatibility
   - Both can coexist, but dashboard is cleaner
6. **Re-enable GUI Suppression:** Check `Disable Component GUI` again

## Scene Hierarchy After Integration

### Desktop Scene (InputTestScene.unity)
```
Scene Root
├── CompanyCore
├── Main Camera
├── Directional Light
├── Plane
└── InputTests (GROUP)
    ├── InputTestPlayer (Movement + Look components)
    ├── InputEventTester (Event detection)
    ├── InputLifecycleTester (Test suite runner)
    └── InputDebugDashboard ← NEW (unified UI with tabs)
```

### VR Scene (VRInputTestScene.unity)
```
Scene Root
├── CompanyCore
├── Lighting
├── DesktopPlayer
├── VRPlayer
├── XR Interaction Manager
├── XRI Input Action Manager
├── EventSystem
├── XR Device Simulator
├── Environment
├── Interaction Objects
├── World-space Canvas
└── InputTests (GROUP)
    ├── InputEventTester ← NEW (was missing)
    ├── VRInputTester
    ├── PlatformSwitchTester
    ├── InputLifecycleTester
    └── InputDebugDashboard ← NEW (unified UI with tabs)
```

## Dashboard Tab Details

### Desktop Tab
- **Movement Test**: W/S/A/D status and diagonal detection
- **Look Test**: Mouse X/Y rotation status
- **Platform Switch**: Buttons to switch between Desktop and VR

### VR Tab
- **Device Status**: Headset available, controller tracking
- **Input State**: Current Move/Look values

### Lifecycle Tab
- **Test Results**: "Passed X Failed Y Pending Z" display
- **Run All Tests**: Button to execute full test suite
- **Reset**: Button to reset state
- **Summary**: Text output of test results

### Events Tab
- **Interact Count**: E key presses
- **Jump Count**: Space key presses
- **Pause Count**: Esc key presses
- **Duplicate Detection**: Genuine duplicate callbacks (should be 0)
- **Reset**: Clear counters

## Troubleshooting

### Dashboard Not Visible
- **Check 1:** Hierarchy has `InputTests > InputDebugDashboard`
- **Check 2:** Component enabled (green checkbox)
- **Check 3:** `Disable Component GUI` is checked (should suppress old panels)
- **Check 4:** Screen resolution not too small (dashboard is 900x500 at 10,60)

### Individual Panels Still Visible
- **Solution:** Make sure `Disable Component GUI` on dashboard is checked
- **Alternative:** You can uncheck to see both (for debugging)

### InputEventTest Missing in VR
- **Solution:** Run "Integrate Dashboard to VR Scene" menu again
- **Verify:** Should see message "Added InputEventTest component to VR scene"

### Tests Showing Wrong Counts
- **Solution:** Ensure dashboard is properly wired to test components
- **Verify:** Inspector on dashboard shows all component references filled

## Expected Test Results After Integration

| Metric | Desktop | VR |
|--------|---------|-----|
| Passed | 26 | 24 |
| Failed | 0 | 0 |
| Pending | 2 | 2 (↓ from 4) |
| Overlapping Panels | None | None |
| Dashboard | Visible | Visible |
| InputEventTest | Present | Present |

## Remaining Pending Tests

| Test | Hardware | Status |
|------|----------|--------|
| Gamepad analog | Requires controller | Pending |
| Asset cleanup | Auto-resolves after 2-3 frames | Pending |
| VR device tracking | Requires Quest headset | Pending |
| VR controller tracking | Requires Quest controllers | Pending |

## Menu Items Available

After integration script is in place, these menu items are available:

```
CompanyCore > Testing > Integrate Dashboard to Current Scene
                     > Integrate Dashboard to Desktop Scene
                     > Integrate Dashboard to VR Scene
```

Use these to update scenes at any time (safe to run multiple times).

## Final Verification Checklist

- [ ] Desktop scene has InputDebugDashboard in Hierarchy
- [ ] VR scene has InputEventTester in Hierarchy
- [ ] VR scene has InputDebugDashboard in Hierarchy
- [ ] Dashboard visible in Play Mode
- [ ] All 4 tabs clickable
- [ ] No overlapping individual panels
- [ ] Desktop tests: 26 passed
- [ ] VR tests: 24 passed, **2 pending (not 4)**
- [ ] Event counters increment on key press
- [ ] Platform switching works (Desktop ↔ VR)

## Next Steps

1. ✅ All scripts created and placed
2. ✅ Integration script with menu items in place
3. → Run menu items to integrate into actual scenes
4. → Enter Play Mode and verify dashboard
5. → Confirm improved test results
6. → Report final status

---

**Integration Date:** 2026-11-25  
**Status:** Ready for manual menu integration
