namespace GameSvr.Scripting
{
    public sealed class MapQuestDefinition
    {
        private readonly List<MapQuestEntryDefinition> _entries = new List<MapQuestEntryDefinition>();

        public string Key { get; }
        public IReadOnlyList<MapQuestEntryDefinition> Entries => _entries;

        public MapQuestDefinition(string key)
        {
            Key = LogicKey.NormalizeOrThrow(key);
        }

        public MapQuestDefinition Add(
            string mapName,
            int flag,
            int value,
            string monsterName,
            string itemName,
            string questScriptName,
            bool grouped = false)
        {
            _entries.Add(new MapQuestEntryDefinition(
                mapName,
                flag,
                value,
                monsterName,
                itemName,
                questScriptName,
                grouped));
            return this;
        }
    }

    public readonly struct MapQuestEntryDefinition
    {
        public string MapName { get; }
        public int Flag { get; }
        public int Value { get; }
        public string MonsterName { get; }
        public string ItemName { get; }
        public string QuestScriptName { get; }
        public bool Grouped { get; }

        public MapQuestEntryDefinition(
            string mapName,
            int flag,
            int value,
            string monsterName,
            string itemName,
            string questScriptName,
            bool grouped = false)
        {
            MapName = mapName ?? string.Empty;
            Flag = flag;
            Value = value;
            MonsterName = monsterName ?? string.Empty;
            ItemName = itemName ?? string.Empty;
            QuestScriptName = questScriptName ?? string.Empty;
            Grouped = grouped;
        }
    }
}
