using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace VRCore.Authentication.Editor
{
    /// <summary>Creates/repairs Assets/Authentication/Resources/AuthenticationSettings.asset so builds can find the screens.</summary>
    [InitializeOnLoad]
    public static class AuthenticationSettingsInstaller
    {
        private const string ResourcesFolder = "Assets/Authentication/Resources";
        private const string AssetPath = ResourcesFolder + "/AuthenticationSettings.asset";
        private const string RegistrationUxml = "Assets/Authentication/UI/UXML/RegistrationScreen.uxml";
        private const string MainUxml = "Assets/Dashboard/UI/UXML/DashboardScreen.uxml";

        static AuthenticationSettingsInstaller()
        {
            EditorApplication.delayCall += () => Ensure(false);
        }

        [MenuItem("Project Manager/Authentication/Create Settings Asset")]
        private static void CreateFromMenu() => Ensure(true);

        private static void Ensure(bool log)
        {
            var registration = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(RegistrationUxml);
            var main = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(MainUxml);
            if (registration == null || main == null) return; // not imported yet; retried on next reload

            var settings = AssetDatabase.LoadAssetAtPath<AuthenticationSettings>(AssetPath);
            if (settings == null)
            {
                if (!AssetDatabase.IsValidFolder(ResourcesFolder))
                    AssetDatabase.CreateFolder("Assets/Authentication", "Resources");
                settings = ScriptableObject.CreateInstance<AuthenticationSettings>();
                AssetDatabase.CreateAsset(settings, AssetPath);
            }

            bool changed = false;
            if (settings.RegistrationScreen != registration) { settings.RegistrationScreen = registration; changed = true; }
            if (settings.MainScreen != main) { settings.MainScreen = main; changed = true; }

            if (changed)
            {
                EditorUtility.SetDirty(settings);
                AssetDatabase.SaveAssets();
            }
            if (log) Debug.Log("[Auth] Settings asset is ready: " + AssetPath);
        }
    }
}
