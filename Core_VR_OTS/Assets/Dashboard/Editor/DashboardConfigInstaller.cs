using UnityEditor;
using UnityEngine;

namespace VRCore.Dashboard.Editor
{
    /// <summary>Creates Assets/Dashboard/Resources/DashboardConfig.asset with default content and the project's existing images.</summary>
    [InitializeOnLoad]
    public static class DashboardConfigInstaller
    {
        private const string AssetPath = "Assets/Dashboard/Resources/DashboardConfig.asset";

        static DashboardConfigInstaller()
        {
            EditorApplication.delayCall += () => Ensure(false);
        }

        [MenuItem("Project Manager/Dashboard/Create Config Asset")]
        private static void CreateFromMenu() => Ensure(true);

        private static void Ensure(bool log)
        {
            var existing = AssetDatabase.LoadAssetAtPath<DashboardConfig>(AssetPath);
            if (existing != null)
            {
                // Older assets lack the module description/duration/objectives; fill only what is empty.
                if (existing.FillMissingModuleDetails())
                {
                    EditorUtility.SetDirty(existing);
                    AssetDatabase.SaveAssets();
                }
                if (log) Debug.Log("[Dashboard] Config asset already exists: " + AssetPath);
                return;
            }

            var config = ScriptableObject.CreateInstance<DashboardConfig>();
            config.ApplyDefaults();

            // Reuse the training photos already in the project; module 4 keeps the placeholder.
            AssignImage(config, 0, "Assets/UI/Login/Images/slide1.png");
            AssignImage(config, 1, "Assets/UI/Login/Images/slide3.png");
            AssignImage(config, 2, "Assets/UI/Login/Images/slide2.png");

            if (!AssetDatabase.IsValidFolder("Assets/Dashboard/Resources"))
                AssetDatabase.CreateFolder("Assets/Dashboard", "Resources");
            AssetDatabase.CreateAsset(config, AssetPath);
            AssetDatabase.SaveAssets();
            if (log) Debug.Log("[Dashboard] Created " + AssetPath);
        }

        private static void AssignImage(DashboardConfig config, int index, string path)
        {
            var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if (texture != null && index < config.modules.Count)
                config.modules[index].image = texture;
        }
    }
}
