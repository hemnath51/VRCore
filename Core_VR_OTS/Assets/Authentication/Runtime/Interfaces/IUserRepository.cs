using System;
using System.Collections.Generic;

namespace VRCore.Authentication
{
    /// <summary>
    /// Storage abstraction. Implementations return copies; callers never share instances with the store.
    /// A backend/API implementation can replace <see cref="JsonUserRepository"/> without touching the service.
    /// </summary>
    public interface IUserRepository
    {
        event Action Changed;

        string LastWarning { get; }

        AuthResult Refresh();
        IReadOnlyList<UserData> GetAll();
        UserData FindById(string userId);
        UserData FindByUsername(string username);
        AuthResult Add(UserData user);
        AuthResult Update(UserData user);
        AuthResult Remove(string userId);
    }
}
