using System;

namespace CompanyCore
{
    public interface ICoreServiceDependencies
    {
        Type[] Dependencies { get; }
    }
}