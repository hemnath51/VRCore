namespace VRCore.Authentication
{
    public enum UserRole
    {
        User = 0,
        Admin = 1
    }

    public enum AccountStatus
    {
        Active = 0,
        Disabled = 1
    }

    public enum AuthError
    {
        None = 0,
        ValidationFailed,
        DuplicateUsername,
        InvalidCredentials,
        AccountDisabled,
        LockedOut,
        NotFound,
        StorageError,
        LastAdmin,
        InvalidSession,
        Busy
    }
}
