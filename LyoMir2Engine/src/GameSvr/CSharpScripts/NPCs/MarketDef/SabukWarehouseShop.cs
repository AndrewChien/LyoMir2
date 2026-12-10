using GameSvr.Scripting;

namespace LyoMir2.CSharpScripts.NPCs.MarketDef
{
    [ScriptModule("npcs/market-def/sabuk-warehouse-shop")]
    public sealed class SabukWarehouseShop : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            const string npcFileName = "Market_Def/沙巴克/仓库-0152";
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
