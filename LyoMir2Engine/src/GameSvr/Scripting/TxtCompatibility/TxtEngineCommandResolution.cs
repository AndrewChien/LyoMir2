namespace GameSvr.Scripting
{
    public sealed class TxtEngineCommandResolution
    {
        public TxtEngineCommandResolution(
            string rawCommandName,
            string effectiveCommandName,
            TxtEngineCommandKind kind,
            string prefix,
            string heroPrefix,
            TxtEngineCommandMetadata metadata,
            TxtEngineCommandAlias alias)
        {
            RawCommandName = rawCommandName ?? string.Empty;
            EffectiveCommandName = TxtEngineCommandRegistry.NormalizeCommandName(effectiveCommandName);
            Kind = kind;
            Prefix = prefix ?? string.Empty;
            HeroPrefix = heroPrefix ?? string.Empty;
            Metadata = metadata;
            Alias = alias;
        }

        public string RawCommandName { get; }

        public string EffectiveCommandName { get; }

        public TxtEngineCommandKind Kind { get; }

        public string Prefix { get; }

        public string HeroPrefix { get; }

        public TxtEngineCommandMetadata Metadata { get; }

        public TxtEngineCommandAlias Alias { get; }

        public bool HasPrefix => Prefix.Length > 0;

        public bool AliasApplied => Alias != null;

        public bool HasMetadata => Metadata != null;
    }
}
