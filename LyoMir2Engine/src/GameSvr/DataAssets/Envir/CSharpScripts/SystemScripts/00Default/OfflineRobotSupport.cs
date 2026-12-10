using GameSvr.Scripting;
using SystemModule;

namespace LomScripts.SystemScripts._00Default
{
    public static class OfflineRobotSupport
    {
        public const string RobotGlobalVars = "QuestDiary/LEGM2.CC假人系统/假人全局变量.txt";
        public const string OfflineRobotNameList = "QuestDiary/LEGM2.CC假人系统/假人名单列表.txt";

        private const string RechargeDelayFile = "QuestDiary/LEGM2.CC假人系统/假人充值公式.txt";
        private const string RecycleDelayFile = "QuestDiary/LEGM2.CC假人系统/假人回收公式.txt";
        private const string RechargeAmountFile = "QuestDiary/LEGM2.CC假人系统/假人充值金额.txt";
        private const string RecycleCountFile = "QuestDiary/LEGM2.CC假人系统/回收装备数量.txt";
        private const string QManageNpcFileName = "MapQuest_def/QManage";

        private static readonly object ScheduleLock = new object();
        private static readonly Dictionary<string, long> NextRechargeTicks = new Dictionary<string, long>(StringComparer.OrdinalIgnoreCase);
        private static readonly Dictionary<string, long> NextRecycleTicks = new Dictionary<string, long>(StringComparer.OrdinalIgnoreCase);

        private static readonly (string Key, string Value)[] DefaultGlobals =
        {
            ("新手等级", "20"),
            ("新手地图", "0"),
            ("假人上线提示", "★玛法勇士〖<$USERNAME>〗来到了<$SERVERNAME>.顿时电闪雷鸣.风云再起"),
            ("版本类型", "0"),
            ("是否加入行会", "4"),
            ("是否允许泡点", "5"),
            ("英雄回血数", "60"),
            ("主号回血数", "60"),
            ("假人随机血", "100"),
            ("假人回城血", "80"),
            ("每秒经验数", "3000"),
            ("土城挂机数", "5"),
            ("回起始时间", "600000"),
            ("充起始时间", "1200000"),
            ("开一键加载", "1"),
            ("假人回家", "1"),
            ("假人外出", "0"),
            ("假人挂机时长", "300"),
            ("假人第一行会", "散人联盟"),
            ("假人第二行会", "情谊天下"),
            ("踢出所有假人", "0"),
            ("是否已充值", "0")
        };

        public static void LoadGlobals(ScriptContext context)
        {
            for (var i = 0; i < DefaultGlobals.Length; i++)
            {
                var item = DefaultGlobals[i];
                var value = context.Api.LoadValue(RobotGlobalVars, "GLOBAL", item.Key, item.Value);
                context.Api.SetGlobalVar(item.Key, value);
            }
        }

        public static bool StartOfflinePlay(ScriptContext context, TPlayObject player)
        {
            if (player == null || !context.Api.NameListContains(OfflineRobotNameList, player.m_sCharName))
            {
                return false;
            }

            context.Api.SetTimer(player, 9, 1);
            MoveHome(context, player);

            var minutes = context.Api.GetGlobalInt("假人挂机时长", 300);
            context.Api.EnableOfflineAutoExp(player, seconds: 7200, point: 1, kickMinutes: Math.Max(1, minutes));
            context.Api.DelayDefaultNpcPageMilliseconds(player, QManageNpcFileName, 5000, "@假人延时下地图");
            ScheduleNextBroadcasts(context, player, force: true);
            return true;
        }

        public static void HandleScheduledBroadcasts(ScriptContext context, TPlayObject player)
        {
            if (player == null || !context.Api.NameListContains(OfflineRobotNameList, player.m_sCharName))
            {
                return;
            }

            EnsureSchedules(context, player);
            var now = Environment.TickCount64;
            var name = player.m_sCharName ?? string.Empty;

            if (IsDue(NextRechargeTicks, name, now))
            {
                BroadcastRandomRecharge(context, player);
                ScheduleNextRecharge(context, player);
            }

            if (IsDue(NextRecycleTicks, name, now))
            {
                BroadcastRandomRecycle(context, player);
                ScheduleNextRecycle(context, player);
            }
        }

        public static void MoveHome(ScriptContext context, TPlayObject player)
        {
            var points = new[,]
            {
                { 327, 333 },
                { 328, 328 },
                { 330, 328 },
                { 332, 330 },
                { 334, 332 },
                { 332, 332 },
                { 330, 332 },
                { 328, 332 },
                { 328, 330 },
                { 330, 330 }
            };
            var index = NextRandom(points.GetLength(0));
            context.Api.Teleport(player, "3", points[index, 0], points[index, 1]);
        }

        public static void MoveRandomMap(ScriptContext context, TPlayObject player)
        {
            if (player == null)
            {
                return;
            }

            context.Api.ReducePKPoint(player, 110);
            context.Api.RepairAllItems(player);
            context.Api.ChangeHp(player, '=', 10000);
            context.Api.ChangeMp(player, '=', 10000);

            switch (NextRandom(3))
            {
                case 0:
                    context.Api.Teleport(player, "65", 0, 0);
                    context.Api.SetAttackMode(player, M2Share.HAM_GUILD);
                    context.Api.GlobalMessage("玩家[" + player.m_sCharName + "],进入龙源血路,神殿皇宫拥有超大BOSS,建议组队前往!", MsgColor.Red, MsgType.System);
                    break;
                case 1:
                    context.Api.Teleport(player, "H007", 0, 0);
                    context.Api.SetAttackMode(player, M2Share.HAM_GUILD);
                    context.Api.GlobalMessage("玩家[" + player.m_sCharName + "],进入环境七层,神殿皇宫拥有超大BOSS,建议组队前往!", MsgColor.Red, MsgType.System);
                    break;
                default:
                    context.Api.Teleport(player, "Fama1", 0, 0);
                    context.Api.SetAttackMode(player, M2Share.HAM_GUILD);
                    context.Api.GlobalMessage("玩家[" + player.m_sCharName + "],进入玛雅神殿,神殿皇宫拥有超大BOSS,建议组队前往!", MsgColor.Red, MsgType.System);
                    break;
            }
        }

        private static void ScheduleNextBroadcasts(ScriptContext context, TPlayObject player, bool force)
        {
            if (force)
            {
                ScheduleNextRecharge(context, player);
                ScheduleNextRecycle(context, player);
                return;
            }

            EnsureSchedules(context, player);
        }

        private static void EnsureSchedules(ScriptContext context, TPlayObject player)
        {
            var name = player?.m_sCharName ?? string.Empty;
            if (string.IsNullOrWhiteSpace(name))
            {
                return;
            }

            using (var __lyoLockScope = SystemModule.Common.LockDiagnostics.Track(ScheduleLock, 12, "GameSvr/DataAssets/Envir/CSharpScripts/SystemScripts/00Default/OfflineRobotSupport.cs :: ScheduleLock"))
            {
                lock (__lyoLockScope.Target)
                {
                    __lyoLockScope.MarkAcquired();
                    if (!NextRechargeTicks.ContainsKey(name))
                    {
                        SetNextLocked(NextRechargeTicks, name, ReadDelay(context, RechargeDelayFile, "充起始时间", 1200000));
                    }

                    if (!NextRecycleTicks.ContainsKey(name))
                    {
                        SetNextLocked(NextRecycleTicks, name, ReadDelay(context, RecycleDelayFile, "回起始时间", 600000));
                    }
                }
            }
        }

        private static void ScheduleNextRecharge(ScriptContext context, TPlayObject player)
        {
            SetNext(NextRechargeTicks, player?.m_sCharName, ReadDelay(context, RechargeDelayFile, "充起始时间", 1200000));
        }

        private static void ScheduleNextRecycle(ScriptContext context, TPlayObject player)
        {
            SetNext(NextRecycleTicks, player?.m_sCharName, ReadDelay(context, RecycleDelayFile, "回起始时间", 600000));
        }

        private static int ReadDelay(ScriptContext context, string fileName, string globalKey, int fallback)
        {
            var configured = context.Api.GetGlobalInt(globalKey, fallback);
            var value = context.Api.ReadRandomIntLine(fileName, configured > 0 ? configured : fallback);
            return Math.Max(1000, value);
        }

        private static bool IsDue(Dictionary<string, long> table, string name, long now)
        {
            if (string.IsNullOrWhiteSpace(name))
            {
                return false;
            }

            using (var __lyoLockScope = SystemModule.Common.LockDiagnostics.Track(ScheduleLock, 12, "GameSvr/DataAssets/Envir/CSharpScripts/SystemScripts/00Default/OfflineRobotSupport.cs :: ScheduleLock"))
            {
                lock (__lyoLockScope.Target)
                {
                    __lyoLockScope.MarkAcquired();
                    return table.TryGetValue(name, out var due) && now >= due;
                }
            }
        }

        private static void SetNext(Dictionary<string, long> table, string name, int delayMilliseconds)
        {
            if (string.IsNullOrWhiteSpace(name))
            {
                return;
            }

            using (var __lyoLockScope = SystemModule.Common.LockDiagnostics.Track(ScheduleLock, 12, "GameSvr/DataAssets/Envir/CSharpScripts/SystemScripts/00Default/OfflineRobotSupport.cs :: ScheduleLock"))
            {
                lock (__lyoLockScope.Target)
                {
                    __lyoLockScope.MarkAcquired();
                    SetNextLocked(table, name, delayMilliseconds);
                }
            }
        }

        private static void SetNextLocked(Dictionary<string, long> table, string name, int delayMilliseconds)
        {
            table[name] = Environment.TickCount64 + Math.Max(1000, delayMilliseconds);
        }

        private static void BroadcastRandomRecharge(ScriptContext context, TPlayObject player)
        {
            if (!Roll(30))
            {
                return;
            }

            var amount = context.Api.ReadRandomIntLine(RechargeAmountFile, 10);
            var payment = Math.Max(0, amount) * 200;
            context.Api.GlobalMessage("★[%s]:玩家" + player.m_sCharName + "使用本服在线自动冲值系统，购买" + payment + "个元宝", MsgColor.Green, MsgType.System);
            context.Api.GlobalMessage("★[%s]:玩家" + player.m_sCharName + "使用本服在线自动冲值系统，获得" + amount + "个积分", MsgColor.Green, MsgType.System);
        }

        private static void BroadcastRandomRecycle(ScriptContext context, TPlayObject player)
        {
            string itemType = null;
            if (Roll(5))
            {
                itemType = "魔龙";
            }
            else if (Roll(3))
            {
                itemType = "赤月";
            }
            else if (Roll(2))
            {
                itemType = "祖玛";
            }

            if (string.IsNullOrEmpty(itemType))
            {
                return;
            }

            var count = context.Api.ReadRandomIntLine(RecycleCountFile, 3);
            var exp = count * 3000;
            var gold = count * 5;
            context.Api.GlobalMessage("〖提示〗[%s]成功回收(" + count + ")件" + itemType + "装备,获得经验+(" + exp + "),元宝+(" + gold + ")!", MsgColor.Green, MsgType.System);
        }

        private static bool Roll(int chance)
        {
            if (chance <= 1)
            {
                return true;
            }

            return NextRandom(chance) == 0;
        }

        private static int NextRandom(int maxExclusive)
        {
            if (maxExclusive <= 1)
            {
                return 0;
            }

            return M2Share.RandomNumber != null ? M2Share.RandomNumber.Random(maxExclusive) : Random.Shared.Next(maxExclusive);
        }
    }
}
