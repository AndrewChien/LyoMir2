namespace GameSvr.Scripting
{
    public static class TxtEngineCommandDiagnostics
    {
        private static readonly object Gate = new object();
        private static readonly List<TxtEngineCommandDiagnostic> UnknownCommands = new List<TxtEngineCommandDiagnostic>();

        public static void RecordUnknownCommand(
            TxtEngineCommandKind kind,
            string rawCommandName,
            string effectiveCommandName,
            string prefix,
            params string[] parameters)
        {
            RecordParserFailure(
                kind,
                rawCommandName,
                effectiveCommandName,
                prefix,
                "UnknownCommand",
                parameters);
        }

        public static void RecordParserFailure(
            TxtEngineCommandKind kind,
            string rawCommandName,
            string effectiveCommandName,
            string prefix,
            string reason,
            params string[] parameters)
        {
            var diagnostic = new TxtEngineCommandDiagnostic(
                kind,
                rawCommandName,
                effectiveCommandName,
                prefix,
                reason,
                parameters);

            using (var __lyoLockScope = SystemModule.Common.LockDiagnostics.Track(Gate, 52, "GameSvr/Scripting/TxtCompatibility/TxtEngineCommandDiagnostics.cs :: Gate"))
            {
                lock (__lyoLockScope.Target)
                {
                    __lyoLockScope.MarkAcquired();
                    UnknownCommands.Add(diagnostic);
                }
            }
        }

        public static IReadOnlyList<TxtEngineCommandDiagnostic> GetUnknownCommandSnapshot()
        {
            using (var __lyoLockScope = SystemModule.Common.LockDiagnostics.Track(Gate, 52, "GameSvr/Scripting/TxtCompatibility/TxtEngineCommandDiagnostics.cs :: Gate"))
            {
                lock (__lyoLockScope.Target)
                {
                    __lyoLockScope.MarkAcquired();
                    return UnknownCommands.ToArray();
                }
            }
        }

        public static void Clear()
        {
            using (var __lyoLockScope = SystemModule.Common.LockDiagnostics.Track(Gate, 52, "GameSvr/Scripting/TxtCompatibility/TxtEngineCommandDiagnostics.cs :: Gate"))
            {
                lock (__lyoLockScope.Target)
                {
                    __lyoLockScope.MarkAcquired();
                    UnknownCommands.Clear();
                }
            }
        }
    }

    public sealed class TxtEngineCommandDiagnostic
    {
        public TxtEngineCommandDiagnostic(
            TxtEngineCommandKind kind,
            string rawCommandName,
            string effectiveCommandName,
            string prefix,
            string reason,
            string[] parameters)
        {
            Kind = kind;
            RawCommandName = rawCommandName ?? string.Empty;
            EffectiveCommandName = effectiveCommandName ?? string.Empty;
            Prefix = prefix ?? string.Empty;
            Reason = reason ?? string.Empty;
            Parameters = parameters ?? Array.Empty<string>();
            CreatedAt = DateTimeOffset.UtcNow;
        }

        public TxtEngineCommandKind Kind { get; }

        public string RawCommandName { get; }

        public string EffectiveCommandName { get; }

        public string Prefix { get; }

        public string Reason { get; }

        public IReadOnlyList<string> Parameters { get; }

        public DateTimeOffset CreatedAt { get; }
    }
}
