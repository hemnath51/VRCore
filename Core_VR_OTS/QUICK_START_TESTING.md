# Quick Start: Testing the Unified Input Dashboard

## TL;DR
1. Rebuild scenes via menu
2. Open scenes in Play Mode
3. Verify dashboard appears
4. Run lifecycle tests

## Detailed Steps

### 1. Rebuild Scenes (5 minutes)
In Unity Editor:
```
Menu: CompanyCore > Testing > Setup Desktop Input Test Scene
Wait for console message "Scene created"

Menu: CompanyCore > Testing > Setup VR Input Test Scene  
Wait for console message "Scene created"
```

### 2. Test Desktop Scene (3 minutes)
```
File > Open Scene > InputTestScene.unity
Ctrl+P (Enter Play Mode)

Observe: Dashboard with [Desktop] [VR] [Lifecycle] [Events] tabs

Test Each Tab:
  Desktop Tab:
    - Press W/A/S/D → verify movement display
    - Move mouse → verify look display
    - Click "-> VR" button → platform switches
    
  VR Tab:
    - Should show "VRInputTest component not found" (expected)
    
  Lifecycle Tab:
    - Click "Run All Tests"
    - Should show: "Passed 26   Failed 0   Pending 2"
    
  Events Tab:
    - Press E → Interact count increases
    - Press Space → Jump count increases
    - Press Esc → Pause count increases
    - Genuine duplicate callbacks should be 0
```

### 3. Test VR Scene (3 minutes)
```
File > Open Scene > VRInputTestScene.unity
Ctrl+P (Enter Play Mode)

Observe: Dashboard appears (same as Desktop)
Verify: Scene hierarchy has InputTests/InputEventTester

Test Lifecycle Tab:
  - Click "Run All Tests"
  - Should show: "Passed 24   Failed 0   Pending 2"
  - (Previously showed Pending 4)
```

### 4. Verify Non-Overlapping UI (1 minute)
```
Press Escape or Ctrl+P to exit Play Mode

Select: InputDebugDashboard in scene hierarchy
Inspector: Uncheck "Disable Component GUI"
Ctrl+P (Enter Play Mode)

Observe: Both dashboard AND individual test panels visible
Conclusion: Both can coexist, but dashboard is cleaner
```

## Expected Results

✓ Dashboard appears with organized tabs  
✓ No overlapping panels  
✓ Desktop scene: 26 tests pass  
✓ VR scene: 24 tests pass, InputEventTest component present  
✓ Event counters work for Interact/Jump/Pause  
✓ Platform switching works (Desktop ↔ VR)  
✓ Manual input (keyboard) is detected and displayed  

## Troubleshooting

**Q: Dashboard doesn't appear**  
A: Check that InputDebugDashboard component exists in scene hierarchy (should be under InputTests group)

**Q: Old overlapping panels still visible**  
A: Select InputDebugDashboard, check that "Disable Component GUI" is set to TRUE

**Q: Lifecycle tests show wrong numbers**  
A: Close other scenes first, then rebuild the specific scene you're testing

**Q: Can't find scenes to open**  
A: Path should be: Assets > VR_Core > CompanyCore > Input > Tests > Scenes > InputTestScene.unity

## Modified Files

```
✓ Created: Assets/VR_Core/CompanyCore/Input/Tests/Manual/InputDebugDashboard.cs
✓ Modified: Assets/VR_Core/CompanyCore/Input/Tests/Editor/VRInputTestSceneSetup.cs
✓ Modified: Assets/VR_Core/CompanyCore/Input/Tests/Editor/InputTestSceneSetup.cs
✓ Rebuilt: Assets/VR_Core/CompanyCore/Input/Tests/Scenes/InputTestScene.unity
✓ Rebuilt: Assets/VR_Core/CompanyCore/Input/Tests/Scenes/VRInputTestScene.unity
```

## Still Pending (Hardware Dependent)

- Gamepad analog stick input
- Meta Quest headset tracking
- Meta Quest controller tracking

These require physical hardware to test and will remain "Pending" until hardware is available.

---

**Total Setup Time:** ~15 minutes  
**Total Test Time:** ~10 minutes  
**Hardware Required:** None (software-based tests only)
