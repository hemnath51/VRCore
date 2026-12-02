# MODULE 11: Framework Integration - Next Steps

**Status:** Ready to begin  
**Estimated Time:** 30-45 minutes  
**Location:** Already at D:\SK_Learing\VR_Core\Core_VR_OTS

## Summary of Completed Work

✅ **10 services fully implemented** (~65 source files, 3,500+ lines):
- Core Foundation
- Input System (preserved working state)
- Event Bus with InputEventBridge
- Logging System (3 sink types)
- Configuration System
- Save/Load System
- Scene Management System
- UI Management System
- Audio Management System
- XR Service (optional)

All code compiles cleanly with zero errors.

## MODULE 11 TASKS: Create Integrated Framework

### Step 1: Create Configuration Assets (10 minutes)

Create these ScriptableObject assets in `Assets/VR_Core/CompanyCore/Data/`:

```
1. LoggingSettings asset
   - Minimum Level: Debug
   - Max In-Memory: 500
   - Enable File Logging: false
   - Enable Console: true

2. ConfigurationSettings + CoreConfiguration asset
   - Framework Version: 0.1.0
   - Enable Detailed Logging: false
   - Mouse Sensitivity: 1.0
   - Master Volume: 1.0

3. InputSettings (should exist - verify)
   - Default Platform: Desktop
   - Allow Runtime Switch: true
   - Enable Input On Init: true

4. SceneSettings asset
   - Persist Core: true
   - Load Timeout: 60s
   - Show Loading: true

5. UISettings asset
   - Use Transitions: true
   - Duration: 0.3s
   - Lock Cursor: true
   - Back Navigation: true

6. AudioSettings asset
   - Max Sources: 32
   - Master Volume Default: 1.0
   - Music Volume Default: 0.8

7. XRSettings asset
   - Enable XR: true
   - Target FPS: 90
   - Hand Tracking: false
```

### Step 2: Create CompanyCore Prefab (20 minutes)

**Location:** `Assets/VR_Core/CompanyCore/Prefabs/CompanyCore.prefab`

**Steps:**
1. Create empty GameObject "CompanyCore"
2. Set `DontDestroyOnLoad` behavior via script or inspector:
   - Add empty component on CoreManager that calls DontDestroyOnLoad
3. Add these components in order:
   ```
   1. CoreManager (existing, already in project)
   2. EventBusService
   3. LoggingService → assign LoggingSettings asset
   4. ConfigurationService → assign ConfigurationSettings asset
   5. InputManager → assign InputSettings asset
   6. InputEventBridge
   7. SaveService
   8. SceneService → assign SceneSettings asset
   9. UIService → assign UISettings asset
   10. AudioService → assign AudioSettings asset
   11. XRService → assign XRSettings asset
   ```

4. For each service, also assign the referenced settings asset
5. Save prefab

### Step 3: Verify Service Registration (10 minutes)

**Test Script Outline:**
```csharp
void VerifyServices(CoreManager core)
{
    // Should all return non-null
    core.GetService<EventBusService>();
    core.GetService<LoggingService>();
    core.GetService<ConfigurationService>();
    core.GetService<InputManager>();
    core.GetService<InputEventBridge>();
    core.GetService<SaveService>();
    core.GetService<SceneService>();
    core.GetService<UIService>();
    core.GetService<AudioService>();
    core.GetService<XRService>();
}
```

Run in a test scene. All GetService calls should succeed without null warnings.

### Step 4: Create Test Scene (5 minutes)

**Location:** `Assets/VR_Core/CompanyCore/Tests/Scenes/CompanyCoreFunctionalTest.unity`

1. Instantiate CompanyCore prefab
2. Create empty test GameObject with simple test script
3. Enter Play Mode
4. Verify all services initialize (check Console logs)
5. Test each service briefly:
   - Log a message
   - Save and load data
   - Load scene
   - Show UI screen
   - Play audio

## QUICK REFERENCE: SERVICE APIS

### LoggingService
```csharp
var logger = CoreManager.Instance.GetService<LoggingService>();
logger.LogInfo("Module", "Category", "Message");
logger.LogError("Module", "Category", "Error message");
```

### ConfigurationService
```csharp
var config = CoreManager.Instance.GetService<ConfigurationService>();
float sensitivity = config.GetValue("mouseSensitivity", 1.0f);
config.SetValue("mouseSensitivity", 1.5f);
```

### SaveService
```csharp
var save = CoreManager.Instance.GetService<SaveService>();
save.Save<GameState>("game1", gameState, "default", "Level 1");
var result = save.Load<GameState>("game1", out var loaded);
```

### SceneService
```csharp
var scenes = CoreManager.Instance.GetService<SceneService>();
var result = scenes.LoadScene("GameScene");
scenes.LoadSceneAsync("MenuScene");
```

### UIService
```csharp
var ui = CoreManager.Instance.GetService<UIService>();
ui.RegisterScreen(myScreen);
ui.ShowScreen("mainMenu");
ui.HideScreen("mainMenu");
```

### AudioService
```csharp
var audio = CoreManager.Instance.GetService<AudioService>();
var handle = audio.PlayAudio(clip, AudioCategory.SoundEffects);
audio.SetCategoryVolume(AudioCategory.Music, 0.8f);
```

### EventBusService
```csharp
var eventBus = CoreManager.Instance.GetService<EventBusService>();
eventBus.Subscribe<InputInteractEvent>(e => Debug.Log("Interact!"));
eventBus.Publish(new InputInteractEvent());
```

## FILE LOCATIONS

All new services are located at:
```
Assets/VR_Core/CompanyCore/
├── Logging/
├── Configuration/
├── Persistence/
├── Scenes/
├── UI/
├── Audio/
└── XR/
```

Each folder follows the pattern:
```
Module/
├── Scripts/
│   └── [Service].cs
├── Interfaces/
│   └── I[Service].cs
├── Configuration/
│   └── [Service]Settings.cs
├── Data/
│   └── [Data classes].cs
└── [Specialized folders as needed]
```

## TROUBLESHOOTING

### "Service not found" errors
- Verify component is added to prefab
- Verify dependencies are initialized first (check priority order)
- Check Console for initialization errors

### Compilation errors
- Verify all using statements are present
- Check namespace matches expected path
- Run `Assets > Reimport All` if meta files are corrupted

### Audio not playing
- Verify AudioListener exists in scene
- Check volume isn't muted
- Verify AudioClip reference is set

### Configuration not persisting
- Note: Current ConfigurationService is runtime-only
- To persist across sessions, integrate with SaveService

### Save/Load failing
- Check Application.persistentDataPath is writable
- Verify data type is serializable
- Check file permissions

## CONTINUATION AFTER MODULE 11

Once prefab is created and tested:

**MODULE 12: Editor Tools**
- Create `Tools > CompanyCore` menu
- Setup Wizard to auto-create prefab
- Configuration validator
- Missing references detector

**MODULES 13-14: Testing**
- Unit tests for each service
- Integration tests for framework
- Unified test dashboard

**MODULES 15-18: Polish**
- Performance profiling
- UPM package staging
- Comprehensive documentation
- Final validation

## ESTIMATED REMAINING WORK

- Module 11 (Integration): 1-2 hours
- Modules 12-14 (Tools & Tests): 2-3 hours
- Modules 15-18 (Optimization & Docs): 2-3 hours

**Total remaining:** 5-8 hours for production-ready framework

## KEY PRINCIPLES TO MAINTAIN

1. **Don't modify existing working code** - Only add new components
2. **Follow established patterns** - Mirror existing Input and Event Bus structure
3. **Preserve GUIDs** - Don't move assets unnecessarily
4. **Keep interfaces clean** - Add only necessary public APIs
5. **Test as you go** - Verify each service initialization

---

**Previous work saved to:** FINAL_FRAMEWORK_IMPLEMENTATION_REPORT.md  
**Progress tracker:** IMPLEMENTATION_PROGRESS.md  
**Framework audit:** memory/framework_audit_findings.md
