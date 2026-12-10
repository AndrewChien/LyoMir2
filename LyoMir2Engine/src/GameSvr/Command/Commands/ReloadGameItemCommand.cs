using GameSvr.CommandSystem;
using SystemModule;
using GameSvr.Scripting;

namespace GameSvr.Command.Commands
{
    /// <summary>
    /// 重新加载物品数据库
    /// </summary>
    [GameCommand("ReloadItemDB", "重新加载物品数据库", 10)]

    public class ReloadGameItemCommand : BaseCommond
    {
        [DefaultCommand]
        public void ReloadMonItems(TPlayObject PlayObject)
        {
            if (ScriptMainTickIsolation.IsInWorldTick)
            {
                PlayObject.SysMsg("世界运行期间禁止同步重载物品数据库，请在停服维护窗口执行。", MsgColor.Red, MsgType.Hint);
                return;
            }

            M2Share.CommonDB.LoadItemsDB();
            PlayObject.SysMsg("物品数据库重新加载完成。", MsgColor.Green, MsgType.Hint);
        }
    }
}
