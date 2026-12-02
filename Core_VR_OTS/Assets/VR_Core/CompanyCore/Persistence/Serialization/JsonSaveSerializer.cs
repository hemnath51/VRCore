using System;
using UnityEngine;

namespace CompanyCore.Persistence
{
    public sealed class JsonSaveSerializer : ISaveSerializer
    {
        public string Serialize<T>(T data) where T : class
        {
            if (data == null)
                throw new ArgumentNullException(nameof(data));

            try
            {
                return JsonUtility.ToJson(data, true);
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
                throw;
            }
        }

        public T Deserialize<T>(string data) where T : class
        {
            if (string.IsNullOrEmpty(data))
                throw new ArgumentNullException(nameof(data));

            try
            {
                return JsonUtility.FromJson<T>(data);
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
                throw;
            }
        }

        public bool CanSerialize(Type type)
        {
            if (type == null)
                return false;

            if (type.IsSerializable)
                return true;

            if (type.IsValueType || type == typeof(string))
                return true;

            return false;
        }
    }
}
