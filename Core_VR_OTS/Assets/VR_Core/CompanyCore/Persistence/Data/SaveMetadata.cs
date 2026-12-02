using System;
using UnityEngine;

namespace CompanyCore.Persistence
{
    [System.Serializable]
    public class SaveMetadata
    {
        [SerializeField]
        private string saveId;

        [SerializeField]
        private string slotName;

        [SerializeField]
        private float timestamp;

        [SerializeField]
        private string saveVersion;

        [SerializeField]
        private int playTimeSeconds;

        [SerializeField]
        private string description;

        public string SaveId => saveId;

        public string SlotName => slotName;

        public float Timestamp => timestamp;

        public string SaveVersion => saveVersion;

        public int PlayTimeSeconds => playTimeSeconds;

        public string Description => description;

        public SaveMetadata(
            string saveId,
            string slotName,
            string saveVersion = "1.0.0",
            int playTimeSeconds = 0,
            string description = "")
        {
            this.saveId = saveId;
            this.slotName = slotName;
            this.timestamp = Time.realtimeSinceStartup;
            this.saveVersion = saveVersion;
            this.playTimeSeconds = playTimeSeconds;
            this.description = description;
        }

        public static SaveMetadata Create(
            string saveId,
            string slotName,
            string description = "")
            => new SaveMetadata(
                saveId,
                slotName,
                "1.0.0",
                0,
                description);
    }
}
