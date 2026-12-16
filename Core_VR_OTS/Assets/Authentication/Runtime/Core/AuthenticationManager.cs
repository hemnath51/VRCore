using UnityEngine;

namespace VRCore.Authentication
{
    /// <summary>
    /// Composition root. Runtime UI and the Editor window build the same service graph from the same
    /// <see cref="JsonUserRepository"/>. Call <see cref="Configure"/> before first use to inject another repository.
    /// </summary>
    public sealed class AuthenticationManager
    {
        private static AuthenticationManager s_instance;

        public static AuthenticationManager Instance => s_instance ??= Create(new JsonUserRepository());

        public IUserRepository Repository { get; }
        public SessionManager Session { get; }
        public AuthenticationService Service { get; }

        private AuthenticationManager(IUserRepository repository, SessionManager session, AuthenticationService service)
        {
            Repository = repository;
            Session = session;
            Service = service;
        }

        public static AuthenticationManager Configure(IUserRepository repository)
        {
            s_instance = Create(repository ?? new JsonUserRepository());
            return s_instance;
        }

        public static AuthenticationManager Create(IUserRepository repository)
        {
            var session = new SessionManager();
            var service = new AuthenticationService(repository, new PasswordHasher(), new AuthenticationValidator(), session);
            return new AuthenticationManager(repository, session, service);
        }

        // Keeps behaviour correct when domain reload is disabled in the Editor.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            s_instance = null;
        }
    }
}
