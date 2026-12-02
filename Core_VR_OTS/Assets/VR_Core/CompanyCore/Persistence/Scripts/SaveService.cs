using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace CompanyCore.Persistence
{
    [DisallowMultipleComponent]
    public sealed class SaveService : MonoBehaviour,
        ICoreService,
        ISaveService
    {
        [Header("Configuration")]
        [SerializeField]
        private string savePath;

        [SerializeField]
        private bool useCustomPath = false;

        private ISaveSerializer serializer;

        private ISaveStorage storage;

        private bool isInitialized;

        public void Initialize(CoreManager core)
        {
            if (isInitialized)
                return;

            if (core == null)
                throw new ArgumentNullException(nameof(core));

            serializer = new JsonSaveSerializer();

            string basePath = useCustomPath && !string.IsNullOrEmpty(savePath)
                ? savePath
                : Application.persistentDataPath;

            storage = new LocalFileSaveStorage(basePath);

            isInitialized = true;

            Debug.Log($"[SaveService] Initialized successfully. Save path: {basePath}");
        }

        public SaveResult Save<T>(
            string saveId,
            T data,
            string slotName = "default",
            string description = "") where T : class
        {
            if (!isInitialized)
                return SaveResult.CreateFailure(
                    new InvalidOperationException("[SaveService] Service not initialized."),
                    "Service not initialized");

            if (string.IsNullOrEmpty(saveId) || data == null)
                return SaveResult.CreateFailure(
                    new ArgumentNullException("saveId or data cannot be null"),
                    "Invalid parameters");

            try
            {
                string serializedData = serializer.Serialize(data);

                SaveMetadata metadata = SaveMetadata.Create(
                    saveId,
                    slotName,
                    description);

                bool success = storage.Save(
                    saveId,
                    slotName,
                    serializedData,
                    metadata);

                if (success)
                {
                    Debug.Log($"[SaveService] Saved {saveId}/{slotName} successfully.");
                    return SaveResult.CreateSuccess(saveId, slotName);
                }
                else
                {
                    return SaveResult.CreateFailure(
                        new Exception("Storage save failed"),
                        "Failed to save data to storage");
                }
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
                return SaveResult.CreateFailure(exception, exception.Message);
            }
        }

        public SaveResult Load<T>(
            string saveId,
            out T data,
            string slotName = "default") where T : class
        {
            data = null;

            if (!isInitialized)
                return SaveResult.CreateFailure(
                    new InvalidOperationException("[SaveService] Service not initialized."),
                    "Service not initialized");

            if (string.IsNullOrEmpty(saveId))
                return SaveResult.CreateFailure(
                    new ArgumentNullException(nameof(saveId)),
                    "Save ID cannot be null or empty");

            try
            {
                bool success = storage.Load(
                    saveId,
                    slotName,
                    out string serializedData,
                    out SaveMetadata metadata);

                if (!success || string.IsNullOrEmpty(serializedData))
                {
                    return SaveResult.CreateFailure(
                        new FileNotFoundException($"Save not found: {saveId}/{slotName}"),
                        "Save file not found");
                }

                data = serializer.Deserialize<T>(serializedData);

                Debug.Log($"[SaveService] Loaded {saveId}/{slotName} successfully.");
                return SaveResult.CreateSuccess(saveId, slotName);
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
                return SaveResult.CreateFailure(exception, exception.Message);
            }
        }

        public bool SaveExists(string saveId, string slotName = "default")
        {
            if (!isInitialized)
                return false;

            return storage.SaveExists(saveId, slotName);
        }

        public bool Delete(string saveId, string slotName = "default")
        {
            if (!isInitialized)
                return false;

            bool success = storage.Delete(saveId, slotName);

            if (success)
            {
                Debug.Log($"[SaveService] Deleted {saveId}/{slotName}.");
            }

            return success;
        }

        public List<SaveMetadata> GetAllSaves()
        {
            if (!isInitialized)
                return new List<SaveMetadata>();

            return storage.GetAllSaves();
        }

        public SaveResult CreateBackup(string saveId, string slotName = "default")
        {
            if (!isInitialized)
                return SaveResult.CreateFailure(
                    new InvalidOperationException("[SaveService] Service not initialized."),
                    "Service not initialized");

            try
            {
                bool loaded = storage.Load(
                    saveId,
                    slotName,
                    out string data,
                    out SaveMetadata metadata);

                if (!loaded)
                    return SaveResult.CreateFailure(
                        new FileNotFoundException("Save not found"),
                        "Save not found");

                string backupSlot = $"{slotName}_backup";

                bool saved = storage.Save(
                    saveId,
                    backupSlot,
                    data,
                    metadata);

                if (saved)
                {
                    Debug.Log($"[SaveService] Backup created: {saveId}/{backupSlot}");
                    return SaveResult.CreateSuccess(saveId, backupSlot);
                }
                else
                {
                    return SaveResult.CreateFailure(
                        new Exception("Backup save failed"),
                        "Failed to create backup");
                }
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
                return SaveResult.CreateFailure(exception, exception.Message);
            }
        }

        public SaveResult RestoreBackup(string saveId, string slotName = "default")
        {
            if (!isInitialized)
                return SaveResult.CreateFailure(
                    new InvalidOperationException("[SaveService] Service not initialized."),
                    "Service not initialized");

            try
            {
                string backupSlot = $"{slotName}_backup";

                bool loaded = storage.Load(
                    saveId,
                    backupSlot,
                    out string data,
                    out SaveMetadata metadata);

                if (!loaded)
                    return SaveResult.CreateFailure(
                        new FileNotFoundException("Backup not found"),
                        "Backup not found");

                bool saved = storage.Save(
                    saveId,
                    slotName,
                    data,
                    metadata);

                if (saved)
                {
                    Debug.Log($"[SaveService] Restored backup: {saveId}/{slotName}");
                    return SaveResult.CreateSuccess(saveId, slotName);
                }
                else
                {
                    return SaveResult.CreateFailure(
                        new Exception("Restore failed"),
                        "Failed to restore backup");
                }
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
                return SaveResult.CreateFailure(exception, exception.Message);
            }
        }

        public void Shutdown()
        {
            if (!isInitialized)
                return;

            isInitialized = false;

            Debug.Log("[SaveService] Shutdown completed.");
        }

        private void OnDestroy()
        {
            Shutdown();
        }
    }
}
