using System.Collections.Generic;

namespace CompanyCore.Persistence
{
    public interface ISaveService
    {
        SaveResult Save<T>(string saveId, T data, string slotName = "default", string description = "") where T : class;

        SaveResult Load<T>(string saveId, out T data, string slotName = "default") where T : class;

        bool SaveExists(string saveId, string slotName = "default");

        bool Delete(string saveId, string slotName = "default");

        List<SaveMetadata> GetAllSaves();

        SaveResult CreateBackup(string saveId, string slotName = "default");

        SaveResult RestoreBackup(string saveId, string slotName = "default");
    }
}
