using GameSvr.Scripting;
using LomScripts.SystemScripts._00Default;
using SystemModule;

namespace LomScripts.NPCs.MarketDef
{
    [ScriptModule("NPCs/MarketDef/OfflineRobotSettingsPages")]
    public sealed class OfflineRobotSettingsPages : IScriptModule
    {
        private const string OnlineNpcFileName = "Market_Def/LEGM2.CC假人NPC/假人上线NPC-jiaren";
        private const string RobotGlobalVars = OfflineRobotSupport.RobotGlobalVars;

        public void Register(ScriptRegistry registry)
        {
            var npc = registry.Npcs.For(OnlineNpcFileName);
            npc.Page("@main", Main);
            npc.Page("@假人设置页面", SettingsPage);
            npc.Page("@下一页", NextPage);
            npc.Page("@假人到指定地图", MapInputPage);
            npc.Page("@踢出所有假人", KickAllRobots);
            npc.Page("@改变踢出", ResetKickAllRobots);
            npc.Page("@设置假人回家", SetRobotsHome);
            npc.Page("@设置假人外出", SetRobotsOut);

            RegisterTextInput(npc, "@@假人到指定地图A", ApplySpecifiedMap);
            RegisterIntSetting(npc, "@土城挂机人数", "@@土城挂机人数A", "土城挂机数", "@下一页", "假人挂机人数，建议设置 1-50。");
            RegisterIntSetting(npc, "@设置假人时长", "@@设置假人时长A", "假人挂机时长", "@下一页", "假人挂机时间，建议设置 60-360 分钟。");
            RegisterIntSetting(npc, "@修改英雄回血", "@@修改英雄回血A", "英雄回血数", "@假人设置页面", "设置英雄每秒回血数量，建议 30-60。");
            RegisterIntSetting(npc, "@修改主号回血", "@@修改主号回血A", "主号回血数", "@假人设置页面", "设置主号每秒回血数量，建议 30-60。");
            RegisterIntSetting(npc, "@开启一键加载", "@@开启一键加载A", "开一键加载", "@假人设置页面", "输入 1 开启，输入 0 关闭。", allowZero: true);
            RegisterIntSetting(npc, "@修改行会类型", "@@修改行会类型A", "是否加入行会", "@下一页", "输入 3 自动加入行会，输入 4 不自动加入。", allowZero: true);
            RegisterIntSetting(npc, "@修改泡点类型", "@@修改泡点类型A", "是否允许泡点", "@假人设置页面", "输入 5 开启泡点经验，输入 6 关闭。");
            RegisterIntSetting(npc, "@修改每秒经验", "@@修改每秒经验A", "每秒经验数", "@假人设置页面", "设置每秒在线泡点经验。");
            RegisterIntSetting(npc, "@修改回城血量", "@@修改回城血量A", "假人回城血", "@假人设置页面", "设置触发回城的最低血量。");
            RegisterIntSetting(npc, "@修改随机血量", "@@修改随机血量A", "假人随机血", "@假人设置页面", "设置触发随机传送的最低血量。");
            RegisterIntSetting(npc, "@修改回收时间", "@@修改回收时间A", "回起始时间", "@下一页", "设置随机回收广播间隔，单位毫秒。");
            RegisterIntSetting(npc, "@修改充值时间", "@@修改充值时间A", "充起始时间", "@下一页", "设置随机充值广播间隔，单位毫秒。");
        }

        private static bool Main(ScriptContext context, TPlayObject player, NpcPageCall call, NpcDialog dialog)
        {
            if (context.Api.IsAdmin(player))
            {
                context.Api.Goto(dialog, "@假人设置页面");
                return true;
            }

            if (!context.Api.NameListContains(OfflineRobotSupport.OfflineRobotNameList, player?.m_sCharName))
            {
                context.Api.MessageBox(player, "你来错地方了，这里不是你能来的。");
                return true;
            }

            OfflineRobotOnlineNpcPages.PrepareListedRobotPlayer(context, player);
            context.Api.Goto(dialog, "@继续");
            return true;
        }

        private static bool SettingsPage(ScriptContext context, TPlayObject player, NpcPageCall call, NpcDialog dialog)
        {
            if (!EnsureAdmin(context, player))
            {
                return true;
            }

            OfflineRobotSupport.LoadGlobals(context);
            dialog.Say("<color=clFuchsia 假人设置总参数：>当前假人版本V3.0 <color=clFuchsia 作者：WWW.LEGM2.CC> <下一页/@下一页>");
            dialog.Say("<color=clOlive --------------------------------------------------------->");
            dialog.Say("<color=clLime 开启一键加载：><color=clOlive 注释：1=开启0=关闭 ><开启一键加载/@开启一键加载> | 当前值[ " + Global(context, "开一键加载") + " ]");
            dialog.Say("<color=clLime 是否允许泡点：><color=clOlive 注释：5=开启6=关闭 ><修改泡点类型/@修改泡点类型> | 当前值[ " + Global(context, "是否允许泡点") + " ]");
            dialog.Say("<color=clLime 设置每秒经验：><color=clOlive 注释：默认3000经验> <修改每秒经验/@修改每秒经验> | 当前值[ " + Global(context, "每秒经验数") + " ]");
            dialog.Say("<color=clLime 假人回城血量：><color=clOlive 注释：低血回盟重阈值 ><修改回城血量/@修改回城血量> | 当前值[ " + Global(context, "假人回城血") + " ]");
            dialog.Say("<color=clLime 假人随机血量：><color=clOlive 注释：低血随机阈值 ><修改随机血量/@修改随机血量> | 当前值[ " + Global(context, "假人随机血") + " ]");
            dialog.Say("<color=clLime 主号每秒回血：><color=clOlive 主号每秒回血数量 ><修改主号回血/@修改主号回血> | 当前值[ " + Global(context, "主号回血数") + " ]");
            dialog.Say("<color=clLime 英雄每秒回血：><color=clOlive 英雄每秒回血数量 ><修改英雄回血/@修改英雄回血> | 当前值[ " + Global(context, "英雄回血数") + " ]");
            return true;
        }

        private static bool NextPage(ScriptContext context, TPlayObject player, NpcPageCall call, NpcDialog dialog)
        {
            if (!EnsureAdmin(context, player))
            {
                return true;
            }

            OfflineRobotSupport.LoadGlobals(context);
            dialog.Say("<color=clFuchsia 假人设置总参数：>当前假人版本V3.0 <color=clFuchsia 作者：WWW.LEGM2.CC> <上一页/@假人设置页面>");
            dialog.Say("<color=clOlive --------------------------------------------------------->");
            dialog.Say("<color=clLime 所有假人回家：><color=clOlive 注释：回到假人地图 ><设置假人回家/@设置假人回家> | 当前值[ 无参 ]");
            dialog.Say("<color=clLime 所有假人外出：><color=clOlive 注释：正常打怪模式 ><设置假人外出/@设置假人外出> | 当前值[ 无参 ]");
            dialog.Say("<color=clLime 假人在线时长：><color=clOlive 注释：默认300分钟 ><设置假人时长/@设置假人时长> | 当前值[ " + Global(context, "假人挂机时长") + " ]");
            dialog.Say("<color=clLime 土城挂机人数：><color=clOlive 注释：默认5个假人 ><土城挂机人数/@土城挂机人数> | 当前值[ " + Global(context, "土城挂机数") + " ]");
            dialog.Say("<color=clLime 自动加入行会：><color=clOlive 注释：3=加入4=不加入 ><修改行会类型/@修改行会类型> | 当前值[ " + Global(context, "是否加入行会") + " ]");
            dialog.Say("<color=clLime 回收广播间隔：><修改回收时间/@修改回收时间> | 当前值[ " + Global(context, "回起始时间") + " ] 毫秒");
            dialog.Say("<color=clLime 充值广播间隔：><修改充值时间/@修改充值时间> | 当前值[ " + Global(context, "充起始时间") + " ] 毫秒");
            dialog.Say("<color=clOlive --------------------------------------------------------->");
            dialog.Say("<踢出所有假人/@踢出所有假人>   <假人到指定地图/@假人到指定地图>");
            return true;
        }

        private static bool MapInputPage(ScriptContext context, TPlayObject player, NpcPageCall call, NpcDialog dialog)
        {
            if (!EnsureAdmin(context, player))
            {
                return true;
            }

            dialog.Say("注释：设置地图编号后，所有假人会在定时循环中传送到指定地图编号。");
            dialog.Say("当前指定地图：[ " + Global(context, "新手地图") + " ]");
            dialog.Say("<输入地图编号/@@假人到指定地图A>   <返回/@下一页>");
            return true;
        }

        private static bool KickAllRobots(ScriptContext context, TPlayObject player, NpcPageCall call, NpcDialog dialog)
        {
            if (!EnsureAdmin(context, player))
            {
                return true;
            }

            SaveInt(context, "踢出所有假人", 1);
            var queued = context.UserEngine?.ClearQueuedAILogons() ?? 0;
            var active = context.UserEngine?.RequestKickAllAIPlayObjects() ?? 0;
            context.Api.LocalMessage(player, "已请求踢出运行态假人" + active + "个，清理待上线队列" + queued + "个；名单挂机假人仍会在定时循环中踢出。", MsgColor.Green, MsgType.Hint);
            context.Api.DelayGotoMilliseconds(player, call, 10000, "@改变踢出");
            return true;
        }

        private static bool ResetKickAllRobots(ScriptContext context, TPlayObject player, NpcPageCall call, NpcDialog dialog)
        {
            SaveInt(context, "踢出所有假人", 0);
            return true;
        }

        private static bool SetRobotsHome(ScriptContext context, TPlayObject player, NpcPageCall call, NpcDialog dialog)
        {
            if (!EnsureAdmin(context, player))
            {
                return true;
            }

            SaveInt(context, "假人回家", 1);
            context.Api.LocalMessage(player, "请耐心等待5秒，假人都回来了！", MsgColor.Green, MsgType.Hint);
            return true;
        }

        private static bool SetRobotsOut(ScriptContext context, TPlayObject player, NpcPageCall call, NpcDialog dialog)
        {
            if (!EnsureAdmin(context, player))
            {
                return true;
            }

            SaveInt(context, "假人外出", 1);
            context.Api.LocalMessage(player, "请耐心等待5秒，假人都出去了！", MsgColor.Green, MsgType.Hint);
            return true;
        }

        private static bool ApplySpecifiedMap(ScriptContext context, TPlayObject player, NpcPageCall call, string input, NpcDialog dialog)
        {
            if (!EnsureAdmin(context, player))
            {
                return true;
            }

            var mapName = (input ?? string.Empty).Trim();
            if (string.IsNullOrWhiteSpace(mapName))
            {
                context.Api.MessageBox(player, "你没有输入任何地图编号。");
                context.Api.Goto(dialog, "@下一页");
                return true;
            }

            SaveInt(context, "新手等级", 1);
            context.Api.SetGlobalVar("新手地图", mapName);
            context.Api.SaveGlobalValue(RobotGlobalVars, "新手地图", mapName);
            context.Api.MessageBox(player, "[提示]：指定地图已经设置成功，所有假人将在定时循环中到达指定地图:" + mapName);
            context.Api.Goto(dialog, "@假人设置页面");
            return true;
        }

        private static void RegisterIntSetting(
            NpcFileRegistry npc,
            string pageKey,
            string inputPageKey,
            string globalKey,
            string returnPageKey,
            string prompt,
            bool allowZero = false)
        {
            npc.Page(pageKey, (context, player, call, dialog) =>
            {
                if (!EnsureAdmin(context, player))
                {
                    return true;
                }

                dialog.Say(prompt);
                dialog.Say("当前值：[ " + Global(context, globalKey) + " ]");
                dialog.Say("<输入数值/" + inputPageKey + ">   <返回/" + returnPageKey + ">");
                return true;
            });

            npc.RequestInput(inputPageKey, (context, player, call, input, dialog) =>
            {
                if (!EnsureAdmin(context, player))
                {
                    return true;
                }

                if (!int.TryParse((input ?? string.Empty).Trim(), out var value) || (!allowZero && value <= 0) || value < 0)
                {
                    context.Api.MessageBox(player, "你没有输入有效数字。");
                    context.Api.Goto(dialog, returnPageKey);
                    return true;
                }

                SaveInt(context, globalKey, value);
                context.Api.Goto(dialog, returnPageKey);
                return true;
            });
        }

        private static void RegisterTextInput(NpcFileRegistry npc, string inputPageKey, OnNpcInputHook callback)
        {
            npc.RequestInput(inputPageKey, callback);
        }

        private static bool EnsureAdmin(ScriptContext context, TPlayObject player)
        {
            if (context.Api.IsAdmin(player))
            {
                return true;
            }

            context.Api.MessageBox(player, "你没有权限使用假人管理设置。");
            return false;
        }

        private static string Global(ScriptContext context, string key)
        {
            return context.Api.GetGlobalVar(key, string.Empty);
        }

        private static void SaveInt(ScriptContext context, string key, int value)
        {
            context.Api.SetGlobalInt(key, value);
            context.Api.SaveGlobalInt(RobotGlobalVars, key, value);
        }
    }
}
