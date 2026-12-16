using System;
using System.Globalization;

namespace VRCore.Authentication
{
    /// <summary>Persisted user record. Only the repository and the service ever see the hash/salt.</summary>
    [Serializable]
    public sealed class UserData
    {
        public string userId;
        public string fullName;
        public string username;
        public string passwordHash;
        public string passwordSalt;
        public int hashIterations;
        public string createdUtc;
        public string lastLoginUtc;
        public AccountStatus status;
        public UserRole role;

        public bool IsActive => status == AccountStatus.Active;
        public bool IsAdmin => role == UserRole.Admin;
        public DateTime? CreatedUtc => ParseUtc(createdUtc);
        public DateTime? LastLoginUtc => ParseUtc(lastLoginUtc);

        public static string FormatUtc(DateTime utc) => utc.ToUniversalTime().ToString("o", CultureInfo.InvariantCulture);

        public static DateTime? ParseUtc(string value)
        {
            if (string.IsNullOrEmpty(value)) return null;
            return DateTime.TryParse(value, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out var parsed)
                ? parsed.ToUniversalTime()
                : (DateTime?)null;
        }

        public UserData Clone() => (UserData)MemberwiseClone();

        /// <summary>Copy with the password material removed; safe to hand to UI code.</summary>
        public UserData ToPublicCopy()
        {
            var copy = Clone();
            copy.passwordHash = string.Empty;
            copy.passwordSalt = string.Empty;
            copy.hashIterations = 0;
            return copy;
        }
    }
}
