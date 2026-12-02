using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace CompanyCore.Scenes
{
    [DisallowMultipleComponent]
    public sealed class SceneService : MonoBehaviour,
        ICoreService,
        ISceneService
    {
        [Header("Configuration")]
        [SerializeField]
        private SceneSettings settings;

        private List<Action<SceneLoadResult>> sceneLoadedListeners;

        private List<Action<string>> sceneUnloadedListeners;

        private bool isInitialized;

        private string currentlyLoadingScene;

        public void Initialize(CoreManager core)
        {
            if (isInitialized)
                return;

            if (core == null)
                throw new ArgumentNullException(nameof(core));

            sceneLoadedListeners = new List<Action<SceneLoadResult>>();
            sceneUnloadedListeners = new List<Action<string>>();

            if (settings == null)
            {
                settings = Resources.Load<SceneSettings>("SceneSettings");

                if (settings == null)
                {
                    Debug.LogWarning(
                        "[SceneService] SceneSettings not found. Using defaults.");
                }
            }

            if (settings != null && settings.PersistCoreBetweenScenes)
            {
                if (core.gameObject != null)
                {
                    DontDestroyOnLoad(core.gameObject);
                }
            }

            isInitialized = true;

            Debug.Log("[SceneService] Initialized successfully.");
        }

        public SceneLoadResult LoadScene(string sceneName, bool additive = false)
        {
            if (!isInitialized)
                return SceneLoadResult.CreateFailure(
                    sceneName,
                    new InvalidOperationException("[SceneService] Service not initialized."),
                    "Service not initialized");

            if (string.IsNullOrEmpty(sceneName))
                return SceneLoadResult.CreateFailure(
                    sceneName,
                    new ArgumentNullException(nameof(sceneName)),
                    "Scene name cannot be null or empty");

            try
            {
                LoadSceneMode mode = additive ? LoadSceneMode.Additive : LoadSceneMode.Single;

                SceneManager.LoadScene(sceneName, mode);

                Scene loadedScene = SceneManager.GetSceneByName(sceneName);

                if (!loadedScene.IsValid())
                    return SceneLoadResult.CreateFailure(
                        sceneName,
                        new Exception("Scene load returned invalid scene"),
                        "Failed to load scene");

                Debug.Log($"[SceneService] Scene loaded: {sceneName}");

                NotifySceneLoaded(
                    SceneLoadResult.CreateSuccess(loadedScene, sceneName));

                return SceneLoadResult.CreateSuccess(loadedScene, sceneName);
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
                return SceneLoadResult.CreateFailure(
                    sceneName,
                    exception,
                    exception.Message);
            }
        }

        public SceneLoadResult LoadSceneAsync(string sceneName, bool additive = false)
        {
            if (!isInitialized)
                return SceneLoadResult.CreateFailure(
                    sceneName,
                    new InvalidOperationException("[SceneService] Service not initialized."),
                    "Service not initialized");

            if (string.IsNullOrEmpty(sceneName))
                return SceneLoadResult.CreateFailure(
                    sceneName,
                    new ArgumentNullException(nameof(sceneName)),
                    "Scene name cannot be null or empty");

            if (!string.IsNullOrEmpty(currentlyLoadingScene))
                Debug.LogWarning(
                    $"[SceneService] Scene already loading: {currentlyLoadingScene}");

            try
            {
                currentlyLoadingScene = sceneName;

                LoadSceneMode mode = additive ? LoadSceneMode.Additive : LoadSceneMode.Single;

                AsyncOperation asyncOp = SceneManager.LoadSceneAsync(sceneName, mode);

                if (asyncOp == null)
                    return SceneLoadResult.CreateFailure(
                        sceneName,
                        new Exception("AsyncOperation is null"),
                        "Failed to initiate async scene load");

                return SceneLoadResult.CreateSuccess(
                    SceneManager.GetSceneByName(sceneName),
                    sceneName);
            }
            catch (Exception exception)
            {
                currentlyLoadingScene = "";
                Debug.LogException(exception);
                return SceneLoadResult.CreateFailure(
                    sceneName,
                    exception,
                    exception.Message);
            }
        }

        public bool UnloadScene(string sceneName)
        {
            if (!isInitialized || string.IsNullOrEmpty(sceneName))
                return false;

            try
            {
                Scene scene = SceneManager.GetSceneByName(sceneName);

                if (!scene.IsValid())
                    return false;

                SceneManager.UnloadSceneAsync(scene);

                NotifySceneUnloaded(sceneName);

                Debug.Log($"[SceneService] Scene unloaded: {sceneName}");

                return true;
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
                return false;
            }
        }

        public bool UnloadSceneAsync(string sceneName)
        {
            if (!isInitialized || string.IsNullOrEmpty(sceneName))
                return false;

            try
            {
                Scene scene = SceneManager.GetSceneByName(sceneName);

                if (!scene.IsValid())
                    return false;

                AsyncOperation asyncOp = SceneManager.UnloadSceneAsync(sceneName);

                if (asyncOp == null)
                    return false;

                return true;
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
                return false;
            }
        }

        public Scene GetSceneByName(string sceneName)
        {
            if (string.IsNullOrEmpty(sceneName))
                return default;

            return SceneManager.GetSceneByName(sceneName);
        }

        public void RegisterSceneLoadedListener(Action<SceneLoadResult> listener)
        {
            if (listener != null && !sceneLoadedListeners.Contains(listener))
            {
                sceneLoadedListeners.Add(listener);
            }
        }

        public void UnregisterSceneLoadedListener(Action<SceneLoadResult> listener)
        {
            if (listener != null)
            {
                sceneLoadedListeners.Remove(listener);
            }
        }

        public void RegisterSceneUnloadedListener(Action<string> listener)
        {
            if (listener != null && !sceneUnloadedListeners.Contains(listener))
            {
                sceneUnloadedListeners.Add(listener);
            }
        }

        public void UnregisterSceneUnloadedListener(Action<string> listener)
        {
            if (listener != null)
            {
                sceneUnloadedListeners.Remove(listener);
            }
        }

        private void NotifySceneLoaded(SceneLoadResult result)
        {
            foreach (Action<SceneLoadResult> listener in sceneLoadedListeners)
            {
                try
                {
                    listener?.Invoke(result);
                }
                catch (Exception exception)
                {
                    Debug.LogException(exception);
                }
            }
        }

        private void NotifySceneUnloaded(string sceneName)
        {
            foreach (Action<string> listener in sceneUnloadedListeners)
            {
                try
                {
                    listener?.Invoke(sceneName);
                }
                catch (Exception exception)
                {
                    Debug.LogException(exception);
                }
            }
        }

        public void Shutdown()
        {
            if (!isInitialized)
                return;

            sceneLoadedListeners.Clear();
            sceneUnloadedListeners.Clear();

            isInitialized = false;

            Debug.Log("[SceneService] Shutdown completed.");
        }

        private void OnDestroy()
        {
            Shutdown();
        }
    }
}
