using GameSvr.CommandSystem;
using SystemModule;

namespace GameSvr
{
    /// <summary>
    /// 显示沙巴克收入金币
    /// </summary>
    [GameCommand("ShowSbkGold", "显示沙巴克收入金币", 10)]
    public class ShowSbkGoldCommand : BaseCommond
    {
        [DefaultCommand]
        public void ShowSbkGold(string[] @Params, TPlayObject PlayObject)
        {
            if (@Params == null)
            {
                return;
            }
            var sCASTLENAME = @Params.Length > 0 ? @Params[0] : "";
            var sCtr = @Params.Length > 1 ? @Params[1] : "";
            var sGold = @Params.Length > 2 ? @Params[2] : "";
            char Ctr;
            int nGold;
            TUserCastle Castle;
            List<string> list;
            if (sCASTLENAME != "" && sCASTLENAME[0] == '?')
            {
                PlayObject.SysMsg(string.Format(M2Share.g_sGameCommandParamUnKnow, this.GameCommand.Name, ""), MsgColor.Red, MsgType.Hint);
                return;
            }
            if (sCASTLENAME == "")
            {
                list = new List<string>();
                M2Share.CastleManager.GetCastleGoldInfo(list);
                for (var i = 0; i < list.Count; i++)
                {
                    PlayObject.SysMsg(list[i], MsgColor.Green, MsgType.Hint);
                }
                return;
            }
            Castle = M2Share.CastleManager.Find(sCASTLENAME);
            if (Castle == null)
            {
                PlayObject.SysMsg(string.Format(M2Share.g_sGameCommandSbkGoldCastleNotFoundMsg, sCASTLENAME), MsgColor.Red, MsgType.Hint);
                return;
            }
            Ctr = sCtr[1];
            nGold = HUtil32.Str_ToInt(sGold, -1);
            if (Ctr is not ('=' or '-' or '+') || nGold < 0 || nGold > 100000000)
            {
                PlayObject.SysMsg(string.Format(M2Share.g_sGameCommandParamUnKnow, this.GameCommand.Name, M2Share.g_sGameCommandSbkGoldHelpMsg), MsgColor.Red, MsgType.Hint);
                return;
            }
            switch (Ctr)
            {
                case '=':
                    Castle.AdjustTotalGold('=', nGold);
                    break;

                case '-':
                    Castle.AdjustTotalGold('-', 1);
                    break;

                case '+':
                    Castle.AdjustTotalGold('+', nGold);
                    break;
            }
        }
    }
}
