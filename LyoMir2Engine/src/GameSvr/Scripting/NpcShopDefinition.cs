namespace GameSvr.Scripting
{
    [Flags]
    public enum NpcShopServices
    {
        None = 0,
        Buy = 1 << 0,
        Sell = 1 << 1,
        Repair = 1 << 2,
        SpecialRepair = 1 << 3,
        Craft = 1 << 4,
        Prices = 1 << 5,
        Storage = 1 << 6,
        BuyBack = 1 << 7,
        UpgradeNow = 1 << 8,
        GetBackUpgrade = 1 << 9,
        SendMessage = 1 << 10,
        UseItemName = 1 << 11,
        OfflineMessage = 1 << 12,
        Consign = 1 << 13
    }

    /// <summary>
    /// C# 侧 NPC 商店定义，用于替代 Market_Def txt 中的商品与交易类型配置。
    /// npcFileName 口径为 NPCs 下的逻辑文件名，不含 .txt。
    /// </summary>
    public sealed class NpcShopDefinition
    {
        public NpcShopDefinition(
            string npcFileName,
            IReadOnlyList<ItemType> types,
            IReadOnlyList<NpcShopGoodDefinition> goods,
            IReadOnlyList<ItemType> usedTypes = null,
            IReadOnlyList<int> questIndices = null,
            IReadOnlyList<string> craftRecipeOutputItemNames = null,
            IReadOnlyList<int> stdModes = null,
            NpcShopServices services = NpcShopServices.None,
            int priceRate = 100)
        {
            if (string.IsNullOrWhiteSpace(npcFileName))
            {
                throw new ArgumentException("npcFileName 不能为空。", nameof(npcFileName));
            }

            NpcFileName = npcFileName.Trim().Replace('\\', '/');
            Key = LogicKey.NormalizeOrThrow($"NPCs/{NpcFileName}");

            Types = types ?? Array.Empty<ItemType>();
            UsedTypes = usedTypes ?? Array.Empty<ItemType>();
            Goods = goods ?? Array.Empty<NpcShopGoodDefinition>();
            QuestIndices = questIndices ?? Array.Empty<int>();
            CraftRecipeOutputItemNames = craftRecipeOutputItemNames ?? Array.Empty<string>();
            StdModes = NormalizeStdModes(stdModes);
            Services = services;
            PriceRate = priceRate;
        }

        public string Key { get; }

        public string NpcFileName { get; }

        public IReadOnlyList<ItemType> Types { get; }

        /// <summary>
        /// 对齐 legacy Market_Def 的 +StdMode 原始交易类型，例如 +5、+6、+43。
        /// </summary>
        public IReadOnlyList<int> StdModes { get; }

        public IReadOnlyList<ItemType> UsedTypes { get; }

        public IReadOnlyList<NpcShopGoodDefinition> Goods { get; }

        public NpcShopServices Services { get; }

        public int PriceRate { get; }

        /// <summary>
        /// 对齐 legacy [Quests]：正数表示接任务 NPC，负数表示交任务 NPC。
        /// </summary>
        public IReadOnlyList<int> QuestIndices { get; }

        /// <summary>
        /// 对齐 legacy [RECIPE]：合成输出物品名列表，用于 NPC Craft 面板。
        /// </summary>
        public IReadOnlyList<string> CraftRecipeOutputItemNames { get; }

        private static IReadOnlyList<int> NormalizeStdModes(IReadOnlyList<int> stdModes)
        {
            if (stdModes == null || stdModes.Count == 0)
            {
                return Array.Empty<int>();
            }

            var values = new List<int>();
            for (var i = 0; i < stdModes.Count; i++)
            {
                var stdMode = stdModes[i];
                if (stdMode < 0 || values.Contains(stdMode))
                {
                    continue;
                }

                values.Add(stdMode);
            }

            return values;
        }
    }
}
