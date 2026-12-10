namespace GameSvr.Scripting
{
    public sealed class TxtEngineCommandMetadata
    {
        public TxtEngineCommandMetadata(
            string commandName,
            TxtEngineCommandKind kind,
            TxtEngineCommandImplementationStatus implementationStatus,
            string targetHandler,
            int minimumParameterCount,
            int maximumParameterCount,
            params string[] aliases)
        {
            CommandName = TxtEngineCommandRegistry.NormalizeCommandName(commandName);
            Kind = kind;
            ImplementationStatus = implementationStatus;
            TargetHandler = targetHandler ?? string.Empty;
            MinimumParameterCount = minimumParameterCount;
            MaximumParameterCount = maximumParameterCount;
            Aliases = NormalizeAliases(aliases);
        }

        public string CommandName { get; }

        public TxtEngineCommandKind Kind { get; }

        public TxtEngineCommandImplementationStatus ImplementationStatus { get; }

        public string TargetHandler { get; }

        public int MinimumParameterCount { get; }

        public int MaximumParameterCount { get; }

        public IReadOnlyList<string> Aliases { get; }

        private static IReadOnlyList<string> NormalizeAliases(string[] aliases)
        {
            if (aliases == null || aliases.Length == 0)
            {
                return Array.Empty<string>();
            }

            var list = new List<string>(aliases.Length);
            for (var i = 0; i < aliases.Length; i++)
            {
                var alias = TxtEngineCommandRegistry.NormalizeCommandName(aliases[i]);
                if (alias.Length > 0)
                {
                    list.Add(alias);
                }
            }

            return list;
        }
    }
}
