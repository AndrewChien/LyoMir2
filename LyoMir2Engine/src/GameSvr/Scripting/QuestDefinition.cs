namespace GameSvr.Scripting
{
    public sealed class QuestDefinition
    {
        public string Key { get; }

        public List<string> Description { get; } = new List<string>();
        public List<string> TaskDescription { get; } = new List<string>();
        public List<string> ReturnDescription { get; } = new List<string>();
        public List<string> CompletionDescription { get; } = new List<string>();

        public List<QuestItemTaskDefinition> CarryItems { get; } = new List<QuestItemTaskDefinition>();
        public List<QuestKillTaskDefinition> KillTasks { get; } = new List<QuestKillTaskDefinition>();
        public List<QuestItemTaskDefinition> ItemTasks { get; } = new List<QuestItemTaskDefinition>();
        public List<QuestFlagTaskDefinition> FlagTasks { get; } = new List<QuestFlagTaskDefinition>();

        public uint GoldReward { get; set; }
        public uint ExpReward { get; set; }
        public uint CreditReward { get; set; }

        public List<QuestItemRewardDefinition> FixedRewards { get; } = new List<QuestItemRewardDefinition>();
        public List<QuestItemRewardDefinition> SelectRewards { get; } = new List<QuestItemRewardDefinition>();

        public int? TimeLimitInSeconds { get; set; }

        public QuestDefinition(string key)
        {
            Key = LogicKey.NormalizeOrThrow(key);
        }
    }

    public readonly struct QuestKillTaskDefinition
    {
        public string MonsterName { get; }
        public int Count { get; }
        public string Message { get; }

        public QuestKillTaskDefinition(string monsterName, int count = 1, string message = "")
        {
            MonsterName = monsterName ?? string.Empty;
            Count = count;
            Message = message ?? string.Empty;
        }
    }

    public readonly struct QuestItemTaskDefinition
    {
        public string ItemName { get; }
        public ushort Count { get; }
        public string Message { get; }

        public QuestItemTaskDefinition(string itemName, ushort count = 1, string message = "")
        {
            ItemName = itemName ?? string.Empty;
            Count = count;
            Message = message ?? string.Empty;
        }
    }

    public readonly struct QuestFlagTaskDefinition
    {
        public int Number { get; }
        public string Message { get; }

        public QuestFlagTaskDefinition(int number, string message = "")
        {
            Number = number;
            Message = message ?? string.Empty;
        }
    }

    public readonly struct QuestItemRewardDefinition
    {
        public string ItemName { get; }
        public ushort Count { get; }

        public QuestItemRewardDefinition(string itemName, ushort count = 1)
        {
            ItemName = itemName ?? string.Empty;
            Count = count;
        }
    }
}
