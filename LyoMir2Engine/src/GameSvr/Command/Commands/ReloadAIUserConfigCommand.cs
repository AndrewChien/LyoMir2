using GameSvr.CommandSystem;
using System;
using SystemModule;

namespace GameSvr
{
    [GameCommand("ReloadRebotsPlay", "重新加载机器人玩家配置", "角色名|all", 10)]
    public class ReloadAIUserConfigCommand : BaseCommond
    {
        [DefaultCommand]
        public string ReloadAIUserConfig(string[] @params, TPlayObject PlayObject)
        {
            if (M2Share.UserEngine == null)
            {
                return "UserEngine 未初始化，无法重新加载机器人玩家配置。";
            }

            if (@params == null || @params.Length == 0 || string.IsNullOrWhiteSpace(@params[0]))
            {
                return "命令格式: @ReloadRebotsPlay 角色名|all";
            }

            var target = @params[0].Trim();
            var result = M2Share.UserEngine.ReloadActiveAIObjectConfigs(IsAll(target) ? null : target);
            if (result.Total == 0)
            {
                return "未找到可重新加载配置的活动机器人玩家: " + target + "。";
            }

            return result.GetSummary();
        }

        private static bool IsAll(string value)
        {
            return string.Equals(value, "all", StringComparison.OrdinalIgnoreCase)
                || string.Equals(value, "*", StringComparison.OrdinalIgnoreCase)
                || string.Equals(value, "全部", StringComparison.OrdinalIgnoreCase);
        }
    }
}
