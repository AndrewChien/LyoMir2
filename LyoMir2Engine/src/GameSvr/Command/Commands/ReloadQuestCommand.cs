using GameSvr.CommandSystem;
using SystemModule;

namespace GameSvr.Command.Commands
{
    /// <summary>
    /// 重新加载任务问答
    /// </summary>
    [GameCommand("ReloadQuest", "重新加载任务问答", 10)]
    public class ReloadQuestCommand : BaseCommond
    {
        [DefaultCommand]
        public void ReloadQuest(TPlayObject PlayObject)
        {
            try
            {
                if (M2Share.LocalDB.LoadQuestDiary() > 0)
                {
                    PlayObject.SysMsg("任务问答重新加载完成。", MsgColor.Green, MsgType.Hint);
                }
                else
                {
                    PlayObject.SysMsg("任务问答重新加载失败。", MsgColor.Red, MsgType.Hint);
                }
            }
            catch
            {
                PlayObject.SysMsg("任务问答重新加载失败。", MsgColor.Red, MsgType.Hint);
            }
        }
    }
}
