using GameSvr.CommandSystem;
using SystemModule;

namespace GameSvr
{
    /// <summary>
    /// 调整身上装备附加属性
    /// </summary>
    [GameCommand("SmakeItem", "调整身上装备附加属性", 10)]
    public class SmakeItemCommand : BaseCommond
    {
        [DefaultCommand]
        public void SmakeItem(string[] @Params, TPlayObject PlayObject)
        {
            if (@Params == null)
            {
                return;
            }
            var nWhere = @Params.Length > 0 ? int.Parse(@Params[0]) : 0;
            var nValueType = @Params.Length > 1 ? int.Parse(@Params[1]) : 0;//参数16为吸伤属性
            var nValue = @Params.Length > 2 ? int.Parse(@Params[2]) : 0;
            string sShowMsg;
            GoodItem StdItem;
            if (nWhere >= 0 && nWhere <= 12 && nValueType >= 0 && nValueType <= 16 && nValue >= 0 && nValue <= 255)
            {
                var userItem = PlayObject.m_UseItems[nWhere];
                if (userItem.wIndex > 0)
                {
                    StdItem = M2Share.UserEngine.GetStdItem(userItem.wIndex);
                    if (StdItem == null)
                    {
                        return;
                    }
                    userItem.btValue[9] = (byte)HUtil32._MIN(255, userItem.btValue[9] + 1);// 累积升级次数
                    if (nValueType == 16 && StdItem.Shape == 188)// 吸伤属性
                    {
                        userItem.ScriptNewItemValues = EnsureScriptNewItemValueArray(userItem.ScriptNewItemValues);
                        userItem.ScriptNewItemValues[20] = HUtil32._MIN(100, nValue);
                    }
                    else if (nValueType > 13 && nValueType < 16)
                    {
                        nValue = HUtil32._MIN(65, nValue);
                        if (nValueType == 14)
                        {
                            userItem.Dura = Convert.ToUInt16(nValue * 1000);
                        }
                        if (nValueType == 15)
                        {
                            userItem.DuraMax = Convert.ToUInt16(nValue * 1000);
                        }
                    }
                    else
                    {
                        userItem.btValue[nValueType] = Convert.ToByte(nValue);
                    }
                    PlayObject.RecalcAbilitys();
                    PlayObject.SendUpdateItem(userItem);
                    sShowMsg = userItem.wIndex.ToString() + '-' + userItem.MakeIndex + ' ' + userItem.Dura + '/'
                        + userItem.DuraMax + ' ' + userItem.btValue[0] + '/'
                        + userItem.btValue[1] + '/' + userItem.btValue[2] + '/'
                        + userItem.btValue[3] + '/' + userItem.btValue[4] + '/' + userItem.btValue[5]
                        + '/' + userItem.btValue[6] + '/' + userItem.btValue[7] + '/' + userItem.btValue[8]
                        + '/' + userItem.btValue[9] + '/' + userItem.btValue[10] + '/' + userItem.btValue[11]
                        + '/' + userItem.btValue[12] + '/' + userItem.btValue[13] + '/' + TPlayObject.GetUserItemNewValue(userItem, 20);
                    PlayObject.SysMsg(sShowMsg, MsgColor.Blue, MsgType.Hint);
                    if (M2Share.g_Config.boShowMakeItemMsg)
                    {
                        M2Share.MainOutMessage("[物品调整] " + PlayObject.m_sCharName + '(' + StdItem.Name + " -> " + sShowMsg + ')');
                    }
                }
                else
                {
                    PlayObject.SysMsg(M2Share.g_sGamecommandSuperMakeHelpMsg, MsgColor.Red, MsgType.Hint);
                }
            }
        }

        private static int[] EnsureScriptNewItemValueArray(int[] values)
        {
            if (values != null && values.Length >= TUserItem.ScriptNewItemValueCount)
            {
                return values;
            }

            var result = new int[TUserItem.ScriptNewItemValueCount];
            if (values != null)
            {
                Array.Copy(values, result, Math.Min(values.Length, result.Length));
            }

            return result;
        }
    }
}
