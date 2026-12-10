using System.Collections.Generic;
using AdminContracts;

namespace GameSvr
{
    public sealed class RobotAIConfigReloadResult
    {
        public string CharacterName { get; set; } = string.Empty;
        public bool Success { get; set; }
        public bool KeptPrevious { get; set; }
        public string ResolvedFileName { get; set; } = string.Empty;
        public string Message { get; set; } = string.Empty;
        public int WarningCount { get; set; }
    }

    public sealed class RobotAIConfigBatchReloadResult
    {
        public string TargetName { get; set; } = string.Empty;
        public int Total { get; set; }
        public int Succeeded { get; set; }
        public int Failed { get; set; }
        public int KeptPrevious { get; set; }
        public int SkippedGhost { get; set; }
        public List<string> Messages { get; } = new List<string>();
        public List<GameServerAdminRobotOperationItemResultDto> Items { get; } = new List<GameServerAdminRobotOperationItemResultDto>();

        public string GetSummary()
        {
            return "活动假人配置重载: total="
                + Total
                + ", success="
                + Succeeded
                + ", failed="
                + Failed
                + ", keptPrevious="
                + KeptPrevious
                + ", skippedGhost="
                + SkippedGhost;
        }
    }
}
