namespace CompanyCore.Persistence
{
    public interface ISaveSerializer
    {
        string Serialize<T>(T data) where T : class;

        T Deserialize<T>(string data) where T : class;

        bool CanSerialize(System.Type type);
    }
}
