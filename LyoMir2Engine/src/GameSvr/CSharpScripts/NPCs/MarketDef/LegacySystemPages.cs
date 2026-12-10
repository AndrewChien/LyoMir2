using GameSvr.Scripting;

namespace LyoMir2.CSharpScripts.NPCs.MarketDef
{
    [ScriptModule("NPCs/MarketDef/LegacySystemPages")]
    public sealed class LegacySystemPages : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            RegisterEmpty(registry.Npcs.For("Market_Def/QChatMission-0"));
            RegisterEmpty(registry.Npcs.For("Market_Def/QMapEvent-0"));
            RegisterQMission(registry.Npcs.For("Market_Def/QMission-0"));
            RegisterEvidence(registry.Npcs.For("Market_Def/举证-0"));
            RegisterEvidence(registry.Npcs.For("Market_Def/举证-3"));
            RegisterEvidence(registry.Npcs.For("Market_Def/举证-GA0"));
            RegisterNewbieReceptionist(registry.Npcs.For("Market_Def/新手接待员-0"));
        }

        private static void RegisterEmpty(NpcFileRegistry npc)
        {
            MarketShopCommon.RegisterEmptyCommandPage(npc, "@main");
        }

        private static void RegisterQMission(NpcFileRegistry npc)
        {
            MarketShopCommon.RegisterRawPage(npc, "@main", "任务分类");
            MarketShopCommon.RegisterRawPage(npc, "@成长任务", "成长任务");
            MarketShopCommon.RegisterRawPage(npc, "@日常任务", "日常任务");
            MarketShopCommon.RegisterRawPage(npc, "@每日活动", "每日活动");
            MarketShopCommon.RegisterRawPage(npc, "@节日活动", "节日活动");
            MarketShopCommon.RegisterRawPage(npc, "@其他任务", "其他任务");
        }

        private static void RegisterEvidence(NpcFileRegistry npc)
        {
            MarketShopCommon.RegisterRawPage(npc, "@main",
                "记忆传奇官方举证制度说明：",
                "<COLOR=clLime ⒈玩家有权利质疑游戏里的任何人物、装备、事件、设置等>",
                "<COLOR=clLime ⒉官方有义务通过举证(交易信息、转账记录等)消除玩家的质疑>",
                "<COLOR=clLime ⒊玩家有任何质疑，可以委托有公信力的行会老大联系官方举证>",
                "<COLOR=clLime ⒋行会老大需要有对举证过程中出现的玩家私人信息进行保密>",
                "<COLOR=clLime ⒌行会老大对官方举证不满意，可以要求更详细的举证，直到满意为止>",
                "<COLOR=clLime ⒍行会老大将举证结果传达给玩家，解除玩家质疑，同时也还官方清白>",
                "<COLOR=clYellow 简单说就是官方通过对有公信力的行会老大进行举证，解除玩家质疑，>",
                "<COLOR=clYellow 创造良好的游戏环境，杜绝各种黑幕，让大家可以安心、放心的游戏！>",
                "注：<COLOR=clRed 官方举证只针对有公信力的、行会人数超过50人的行会老大>",
                "　　<COLOR=clRed 只要是有公信力的行会老大，玩家都可以委托其联系官方举证>",
                "　　<COLOR=clRed 官方可以对多位行会老大进行同时举证，确保公开公正>");
        }

        private static void RegisterNewbieReceptionist(NpcFileRegistry npc)
        {
            MarketShopCommon.RegisterRawPage(npc, "@main",
                "<$SERVERNAME> <80%复原+20%创新>              ※<开区人民币奖励设置/@jiangli>※",
                "复原2001-2003年全部传奇经典游戏内容，打造最全面回忆版本",
                "还原当年挖矿、蹲尸王殿、升刀、下赤月、拿沙等经典记忆",
                "同时合理调整与创新部分游戏内容，增强游戏新鲜感与可玩性",
                "祝您在游戏中找回丢失多年的传奇感动!!!");

            MarketShopCommon.RegisterRawPage(npc, "@jiangli",
                "　",
                "<[冲级奖励]/@jiangli1>",
                "<[幸运奖励]/@jiangli2>",
                "<[攻沙奖励]/@jiangli3>",
                "<返回/@main>");

            MarketShopCommon.RegisterRawPage(npc, "@jiangli1",
                "　",
                "第一位等级达到[43级]的法师 奖励人民币100元 2-10名奖励QQ会员1个月",
                "第一位等级达到[42级]的战士 奖励人民币100元 2-10名奖励QQ会员1个月",
                "第一位等级达到[42级]的道士 奖励人民币100元 2-10名奖励QQ会员1个月",
                "以联系客服QQ的时间先后为准");

            MarketShopCommon.RegisterRawPage(npc, "@jiangli2",
                "　",
                "第一位打出[力量戒指]的玩家奖励人民币100元",
                "第一位打出[紫碧螺]的玩家奖励人民币100元",
                "第一位打出[泰坦戒指]的玩家奖励人民币100元",
                "以联系客服QQ的时间先后为准 装备不收回");

            MarketShopCommon.RegisterRawPage(npc, "@jiangli3",
                "　",
                "新区开区30-60天后，开始攻打沙巴克",
                "前三次攻沙由官方发起，全区统一递交头像",
                "占领沙城的行会分别奖励人民币：800元、1000元、1200元",
                "每次攻沙结束后，沙巴克由官方接管，确保公平",
                "注：前三次攻沙之间的时间间隔为7-10天，之后由各行会自主申请攻城！");
        }
    }
}
