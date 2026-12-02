using UnityEngine.SceneManagement;

namespace CompanyCore.Scenes
{
    public readonly struct SceneLoadRequest
    {
        public string SceneName { get; }

        public LoadSceneMode LoadMode { get; }

        public bool ActivateScene { get; }

        public int TimeoutSeconds { get; }

        public SceneLoadRequest(
            string sceneName,
            LoadSceneMode loadMode = LoadSceneMode.Single,
            bool activateScene = true,
            int timeoutSeconds = 60)
        {
            SceneName = sceneName;
            LoadMode = loadMode;
            ActivateScene = activateScene;
            TimeoutSeconds = timeoutSeconds;
        }
    }
}
