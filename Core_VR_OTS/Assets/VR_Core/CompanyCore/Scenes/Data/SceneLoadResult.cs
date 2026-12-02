using System;
using UnityEngine.SceneManagement;

namespace CompanyCore.Scenes
{
    public readonly struct SceneLoadResult
    {
        public bool Success { get; }

        public Scene LoadedScene { get; }

        public string SceneName { get; }

        public Exception Exception { get; }

        public string ErrorMessage { get; }

        public SceneLoadResult(
            bool success,
            Scene loadedScene = default,
            string sceneName = "",
            Exception exception = null,
            string errorMessage = "")
        {
            Success = success;
            LoadedScene = loadedScene;
            SceneName = sceneName;
            Exception = exception;
            ErrorMessage = errorMessage;
        }

        public static SceneLoadResult CreateSuccess(Scene scene, string sceneName)
            => new(true, scene, sceneName);

        public static SceneLoadResult CreateFailure(
            string sceneName,
            Exception exception,
            string errorMessage)
            => new(false, default, sceneName, exception, errorMessage);
    }
}
