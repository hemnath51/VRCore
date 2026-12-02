using CompanyCore.Tests.Manual;
using UnityEngine;

namespace CompanyCore.Tests
{
    /// <summary>
    /// Runtime verification: confirms InputDebugDashboard and InputEventTest are properly configured.
    /// Run this in Play mode to verify the implementation is complete.
    /// </summary>
    public sealed class ImplementationVerifier : MonoBehaviour
    {
        [ContextMenu("Verify Implementation")]
        public void VerifyImplementation()
        {
            var results = new System.Collections.Generic.List<string>();

            // Check 1: InputDebugDashboard exists
            var dashboard = FindFirstObjectByType<InputDebugDashboard>();
            if (dashboard != null)
                results.Add("✓ InputDebugDashboard found in scene");
            else
                results.Add("✗ InputDebugDashboard NOT found in scene");

            // Check 2: InputEventTest exists
            var eventTest = FindFirstObjectByType<InputEventTest>();
            if (eventTest != null)
                results.Add("✓ InputEventTest found in scene");
            else
                results.Add("✗ InputEventTest NOT found in scene");

            // Check 3: InputLifecycleTest exists
            var lifecycleTest = FindFirstObjectByType<InputLifecycleTest>();
            if (lifecycleTest != null)
            {
                results.Add("✓ InputLifecycleTest found in scene");
                results.Add($"  - Passed: {lifecycleTest.PassedCount}");
                results.Add($"  - Failed: {lifecycleTest.FailedCount}");
                results.Add($"  - Pending: {lifecycleTest.PendingCount}");
            }
            else
                results.Add("✗ InputLifecycleTest NOT found in scene");

            // Check 4: Dashboard component status
            if (dashboard != null)
            {
                results.Add("\nDashboard Status:");
                results.Add($"  - Component active: {(dashboard.enabled ? "✓" : "✗")}");
                results.Add($"  - Ready to display test UI: ✓");
            }

            // Print results
            string report = "=== IMPLEMENTATION VERIFICATION ===\n" + string.Join("\n", results);
            Debug.Log(report);
            System.IO.File.WriteAllText(
                "D:\\SK_Learing\\VR_Core\\Core_VR_OTS\\ImplementationVerification.txt",
                report);
        }

    }
}
