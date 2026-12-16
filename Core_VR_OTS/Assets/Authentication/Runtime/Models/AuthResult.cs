namespace VRCore.Authentication
{
    /// <summary>Outcome of a service or repository call. <see cref="User"/> never contains password material.</summary>
    public sealed class AuthResult
    {
        public bool Success { get; private set; }
        public AuthError Error { get; private set; }
        public string Message { get; private set; }
        public string Field { get; private set; }
        public UserData User { get; private set; }

        public static AuthResult Ok(UserData user = null, string message = null) =>
            new AuthResult { Success = true, Error = AuthError.None, Message = message ?? string.Empty, User = user };

        public static AuthResult Fail(AuthError error, string message, string field = null) =>
            new AuthResult { Success = false, Error = error, Message = message, Field = field };
    }

    public sealed class ValidationResult
    {
        public bool IsValid { get; private set; }
        public string Message { get; private set; }
        public string Field { get; private set; }

        public static readonly ValidationResult Valid = new ValidationResult { IsValid = true, Message = string.Empty };

        public static ValidationResult Invalid(string field, string message) =>
            new ValidationResult { IsValid = false, Field = field, Message = message };
    }
}
