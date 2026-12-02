
using System;
using System.Collections.Generic;
using UnityEngine;

namespace CompanyCore
{
    [DefaultExecutionOrder(-1000)]
    public sealed class CoreManager : MonoBehaviour
    {
        public static CoreManager Instance { get; private set; }

        [Header("Core Settings")]
        [SerializeField]
        private bool persistAcrossScenes = true;

        [Header("Core Services")]
        [SerializeField]
        private List<MonoBehaviour> services = new();

        private readonly List<ICoreService> initializedServices = new();

        public bool IsInitialized { get; private set; }

        // ==================================================
        // UNITY LIFECYCLE
        // ==================================================

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Debug.LogWarning(
                    "[CompanyCore] Duplicate CoreManager detected.",
                    this
                );

                Destroy(gameObject);
                return;
            }

            Instance = this;

            if (persistAcrossScenes)
            {
                DontDestroyOnLoad(gameObject);
            }

            InitializeCore();
        }

        // ==================================================
        // CORE INITIALIZATION
        // ==================================================

        private void InitializeCore()
        {
            if (IsInitialized)
                return;

            Debug.Log("[CompanyCore] Initialization Started.");

            List<ICoreService> pendingServices = new();

            foreach (MonoBehaviour component in services)
            {
                if (component == null)
                {
                    Debug.LogWarning(
                        "[CompanyCore] Missing service reference.",
                        this
                    );

                    continue;
                }

                if (component is not ICoreService service)
                {
                    Debug.LogError(
                        $"{component.name} does not implement ICoreService.",
                        component
                    );

                    continue;
                }

                if (ContainsServiceType(pendingServices, service.GetType()))
                {
                    Debug.LogWarning(
                        $"[CompanyCore] Duplicate service: {service.GetType().Name}"
                    );

                    continue;
                }

                pendingServices.Add(service);
            }

            InitializeServicesInOrder(pendingServices);

            IsInitialized = true;

            Debug.Log("[CompanyCore] Initialization Completed.");
        }

        // ==================================================
        // INITIALIZATION ORDER
        // ==================================================

        private void InitializeServicesInOrder(
            List<ICoreService> pendingServices)
        {
            while (pendingServices.Count > 0)
            {
                ICoreService nextService = null;
                int bestPriority = int.MaxValue;

                foreach (ICoreService service in pendingServices)
                {
                    if (!AreDependenciesReady(service))
                        continue;

                    int priority = GetPriority(service);

                    if (nextService == null || priority < bestPriority)
                    {
                        nextService = service;
                        bestPriority = priority;
                    }
                }

                if (nextService == null)
                {
                    ReportUnresolvedDependencies(pendingServices);
                    break;
                }

                pendingServices.Remove(nextService);

                InitializeService(nextService);
            }
        }

        private int GetPriority(ICoreService service)
        {
            if (service is ICoreServicePriority priorityService)
            {
                return priorityService.InitializationPriority;
            }

            return 0;
        }

        // ==================================================
        // DEPENDENCY MANAGEMENT
        // ==================================================

        private Type[] GetDependencies(ICoreService service)
        {
            if (service is ICoreServiceDependencies dependencyService)
            {
                return dependencyService.Dependencies
                    ?? Array.Empty<Type>();
            }

            return Array.Empty<Type>();
        }

        private bool AreDependenciesReady(ICoreService service)
        {
            Type[] dependencies = GetDependencies(service);

            foreach (Type dependency in dependencies)
            {
                if (dependency == null)
                    return false;

                bool found = false;

                foreach (ICoreService initialized in initializedServices)
                {
                    if (dependency.IsAssignableFrom(initialized.GetType()))
                    {
                        found = true;
                        break;
                    }
                }

                if (!found)
                    return false;
            }

            return true;
        }

        private void ReportUnresolvedDependencies(
            List<ICoreService> pendingServices)
        {
            foreach (ICoreService service in pendingServices)
            {
                Type[] dependencies = GetDependencies(service);

                foreach (Type dependency in dependencies)
                {
                    if (dependency == null)
                    {
                        Debug.LogError(
                            $"[CompanyCore] {service.GetType().Name} has a null dependency."
                        );

                        continue;
                    }

                    bool providerExists = false;
                    bool providerInitialized = false;

                    foreach (ICoreService candidate in pendingServices)
                    {
                        if (candidate != service &&
                            dependency.IsAssignableFrom(candidate.GetType()))
                        {
                            providerExists = true;
                            break;
                        }
                    }

                    foreach (ICoreService initialized in initializedServices)
                    {
                        if (dependency.IsAssignableFrom(initialized.GetType()))
                        {
                            providerInitialized = true;
                            break;
                        }
                    }

                    if (!providerExists && !providerInitialized)
                    {
                        Debug.LogError(
                            $"[CompanyCore] Missing dependency: " +
                            $"{service.GetType().Name} requires {dependency.Name}."
                        );
                    }
                    else if (!providerInitialized)
                    {
                        Debug.LogError(
                            $"[CompanyCore] Unresolved dependency: " +
                            $"{service.GetType().Name} requires {dependency.Name}. " +
                            "Check for circular dependencies or failed initialization."
                        );
                    }
                }
            }
        }

        // ==================================================
        // INTERNAL SERVICE INITIALIZATION
        // ==================================================

        private bool InitializeService(ICoreService service)
        {
            if (service == null)
                return false;

            Type serviceType = service.GetType();

            if (ContainsServiceType(initializedServices, serviceType))
            {
                Debug.LogWarning(
                    $"[CompanyCore] {serviceType.Name} is already registered."
                );

                return false;
            }

            if (!AreDependenciesReady(service))
            {
                Debug.LogError(
                    $"[CompanyCore] Cannot initialize {serviceType.Name}. " +
                    "Required dependencies are not initialized."
                );

                return false;
            }

            try
            {
                service.Initialize(this);

                initializedServices.Add(service);

                Debug.Log(
                    $"[CompanyCore] {serviceType.Name} Registered Successfully."
                );

                return true;
            }
            catch (Exception exception)
            {
                Debug.LogError(
                    $"[CompanyCore] Failed to initialize {serviceType.Name}."
                );

                Debug.LogException(exception);

                return false;
            }
        }

        // ==================================================
        // RUNTIME SERVICE REGISTRATION
        // ==================================================

        public bool RegisterService(ICoreService service)
        {
            if (!IsInitialized)
            {
                Debug.LogError(
                    "[CompanyCore] Cannot register runtime service. " +
                    "Core is not initialized."
                );

                return false;
            }

            if (service == null ||
                (service is UnityEngine.Object unityObject &&
                 unityObject == null))
            {
                Debug.LogError(
                    "[CompanyCore] Cannot register a null or destroyed service."
                );

                return false;
            }

            Type serviceType = service.GetType();

            if (ContainsServiceType(initializedServices, serviceType))
            {
                Debug.LogWarning(
                    $"[CompanyCore] {serviceType.Name} is already registered."
                );

                return false;
            }

            if (!AreDependenciesReady(service))
            {
                Debug.LogError(
                    $"[CompanyCore] Cannot register {serviceType.Name}. " +
                    "Required dependencies are not initialized."
                );

                return false;
            }

            bool success = InitializeService(service);

            if (!success)
                return false;

            if (service is MonoBehaviour component &&
                !services.Contains(component))
            {
                services.Add(component);
            }

            Debug.Log(
                $"[CompanyCore] Runtime registration completed: {serviceType.Name}."
            );

            return true;
        }

        // ==================================================
        // SERVICE REGISTRATION CHECK
        // ==================================================

        private bool ContainsServiceType(
            List<ICoreService> collection,
            Type serviceType)
        {
            foreach (ICoreService service in collection)
            {
                if (service.GetType() == serviceType)
                    return true;
            }

            return false;
        }

        // ==================================================
        // SERVICE LOCATOR
        // ==================================================

        public T GetService<T>() where T : class
        {
            foreach (ICoreService service in initializedServices)
            {
                if (service is T requestedService)
                {
                    return requestedService;
                }
            }

            Debug.LogWarning(
                $"[CompanyCore] Service {typeof(T).Name} not found."
            );

            return null;
        }

        public bool TryGetService<T>(out T service) where T : class
        {
            service = null;

            foreach (ICoreService registered in initializedServices)
            {
                if (registered is T requestedService)
                {
                    service = requestedService;
                    return true;
                }
            }

            return false;
        }

        // ==================================================
        // SHUTDOWN
        // ==================================================

        private void OnDestroy()
        {
            if (Instance != this)
                return;

            ShutdownCore();

            Instance = null;
        }

        private void ShutdownCore()
        {
            for (int i = initializedServices.Count - 1; i >= 0; i--)
            {
                try
                {
                    initializedServices[i].Shutdown();
                }
                catch (Exception exception)
                {
                    Debug.LogException(exception);
                }
            }

            initializedServices.Clear();

            IsInitialized = false;

            Debug.Log("[CompanyCore] Shutdown Completed.");
        }
    }
}
