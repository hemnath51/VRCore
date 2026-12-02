using System.Collections.Generic;

namespace CompanyCore.Persistence
{
    public interface ISaveStorage
    {
        bool SaveExists(string saveId, string slotName = "default");

        bool Save(string saveId, string slotName, string data, SaveMetadata metadata);

        bool Load(string saveId, string slotName, out string data, out SaveMetadata metadata);

        bool Delete(string saveId, string slotName = "default");

        List<SaveMetadata> GetAllSaves();

        bool ClearAll();
    }
}
