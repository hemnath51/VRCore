using System;
using System.Collections.Generic;
using UnityEngine;

namespace VRCore.Authentication
{
    /// <summary>
    /// Business rules for registration, login and user administration. Depends only on abstractions,
    /// so the repository can be swapped for a backend API later.
    /// </summary>
    public sealed class AuthenticationService
    {
        private const int MaxFailedAttempts = 5;
        private static readonly TimeSpan LockoutDuration = TimeSpan.FromSeconds(30);
        private const string InvalidCredentialsMessage = "Invalid username or password.";

        private sealed class FailureState
        {
            public int Count;
            public DateTime LockedUntilUtc;
        }

        private readonly IUserRepository m_repository;
        private readonly PasswordHasher m_hasher;
        private readonly AuthenticationValidator m_validator;
        private readonly SessionManager m_session;
        private readonly Dictionary<string, FailureState> m_failures =
            new Dictionary<string, FailureState>(StringComparer.OrdinalIgnoreCase);

        // Used to burn comparable CPU time when the username is unknown.
        private readonly string m_dummySalt;
        private readonly string m_dummyHash;

        public event Action<UserData> UserRegistered;
        public event Action<SessionUser> LoggedIn;
        public event Action LoggedOut;

        public SessionManager Session => m_session;
        public AuthenticationValidator Validator => m_validator;

        public AuthenticationService(IUserRepository repository, PasswordHasher hasher,
            AuthenticationValidator validator, SessionManager session)
        {
            m_repository = repository ?? throw new ArgumentNullException(nameof(repository));
            m_hasher = hasher ?? throw new ArgumentNullException(nameof(hasher));
            m_validator = validator ?? throw new ArgumentNullException(nameof(validator));
            m_session = session ?? throw new ArgumentNullException(nameof(session));

            m_dummySalt = m_hasher.GenerateSalt();
            m_dummyHash = m_hasher.Hash(Guid.NewGuid().ToString("N"), m_dummySalt, m_hasher.Iterations);
        }

        // ------------------------------------------------------------ runtime flows

        public AuthResult Register(string fullName, string username, string password, string confirmPassword)
        {
            var validation = m_validator.ValidateRegistration(fullName, username, password, confirmPassword);
            if (!validation.IsValid)
                return AuthResult.Fail(AuthError.ValidationFailed, validation.Message, validation.Field);

            var result = CreateRecord(fullName, username, password, UserRole.User, AccountStatus.Active);
            if (result.Success)
                UserRegistered?.Invoke(result.User);
            return result;
        }

        public AuthResult Login(string username, string password)
        {
            var validation = m_validator.ValidateLogin(username, password);
            if (!validation.IsValid)
                return AuthResult.Fail(AuthError.ValidationFailed, validation.Message, validation.Field);

            string name = username.Trim();

            if (m_failures.TryGetValue(name, out var state) && state.LockedUntilUtc > DateTime.UtcNow)
            {
                int seconds = Mathf.CeilToInt((float)(state.LockedUntilUtc - DateTime.UtcNow).TotalSeconds);
                return AuthResult.Fail(AuthError.LockedOut, $"Too many failed attempts. Try again in {seconds}s.");
            }

            UserData user = m_repository.FindByUsername(name);
            bool passwordOk;
            if (user == null)
            {
                m_hasher.Verify(password, m_dummySalt, m_hasher.Iterations, m_dummyHash);
                passwordOk = false;
            }
            else
            {
                passwordOk = m_hasher.Verify(password, user.passwordSalt, user.hashIterations, user.passwordHash);
            }

            if (!passwordOk)
            {
                RegisterFailure(name);
                return AuthResult.Fail(AuthError.InvalidCredentials, InvalidCredentialsMessage);
            }

            if (!user.IsActive)
                return AuthResult.Fail(AuthError.AccountDisabled, "This account has been disabled. Contact your administrator.");

            m_failures.Remove(name);

            DateTime now = DateTime.UtcNow;
            user.lastLoginUtc = UserData.FormatUtc(now);
            var update = m_repository.Update(user);
            if (!update.Success)
                Debug.LogWarning("[Auth] Login succeeded but last-login could not be saved: " + update.Message);

            var sessionUser = new SessionUser(user, now);
            m_session.Start(sessionUser);
            LoggedIn?.Invoke(sessionUser);
            return AuthResult.Ok(user.ToPublicCopy());
        }

        public void Logout()
        {
            if (!m_session.IsAuthenticated) return;
            m_session.End();
            LoggedOut?.Invoke();
        }

        /// <summary>Confirms the signed-in user still exists and is active; ends the session if not.</summary>
        public bool ValidateSession(out string reason)
        {
            reason = string.Empty;
            var current = m_session.CurrentUser;
            if (current == null)
            {
                reason = "Please log in to continue.";
                return false;
            }

            UserData stored = m_repository.FindById(current.UserId);
            if (stored == null)
                reason = "Your account no longer exists.";
            else if (!stored.IsActive)
                reason = "Your account has been disabled.";
            else if (!string.Equals(stored.username, current.Username, StringComparison.Ordinal) || stored.role != current.Role)
                reason = "Your account was changed. Please log in again.";

            if (reason.Length == 0) return true;

            Logout();
            return false;
        }

        // ------------------------------------------------------------ administration (Editor window)

        public IReadOnlyList<UserData> GetUsers()
        {
            var all = m_repository.GetAll();
            var list = new List<UserData>(all.Count);
            foreach (var u in all) list.Add(u.ToPublicCopy());
            return list;
        }

        public AuthResult CreateUser(string fullName, string username, string password, UserRole role, AccountStatus status)
        {
            var validation = ValidateIdentity(fullName, username);
            if (!validation.IsValid)
                return AuthResult.Fail(AuthError.ValidationFailed, validation.Message, validation.Field);

            validation = m_validator.ValidatePassword(password, username);
            if (!validation.IsValid)
                return AuthResult.Fail(AuthError.ValidationFailed, validation.Message, validation.Field);

            return CreateRecord(fullName, username, password, role, status);
        }

        public AuthResult UpdateUser(string userId, string fullName, string username, UserRole role)
        {
            var validation = ValidateIdentity(fullName, username);
            if (!validation.IsValid)
                return AuthResult.Fail(AuthError.ValidationFailed, validation.Message, validation.Field);

            UserData user = m_repository.FindById(userId);
            if (user == null) return AuthResult.Fail(AuthError.NotFound, "User no longer exists.");

            if (user.IsAdmin && role != UserRole.Admin && IsLastActiveAdmin(user))
                return AuthResult.Fail(AuthError.LastAdmin, "Cannot change the role of the last active administrator.");

            user.fullName = fullName.Trim();
            user.username = username.Trim();
            user.role = role;
            return m_repository.Update(user);
        }

        public AuthResult SetStatus(string userId, AccountStatus status)
        {
            UserData user = m_repository.FindById(userId);
            if (user == null) return AuthResult.Fail(AuthError.NotFound, "User no longer exists.");

            if (status == AccountStatus.Disabled && IsLastActiveAdmin(user))
                return AuthResult.Fail(AuthError.LastAdmin, "Cannot disable the last active administrator.");

            user.status = status;
            return m_repository.Update(user);
        }

        public AuthResult ResetPassword(string userId, string newPassword, string confirmPassword)
        {
            UserData user = m_repository.FindById(userId);
            if (user == null) return AuthResult.Fail(AuthError.NotFound, "User no longer exists.");

            var validation = m_validator.ValidatePassword(newPassword, user.username);
            if (!validation.IsValid)
                return AuthResult.Fail(AuthError.ValidationFailed, validation.Message, "password");
            if (!string.Equals(newPassword, confirmPassword, StringComparison.Ordinal))
                return AuthResult.Fail(AuthError.ValidationFailed, "Passwords do not match.", "confirm");

            ApplyPassword(user, newPassword);
            m_failures.Remove(user.username);
            return m_repository.Update(user);
        }

        public AuthResult DeleteUser(string userId)
        {
            UserData user = m_repository.FindById(userId);
            if (user == null) return AuthResult.Fail(AuthError.NotFound, "User no longer exists.");

            if (IsLastActiveAdmin(user))
                return AuthResult.Fail(AuthError.LastAdmin, "Cannot delete the last active administrator.");

            return m_repository.Remove(userId);
        }

        // ------------------------------------------------------------ helpers

        private ValidationResult ValidateIdentity(string fullName, string username)
        {
            var result = m_validator.ValidateFullName(fullName);
            return result.IsValid ? m_validator.ValidateUsername(username) : result;
        }

        private AuthResult CreateRecord(string fullName, string username, string password, UserRole role, AccountStatus status)
        {
            var user = new UserData
            {
                userId = Guid.NewGuid().ToString("N"),
                fullName = fullName.Trim(),
                username = username.Trim(),
                createdUtc = UserData.FormatUtc(DateTime.UtcNow),
                lastLoginUtc = string.Empty,
                status = status,
                role = role
            };
            ApplyPassword(user, password);
            return m_repository.Add(user);
        }

        private void ApplyPassword(UserData user, string password)
        {
            user.passwordSalt = m_hasher.GenerateSalt();
            user.hashIterations = m_hasher.Iterations;
            user.passwordHash = m_hasher.Hash(password, user.passwordSalt, user.hashIterations);
        }

        private bool IsLastActiveAdmin(UserData user)
        {
            if (!user.IsAdmin || !user.IsActive) return false;
            foreach (var other in m_repository.GetAll())
                if (other.userId != user.userId && other.IsAdmin && other.IsActive) return false;
            return true;
        }

        private void RegisterFailure(string username)
        {
            if (!m_failures.TryGetValue(username, out var state))
            {
                state = new FailureState();
                m_failures[username] = state;
            }
            state.Count++;
            if (state.Count >= MaxFailedAttempts)
            {
                state.Count = 0;
                state.LockedUntilUtc = DateTime.UtcNow + LockoutDuration;
            }
        }
    }
}
