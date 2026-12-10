using GameSvr.CommandSystem;
using System.IO;
using SystemModule;

namespace GameSvr
{
    [GameCommand("ReloadAbuse", "无用", 10)]
    public class ReloadAbuseCommand : BaseCommond
    {
        [DefaultCommand]
        public void ReloadAbuse(TPlayObject PlayObject)
        {
            try
            {
                if (M2Share.LoadAbuseInformation(Path.Combine(M2Share.sConfigPath, ".\\abuse.txt")))
                {
                    PlayObject.SysMsg("文字过滤信息重新加载完成。", MsgColor.Green, MsgType.Hint);
                }
                else
                {
                    PlayObject.SysMsg("文字过滤信息重新加载失败。", MsgColor.Red, MsgType.Hint);
                }
            }
            catch
            {
                PlayObject.SysMsg("文字过滤信息重新加载失败。", MsgColor.Red, MsgType.Hint);
            }
        }
    }
}
