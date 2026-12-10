namespace GameSvr.Scripting
{
    public sealed class TxtEngineCommandAlias
    {
        public TxtEngineCommandAlias(
            string aliasName,
            string targetCommandName,
            TxtEngineCommandKind kind,
            string reason)
        {
            AliasName = TxtEngineCommandRegistry.NormalizeCommandName(aliasName);
            TargetCommandName = TxtEngineCommandRegistry.NormalizeCommandName(targetCommandName);
            Kind = kind;
            Reason = reason ?? string.Empty;
        }

        public string AliasName { get; }

        public string TargetCommandName { get; }

        public TxtEngineCommandKind Kind { get; }

        public string Reason { get; }
    }
}
