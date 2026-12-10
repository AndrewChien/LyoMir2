namespace GameSvr.Scripting
{
    public static class CSharpMapQuestProvider
    {
        public static bool TryLoad(
            MapQuestRegistry registry,
            out IReadOnlyList<MapQuestEntryDefinition> entries,
            out string error)
        {
            entries = Array.Empty<MapQuestEntryDefinition>();
            error = string.Empty;

            if (registry == null || registry.Count == 0)
            {
                return false;
            }

            var result = new List<MapQuestEntryDefinition>();
            foreach (var definition in registry.Definitions.Values)
            {
                if (definition?.Entries == null)
                {
                    continue;
                }

                foreach (var entry in definition.Entries)
                {
                    if (!Validate(entry, out error))
                    {
                        error = definition.Key + " " + error;
                        entries = Array.Empty<MapQuestEntryDefinition>();
                        return false;
                    }

                    result.Add(entry);
                }
            }

            entries = result;
            return result.Count > 0;
        }

        private static bool Validate(MapQuestEntryDefinition entry, out string error)
        {
            error = string.Empty;

            if (string.IsNullOrWhiteSpace(entry.MapName))
            {
                error = "MapName 不能为空。";
                return false;
            }

            if (entry.Flag < 0)
            {
                error = "Flag 不能小于 0。";
                return false;
            }

            if (entry.Value < 0)
            {
                error = "Value 不能小于 0。";
                return false;
            }

            if (string.IsNullOrWhiteSpace(entry.MonsterName))
            {
                error = "MonsterName 不能为空；旧 MapQuest 至少需要怪物名。";
                return false;
            }

            if (string.IsNullOrWhiteSpace(entry.QuestScriptName))
            {
                error = "QuestScriptName 不能为空。";
                return false;
            }

            return true;
        }
    }
}
