namespace GameSvr.Scripting
{
    public sealed class DropAttemptContext
    {
        public string Source { get; }
        public string DropTableKey { get; }
        public TPlayObject Player { get; }
        public TBaseObject Monster { get; }
        public DropEntryDefinition Entry { get; }

        public DropAttemptContext(
            string source,
            TPlayObject player,
            TBaseObject monster,
            string dropTableKey = "",
            DropEntryDefinition entry = null)
        {
            Source = source ?? string.Empty;
            Player = player;
            Monster = monster;
            DropTableKey = dropTableKey ?? string.Empty;
            Entry = entry;
        }
    }
}
