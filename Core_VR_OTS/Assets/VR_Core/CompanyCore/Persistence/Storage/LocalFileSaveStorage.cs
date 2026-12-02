using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace CompanyCore.Persistence
{
    public sealed class LocalFileSaveStorage : ISaveStorage
    {
        private readonly string basePath;

        private const string MetadataExtension = ".meta";

        private const string DataExtension = ".dat";

        private const string BackupExtension = ".bak";

        public LocalFileSaveStorage(string basePath = null)
        {
            this.basePath = basePath ?? Application.persistentDataPath;

            if (!Directory.Exists(this.basePath))
            {
                Directory.CreateDirectory(this.basePath);
            }
        }

        public bool SaveExists(string saveId, string slotName = "default")
        {
            if (string.IsNullOrEmpty(saveId))
                return false;

            string dataPath = GetDataFilePath(saveId, slotName);
            return File.Exists(dataPath);
        }

        public bool Save(
            string saveId,
            string slotName,
            string data,
            SaveMetadata metadata)
        {
            if (string.IsNullOrEmpty(saveId) || data == null || metadata == null)
                return false;

            try
            {
                string dataPath = GetDataFilePath(saveId, slotName);
                string metaPath = GetMetadataFilePath(saveId, slotName);

                File.WriteAllText(dataPath, data);

                string metadataJson = JsonUtility.ToJson(metadata, true);
                File.WriteAllText(metaPath, metadataJson);

                return true;
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
                return false;
            }
        }

        public bool Load(
            string saveId,
            string slotName,
            out string data,
            out SaveMetadata metadata)
        {
            data = null;
            metadata = null;

            if (string.IsNullOrEmpty(saveId))
                return false;

            try
            {
                string dataPath = GetDataFilePath(saveId, slotName);
                string metaPath = GetMetadataFilePath(saveId, slotName);

                if (!File.Exists(dataPath) || !File.Exists(metaPath))
                    return false;

                data = File.ReadAllText(dataPath);
                string metadataJson = File.ReadAllText(metaPath);

                metadata = JsonUtility.FromJson<SaveMetadata>(metadataJson);

                return true;
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
                return false;
            }
        }

        public bool Delete(string saveId, string slotName = "default")
        {
            if (string.IsNullOrEmpty(saveId))
                return false;

            try
            {
                string dataPath = GetDataFilePath(saveId, slotName);
                string metaPath = GetMetadataFilePath(saveId, slotName);

                if (File.Exists(dataPath))
                    File.Delete(dataPath);

                if (File.Exists(metaPath))
                    File.Delete(metaPath);

                return true;
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
                return false;
            }
        }

        public List<SaveMetadata> GetAllSaves()
        {
            List<SaveMetadata> saves = new();

            try
            {
                string[] metaFiles = Directory.GetFiles(
                    basePath,
                    $"*{MetadataExtension}");

                foreach (string metaFile in metaFiles)
                {
                    try
                    {
                        string json = File.ReadAllText(metaFile);
                        SaveMetadata metadata = JsonUtility.FromJson<SaveMetadata>(json);

                        if (metadata != null)
                            saves.Add(metadata);
                    }
                    catch (Exception exception)
                    {
                        Debug.LogException(exception);
                    }
                }
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
            }

            return saves;
        }

        public bool ClearAll()
        {
            try
            {
                string[] dataFiles = Directory.GetFiles(
                    basePath,
                    $"*{DataExtension}");

                foreach (string file in dataFiles)
                {
                    try
                    {
                        File.Delete(file);
                    }
                    catch (Exception exception)
                    {
                        Debug.LogException(exception);
                    }
                }

                string[] metaFiles = Directory.GetFiles(
                    basePath,
                    $"*{MetadataExtension}");

                foreach (string file in metaFiles)
                {
                    try
                    {
                        File.Delete(file);
                    }
                    catch (Exception exception)
                    {
                        Debug.LogException(exception);
                    }
                }

                return true;
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
                return false;
            }
        }

        private string GetDataFilePath(string saveId, string slotName)
            => Path.Combine(basePath, $"{saveId}_{slotName}{DataExtension}");

        private string GetMetadataFilePath(string saveId, string slotName)
            => Path.Combine(basePath, $"{saveId}_{slotName}{MetadataExtension}");
    }
}
