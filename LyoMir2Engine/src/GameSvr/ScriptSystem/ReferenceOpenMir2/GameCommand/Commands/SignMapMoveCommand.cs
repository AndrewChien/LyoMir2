using SystemModule.Actors;

using OpenMir2;
using SystemModule;
using SystemModule.Enums;
using SystemModule.Maps;

namespace CommandModule.Commands
{
    /// <summary>
    /// 回到上次死亡地点
    /// </summary>
    [Command("SignMapMove", "回到上次死亡地点", 10)]
    public class SignMapMoveCommand : GameCommand
    {
        [ExecuteCommand]
        public void Execute(IPlayerActor PlayerActor)
        {
            if (PlayerActor == null)
            {
                return;
            }

            if (!PlayerActor.HasSignMap || string.IsNullOrWhiteSpace(PlayerActor.SignMapName))
            {
                PlayerActor.SysMsg("未记录上次死亡地点。", MsgColor.Red, MsgType.Hint);
                return;
            }

            IEnvirnoment envir = SystemShare.MapMgr.FindMap(PlayerActor.SignMapName);
            if (envir == null)
            {
                PlayerActor.SysMsg(string.Format(CommandHelp.TheMapNotFound, PlayerActor.SignMapName), MsgColor.Red, MsgType.Hint);
                return;
            }

            if (PlayerActor.Permission < Command.PermissionMin && !SystemShare.CanMoveMap(PlayerActor.SignMapName))
            {
                PlayerActor.SysMsg(string.Format(CommandHelp.TheMapDisableMove, PlayerActor.SignMapName, envir.MapDesc), MsgColor.Red, MsgType.Hint);
                return;
            }

            if (!envir.CellMatch(PlayerActor.SignMapX, PlayerActor.SignMapY) || !envir.CanWalk(PlayerActor.SignMapX, PlayerActor.SignMapY, true))
            {
                PlayerActor.SysMsg(string.Format(CommandHelp.GameCommandPositionMoveCanotMoveToMap, PlayerActor.SignMapName, PlayerActor.SignMapX, PlayerActor.SignMapY), MsgColor.Green, MsgType.Hint);
                return;
            }

            PlayerActor.SendRefMsg(Messages.RM_SPACEMOVE_FIRE, 0, 0, 0, 0, "");
            PlayerActor.SpaceMove(PlayerActor.SignMapName, PlayerActor.SignMapX, PlayerActor.SignMapY, 0);
        }
    }
}
