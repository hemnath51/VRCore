#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.XR.Management;
using UnityEditor.XR.Management.Metadata;
using UnityEngine;
using UnityEngine.XR.Management;
using UnityEngine.XR.OpenXR;

namespace CompanyCore.Tests.EditorTools
{
    /// <summary>
    /// One-click XR project configuration for Phase 07 testing:
    ///  - XR Plug-in Management: OpenXR loader for PC Standalone and Android.
    ///  - OpenXR interaction profiles: Oculus Touch, Meta Quest Touch Pro/Plus.
    ///  - Meta Quest Support feature on Android.
    /// Idempotent (safe to run repeatedly). Does not change any scene or script.
    /// NOTE: with OpenXR enabled, entering Play Mode tries to start the active OpenXR runtime.
    /// With no runtime the loader logs an initialization error and Desktop play still works;
    /// with Quest Link / Oculus runtime active, the Game view renders to the headset.
    /// </summary>
    public static class XRProjectSetup
    {
        private const string OpenXRLoaderType = "UnityEngine.XR.OpenXR.OpenXRLoader";
        private const string SettingsAssetPath = "Assets/XR/XRGeneralSettingsPerBuildTarget.asset";

        // Quest 2 = Oculus Touch; Quest 3 = Meta Quest Touch Plus (falls back to Oculus Touch).
        private static readonly string[] ProfileTypeNames =
        {
            "OculusTouchControllerProfile",
            "MetaQuestTouchPlusControllerProfile"
        };

        private const string InteractionLayerAssetPath =
            "Assets/XRI/Settings/Resources/InteractionLayerSettings.asset";
        private const int TeleportLayerIndex = 31;

        [MenuItem("CompanyCore/Testing/Enable OpenXR (Desktop + Android)")]
        public static void EnableOpenXR()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.LogError("[XRProjectSetup] Exit Play Mode first.");
                return;
            }

            var perTarget = GetOrCreatePerBuildTargetSettings();
            if (perTarget == null)
            {
                Debug.LogError("[XRProjectSetup] Could not create XR General Settings.");
                return;
            }

            var report = new List<string>();

            ConfigureGroup(perTarget, BuildTargetGroup.Standalone, report, false);
            ConfigureGroup(perTarget, BuildTargetGroup.Android, report, true);

            ApplyRunInBackground(report);
            ApplyTeleportInteractionLayer(report);

            EditorUtility.SetDirty(perTarget);
            AssetDatabase.SaveAssets();

            Debug.Log("[XRProjectSetup] Done:\n - " + string.Join("\n - ", report));
        }

        // XR Plug-in Management validation: Run In Background must be on (or Input System
        // background behaviour changed) to avoid head-locked rendering when focus is lost.
        private static void ApplyRunInBackground(List<string> report)
        {
            if (PlayerSettings.runInBackground)
            {
                report.Add("Run In Background: already enabled.");
                return;
            }

            PlayerSettings.runInBackground = true;
            report.Add("Run In Background: enabled.");
        }

        // XRI Starter Assets expect XR Interaction Layer 31 to be named "Teleport".
        // These are XR Interaction Layers (InteractionLayerSettings), not Unity Physics layers.
        // Only an EMPTY layer 31 is named; an existing different name is never overwritten.
        private static void ApplyTeleportInteractionLayer(List<string> report)
        {
            var asset = AssetDatabase.LoadAssetAtPath<ScriptableObject>(InteractionLayerAssetPath);
            if (asset == null)
            {
                report.Add("Interaction Layers: settings asset not found at " + InteractionLayerAssetPath);
                return;
            }

            var so = new SerializedObject(asset);
            SerializedProperty names = so.FindProperty("m_LayerNames");
            if (names == null || !names.isArray || names.arraySize <= TeleportLayerIndex)
            {
                report.Add("Interaction Layers: unexpected settings layout, left unchanged.");
                return;
            }

            SerializedProperty slot = names.GetArrayElementAtIndex(TeleportLayerIndex);
            string current = slot.stringValue;

            if (current == "Teleport")
            {
                report.Add("Interaction Layer 31: already 'Teleport'.");
                return;
            }

            if (!string.IsNullOrEmpty(current))
            {
                report.Add($"Interaction Layer 31 is already used as '{current}'; left unchanged.");
                return;
            }

            slot.stringValue = "Teleport";
            so.ApplyModifiedProperties();
            EditorUtility.SetDirty(asset);
            AssetDatabase.SaveAssets();
            report.Add("Interaction Layer 31: set to 'Teleport'.");
        }

        /// <summary>
        /// Read-only: logs the XR Project Validation failures per platform by calling the same
        /// (internal) check the Project Validation window uses. Changes nothing.
        /// </summary>
        [MenuItem("CompanyCore/Testing/Report XR Project Validation")]
        public static void ReportValidation()
        {
            Type validator = Type.GetType("Unity.XR.CoreUtils.Editor.BuildValidator, Unity.XR.CoreUtils.Editor");
            var method = validator?.GetMethod(
                "GetCurrentValidationIssues",
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static);

            if (method == null)
            {
                Debug.LogWarning("[XRProjectSetup] Validation API not found; open Project Settings > XR Plug-in Management > Project Validation.");
                return;
            }

            foreach (BuildTargetGroup group in new[] { BuildTargetGroup.Standalone, BuildTargetGroup.Android })
            {
                var failures = Activator.CreateInstance(method.GetParameters()[0].ParameterType);
                method.Invoke(null, new object[] { failures, group });

                var lines = new List<string>();
                foreach (object rule in (System.Collections.IEnumerable)failures)
                {
                    object message = rule.GetType().GetProperty("Message")?.GetValue(rule);
                    lines.Add(message?.ToString());
                }

                Debug.Log($"[XRProjectSetup] Validation {group}: {lines.Count} issue(s)" +
                          (lines.Count > 0 ? "\n - " + string.Join("\n - ", lines) : ""));
            }
        }

        private static XRGeneralSettingsPerBuildTarget GetOrCreatePerBuildTargetSettings()
        {
            EditorBuildSettings.TryGetConfigObject(
                XRGeneralSettings.k_SettingsKey, out XRGeneralSettingsPerBuildTarget existing);

            if (existing != null)
                return existing;

            var guids = AssetDatabase.FindAssets("t:XRGeneralSettingsPerBuildTarget");
            if (guids.Length > 0)
            {
                existing = AssetDatabase.LoadAssetAtPath<XRGeneralSettingsPerBuildTarget>(
                    AssetDatabase.GUIDToAssetPath(guids[0]));
            }

            if (existing == null)
            {
                existing = ScriptableObject.CreateInstance<XRGeneralSettingsPerBuildTarget>();
                AssetDatabase.CreateAsset(existing, SettingsAssetPath);
                AssetDatabase.SaveAssets();
            }

            EditorBuildSettings.AddConfigObject(XRGeneralSettings.k_SettingsKey, existing, true);
            return existing;
        }

        private static void ConfigureGroup(
            XRGeneralSettingsPerBuildTarget perTarget,
            BuildTargetGroup group,
            List<string> report,
            bool questFeature)
        {
            try
            {
                if (!perTarget.HasSettingsForBuildTarget(group))
                    perTarget.CreateDefaultSettingsForBuildTarget(group);

                if (!perTarget.HasManagerSettingsForBuildTarget(group))
                    perTarget.CreateDefaultManagerSettingsForBuildTarget(group);

                XRGeneralSettings general = perTarget.SettingsForBuildTarget(group);
                general.InitManagerOnStart = true;

                XRManagerSettings manager = perTarget.ManagerSettingsForBuildTarget(group);

                bool hasLoader = false;
                foreach (var loader in manager.activeLoaders)
                {
                    if (loader != null && loader.GetType().FullName == OpenXRLoaderType)
                        hasLoader = true;
                }

                if (!hasLoader && !XRPackageMetadataStore.AssignLoader(manager, OpenXRLoaderType, group))
                {
                    report.Add($"{group}: FAILED to assign OpenXR loader.");
                    return;
                }

                report.Add($"{group}: OpenXR loader enabled.");

                EnableFeatures(group, questFeature, report);
                EditorUtility.SetDirty(manager);
                EditorUtility.SetDirty(general);
            }
            catch (Exception ex)
            {
                report.Add($"{group}: skipped ({ex.GetType().Name}: {ex.Message})");
            }
        }

        private static void EnableFeatures(BuildTargetGroup group, bool questFeature, List<string> report)
        {
            OpenXRSettings settings = OpenXRSettings.GetSettingsForBuildTargetGroup(group);
            if (settings == null)
            {
                report.Add($"{group}: OpenXR settings not available yet.");
                return;
            }

            var enabled = new List<string>();

            foreach (var feature in settings.GetFeatures())
            {
                if (feature == null)
                    continue;

                string typeName = feature.GetType().Name;
                bool wanted = Array.IndexOf(ProfileTypeNames, typeName) >= 0 ||
                              (questFeature && typeName == "MetaQuestFeature");

                if (!wanted || feature.enabled)
                    continue;

                feature.enabled = true;
                EditorUtility.SetDirty(feature);
                enabled.Add(typeName);
            }

            EditorUtility.SetDirty(settings);
            report.Add($"{group}: features enabled now: {(enabled.Count == 0 ? "none (already set or unavailable)" : string.Join(", ", enabled))}");
        }
    }
}
#endif
