using GameSvr.Scripting;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using SystemModule;

namespace LomScripts.SystemScripts._00Default
{
    /// <summary>
    /// 对齐：Envir/UserCmd.txt、QFunction @UserCmd1-9
    /// 以及 Envir/SystemScripts/00Default/CustomCommands.txt 的命令物品入口。
    /// </summary>
    [ScriptModule("SystemScripts/00Default/CustomCommandHooks")]
    public sealed class CustomCommandHooks : IScriptModule
    {
        private const byte RainlightDressEffectType = 27;
        private const string ShinsuGuardItem = "神兽护卫[7d]";
        private const string RestStoneItem = "安息之石[7d]";
        private const string AncientStoneItem = "远古神石[3d]";
        private const string WebCommandUrl = "http://www.aresm2.com/web.htm";
        private static readonly SystemModule.Common.BoundedSerialExecutor RechargeListExecutor = new SystemModule.Common.BoundedSerialExecutor(128);
        private static readonly Encoding RechargeListEncoding = SystemModule.LegacyProtocolEncoding.Gb2312;
        private static readonly (string RelativePath, int Amount, bool StopAfterAward)[] RechargeGameGoldSources = CreateRechargeGameGoldSources();

        public void Register(ScriptRegistry registry)
        {
            registry.RegisterCustomCommand("召唤神兽");
            registry.RegisterCustomCommand("PK");
            registry.RegisterCustomCommand("外形关闭");
            registry.RegisterCustomCommand("雨光开启");
            registry.RegisterCustomCommand("雨光关闭");
            registry.RegisterCustomCommand("安息开启");
            registry.RegisterCustomCommand("安息关闭");
            registry.RegisterCustomCommand("远古开启");
            registry.RegisterCustomCommand("远古关闭");
            registry.RegisterCustomCommand("元宝");
            registry.RegisterCustomCommand("代练");
            registry.RegisterCustomCommand("离线摆摊");
            registry.RegisterCustomCommand("喊");
            registry.RegisterCustomCommand("传");
            registry.RegisterCustomCommand("公告");
            registry.RegisterCustomCommand("web");
            registry.RegisterCustomCommand("洗红名");
            registry.RegisterCustomCommand("检测");
            registry.RegisterCustomCommand("邮件");
            registry.RegisterCustomCommand("一");
            registry.RegisterCustomCommand("二");
            registry.RegisterCustomCommand("三");

            registry.RegisterOnPlayerCustomCommand(OnPlayerCustomCommand);
        }

        private static ScriptHookResult OnPlayerCustomCommand(ScriptContext context, TPlayObject player, string command, string[] args)
        {
            if (player == null)
            {
                return ScriptHookResult.Continue;
            }

            var cmd = command?.Trim() ?? string.Empty;
            if (cmd.Length == 0)
            {
                return ScriptHookResult.Continue;
            }

            if (string.Equals(cmd, "召唤神兽", StringComparison.OrdinalIgnoreCase))
            {
                if (!context.Api.HasItem(player, ShinsuGuardItem))
                {
                    context.Api.Hint(player, "需要神兽护卫卷书(可在游戏商城购买)");
                    return ScriptHookResult.Handled;
                }

                if (context.Api.GetPetCount(player) > 0)
                {
                    context.Api.ClearPets(player);
                    return ScriptHookResult.Handled;
                }

                context.Api.GivePet(player, "神兽", petCount: 1, petLevel: 0);
                context.Api.Hint(player, "一只神兽被召唤来协助你战斗");
                return ScriptHookResult.Handled;
            }

            if (string.Equals(cmd, "PK", StringComparison.OrdinalIgnoreCase))
            {
                context.Api.Hint(player, "你现在的PK值为 " + player.m_nPkPoint);
                context.Api.Hint(player, "你现在的声望为 " + context.Api.GetCredit(player) + " 点，使用 @洗红名 可消除100点PK值。");
                return ScriptHookResult.Handled;
            }

            if (string.Equals(cmd, "洗红名", StringComparison.OrdinalIgnoreCase))
            {
                context.Api.OpenDefaultNpcPage(player, "Market_Def/QFunction-0", "@UserCmd2");
                return ScriptHookResult.Handled;
            }

            if (string.Equals(cmd, "元宝", StringComparison.OrdinalIgnoreCase))
            {
                return ClaimRechargeGameGold(context, player);
            }

            if (string.Equals(cmd, "代练", StringComparison.OrdinalIgnoreCase))
            {
                context.Api.OpenDefaultNpcPage(player, "Market_Def/QFunction-0", "@系统代练");
                return ScriptHookResult.Handled;
            }

            if (string.Equals(cmd, "web", StringComparison.OrdinalIgnoreCase))
            {
                if (!context.Api.OpenBrowser(player, WebCommandUrl))
                {
                    context.Api.MessageBox(player, "客户端内嵌网页打开失败，当前地址：" + WebCommandUrl);
                }

                return ScriptHookResult.Handled;
            }

            if (string.Equals(cmd, "邮件", StringComparison.OrdinalIgnoreCase))
            {
                return HandleNpcParcelCommand(context, player, args);
            }

            if (string.Equals(cmd, "喊", StringComparison.OrdinalIgnoreCase))
            {
                var message = GetRawArgs(args);
                if (string.IsNullOrWhiteSpace(message))
                {
                    context.Api.OpenDefaultNpcPage(player, "Market_Def/QFunction-0", "@UserCmd4");
                    return ScriptHookResult.Handled;
                }

                if (!context.Api.CheckGameGold(player, ">", 4) || context.Api.TakeGameGold(player, 5) != 5)
                {
                    context.Api.Hint(player, "提示：喊话一次需要5元宝");
                    return ScriptHookResult.Handled;
                }

                context.Api.GlobalMessage(player.m_sCharName + ": " + message, MsgColor.Red, MsgType.Cust);
                return ScriptHookResult.Handled;
            }

            if (string.Equals(cmd, "传", StringComparison.OrdinalIgnoreCase))
            {
                var message = GetRawArgs(args);
                if (string.IsNullOrWhiteSpace(message))
                {
                    context.Api.OpenDefaultNpcPage(player, "Market_Def/QFunction-0", "@UserCmd6");
                    return ScriptHookResult.Handled;
                }

                if (!context.Api.CheckGameGold(player, ">", 5) || context.Api.TakeGameGold(player, 6) != 6)
                {
                    context.Api.Hint(player, "提示：使用千里传音需要支付6元宝");
                    return ScriptHookResult.Handled;
                }

                context.Api.ScriptSendMessage(player.m_sCharName + ":" + message, 0, 151, 235);
                return ScriptHookResult.Handled;
            }

            if (string.Equals(cmd, "公告", StringComparison.OrdinalIgnoreCase))
            {
                if (!context.Api.IsAdmin(player))
                {
                    context.Api.MessageBox(player, "权限不足，无法发送公告。");
                    return ScriptHookResult.Handled;
                }

                var message = GetRawArgs(args);
                if (string.IsNullOrWhiteSpace(message))
                {
                    context.Api.OpenDefaultNpcPage(player, "Market_Def/QFunction-0", "@UserCmd7");
                    return ScriptHookResult.Handled;
                }

                SendScrollMessage(message, 251, 0);
                return ScriptHookResult.Handled;
            }

            if (string.Equals(cmd, "检测", StringComparison.OrdinalIgnoreCase))
            {
                context.Api.OpenDefaultNpcPage(player, "Market_Def/QFunction-0", "@UserCmd9");
                return ScriptHookResult.Handled;
            }

            if (string.Equals(cmd, "离线摆摊", StringComparison.OrdinalIgnoreCase))
            {
                if (!context.Api.IsOnMap(player, "GA0"))
                {
                    context.Api.MessageBox(player, "离线摆摊只可以在[庄园]使用");
                    return ScriptHookResult.Handled;
                }

                context.Api.OpenDefaultNpcPage(player, "Market_Def/QFunction-0", "@UserCmd3");
                return ScriptHookResult.Handled;
            }

            if (string.Equals(cmd, "一", StringComparison.OrdinalIgnoreCase)
                || string.Equals(cmd, "二", StringComparison.OrdinalIgnoreCase)
                || string.Equals(cmd, "三", StringComparison.OrdinalIgnoreCase))
            {
                ApplyStallLook(context, player, GetStallLookIndex(cmd));
                return ScriptHookResult.Handled;
            }

            if (string.Equals(cmd, "外形关闭", StringComparison.OrdinalIgnoreCase))
            {
                context.Api.ClearStallLook(player);
                context.Api.RemoveBuff(player, BuffType.变形效果);
                context.Api.Hint(player, "外观效果已解除 ");
                return ScriptHookResult.Handled;
            }

            if (string.Equals(cmd, "雨光开启", StringComparison.OrdinalIgnoreCase))
            {
                if (player.m_btDressEffType == RainlightDressEffectType)
                {
                    context.Api.AddBuffFromSetBuffs(player, BuffType.华丽雨光, player, seconds: 1800, refreshStats: false);
                    context.Api.Hint(player, "攻击/魔攻/道术+3, 敏捷+4, 中毒恢复+1, 经验值+30%");
                }
                else
                {
                    context.Api.Hint(player, "你没有穿着华丽的雨光时装!");
                }

                return ScriptHookResult.Handled;
            }

            if (string.Equals(cmd, "雨光关闭", StringComparison.OrdinalIgnoreCase))
            {
                if (player.m_btDressEffType == RainlightDressEffectType)
                {
                    context.Api.RemoveBuff(player, BuffType.华丽雨光);
                    context.Api.Hint(player, "雨光特效已经停止");
                }
                else
                {
                    context.Api.Hint(player, "你没有穿着华丽的雨光时装！");
                }

                return ScriptHookResult.Handled;
            }

            if (string.Equals(cmd, "安息开启", StringComparison.OrdinalIgnoreCase))
            {
                if (context.Api.HasItem(player, RestStoneItem))
                {
                    context.Api.AddBuffFromSetBuffs(player, BuffType.安息之气, player, seconds: 14400, refreshStats: false);
                    context.Api.Hint(player, "经验提高30%");
                }
                else
                {
                    context.Api.Hint(player, "你没有 安息之石!");
                }

                return ScriptHookResult.Handled;
            }

            if (string.Equals(cmd, "安息关闭", StringComparison.OrdinalIgnoreCase))
            {
                if (context.Api.HasItem(player, RestStoneItem))
                {
                    context.Api.RemoveBuff(player, BuffType.安息之气);
                    context.Api.Hint(player, "经验提高BUFF已经停止");
                }
                else
                {
                    context.Api.Hint(player, "你没有 安息之石！");
                }

                return ScriptHookResult.Handled;
            }

            if (string.Equals(cmd, "远古开启", StringComparison.OrdinalIgnoreCase))
            {
                if (context.Api.HasItem(player, AncientStoneItem))
                {
                    context.Api.AddBuffFromSetBuffs(player, BuffType.远古气息, player, seconds: 14400, refreshStats: false);
                    context.Api.Hint(player, "经验提高50%");
                }
                else
                {
                    context.Api.Hint(player, "你没有 远古神石!");
                }

                return ScriptHookResult.Handled;
            }

            if (string.Equals(cmd, "远古关闭", StringComparison.OrdinalIgnoreCase))
            {
                if (context.Api.HasItem(player, AncientStoneItem))
                {
                    context.Api.RemoveBuff(player, BuffType.远古气息);
                    context.Api.Hint(player, "经验提高BUFF已经停止");
                }
                else
                {
                    context.Api.Hint(player, "你没有 远古神石！");
                }

                return ScriptHookResult.Handled;
            }

            return ScriptHookResult.Continue;
        }

        private static ScriptHookResult HandleNpcParcelCommand(ScriptContext context, TPlayObject player, string[] args)
        {
            var action = args != null && args.Length > 0 ? (args[0] ?? string.Empty).Trim() : string.Empty;
            if (action.Length == 0
                || string.Equals(action, "帮助", StringComparison.OrdinalIgnoreCase)
                || string.Equals(action, "help", StringComparison.OrdinalIgnoreCase)
                || string.Equals(action, "open", StringComparison.OrdinalIgnoreCase))
            {
                ShowNpcParcelCommandUsage(context, player);
                context.Api.OpenNpcSendParcelPanel(player);
                return ScriptHookResult.Handled;
            }

            if (string.Equals(action, "领取", StringComparison.OrdinalIgnoreCase)
                || string.Equals(action, "collect", StringComparison.OrdinalIgnoreCase))
            {
                var collect = context.Api.CollectNpcParcelsDetailed(player);
                if (collect.Success)
                {
                    context.Api.Hint(
                        player,
                        "NPC邮件领取成功：包裹="
                        + collect.ParcelCount.ToString(CultureInfo.InvariantCulture)
                        + "，物品="
                        + collect.ItemCount.ToString(CultureInfo.InvariantCulture)
                        + "，金币="
                        + collect.Gold.ToString(CultureInfo.InvariantCulture));
                }
                else
                {
                    context.Api.Hint(player, "NPC邮件领取失败：" + collect.Message);
                }

                return ScriptHookResult.Handled;
            }

            if (string.Equals(action, "预览", StringComparison.OrdinalIgnoreCase)
                || string.Equals(action, "preview", StringComparison.OrdinalIgnoreCase))
            {
                var itemMessage = string.Empty;
                if (!TryParseNpcParcelGold(args, 1, out var gold)
                    || !TryParseNpcParcelStampedArg(args, 2, out var stamped)
                    || !TryParseNpcParcelItemIndexes(args, 3, out var itemMakeIndexes, out itemMessage))
                {
                    context.Api.Hint(player, string.IsNullOrEmpty(itemMessage) ? "NPC邮件预览参数无效。" : itemMessage);
                    ShowNpcParcelCommandUsage(context, player);
                    return ScriptHookResult.Handled;
                }

                var preview = context.Api.PreviewNpcParcelCost(player, itemMakeIndexes, gold, stamped);
                if (preview.Success)
                {
                    context.Api.Hint(
                        player,
                        "NPC邮件预览成功：金币="
                        + preview.Gold.ToString(CultureInfo.InvariantCulture)
                        + "，物品="
                        + preview.ItemUniqueIds.Length.ToString(CultureInfo.InvariantCulture)
                        + "，预计手续费="
                        + preview.Cost.ToString(CultureInfo.InvariantCulture)
                        + "，基础费用="
                        + preview.BaseCost.ToString(CultureInfo.InvariantCulture));
                }
                else
                {
                    context.Api.Hint(player, "NPC邮件预览失败：" + preview.Message);
                }

                return ScriptHookResult.Handled;
            }

            if (string.Equals(action, "发送", StringComparison.OrdinalIgnoreCase)
                || string.Equals(action, "send", StringComparison.OrdinalIgnoreCase))
            {
                var itemMessage = string.Empty;
                if (args == null
                    || args.Length < 3
                    || string.IsNullOrWhiteSpace(args[1])
                    || !TryParseNpcParcelGold(args, 2, out var gold)
                    || !TryParseNpcParcelStampedArg(args, 3, out var stamped)
                    || !TryParseNpcParcelItemIndexes(args, 4, out var itemMakeIndexes, out itemMessage))
                {
                    context.Api.Hint(player, string.IsNullOrEmpty(itemMessage) ? "NPC邮件发送参数无效。" : itemMessage);
                    ShowNpcParcelCommandUsage(context, player);
                    return ScriptHookResult.Handled;
                }

                var send = context.Api.SendNpcParcel(player, args[1], itemMakeIndexes, gold, stamped);
                if (send.Success)
                {
                    context.Api.Hint(
                        player,
                        "NPC邮件发送成功：收件人="
                        + send.ReceiverName
                        + "，金币="
                        + send.Gold.ToString(CultureInfo.InvariantCulture)
                        + "，物品="
                        + send.ItemCount.ToString(CultureInfo.InvariantCulture)
                        + "，手续费="
                        + send.Cost.ToString(CultureInfo.InvariantCulture));
                }
                else
                {
                    context.Api.Hint(player, "NPC邮件发送失败：" + send.Message);
                }

                return ScriptHookResult.Handled;
            }

            ShowNpcParcelCommandUsage(context, player);
            return ScriptHookResult.Handled;
        }

        private static void ShowNpcParcelCommandUsage(ScriptContext context, TPlayObject player)
        {
            context.Api.Hint(player, "NPC邮件命令：@邮件 领取；@邮件 预览 金币 邮票 MakeIndex列表；@邮件 发送 收件人 金币 邮票 MakeIndex列表。无物品填 -，邮票填 0 或 1。");
        }

        private static bool TryParseNpcParcelGold(string[] args, int index, out uint gold)
        {
            gold = 0;
            if (args == null || index < 0 || index >= args.Length)
            {
                return false;
            }

            return uint.TryParse((args[index] ?? string.Empty).Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out gold);
        }

        private static bool TryParseNpcParcelStampedArg(string[] args, int index, out bool stamped)
        {
            stamped = false;
            if (args == null || index < 0 || index >= args.Length)
            {
                return true;
            }

            var value = (args[index] ?? string.Empty).Trim();
            if (value.Length == 0
                || string.Equals(value, "0", StringComparison.OrdinalIgnoreCase)
                || string.Equals(value, "false", StringComparison.OrdinalIgnoreCase)
                || string.Equals(value, "no", StringComparison.OrdinalIgnoreCase)
                || string.Equals(value, "否", StringComparison.OrdinalIgnoreCase)
                || string.Equals(value, "-", StringComparison.OrdinalIgnoreCase))
            {
                stamped = false;
                return true;
            }

            if (string.Equals(value, "1", StringComparison.OrdinalIgnoreCase)
                || string.Equals(value, "true", StringComparison.OrdinalIgnoreCase)
                || string.Equals(value, "yes", StringComparison.OrdinalIgnoreCase)
                || string.Equals(value, "是", StringComparison.OrdinalIgnoreCase)
                || string.Equals(value, "邮票", StringComparison.OrdinalIgnoreCase))
            {
                stamped = true;
                return true;
            }

            return false;
        }

        private static bool TryParseNpcParcelItemIndexes(string[] args, int startIndex, out int[] itemMakeIndexes, out string message)
        {
            itemMakeIndexes = Array.Empty<int>();
            message = string.Empty;
            if (args == null || startIndex < 0 || startIndex >= args.Length)
            {
                return true;
            }

            var itemText = string.Join(" ", args, startIndex, args.Length - startIndex).Trim();
            if (itemText.Length == 0
                || string.Equals(itemText, "-", StringComparison.OrdinalIgnoreCase)
                || string.Equals(itemText, "无", StringComparison.OrdinalIgnoreCase)
                || string.Equals(itemText, "none", StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }

            var tokens = itemText.Split(new[] { ',', '，', ';', '；', ' ' }, StringSplitOptions.RemoveEmptyEntries);
            var indexes = new List<int>(tokens.Length);
            for (var i = 0; i < tokens.Length; i++)
            {
                var token = tokens[i].Trim();
                if (!int.TryParse(token, NumberStyles.Integer, CultureInfo.InvariantCulture, out var makeIndex) || makeIndex <= 0)
                {
                    message = "NPC邮件物品 MakeIndex 无效：" + token;
                    return false;
                }

                indexes.Add(makeIndex);
            }

            itemMakeIndexes = indexes.ToArray();
            return true;
        }

        public static ScriptHookResult ClaimRechargeGameGold(ScriptContext context, TPlayObject player)
        {
            if (player == null)
            {
                return ScriptHookResult.Handled;
            }

            var account = (player.m_sUserID ?? string.Empty).Trim();
            if (account.Length == 0)
            {
                context.Api.MessageBox(player, "当前角色没有有效登录帐号，无法领取充值元宝。");
                return ScriptHookResult.Handled;
            }

            var totalClaimed = 0;
            var claimedCount = 0;
            while (true)
            {
                var claimedThisPass = false;
                for (var i = 0; i < RechargeGameGoldSources.Length; i++)
                {
                    var source = RechargeGameGoldSources[i];
                    var path = ResolveEnvirFilePath(source.RelativePath);
                    if (!TryConsumeAccountListEntry(path, account))
                    {
                        continue;
                    }

                    var given = context.Api.GiveGameGold(player, source.Amount);
                    totalClaimed += given;
                    claimedCount++;
                    claimedThisPass = true;
                    context.Api.ScriptSendMessage(
                        "★玩家[" + player.m_sCharName + "]使用官网在线充值，获得" + given + "元宝.本游戏元宝仅限购买辅助物品(如：喇叭、烟花)及玩家之间交易！",
                        channel: 1);

                    if (source.StopAfterAward)
                    {
                        ShowRechargeStatus(context, player, claimedCount, totalClaimed);
                        return ScriptHookResult.Handled;
                    }

                    break;
                }

                if (!claimedThisPass)
                {
                    break;
                }
            }

            ShowRechargeStatus(context, player, claimedCount, totalClaimed);
            return ScriptHookResult.Handled;
        }

        public static ScriptHookResult StartOfflineStall(ScriptContext context, TPlayObject player)
        {
            if (player == null)
            {
                return ScriptHookResult.Handled;
            }

            if (!context.Api.IsOnMap(player, "GA0"))
            {
                context.Api.MessageBox(player, "离线摆摊只可以在[庄园]使用");
                return ScriptHookResult.Handled;
            }

            if ((context.PlayerState ?? context.ForPlayer(player))?.GetCurrentCellObjectCount() >= 2)
            {
                context.Api.MessageBox(player, "不能与他人重叠");
                return ScriptHookResult.Handled;
            }

            if (!context.Api.CheckGold(player, ">=", 1000) || context.Api.TakeGold(player, 1000) != 1000)
            {
                context.Api.MessageBox(player, "金币不足");
                return ScriptHookResult.Handled;
            }

            context.Api.SetAdminMode(player, true);
            context.Api.EnableOfflineAutoExp(player, 7200, 1);
            return ScriptHookResult.Handled;
        }

        public static ScriptHookResult ApplyStallLook(ScriptContext context, TPlayObject player, int lookIndex)
        {
            if (player == null)
            {
                return ScriptHookResult.Handled;
            }

            if (!context.Api.IsOnMap(player, "GA0"))
            {
                context.Api.MessageBox(player, "离线摆摊只可以在[庄园]使用");
                return ScriptHookResult.Handled;
            }

            if (!context.Api.SetStallLook(player, lookIndex))
            {
                context.Api.MessageBox(player, "摆摊外观切换失败");
                return ScriptHookResult.Handled;
            }

            context.Api.Hint(player, "摆摊外观已切换为类型" + (lookIndex + 1).ToString(System.Globalization.CultureInfo.InvariantCulture));
            return ScriptHookResult.Handled;
        }

        private static int GetStallLookIndex(string command)
        {
            if (string.Equals(command, "二", StringComparison.OrdinalIgnoreCase))
            {
                return 1;
            }

            return string.Equals(command, "三", StringComparison.OrdinalIgnoreCase) ? 2 : 0;
        }

        private static void SendScrollMessage(string message, int frontColor, int backColor)
        {
            if (string.IsNullOrWhiteSpace(message))
            {
                return;
            }

            foreach (var target in M2Share.UserEngine?.PlayObjects ?? Enumerable.Empty<TPlayObject>())
            {
                target?.SendMsg(target, Grobal2.RM_MOVEMESSAGE, 0, frontColor, backColor, 0, message);
            }
        }

        private static void ShowRechargeStatus(ScriptContext context, TPlayObject player, int claimedCount, int totalClaimed)
        {
            if (claimedCount > 0)
            {
                context.Api.LocalMessage(player, "提示：本次共领取" + totalClaimed + "元宝。", MsgColor.Green, MsgType.Say);
            }

            context.Api.MessageBox(
                player,
                "您当前拥有:" + context.Api.GetGameGold(player) + "元宝" + Environment.NewLine +
                "充值元宝请登录：www.aresm2.com" + Environment.NewLine +
                "注意：充值请填写正确的游戏帐号");
        }

        private static bool TryConsumeAccountListEntry(string filePath, string account)
        {
            if (string.IsNullOrWhiteSpace(filePath) || string.IsNullOrWhiteSpace(account))
            {
                return false;
            }

            try
            {
                return RechargeListExecutor.Execute(() =>
                {
                    if (!File.Exists(filePath))
                    {
                        return false;
                    }

                    var lines = File.ReadAllLines(filePath, RechargeListEncoding);
                    for (var i = 0; i < lines.Length; i++)
                    {
                        if (!string.Equals(lines[i].Trim(), account, StringComparison.OrdinalIgnoreCase))
                        {
                            continue;
                        }

                        var remainingLines = new List<string>(lines.Length - 1);
                        for (var j = 0; j < lines.Length; j++)
                        {
                            if (j != i)
                            {
                                remainingLines.Add(lines[j]);
                            }
                        }

                        File.WriteAllLines(filePath, remainingLines, RechargeListEncoding);
                        return true;
                    }

                    return false;
                });
            }
            catch (Exception ex)
            {
                M2Share.MainOutMessage("[CSharpScripts] 充值元宝名单读取失败 file=" + filePath + " error=" + ex.Message);
            }

            return false;
        }

        private static string ResolveEnvirFilePath(string relativePath)
        {
            var normalized = (relativePath ?? string.Empty)
                .Trim()
                .Replace('/', Path.DirectorySeparatorChar)
                .Replace('\\', Path.DirectorySeparatorChar);
            if (Path.IsPathRooted(normalized))
            {
                return Path.GetFullPath(normalized);
            }

            var configPath = string.IsNullOrWhiteSpace(M2Share.sConfigPath)
                ? AppContext.BaseDirectory
                : M2Share.sConfigPath;
            var envirDir = string.IsNullOrWhiteSpace(M2Share.g_Config?.sEnvirDir)
                ? "Envir"
                : M2Share.g_Config.sEnvirDir;
            return Path.GetFullPath(Path.Combine(configPath, envirDir, normalized));
        }

        private static (string RelativePath, int Amount, bool StopAfterAward)[] CreateRechargeGameGoldSources()
        {
            var sources = new List<(string RelativePath, int Amount, bool StopAfterAward)>();
            AddRechargeGameGoldSources(sources, "锋锐充值", prefix: string.Empty, maxFileCode: 90000, stopAfterFileCode: 10000);
            AddRechargeGameGoldSources(sources, "冲值元宝", prefix: "pay", maxFileCode: 10000, stopAfterFileCode: 0);
            AddRechargeGameGoldSources(sources, "freenet", prefix: string.Empty, maxFileCode: 10000, stopAfterFileCode: 10000);
            return sources.ToArray();
        }

        private static void AddRechargeGameGoldSources(
            List<(string RelativePath, int Amount, bool StopAfterAward)> sources,
            string folderName,
            string prefix,
            int maxFileCode,
            int stopAfterFileCode)
        {
            for (var i = 1; i <= 9; i++)
            {
                sources.Add((Path.Combine("QuestDiary", folderName, prefix + i.ToString("00") + ".txt"), i, false));
            }

            for (var unit = 1; unit <= maxFileCode; unit *= 10)
            {
                var maxLeading = Math.Min(9, maxFileCode / unit);
                for (var i = 1; i <= maxLeading; i++)
                {
                    var fileCode = i * unit;
                    var amount = fileCode * 10;
                    var stopAfterAward = stopAfterFileCode > 0 && fileCode == stopAfterFileCode;
                    sources.Add((Path.Combine("QuestDiary", folderName, prefix + fileCode + ".txt"), amount, stopAfterAward));
                }
            }
        }

        private static string GetRawArgs(string[] args)
        {
            if (args == null || args.Length == 0)
            {
                return string.Empty;
            }

            return string.Join(" ", args).Trim();
        }
    }
}
