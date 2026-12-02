using UnityEngine;


namespace CompanyCore
{
    public interface ICoreService
    {
        void Initialize(CoreManager core);

        void Shutdown();
    }

}
