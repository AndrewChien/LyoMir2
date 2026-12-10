using GameSvr.Scripting;

namespace LyoMir2.CSharpScripts.NPCs
{
    [ScriptModule("npcs/csharp-smoke-shop")]
    public sealed class CSharpSmokeShop : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            registry.RegisterNpcShop(new NpcShopDefinition(
                npcFileName: "Market_Def/CSharpSmokeShop-0",
                types: new[] { ItemType.武器 },
                goods: new[]
                {
                    new NpcShopGoodDefinition("木剑", 10)
                },
                services: NpcShopServices.Buy | NpcShopServices.Sell,
                craftRecipeOutputItemNames: new[] { "仙界宝玉" }));

            var npc = registry.Npcs.For("Market_Def/CSharpSmokeShop-0");
            npc.Page("@main", (context, player, call, dialog) =>
            {
                dialog.Say("C# 商店定义已接管商品列表。");
                dialog.Button("买卖", "@buy");
                dialog.Button("炼制", "@craft");
                dialog.Close();
                return true;
            });

            npc.Page("@buy", (context, player, call, dialog) =>
            {
                dialog.Say("请挑选要购买的物品。");
                dialog.Button("返回", "@main");
                return true;
            });

            npc.Page("@sell", (context, player, call, dialog) =>
            {
                dialog.Say("请放上去要卖的物品。");
                dialog.Button("返回", "@main");
                return true;
            });

            npc.Page("@craft", (context, player, call, dialog) =>
            {
                context.Api.OpenNpcCraftPanel(player, call);
                return true;
            });
        }
    }
}
