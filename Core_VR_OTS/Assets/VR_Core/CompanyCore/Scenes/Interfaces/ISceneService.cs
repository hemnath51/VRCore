using System;
using UnityEngine.SceneManagement;

namespace CompanyCore.Scenes
{
    public interface ISceneService
    {
        SceneLoadResult LoadScene(string sceneName, bool additive = false);

        SceneLoadResult LoadSceneAsync(string sceneName, bool additive = false);

        bool UnloadScene(string sceneName);

        bool UnloadSceneAsync(string sceneName);

        Scene GetSceneByName(string sceneName);

        void RegisterSceneLoadedListener(Action<SceneLoadResult> listener);

        void UnregisterSceneLoadedListener(Action<SceneLoadResult> listener);

        void RegisterSceneUnloadedListener(Action<string> listener);

        void UnregisterSceneUnloadedListener(Action<string> listener);
    }
}
