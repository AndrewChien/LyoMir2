using System;
using GameSvr.Scripting;
using SystemModule;

namespace LyoMir2.CSharpScripts.NPCs.MarketDef
{
    [ScriptModule("NPCs/MarketDef/SystemTrainingPages")]
    public sealed class SystemTrainingPages : IScriptModule
    {
        private const string QFunctionNpc = "Market_Def/QFunction-0";
        private const string QFunctionNpcCopy = "Market_Def/QFunction-0 - 副本";
        private const string TrainingDataRelativePath = "QuestDiary\\代练系统\\代练数据.txt";
        private const string RemainingMinutesKey = "时长";
        private const string MarkerMinuteKey = "标识";

        private static readonly TrainingLevel[] Levels =
        {
            new TrainingLevel(
                index: 1,
                name: "一级代练",
                flagIndex: 601,
                minLevel: 0,
                expPerMinute: 500,
                effectId: 75,
                menuPage: "@一级",
                openPage: "@1J",
                claimPage: "@LQ1",
                confirmClaimPage: "@LQ01",
                cancelPage: "@xiao01",
                confirmCancelPage: "@xiao11",
                pendingMIndex: 51,
                hourlyText: "每小时30000经验 消耗0.33元宝",
                purchaseOptions: new[]
                {
                    new TrainingPurchase("@k01", "开启一级代练[3小时]", 180, 1),
                    new TrainingPurchase("@k02", "开启一级代练[1天]", 1440, 8),
                    new TrainingPurchase("@k03", "开启一级代练[1周]", 10080, 56)
                }),
            new TrainingLevel(
                index: 2,
                name: "二级代练",
                flagIndex: 602,
                minLevel: 35,
                expPerMinute: 1000,
                effectId: 76,
                menuPage: "@二级",
                openPage: "@2J",
                claimPage: "@LQ2",
                confirmClaimPage: "@LQ02",
                cancelPage: "@xiao02",
                confirmCancelPage: "@xiao22",
                pendingMIndex: 52,
                hourlyText: "每小时60000经验 消耗1元宝",
                purchaseOptions: new[]
                {
                    new TrainingPurchase("@kk01", "开启二级代练[3小时]", 180, 3),
                    new TrainingPurchase("@kk02", "开启二级代练[1天]", 1440, 24),
                    new TrainingPurchase("@kk03", "开启二级代练[1周]", 10080, 168)
                }),
            new TrainingLevel(
                index: 3,
                name: "三级代练",
                flagIndex: 603,
                minLevel: 40,
                expPerMinute: 1500,
                effectId: 77,
                menuPage: "@三级",
                openPage: "@3J",
                claimPage: "@LQ3",
                confirmClaimPage: "@LQ03",
                cancelPage: "@xiao03",
                confirmCancelPage: "@xiao33",
                pendingMIndex: 53,
                hourlyText: "每小时90000经验 消耗3元宝",
                purchaseOptions: new[]
                {
                    new TrainingPurchase("@kkk01", "开启三级代练[3小时]", 180, 9),
                    new TrainingPurchase("@kkk02", "开启三级代练[1天]", 1440, 72),
                    new TrainingPurchase("@kkk03", "开启三级代练[1周]", 10080, 504)
                })
        };

        public void Register(ScriptRegistry registry)
        {
            RegisterPages(registry.Npcs.For(QFunctionNpc));
            RegisterPages(registry.Npcs.For(QFunctionNpcCopy));
        }

        private static void RegisterPages(NpcFileRegistry npc)
        {
            RegisterMainPage(npc);
            for (var i = 0; i < Levels.Length; i++)
            {
                RegisterLevelPages(npc, Levels[i]);
            }
        }

        private static void RegisterMainPage(NpcFileRegistry npc)
        {
            npc.Page("@系统代练", (context, player, call, dialog) =>
            {
                dialog.Say("<COLOR=clLime 官方代练有效取代脱机外挂升级、人工代练等非常规>");
                dialog.Say("<COLOR=clLime 练级方式，为您解决没时间练级，不喜欢练级的烦恼>");
                dialog.Say("<COLOR=clLime 相比其他的方式，官方代练更方便、更安全、更廉价>");
                dialog.Say("<COLOR=clSkyBlue 开启代练后 人物无论是在线游戏 还是下线休息 都不受任何影响>");
                dialog.Say("<COLOR=clSkyBlue 随时随地都可以领取已经完成的代练经验 非常方便>");
                dialog.Say(" ");
                dialog.Say("≮   <[一级代练]/@一级>   -   <[二级代练]/@二级>   -   <[三级代练]/@三级>   ≯");
                dialog.Say(" ");
                dialog.Say("　                      <[关闭]/@exit>");
                return true;
            });
        }

        private static void RegisterLevelPages(NpcFileRegistry npc, TrainingLevel level)
        {
            npc.Page(level.MenuPage, (context, player, call, dialog) => ShowLevelMenu(context, player, dialog, level));
            npc.Page(level.OpenPage, (context, player, call, dialog) => ShowPurchaseMenu(context, player, dialog, level));
            npc.Page(level.ClaimPage, (context, player, call, dialog) => ShowClaimMenu(context, player, dialog, level));
            npc.Page(level.ConfirmClaimPage, (context, player, call, dialog) => ConfirmClaim(context, player, call, level));
            npc.Page(level.CancelPage, (context, player, call, dialog) => ShowCancelConfirm(dialog, level));
            npc.Page(level.ConfirmCancelPage, (context, player, call, dialog) => ConfirmCancel(context, player, call, level));

            for (var i = 0; i < level.PurchaseOptions.Length; i++)
            {
                var purchase = level.PurchaseOptions[i];
                npc.Page(purchase.PageKey, (context, player, call, dialog) => BuyTrainingTime(context, player, level, purchase));
            }
        }

        private static bool ShowLevelMenu(ScriptContext context, TPlayObject player, NpcDialog dialog, TrainingLevel level)
        {
            if (player == null)
            {
                return true;
            }

            if (level.MinLevel > 0 && context.Api.GetLevel(player) < level.MinLevel)
            {
                context.Api.MessageBox(player, "超过" + level.MinLevel + "级才可以使用" + ToChineseLevel(level.Index) + "级代练");
                return true;
            }

            var conflict = GetActiveConflict(context, player, level);
            if (conflict != null)
            {
                context.Api.MessageBox(player, "你已开启" + ToChineseLevel(conflict.Index) + "级代练，请先取消");
                return true;
            }

            dialog.Say("　");
            dialog.Say("<COLOR=clFuchsia " + level.Name + "：" + level.HourlyText + ">");
            dialog.Say(" ");
            dialog.Say("<[开启" + level.Name + "]/" + level.OpenPage + ">");
            dialog.Say(" ");
            dialog.Say("<[领取代练经验]/" + level.ClaimPage + ">");
            dialog.Say(" ");
            dialog.Say("<[取消当前代练]/" + level.CancelPage + ">");
            dialog.Say("　                                           <[返回]/@系统代练>");
            return true;
        }

        private static bool ShowPurchaseMenu(ScriptContext context, TPlayObject player, NpcDialog dialog, TrainingLevel level)
        {
            var data = LoadTrainingData(context, player);
            if (context.Api.GetFlag(player, level.FlagIndex)
                && data.MarkerMinute < CurrentSystemMinute()
                && data.RemainingMinutes > 0)
            {
                dialog.Say("　");
                dialog.Say("请先领取已经完成的代练经验");
                dialog.Say(" ");
                dialog.Say("<[领取代练经验]/" + level.ClaimPage + ">");
                dialog.Say(" ");
                dialog.Say("<[返回]/" + level.MenuPage + ">");
                return true;
            }

            dialog.Say("代练时间可叠加累计，可随时领取已经完成的代练经验！");
            dialog.Say(" ");
            for (var i = 0; i < level.PurchaseOptions.Length; i++)
            {
                var purchase = level.PurchaseOptions[i];
                dialog.Say("<" + purchase.Title + "/" + purchase.PageKey + ">(" + purchase.Minutes + "分钟)");
                dialog.Say(" ");
            }

            dialog.Say("<[返回]/" + level.MenuPage + ">");
            return true;
        }

        private static bool BuyTrainingTime(ScriptContext context, TPlayObject player, TrainingLevel level, TrainingPurchase purchase)
        {
            if (player == null)
            {
                return true;
            }

            if (!context.Api.CheckGameGold(player, ">", purchase.GameGoldCost - 1)
                || context.Api.TakeGameGold(player, purchase.GameGoldCost) != purchase.GameGoldCost)
            {
                context.Api.MessageBox(player, "元宝不足，请及时充值！");
                return true;
            }

            var data = LoadTrainingData(context, player);
            data.RemainingMinutes += purchase.Minutes;
            data.MarkerMinute = CurrentSystemMinute();
            SaveTrainingData(context, player, data);
            context.Api.SetFlag(player, level.FlagIndex, true);
            context.Api.LocalMessage(
                player,
                "[提示]：" + level.Name + "时间增加" + purchase.Minutes + "分钟--总计：" + data.RemainingMinutes + "分钟",
                MsgColor.Blue,
                MsgType.Say);
            return true;
        }

        private static bool ShowClaimMenu(ScriptContext context, TPlayObject player, NpcDialog dialog, TrainingLevel level)
        {
            if (player == null)
            {
                return true;
            }

            if (!context.Api.GetFlag(player, level.FlagIndex))
            {
                context.Api.MessageBox(player, "您尚未开启" + level.Name);
                return true;
            }

            var data = LoadTrainingData(context, player);
            if (data.RemainingMinutes <= 0)
            {
                context.Api.MessageBox(player, "您的代练时间已经用完，请重新开启！");
                return true;
            }

            var completedMinutes = Math.Max(0, CurrentSystemMinute() - data.MarkerMinute);
            SetPendingCompletedMinutes(player, level.PendingMIndex, completedMinutes);

            dialog.Say("　");
            dialog.Say("您的" + level.Name + "时间剩余：" + data.RemainingMinutes + " 分钟");
            dialog.Say(" ");
            dialog.Say("当前系统已经为您完成：" + completedMinutes + " 分钟");
            dialog.Say(" ");
            dialog.Say("<[确定领取]/" + level.ConfirmClaimPage + ">");
            dialog.Say(" ");
            dialog.Say("<[返回]/" + level.MenuPage + ">");
            return true;
        }

        private static bool ConfirmClaim(ScriptContext context, TPlayObject player, NpcPageCall call, TrainingLevel level)
        {
            if (player == null)
            {
                return true;
            }

            var completedMinutes = GetPendingCompletedMinutes(player, level.PendingMIndex);
            if (completedMinutes <= 0)
            {
                context.Api.MessageBox(player, "系统代练正在进行中，请耐心等待。。。");
                return true;
            }

            var data = LoadTrainingData(context, player);
            if (data.RemainingMinutes <= 0)
            {
                context.Api.MessageBox(player, "您的代练时间已经用完，请重新开启！");
                return true;
            }

            var claimedMinutes = Math.Min(data.RemainingMinutes, completedMinutes);
            var exp = claimedMinutes * level.ExpPerMinute;
            context.Api.GiveExp(player, exp);
            data.MarkerMinute = CurrentSystemMinute();
            if (data.RemainingMinutes > completedMinutes)
            {
                data.RemainingMinutes -= completedMinutes;
                SaveTrainingData(context, player, data);
                context.Api.CloseNpcDialog(player, call);
                context.Api.LocalMessage(player, "[提示]：系统代练完成" + completedMinutes + "分钟，获得" + exp + "经验！", MsgColor.Blue, MsgType.Say);
                context.Api.MessageBox(player, "[提示]：系统代练完成" + completedMinutes + "分钟，获得" + exp + "经验！");
            }
            else
            {
                data.RemainingMinutes = 0;
                SaveTrainingData(context, player, data);
                context.Api.SetFlag(player, level.FlagIndex, false);
                context.Api.CloseNpcDialog(player, call);
                context.Api.LocalMessage(player, "[提示]：您的代练时间已经用完，最终获得" + exp + "经验！", MsgColor.Blue, MsgType.Say);
                context.Api.MessageBox(player, "您的代练时间已经用完，请重新开启！");
            }

            SetPendingCompletedMinutes(player, level.PendingMIndex, 0);
            context.Api.PlayEffect(player, level.EffectId);
            return true;
        }

        private static bool ShowCancelConfirm(NpcDialog dialog, TrainingLevel level)
        {
            dialog.Say("请注意！！！");
            dialog.Say(" ");
            dialog.Say("<取消" + level.Name + "，元宝不予退还，经验不予兑现，代练时间清零>");
            dialog.Say(" ");
            dialog.Say("你确定取消" + level.Name + "吗？");
            dialog.Say(" ");
            dialog.Say("<[确定]/" + level.ConfirmCancelPage + ">          <[返回]/" + level.MenuPage + ">");
            return true;
        }

        private static bool ConfirmCancel(ScriptContext context, TPlayObject player, NpcPageCall call, TrainingLevel level)
        {
            if (player == null)
            {
                return true;
            }

            if (!context.Api.GetFlag(player, level.FlagIndex))
            {
                context.Api.MessageBox(player, "你尚未开启当前代练，无法取消");
                return true;
            }

            context.Api.SetFlag(player, level.FlagIndex, false);
            var data = LoadTrainingData(context, player);
            data.RemainingMinutes = 0;
            SaveTrainingData(context, player, data);
            context.Api.CloseNpcDialog(player, call);
            context.Api.MessageBox(player, "当前代练取消成功");
            return true;
        }

        private static TrainingLevel GetActiveConflict(ScriptContext context, TPlayObject player, TrainingLevel current)
        {
            for (var i = 0; i < Levels.Length; i++)
            {
                var level = Levels[i];
                if (level.FlagIndex != current.FlagIndex && context.Api.GetFlag(player, level.FlagIndex))
                {
                    return level;
                }
            }

            return null;
        }

        private static void SetPendingCompletedMinutes(TPlayObject player, int index, int minutes)
        {
            if (player?.m_nMval == null || index < 0 || index >= player.m_nMval.Length)
            {
                return;
            }

            player.m_nMval[index] = Math.Max(0, minutes);
        }

        private static int GetPendingCompletedMinutes(TPlayObject player, int index)
        {
            if (player?.m_nMval == null || index < 0 || index >= player.m_nMval.Length)
            {
                return 0;
            }

            return Math.Max(0, player.m_nMval[index]);
        }

        private static TrainingData LoadTrainingData(ScriptContext context, TPlayObject player)
        {
            var sectionName = GetSectionName(player);
            if (sectionName.Length == 0)
            {
                return new TrainingData();
            }

            var markerDefault = CurrentSystemMinute();
            return new TrainingData
            {
                RemainingMinutes = ReadInt(context.Api.LoadValue(player, TrainingDataRelativePath, sectionName, RemainingMinutesKey, "0"), 0),
                MarkerMinute = ReadInt(context.Api.LoadValue(player, TrainingDataRelativePath, sectionName, MarkerMinuteKey, markerDefault.ToString()), markerDefault)
            };
        }

        private static void SaveTrainingData(ScriptContext context, TPlayObject player, TrainingData trainingData)
        {
            var sectionName = GetSectionName(player);
            if (sectionName.Length == 0)
            {
                return;
            }

            context.Api.SaveValue(player, TrainingDataRelativePath, sectionName, RemainingMinutesKey, Math.Max(0, trainingData.RemainingMinutes).ToString());
            context.Api.SaveValue(player, TrainingDataRelativePath, sectionName, MarkerMinuteKey, Math.Max(0, trainingData.MarkerMinute).ToString());
        }

        private static string GetSectionName(TPlayObject player)
        {
            return (player?.m_sCharName ?? string.Empty).Trim();
        }

        private static int ReadInt(string value, int defaultValue)
        {
            if (int.TryParse(value, out var result))
            {
                return Math.Max(0, result);
            }

            return Math.Max(0, defaultValue);
        }

        private static int CurrentSystemMinute()
        {
            return (int)(DateTimeOffset.UtcNow.ToUnixTimeSeconds() / 60);
        }

        private static string ToChineseLevel(int index)
        {
            switch (index)
            {
                case 1:
                    return "一";
                case 2:
                    return "二";
                case 3:
                    return "三";
                default:
                    return index.ToString();
            }
        }

        private sealed class TrainingLevel
        {
            public TrainingLevel(
                int index,
                string name,
                int flagIndex,
                int minLevel,
                int expPerMinute,
                int effectId,
                string menuPage,
                string openPage,
                string claimPage,
                string confirmClaimPage,
                string cancelPage,
                string confirmCancelPage,
                int pendingMIndex,
                string hourlyText,
                TrainingPurchase[] purchaseOptions)
            {
                Index = index;
                Name = name;
                FlagIndex = flagIndex;
                MinLevel = minLevel;
                ExpPerMinute = expPerMinute;
                EffectId = effectId;
                MenuPage = menuPage;
                OpenPage = openPage;
                ClaimPage = claimPage;
                ConfirmClaimPage = confirmClaimPage;
                CancelPage = cancelPage;
                ConfirmCancelPage = confirmCancelPage;
                PendingMIndex = pendingMIndex;
                HourlyText = hourlyText;
                PurchaseOptions = purchaseOptions;
            }

            public int Index { get; }
            public string Name { get; }
            public int FlagIndex { get; }
            public int MinLevel { get; }
            public int ExpPerMinute { get; }
            public int EffectId { get; }
            public string MenuPage { get; }
            public string OpenPage { get; }
            public string ClaimPage { get; }
            public string ConfirmClaimPage { get; }
            public string CancelPage { get; }
            public string ConfirmCancelPage { get; }
            public int PendingMIndex { get; }
            public string HourlyText { get; }
            public TrainingPurchase[] PurchaseOptions { get; }
        }

        private sealed class TrainingPurchase
        {
            public TrainingPurchase(string pageKey, string title, int minutes, int gameGoldCost)
            {
                PageKey = pageKey;
                Title = title;
                Minutes = minutes;
                GameGoldCost = gameGoldCost;
            }

            public string PageKey { get; }
            public string Title { get; }
            public int Minutes { get; }
            public int GameGoldCost { get; }
        }

        private struct TrainingData
        {
            public int RemainingMinutes;
            public int MarkerMinute;
        }
    }
}
