namespace GameSvr.Scripting
{
    public sealed class RecipeDefinition
    {
        public string Key { get; }
        public string SourceKey { get; }
        public string OutputItemName { get; set; }
        public ushort Amount { get; set; } = 1;
        public byte Chance { get; set; } = 100;
        public uint Gold { get; set; }
        public List<string> Tools { get; } = new List<string>();
        public List<RecipeIngredientDefinition> Ingredients { get; } = new List<RecipeIngredientDefinition>();
        public int? RequiredLevel { get; set; }
        public string RequiredGender { get; set; } = string.Empty;
        public List<string> RequiredClass { get; } = new List<string>();
        public List<int> RequiredFlag { get; } = new List<int>();
        public List<int> RequiredQuest { get; } = new List<int>();

        public RecipeDefinition(string key)
        {
            SourceKey = key ?? string.Empty;
            Key = LogicKey.NormalizeOrThrow(key);
            OutputItemName = GetDefaultOutputItemName(SourceKey);
            if (string.IsNullOrWhiteSpace(OutputItemName))
            {
                OutputItemName = GetDefaultOutputItemName(Key);
            }
        }

        private static string GetDefaultOutputItemName(string key)
        {
            if (string.IsNullOrWhiteSpace(key))
            {
                return string.Empty;
            }

            var normalized = key.Trim().Replace('\\', '/');
            if (normalized.EndsWith(".txt", StringComparison.OrdinalIgnoreCase))
            {
                normalized = normalized.Substring(0, normalized.Length - 4);
            }
            else if (normalized.EndsWith(".cs", StringComparison.OrdinalIgnoreCase))
            {
                normalized = normalized.Substring(0, normalized.Length - 3);
            }

            var lastSlash = normalized.LastIndexOf('/');
            return lastSlash >= 0 && lastSlash + 1 < normalized.Length
                ? normalized.Substring(lastSlash + 1)
                : normalized;
        }
    }

    public readonly struct RecipeIngredientDefinition
    {
        public string ItemName { get; }
        public ushort Count { get; }
        public ushort RequiredDura { get; }
        public bool FailDisappear { get; }

        public RecipeIngredientDefinition(string itemName, ushort count = 1, ushort requiredDura = 0, bool failDisappear = false)
        {
            ItemName = itemName ?? string.Empty;
            Count = count;
            RequiredDura = requiredDura;
            FailDisappear = failDisappear;
        }
    }
}
