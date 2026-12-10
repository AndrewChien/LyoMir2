using GameSvr.CommandSystem;
using System;
using SystemModule;

namespace GameSvr
{
    /// <summary>
    /// 剔除AI玩家
    /// </summary>
    [GameCommand("KickRebotsPlay", "剔除机器人玩家", "角色名|all|queue", 10)]
    public class KickAIUserCommand : BaseCommond
    {
        [DefaultCommand]
        public string KickAIUser(string[] @params, TPlayObject PlayObject)
        {
            if (M2Share.UserEngine == null)
            {
                return "UserEngine未初始化，无法剔除机器人玩家。";
            }

            if (@params == null || @params.Length == 0 || string.IsNullOrWhiteSpace(@params[0]))
            {
                return "命令格式: @KickRebotsPlay 角色名|all|queue";
            }

            var target = @params[0].Trim();
            if (IsAll(target))
            {
                var queued = M2Share.UserEngine.ClearQueuedAILogons();
                var active = M2Share.UserEngine.RequestKickAllAIPlayObjects();
                return "已请求剔除所有机器人玩家，活动假人: " + active + "，待上线队列: " + queued + "。";
            }

            if (IsQueue(target))
            {
                var queued = M2Share.UserEngine.ClearQueuedAILogons();
                return "已清空机器人玩家待上线队列: " + queued + "。";
            }

            var removedQueued = M2Share.UserEngine.RemoveQueuedAILogon(target);
            var kickedActive = M2Share.UserEngine.RequestKickAIPlayObject(target) ? 1 : 0;
            if (removedQueued + kickedActive == 0)
            {
                return "未找到机器人玩家或待上线队列角色: " + target;
            }

            return "已请求剔除机器人玩家 " + target + "，活动假人: " + kickedActive + "，待上线队列: " + removedQueued + "。";
        }

        private static bool IsAll(string value)
        {
            return string.Equals(value, "all", StringComparison.OrdinalIgnoreCase)
                || string.Equals(value, "*", StringComparison.OrdinalIgnoreCase)
                || string.Equals(value, "全部", StringComparison.OrdinalIgnoreCase);
        }

        private static bool IsQueue(string value)
        {
            return string.Equals(value, "queue", StringComparison.OrdinalIgnoreCase)
                || string.Equals(value, "queued", StringComparison.OrdinalIgnoreCase)
                || string.Equals(value, "队列", StringComparison.OrdinalIgnoreCase);
        }
    }
}
