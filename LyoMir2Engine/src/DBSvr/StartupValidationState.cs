using System;

namespace DBSvr
{
    public sealed class StartupValidationState
    {
        public StartupValidationState(TimeSpan timeout, string requiredProvider)
        {
            Timeout = timeout <= TimeSpan.Zero ? TimeSpan.FromSeconds(30) : timeout;
            RequiredProvider = string.IsNullOrWhiteSpace(requiredProvider) ? "Sqlite" : requiredProvider;
        }

        public TimeSpan Timeout { get; }

        public string RequiredProvider { get; }

        public bool Completed { get; private set; }

        public bool Success { get; private set; }

        public string Message { get; private set; } = string.Empty;

        public void Succeed(string message)
        {
            Completed = true;
            Success = true;
            Message = message ?? string.Empty;
        }

        public void Fail(string message)
        {
            Completed = true;
            Success = false;
            Message = message ?? string.Empty;
        }
    }
}
