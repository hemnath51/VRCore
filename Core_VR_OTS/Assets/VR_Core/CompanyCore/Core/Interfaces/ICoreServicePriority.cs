using UnityEngine;

namespace CompanyCore
{
    public interface ICoreServicePriority
    {
        int InitializationPriority { get; }
    }
}
