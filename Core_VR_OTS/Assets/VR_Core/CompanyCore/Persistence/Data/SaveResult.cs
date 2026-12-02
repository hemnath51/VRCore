using System;

namespace CompanyCore.Persistence
{
    public readonly struct SaveResult
    {
        public bool Success { get; }

        public string SaveId { get; }

        public string SlotName { get; }

        public Exception Exception { get; }

        public string ErrorMessage { get; }

        public SaveResult(
            bool success,
            string saveId = "",
            string slotName = "",
            Exception exception = null,
            string errorMessage = "")
        {
            Success = success;
            SaveId = saveId;
            SlotName = slotName;
            Exception = exception;
            ErrorMessage = errorMessage;
        }

        public static SaveResult CreateSuccess(
            string saveId,
            string slotName)
            => new(true, saveId, slotName);

        public static SaveResult CreateFailure(
            Exception exception,
            string errorMessage)
            => new(false, "", "", exception, errorMessage);
    }
}
