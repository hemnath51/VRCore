namespace VRCore.Authentication
{
    public sealed class AuthenticationValidator
    {
        public const int MinUsernameLength = 3;
        public const int MaxUsernameLength = 32;
        public const int MinPasswordLength = 8;
        public const int MaxPasswordLength = 128;
        public const int MaxFullNameLength = 64;

        public const string PasswordRules = "At least 8 characters with upper-case, lower-case and a number.";

        public ValidationResult ValidateLogin(string username, string password)
        {
            if (string.IsNullOrWhiteSpace(username))
                return ValidationResult.Invalid("username", "Please enter your username.");
            if (string.IsNullOrEmpty(password))
                return ValidationResult.Invalid("password", "Please enter your password.");
            return ValidationResult.Valid;
        }

        public ValidationResult ValidateFullName(string fullName)
        {
            string value = fullName == null ? string.Empty : fullName.Trim();
            if (value.Length == 0)
                return ValidationResult.Invalid("fullName", "Full name is required.");
            if (value.Length < 2)
                return ValidationResult.Invalid("fullName", "Full name is too short.");
            if (value.Length > MaxFullNameLength)
                return ValidationResult.Invalid("fullName", $"Full name must be at most {MaxFullNameLength} characters.");
            return ValidationResult.Valid;
        }

        public ValidationResult ValidateUsername(string username)
        {
            string value = username == null ? string.Empty : username.Trim();
            if (value.Length == 0)
                return ValidationResult.Invalid("username", "Username is required.");
            if (value.Length < MinUsernameLength || value.Length > MaxUsernameLength)
                return ValidationResult.Invalid("username", $"Username must be {MinUsernameLength}-{MaxUsernameLength} characters.");
            if (!char.IsLetterOrDigit(value[0]))
                return ValidationResult.Invalid("username", "Username must start with a letter or number.");
            foreach (char c in value)
            {
                bool allowed = (c < 128 && char.IsLetterOrDigit(c)) || c == '.' || c == '_' || c == '-';
                if (!allowed)
                    return ValidationResult.Invalid("username", "Username may only contain letters, numbers, '.', '_' and '-'.");
            }
            return ValidationResult.Valid;
        }

        public ValidationResult ValidatePassword(string password, string username = null)
        {
            if (string.IsNullOrEmpty(password))
                return ValidationResult.Invalid("password", "Password is required.");
            if (password.Length < MinPasswordLength)
                return ValidationResult.Invalid("password", $"Password must be at least {MinPasswordLength} characters.");
            if (password.Length > MaxPasswordLength)
                return ValidationResult.Invalid("password", $"Password must be at most {MaxPasswordLength} characters.");

            bool upper = false, lower = false, digit = false;
            foreach (char c in password)
            {
                if (char.IsUpper(c)) upper = true;
                else if (char.IsLower(c)) lower = true;
                else if (char.IsDigit(c)) digit = true;
            }
            if (!upper || !lower || !digit)
                return ValidationResult.Invalid("password", "Password needs an upper-case letter, a lower-case letter and a number.");

            if (!string.IsNullOrEmpty(username) &&
                string.Equals(password, username.Trim(), System.StringComparison.OrdinalIgnoreCase))
                return ValidationResult.Invalid("password", "Password must not be the same as the username.");

            return ValidationResult.Valid;
        }

        public ValidationResult ValidateRegistration(string fullName, string username, string password, string confirmPassword)
        {
            var result = ValidateFullName(fullName);
            if (!result.IsValid) return result;

            result = ValidateUsername(username);
            if (!result.IsValid) return result;

            result = ValidatePassword(password, username);
            if (!result.IsValid) return result;

            if (string.IsNullOrEmpty(confirmPassword))
                return ValidationResult.Invalid("confirm", "Please confirm your password.");
            if (!string.Equals(password, confirmPassword, System.StringComparison.Ordinal))
                return ValidationResult.Invalid("confirm", "Passwords do not match.");

            return ValidationResult.Valid;
        }
    }
}
