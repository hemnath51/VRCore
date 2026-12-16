using System;

namespace VRCore.Authentication
{
    /// <summary>In-memory session only. Nothing is persisted, so a restart always requires a fresh login.</summary>
    public sealed class SessionManager
    {
        public SessionUser CurrentUser { get; private set; }
        public bool IsAuthenticated => CurrentUser != null;

        public event Action<SessionUser> SessionStarted;
        public event Action SessionEnded;

        public void Start(SessionUser user)
        {
            if (user == null) throw new ArgumentNullException(nameof(user));
            CurrentUser = user;
            SessionStarted?.Invoke(user);
        }

        public void End()
        {
            if (CurrentUser == null) return;
            CurrentUser = null;
            SessionEnded?.Invoke();
        }
    }
}
