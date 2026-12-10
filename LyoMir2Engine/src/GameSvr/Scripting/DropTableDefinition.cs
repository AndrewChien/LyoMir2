namespace GameSvr.Scripting
{
    public sealed class DropTableDefinition
    {
        public string Key { get; }
        public List<DropEntryDefinition> Drops { get; } = new List<DropEntryDefinition>();

        public DropTableDefinition(string key)
        {
            Key = LogicKey.NormalizeOrThrow(key);
        }
    }

    public sealed class DropEntryDefinition
    {
        public int SelPoint { get; set; }
        public int Chance { get; set; }
        public int Weight { get; set; } = 1;
        public Func<DropAttemptContext, bool> Condition { get; set; }
        public string ItemName { get; set; } = string.Empty;
        public ushort Count { get; set; } = 1;
        public uint Gold { get; set; }
        public bool QuestRequired { get; set; }
        public DropGroupDefinition Group { get; set; }

        public static DropEntryDefinition Item(int chance, string itemName, ushort count = 1, bool questRequired = false)
        {
            return Item(0, chance, itemName, count, questRequired);
        }

        public static DropEntryDefinition Item(int selPoint, int chance, string itemName, ushort count = 1, bool questRequired = false)
        {
            return new DropEntryDefinition
            {
                SelPoint = selPoint,
                Chance = chance,
                ItemName = itemName ?? string.Empty,
                Count = count,
                QuestRequired = questRequired
            };
        }

        public static DropEntryDefinition GoldDrop(int chance, uint gold)
        {
            return GoldDrop(0, chance, gold);
        }

        public static DropEntryDefinition GoldDrop(int selPoint, int chance, uint gold)
        {
            return new DropEntryDefinition
            {
                SelPoint = selPoint,
                Chance = chance,
                Gold = gold
            };
        }

        public static DropEntryDefinition GroupDrop(int chance, DropGroupDefinition group)
        {
            return new DropEntryDefinition
            {
                Chance = chance,
                Group = group
            };
        }
    }

    public sealed class DropGroupDefinition
    {
        public bool Random { get; set; }
        public bool First { get; set; }
        public List<DropEntryDefinition> Drops { get; } = new List<DropEntryDefinition>();
    }
}
