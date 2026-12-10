using GameSvr.Scripting;

namespace LyoMir2.CSharpScripts.NPCs.MarketDef
{
    [ScriptModule("npcs/market-def/common-warehouse-shops")]
    public sealed class CommonWarehouseShops : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            RegisterWarehouse(registry, "Market_Def/白日门/仓库-11");
            RegisterWarehouse(registry, "Market_Def/苍月岛/仓库-5");
            RegisterWarehouse(registry, "Market_Def/封魔谷/恶魔保管员-b347");
            RegisterWarehouse(registry, "Market_Def/幻境-影之道/幻境_仓库管理员-H003");
            RegisterWarehouse(registry, "Market_Def/幻境-影之道/幻境_仓库管理员-H007");
            RegisterWarehouse(registry, "Market_Def/幻境-影之道/影之道_仓库保管员-H203");
            RegisterWarehouse(registry, "Market_Def/盟重土城/仓库-0145");
            RegisterWarehouse(registry, "Market_Def/盟重土城/悦来客栈-3");
        }

        private static void RegisterWarehouse(ScriptRegistry registry, string npcFileName)
        {
            MarketShopCommon.RegisterShop(registry, npcFileName, new NpcShopDefinition(
                npcFileName: npcFileName,
                types: Array.Empty<ItemType>(),
                stdModes: Array.Empty<int>(),
                goods: Array.Empty<NpcShopGoodDefinition>(),
                services: NpcShopServices.Storage | NpcShopServices.BuyBack,
                priceRate: 100));

            StorageExchangeShopPages.RegisterStorageExchangePages(
                registry,
                npcFileName,
                new[]
                {
                    "需要帮什么忙吗？",
                    "目前不收保管费，请多利用。"
                },
                includeTradePages: false,
                includePotionBind: true);
        }
    }
}
