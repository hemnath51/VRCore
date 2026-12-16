using System;

namespace VRCore.Authentication
{
    /// <summary>Immutable snapshot of the signed-in user. Holds no password material.</summary>
    public sealed class SessionUser
    {
        public string UserId { get; }
        public string FullName { get; }
        public string Username { get; }
        public UserRole Role { get; }
        public DateTime LoginUtc { get; }

        public SessionUser(UserData user, DateTime loginUtc)
        {
            UserId = user.userId;
            FullName = user.fullName;
            Username = user.username;
            Role = user.role;
            LoginUtc = loginUtc;
        }
    }
}
