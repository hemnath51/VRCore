using System;

namespace CompanyCore
{
    public sealed class EventSubscription : IDisposable
    {
        private Action unsubscribe;

        public bool IsDisposed => unsubscribe == null;

        public EventSubscription(Action unsubscribe)
        {
            this.unsubscribe = unsubscribe
                ?? throw new ArgumentNullException(
                    nameof(unsubscribe));
        }

        /// <summary>
        /// Marks the token as disposed without running the unsubscribe callback.
        /// Used by EventBus when the subscription was already removed another way
        /// (Unsubscribe, Clear or service shutdown).
        /// </summary>
        internal void Invalidate()
        {
            unsubscribe = null;
        }

        public void Dispose()
        {
            if (IsDisposed)
                return;

            Action callback = unsubscribe;

            unsubscribe = null;

            callback.Invoke();
        }
    }
}