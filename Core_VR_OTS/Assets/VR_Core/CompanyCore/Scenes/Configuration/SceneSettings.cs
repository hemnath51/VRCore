using UnityEngine;

namespace CompanyCore.Scenes
{
    [CreateAssetMenu(
        fileName = "SceneSettings",
        menuName = "CompanyCore/Scenes/SceneSettings")]
    public class SceneSettings : ScriptableObject
    {
        [Header("Scene Management")]
        [SerializeField]
        private bool persistCoreBetweenScenes = true;

        [SerializeField]
        private float sceneLoadTimeoutSeconds = 60f;

        [Header("Loading Screen")]
        [SerializeField]
        private bool showLoadingScreen = true;

        [SerializeField]
        private float loadingScreenMinDurationSeconds = 0.5f;

        public bool PersistCoreBetweenScenes =>
            persistCoreBetweenScenes;

        public float SceneLoadTimeoutSeconds =>
            sceneLoadTimeoutSeconds;

        public bool ShowLoadingScreen =>
            showLoadingScreen;

        public float LoadingScreenMinDurationSeconds =>
            loadingScreenMinDurationSeconds;
    }
}
