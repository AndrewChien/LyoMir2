using GameSvr.Scripting;
using LomScripts.SystemScripts._00Default;
using SystemModule;

namespace LomScripts.NPCs.MarketDef
{
    [ScriptModule("NPCs/MarketDef/OfflineRobotOnlineNpcPages")]
    public sealed class OfflineRobotOnlineNpcPages : IScriptModule
    {
        private const string OnlineNpcFileName = "Market_Def/LEGM2.CC假人NPC/假人上线NPC-jiaren";

        private static readonly string[] WarriorSkills =
        {
            "基本剑术",
            "攻杀剑术",
            "刺杀剑术",
            "半月弯刀",
            "野蛮冲撞",
            "烈火剑法"
        };

        private static readonly string[] WizardSkills =
        {
            "火球术",
            "抗拒火环",
            "诱惑之光",
            "瞬息移动",
            "地狱火",
            "雷电术",
            "大火球",
            "爆裂火焰",
            "火墙",
            "疾光电影",
            "地狱雷光",
            "魔法盾",
            "圣言术",
            "冰咆哮"
        };

        private static readonly string[] TaoistSkills =
        {
            "治愈术",
            "精神力战法",
            "施毒术",
            "灵魂火符",
            "召唤骷髅",
            "隐身术",
            "集体隐身术",
            "幽灵盾",
            "困魔咒",
            "心灵启示",
            "神圣战甲术",
            "群体治疗术",
            "召唤神兽"
        };

        private static readonly string[] HeroWarriorSkills =
        {
            "英雄基本剑术",
            "英雄攻杀剑术",
            "英雄刺杀剑术",
            "英雄半月弯刀",
            "英雄野蛮冲撞",
            "英雄烈火剑法"
        };

        private static readonly string[] HeroWizardSkills =
        {
            "英雄火球术",
            "英雄抗拒火环",
            "英雄诱惑之光",
            "英雄地狱火",
            "英雄雷电术",
            "英雄瞬息移动",
            "英雄大火球",
            "英雄爆裂火焰",
            "英雄火墙",
            "英雄疾光电影",
            "英雄地狱雷光",
            "英雄魔法盾",
            "英雄圣言术",
            "英雄冰咆哮",
            "英雄灭天火"
        };

        private static readonly string[] HeroTaoistSkills =
        {
            "英雄治愈术",
            "英雄精神战法",
            "英雄施毒术",
            "英雄灵魂火符",
            "英雄召唤骷髅",
            "英雄隐身术",
            "英雄集体隐身",
            "英雄幽灵盾",
            "英雄神圣战甲",
            "英雄心灵启示",
            "英雄困魔咒",
            "英雄群疗术",
            "英雄召唤神兽"
        };

        public void Register(ScriptRegistry registry)
        {
            var npc = registry.Npcs.For(OnlineNpcFileName);
            npc.Page("@继续", ContinuePage);
            npc.Page("@商店套", (context, player, call, dialog) => GiveSet(context, player, "商店套", StoreWarrior, StoreWizard, StoreTaoist));
            npc.Page("@沃玛套", (context, player, call, dialog) => GiveSet(context, player, "沃玛套", WomaWarrior, WomaWizard, WomaTaoist));
            npc.Page("@祖玛套", (context, player, call, dialog) => GiveSet(context, player, "祖玛套", ZumaWarrior, ZumaWizard, ZumaTaoist));
            npc.Page("@赤月套", (context, player, call, dialog) => GiveSet(context, player, "赤月套", ChiyueWarrior, ChiyueWizard, ChiyueTaoist));

            npc.Page("@英雄技能", GiveHeroSkillsPage);
            npc.Page("@合击技能", ComboPage);
            npc.Page("@LQHL", HeroFireDragonHeartPage);
            npc.Page("@英雄商店套", (context, player, call, dialog) => GiveHeroSet(context, player, dialog, "商店套", StoreWarrior, StoreWizard, StoreTaoist));
            npc.Page("@英雄沃玛套", (context, player, call, dialog) => GiveHeroSet(context, player, dialog, "沃玛套", WomaWarrior, WomaWizard, WomaTaoist));
            npc.Page("@英雄祖玛套", (context, player, call, dialog) => GiveHeroSet(context, player, dialog, "祖玛套", ZumaWarrior, ZumaWizard, ZumaTaoist));
            npc.Page("@英雄赤月套", (context, player, call, dialog) => GiveHeroSet(context, player, dialog, "赤月套", ChiyueWarrior, ChiyueWizard, ChiyueTaoist));

            RegisterComboPage(npc, "@hj1", "破魂斩");
            RegisterComboPage(npc, "@hj2", "噬魂沼泽");
            RegisterComboPage(npc, "@hj3", "火龙气焰");
            RegisterComboPage(npc, "@hj4", "雷霆一击");
            RegisterComboPage(npc, "@hj5", "末日审判");
            RegisterComboPage(npc, "@hj6", "劈星斩");
            npc.Page("@exit", (context, player, call, dialog) => true);
        }

        public static bool PrepareListedRobotPlayer(ScriptContext context, TPlayObject player)
        {
            if (player == null || !context.Api.NameListContains(OfflineRobotSupport.OfflineRobotNameList, player.m_sCharName))
            {
                return false;
            }

            context.Api.ChangeLevel(player, 40);
            context.Api.ClearBagItems(player);
            return true;
        }

        private static bool ContinuePage(ScriptContext context, TPlayObject player, NpcPageCall call, NpcDialog dialog)
        {
            if (!EnsureListedRobot(context, player, dialog))
            {
                return true;
            }

            dialog.Say("主号领取装备：<商店套/@商店套>  <沃玛套/@沃玛套>  <祖玛套/@祖玛套>  <赤月套/@赤月套>");
            dialog.Say(" ");
            dialog.Say("英雄领取装备：<商店套/@英雄商店套>  <沃玛套/@英雄沃玛套>  <祖玛套/@英雄祖玛套>  <赤月套/@英雄赤月套>");
            dialog.Say(" ");
            dialog.Say("领取英雄技能：<英雄技能/@英雄技能>");
            dialog.Say(" ");
            dialog.Say("领取英雄合击：<领取合击技能/@合击技能>");
            dialog.Say(" ");
            dialog.Say("<关闭/@exit>");
            return true;
        }

        private static bool ComboPage(ScriptContext context, TPlayObject player, NpcPageCall call, NpcDialog dialog)
        {
            if (!EnsureListedRobot(context, player, dialog))
            {
                return true;
            }

            dialog.Say("战士 +战士合击：<[破 魂 斩]/@hj1>       道士+道士合击:<[噬魂沼泽]/@hj2>");
            dialog.Say("法师 +法师合击：<[火龙气焰]/@hj3>       战士+法师合击:<[雷霆一击]/@hj4>");
            dialog.Say("道士 +法师合击：<[末日审判]/@hj5>       战士+道士合击:<[劈星斩]/@hj6>");
            dialog.Say("合击的必备物品：<[火龙之心]/@LQHL>");
            dialog.Say(" ");
            dialog.Say("<返回/@继续>   <关闭/@exit>");
            return true;
        }

        private static bool GiveSet(
            ScriptContext context,
            TPlayObject player,
            string setName,
            GearSet warriorSet,
            GearSet wizardSet,
            GearSet taoistSet)
        {
            if (!EnsureListedRobot(context, player, null))
            {
                return true;
            }

            var set = SelectSet(context, player, warriorSet, wizardSet, taoistSet);
            if (set == null)
            {
                context.Api.LocalMessage(player, "当前职业无法领取" + setName + "。", MsgColor.Red, MsgType.Hint);
                return true;
            }

            GiveItems(context, player, set);
            TakeOnItems(context, player, set);
            GiveSkills(context, player, set.Skills);
            context.Api.LocalMessage(player, "主号" + setName + "装备和技能领取完成。", MsgColor.Green, MsgType.Hint);
            return true;
        }

        private static GearSet SelectSet(ScriptContext context, TPlayObject player, GearSet warriorSet, GearSet wizardSet, GearSet taoistSet)
        {
            if (context.Api.CheckJob(player, "warrior"))
            {
                return warriorSet;
            }

            if (context.Api.CheckJob(player, "wizard"))
            {
                return wizardSet;
            }

            if (context.Api.CheckJob(player, "taoist"))
            {
                return taoistSet;
            }

            return null;
        }

        private static void GiveItems(ScriptContext context, TPlayObject player, GearSet set)
        {
            foreach (var item in set.Items)
            {
                if (item.Count > 0)
                {
                    context.Api.GiveItem(player, item.Name, item.Count);
                }
            }
        }

        private static void TakeOnItems(ScriptContext context, TPlayObject player, GearSet set)
        {
            foreach (var item in set.TakeOnItems)
            {
                context.Api.TakeOnItem(player, item.Name, item.Slot);
            }
        }

        private static void GiveSkills(ScriptContext context, TPlayObject player, string[] skills)
        {
            foreach (var skill in skills)
            {
                context.Api.GiveSkill(player, skill, 3);
            }
        }

        private static bool GiveHeroSet(
            ScriptContext context,
            TPlayObject player,
            NpcDialog dialog,
            string setName,
            GearSet warriorSet,
            GearSet wizardSet,
            GearSet taoistSet)
        {
            if (!EnsureListedRobot(context, player, dialog))
            {
                return true;
            }

            var hero = EnsureAttachedHero(context, player, dialog);
            if (hero == null)
            {
                return true;
            }

            var set = SelectSet(context, hero, warriorSet, wizardSet, taoistSet);
            if (set == null)
            {
                context.Api.LocalMessage(player, "当前英雄职业无法领取" + setName + "。", MsgColor.Red, MsgType.Hint);
                return true;
            }

            GiveHeroItems(context, player, set);
            TakeOnHeroItems(context, player, set);
            context.Api.LocalMessage(player, "英雄" + setName + "装备领取完成。", MsgColor.Green, MsgType.Hint);
            return true;
        }

        private static bool GiveHeroSkillsPage(ScriptContext context, TPlayObject player, NpcPageCall call, NpcDialog dialog)
        {
            if (!EnsureListedRobot(context, player, dialog))
            {
                return true;
            }

            var hero = EnsureAttachedHero(context, player, dialog);
            if (hero == null)
            {
                return true;
            }

            var skills = SelectHeroSkills(context, hero);
            if (skills == null)
            {
                context.Api.LocalMessage(player, "当前英雄职业无法领取英雄技能。", MsgColor.Red, MsgType.Hint);
                return true;
            }

            GiveHeroSkills(context, player, skills);
            context.Api.LocalMessage(player, "英雄技能领取完成。", MsgColor.Green, MsgType.Hint);
            return true;
        }

        private static bool HeroFireDragonHeartPage(ScriptContext context, TPlayObject player, NpcPageCall call, NpcDialog dialog)
        {
            if (!EnsureListedRobot(context, player, dialog))
            {
                return true;
            }

            if (EnsureAttachedHero(context, player, dialog) == null)
            {
                return true;
            }

            GiveHeroFireDragonHeart(context, player);
            context.Api.LocalMessage(player, "英雄火龙之心领取完成。", MsgColor.Green, MsgType.Hint);
            return true;
        }

        private static void RegisterComboPage(NpcFileRegistry npc, string pageKey, string skillName)
        {
            npc.Page(pageKey, (context, player, call, dialog) =>
            {
                if (!EnsureListedRobot(context, player, dialog))
                {
                    return true;
                }

                if (EnsureAttachedHero(context, player, dialog) == null)
                {
                    return true;
                }

                context.Api.GiveHeroSkill(player, skillName, 3);
                GiveHeroFireDragonHeart(context, player);
                context.Api.LocalMessage(player, "英雄合击[" + skillName + "]领取完成。", MsgColor.Green, MsgType.Hint);
                return true;
            });
        }

        private static string[] SelectHeroSkills(ScriptContext context, TPlayObject hero)
        {
            if (context.Api.CheckJob(hero, "warrior"))
            {
                return HeroWarriorSkills;
            }

            if (context.Api.CheckJob(hero, "wizard"))
            {
                return HeroWizardSkills;
            }

            if (context.Api.CheckJob(hero, "taoist"))
            {
                return HeroTaoistSkills;
            }

            return null;
        }

        private static void GiveHeroItems(ScriptContext context, TPlayObject player, GearSet set)
        {
            foreach (var item in set.Items)
            {
                if (item.Count > 0)
                {
                    context.Api.GiveHeroItem(player, item.Name, item.Count);
                }
            }
        }

        private static void TakeOnHeroItems(ScriptContext context, TPlayObject player, GearSet set)
        {
            foreach (var item in set.TakeOnItems)
            {
                context.Api.TakeOnHeroItem(player, item.Name, item.Slot);
            }
        }

        private static void GiveHeroSkills(ScriptContext context, TPlayObject player, string[] skills)
        {
            foreach (var skill in skills)
            {
                context.Api.GiveHeroSkill(player, skill, 3);
            }
        }

        private static void GiveHeroFireDragonHeart(ScriptContext context, TPlayObject player)
        {
            if (!context.Api.HasHeroItem(player, "火龙之心", 1))
            {
                context.Api.GiveHeroItem(player, "火龙之心", 1);
            }

            context.Api.TakeOnHeroItem(player, "火龙之心", Grobal2.U_BUJUK);
        }

        private static TPlayObject EnsureAttachedHero(ScriptContext context, TPlayObject player, NpcDialog dialog)
        {
            var hero = context.Api.GetAttachedHero(player);
            if (hero != null)
            {
                return hero;
            }

            dialog.Say("未找到在线英雄或玩家型从属对象，无法执行英雄补给。");
            dialog.Say(" ");
            dialog.Say("<返回/@继续>   <关闭/@exit>");
            return null;
        }

        private static bool EnsureListedRobot(ScriptContext context, TPlayObject player, NpcDialog dialog)
        {
            if (player != null && context.Api.NameListContains(OfflineRobotSupport.OfflineRobotNameList, player.m_sCharName))
            {
                return true;
            }

            if (dialog != null)
            {
                dialog.Say("你来错地方了，这里不是你能来的。");
                dialog.Say("<关闭/@exit>");
            }
            else
            {
                context.Api.MessageBox(player, "你来错地方了，这里不是你能来的。");
            }

            return false;
        }

        private static GearSet Set(string[] skills, params GearItem[] items)
        {
            return new GearSet(skills, items);
        }

        private static GearItem Item(string name, int count, int slot)
        {
            return new GearItem(name, count, slot);
        }

        private sealed class GearSet
        {
            public GearSet(string[] skills, GearItem[] items)
            {
                Skills = skills;
                Items = items;
                TakeOnItems = items;
            }

            public string[] Skills { get; }
            public GearItem[] Items { get; }
            public GearItem[] TakeOnItems { get; }
        }

        private sealed class GearItem
        {
            public GearItem(string name, int count, int slot)
            {
                Name = name;
                Count = count;
                Slot = slot;
            }

            public string Name { get; }
            public int Count { get; }
            public int Slot { get; }
        }

        private static readonly GearSet ChiyueWarrior = Set(WarriorSkills,
            Item("裁决之杖", 1, Grobal2.U_WEAPON),
            Item("圣战头盔", 1, Grobal2.U_HELMET),
            Item("圣战戒指", 1, Grobal2.U_RINGL),
            Item("圣战戒指", 1, Grobal2.U_RINGR),
            Item("圣战手镯", 1, Grobal2.U_ARMRINGL),
            Item("圣战手镯", 1, Grobal2.U_ARMRINGR),
            Item("圣战项链", 1, Grobal2.U_NECKLACE),
            Item("天魔神甲", 1, Grobal2.U_DRESS),
            Item("圣战宝甲", 1, Grobal2.U_DRESS));

        private static readonly GearSet ChiyueWizard = Set(WizardSkills,
            Item("骨玉权杖", 1, Grobal2.U_WEAPON),
            Item("法神头盔", 1, Grobal2.U_HELMET),
            Item("法神戒指", 1, Grobal2.U_RINGL),
            Item("法神戒指", 1, Grobal2.U_RINGR),
            Item("法神手镯", 1, Grobal2.U_ARMRINGL),
            Item("法神手镯", 1, Grobal2.U_ARMRINGR),
            Item("法神项链", 1, Grobal2.U_NECKLACE),
            Item("法神披风", 1, Grobal2.U_DRESS),
            Item("霓裳羽衣", 1, Grobal2.U_DRESS));

        private static readonly GearSet ChiyueTaoist = Set(TaoistSkills,
            Item("龙纹剑", 1, Grobal2.U_WEAPON),
            Item("天尊头盔", 1, Grobal2.U_HELMET),
            Item("天尊戒指", 1, Grobal2.U_RINGL),
            Item("天尊戒指", 1, Grobal2.U_RINGR),
            Item("天尊手镯", 1, Grobal2.U_ARMRINGL),
            Item("天尊手镯", 1, Grobal2.U_ARMRINGR),
            Item("天尊项链", 1, Grobal2.U_NECKLACE),
            Item("天尊道袍", 1, Grobal2.U_DRESS),
            Item("天师长袍", 1, Grobal2.U_DRESS));

        private static readonly GearSet ZumaWarrior = Set(WarriorSkills,
            Item("裁决之杖", 1, Grobal2.U_WEAPON),
            Item("黑铁头盔", 1, Grobal2.U_HELMET),
            Item("力量戒指", 1, Grobal2.U_RINGL),
            Item("力量戒指", 1, Grobal2.U_RINGR),
            Item("骑士手镯", 1, Grobal2.U_ARMRINGL),
            Item("骑士手镯", 1, Grobal2.U_ARMRINGR),
            Item("绿色项链", 1, Grobal2.U_NECKLACE),
            Item("战神盔甲(男)", 1, Grobal2.U_DRESS),
            Item("战神盔甲(女)", 1, Grobal2.U_DRESS));

        private static readonly GearSet ZumaWizard = Set(WizardSkills,
            Item("骨玉权杖", 1, Grobal2.U_WEAPON),
            Item("道士头盔", 1, Grobal2.U_HELMET),
            Item("紫碧螺", 1, Grobal2.U_RINGL),
            Item("紫碧螺", 1, Grobal2.U_RINGR),
            Item("龙之手镯", 1, Grobal2.U_ARMRINGL),
            Item("龙之手镯", 1, Grobal2.U_ARMRINGR),
            Item("恶魔铃铛", 1, Grobal2.U_NECKLACE),
            Item("恶魔长袍(男)", 1, Grobal2.U_DRESS),
            Item("恶魔长袍(女)", 1, Grobal2.U_DRESS));

        private static readonly GearSet ZumaTaoist = Set(TaoistSkills,
            Item("龙纹剑", 1, Grobal2.U_WEAPON),
            Item("道士头盔", 1, Grobal2.U_HELMET),
            Item("泰坦戒指", 1, Grobal2.U_RINGL),
            Item("泰坦戒指", 1, Grobal2.U_RINGR),
            Item("三眼手镯", 1, Grobal2.U_ARMRINGL),
            Item("三眼手镯", 1, Grobal2.U_ARMRINGR),
            Item("灵魂项链", 1, Grobal2.U_NECKLACE),
            Item("灵魂战衣(男)", 1, Grobal2.U_DRESS),
            Item("灵魂战衣(女)", 1, Grobal2.U_DRESS));

        private static readonly GearSet WomaWarrior = Set(WarriorSkills,
            Item("井中月", 1, Grobal2.U_WEAPON),
            Item("道士头盔", 1, Grobal2.U_HELMET),
            Item("龙之戒指", 1, Grobal2.U_RINGL),
            Item("龙之戒指", 1, Grobal2.U_RINGR),
            Item("幽灵手套", 1, Grobal2.U_ARMRINGL),
            Item("幽灵手套", 1, Grobal2.U_ARMRINGR),
            Item("幽灵项链", 1, Grobal2.U_NECKLACE),
            Item("重盔甲(男)", 1, Grobal2.U_DRESS),
            Item("重盔甲(女)", 1, Grobal2.U_DRESS));

        private static readonly GearSet WomaWizard = Set(WizardSkills,
            Item("魔杖", 1, Grobal2.U_WEAPON),
            Item("道士头盔", 1, Grobal2.U_HELMET),
            Item("红宝石戒指", 1, Grobal2.U_RINGL),
            Item("红宝石戒指", 1, Grobal2.U_RINGR),
            Item("思贝儿手镯", 1, Grobal2.U_ARMRINGL),
            Item("思贝儿手镯", 1, Grobal2.U_ARMRINGR),
            Item("生命项链", 1, Grobal2.U_NECKLACE),
            Item("魔法长袍(男)", 1, Grobal2.U_DRESS),
            Item("魔法长袍(女)", 1, Grobal2.U_DRESS));

        private static readonly GearSet WomaTaoist = Set(TaoistSkills,
            Item("银蛇", 1, Grobal2.U_WEAPON),
            Item("道士头盔", 1, Grobal2.U_HELMET),
            Item("铂金戒指", 1, Grobal2.U_RINGL),
            Item("铂金戒指", 1, Grobal2.U_RINGR),
            Item("心灵手镯", 1, Grobal2.U_ARMRINGL),
            Item("心灵手镯", 1, Grobal2.U_ARMRINGR),
            Item("天竺项链", 1, Grobal2.U_NECKLACE),
            Item("灵魂战衣(男)", 1, Grobal2.U_DRESS),
            Item("灵魂战衣(女)", 1, Grobal2.U_DRESS));

        private static readonly GearSet StoreWarrior = Set(WarriorSkills,
            Item("炼狱", 1, Grobal2.U_WEAPON),
            Item("道士头盔", 1, Grobal2.U_HELMET),
            Item("珊瑚戒指", 1, Grobal2.U_RINGL),
            Item("珊瑚戒指", 1, Grobal2.U_RINGR),
            Item("死神手套", 1, Grobal2.U_ARMRINGL),
            Item("死神手套", 1, Grobal2.U_ARMRINGR),
            Item("蓝翡翠项链", 1, Grobal2.U_NECKLACE),
            Item("重盔甲(男)", 1, Grobal2.U_DRESS),
            Item("重盔甲(女)", 1, Grobal2.U_DRESS));

        private static readonly GearSet StoreWizard = Set(WizardSkills,
            Item("魔杖", 1, Grobal2.U_WEAPON),
            Item("道士头盔", 1, Grobal2.U_HELMET),
            Item("魅力戒指", 1, Grobal2.U_RINGL),
            Item("魅力戒指", 1, Grobal2.U_RINGR),
            Item("黑檀手镯", 1, Grobal2.U_ARMRINGL),
            Item("黑檀手镯", 1, Grobal2.U_ARMRINGR),
            Item("放大镜", 1, Grobal2.U_NECKLACE),
            Item("魔法长袍(男)", 1, Grobal2.U_DRESS),
            Item("魔法长袍(女)", 1, Grobal2.U_DRESS));

        private static readonly GearSet StoreTaoist = Set(TaoistSkills,
            Item("银蛇", 1, Grobal2.U_WEAPON),
            Item("道士头盔", 1, Grobal2.U_HELMET),
            Item("降妖除魔戒指", 1, Grobal2.U_RINGL),
            Item("降妖除魔戒指", 1, Grobal2.U_RINGR),
            Item("道士手镯", 1, Grobal2.U_ARMRINGL),
            Item("道士手镯", 1, Grobal2.U_ARMRINGR),
            Item("竹笛", 1, Grobal2.U_NECKLACE),
            Item("灵魂战衣(男)", 1, Grobal2.U_DRESS),
            Item("灵魂战衣(女)", 1, Grobal2.U_DRESS));
    }
}
