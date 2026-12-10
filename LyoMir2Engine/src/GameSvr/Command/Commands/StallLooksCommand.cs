using GameSvr.CommandSystem;
using GameSvr.Scripting;
using SystemModule;

namespace GameSvr
{
    /// <summary>
    /// 调整离线摆摊外观，兼容旧脚本 GMEXECUTE StallLooks 0/1/2。
    /// </summary>
    [GameCommand("StallLooks", "调整离线摆摊外观", "外观编号(0-2)", 10)]
    public class StallLooksCommand : BaseCommond
    {
        [DefaultCommand]
        public string StallLooks(string[] parameters, TPlayObject playObject)
        {
            if (playObject == null || parameters == null || parameters.Length == 0)
            {
                return "命令格式: @StallLooks 外观编号(0-2)";
            }

            if (!int.TryParse(parameters[0], out var lookIndex) || lookIndex < 0 || lookIndex > 2)
            {
                return "摆摊外观编号必须为0、1或2";
            }

            return new ScriptApi().SetStallLook(playObject, lookIndex)
                ? string.Empty
                : "摆摊外观切换失败";
        }
    }
}
