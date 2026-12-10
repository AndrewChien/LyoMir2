using SystemModule;
using SystemModule.Common;

namespace GameSvr
{
    public partial class AIObjectConf : IniFile
    {
        private readonly List<string> _warnings = new List<string>();
        private readonly string _fileName = string.Empty;

        public IReadOnlyList<string> Warnings => _warnings;
        public string SourceFileName => _fileName;

        public AIObjectConf(string fileName) : base(fileName)
        {
            _fileName = fileName ?? string.Empty;
            Load();
        }

        public void LoadConfig(RobotPlayObject playObject)
        {
            string sLineText;
            string sMagicName;
            string sItemName;
            string sSayMsg;
            TUserItem UserItem;
            TMagic Magic;
            TUserMagic UserMagic;
            GoodItem StdItem;
            _warnings.Clear();
            if (playObject == null)
            {
                AddWarning("配置应用目标为空。");
                return;
            }

            playObject.m_boNoDropItem = ReadBoolDiagnostic("Info", "NoDropItem", true);// 是否掉包裹物品
            playObject.m_boNoDropUseItem = ReadBoolDiagnostic("Info", "DropUseItem", true);// 是否掉装备
            playObject.m_nDropUseItemRate = ReadIntClamped("Info", "DropUseItemRate", 100, 0, 100);// 掉装备机率
            playObject.m_btJob = (byte)ReadIntClamped("Info", "Job", 0, 0, 2);
            playObject.m_btGender = ReadGender("Info", "Gender", PlayGender.Man);
            playObject.m_btHair = (byte)ReadIntClamped("Info", "Hair", 0, 0, byte.MaxValue);
            playObject.m_Abil.Level = (ushort)ReadIntClamped("Info", "Level", 1, 1, M2Share.MAXUPLEVEL);
            playObject.m_Abil.MaxExp = playObject.GetLevelExp(playObject.m_Abil.Level);
            playObject.m_boProtectStatus = ReadBoolDiagnostic("Info", "ProtectStatus", false);// 是否守护模式
            playObject.m_btAttatckMode = (byte)ReadIntClamped("Info", "AttatckMode", 6, 0, 6);// 攻击模式
            var userEngine = M2Share.UserEngine;
            sLineText = ReadString("Info", "UseSkill", "");
            if (!string.IsNullOrWhiteSpace(sLineText))
            {
                if (userEngine == null)
                {
                    AddWarning("UserEngine 未初始化，已跳过 UseSkill。");
                }
                else
                {
                    foreach (var value in SplitListValues(sLineText))
                    {
                        sMagicName = value.Trim();
                        if (playObject.FindMagic(sMagicName) == null)
                        {
                            Magic = userEngine.FindMagic(sMagicName);
                            if (Magic != null)
                            {
                                if (Magic.btJob == 99 || Magic.btJob == playObject.m_btJob)
                                {
                                    UserMagic = new TUserMagic();
                                    UserMagic.MagicInfo = Magic;
                                    UserMagic.wMagIdx = Magic.wMagicID;
                                    UserMagic.btLevel = 3;
                                    UserMagic.btKey = 0;
                                    UserMagic.nTranPoint = Magic.MaxTrain[3];
                                    playObject.m_MagicList.Add(UserMagic);
                                    playObject.TrackAIConfigGeneratedMagic(UserMagic);
                                }
                            }
                            else
                            {
                                AddWarning("UseSkill 中未找到技能: " + sMagicName);
                            }
                        }
                    }
                }
            }
            sLineText = ReadString("Info", "InitItems", "");
            if (!string.IsNullOrWhiteSpace(sLineText))
            {
                if (userEngine == null)
                {
                    AddWarning("UserEngine 未初始化，已跳过 InitItems。");
                }
                else
                {
                    foreach (var value in SplitListValues(sLineText))
                    {
                        sItemName = value.Trim();
                        StdItem = userEngine.GetStdItem(sItemName);
                        if (StdItem != null)
                        {
                            UserItem = new TUserItem();
                            if (userEngine.CopyToUserItemFromName(sItemName, ref UserItem))
                            {
                                if (HotPathValueSets.IsEquipmentValueMode(StdItem.StdMode))
                                {
                                    if (StdItem.Shape == 130 || StdItem.Shape == 131 || StdItem.Shape == 132)
                                    {
                                        //M2Share.UserEngine.GetUnknowItemValue(UserItem);
                                    }
                                }
                                if (!playObject.AddItemToBag(UserItem))
                                {
                                    UserItem = null;
                                    break;
                                }
                                playObject.TrackAIConfigGeneratedBagItem(UserItem);
                                playObject.m_BagItemNames.Add(StdItem.Name);
                            }
                            else
                            {
                                AddWarning("InitItems 中物品生成失败: " + sItemName);
                                UserItem = null;
                            }
                        }
                        else
                        {
                            AddWarning("InitItems 中未找到物品: " + sItemName);
                        }
                    }
                }
            }

            var sayMessages = new List<string>(10);
            for (var i = 0; i <= 9; i++)
            {
                sSayMsg = ReadString("MonSay", i.ToString(), "");
                if (sSayMsg != "")
                {
                    sayMessages.Add(sSayMsg);
                }
                else
                {
                    break;
                }
            }
            playObject.m_AISayMsgList = sayMessages;

            playObject.m_UseItemNames ??= new string[13];
            playObject.m_UseItemNames[Grobal2.U_DRESS] = ReadString("UseItems", "UseItems0", "布衣(男)"); // '衣服';
            playObject.m_UseItemNames[Grobal2.U_WEAPON] = ReadString("UseItems", "UseItems1", "木剑"); // '武器';
            playObject.m_UseItemNames[Grobal2.U_RIGHTHAND] = ReadString("UseItems", "UseItems2", ""); // '照明物';
            playObject.m_UseItemNames[Grobal2.U_NECKLACE] = ReadString("UseItems", "UseItems3", ""); // '项链';
            playObject.m_UseItemNames[Grobal2.U_HELMET] = ReadString("UseItems", "UseItems4", ""); // '头盔';
            playObject.m_UseItemNames[Grobal2.U_ARMRINGL] = ReadString("UseItems", "UseItems5", ""); // '左手镯';
            playObject.m_UseItemNames[Grobal2.U_ARMRINGR] = ReadString("UseItems", "UseItems6", ""); // '右手镯';
            playObject.m_UseItemNames[Grobal2.U_RINGL] = ReadString("UseItems", "UseItems7", ""); // '左戒指';
            playObject.m_UseItemNames[Grobal2.U_RINGR] = ReadString("UseItems", "UseItems8", ""); // '右戒指';
            if (userEngine == null)
            {
                AddWarning("UserEngine 未初始化，已跳过 UseItems 装备生成。");
            }
            else
            {
                for (var i = Grobal2.U_DRESS; i <= Grobal2.U_CHARM; i++)
                {
                    if (!string.IsNullOrWhiteSpace(playObject.m_UseItemNames[i]))
                    {
                        StdItem = userEngine.GetStdItem(playObject.m_UseItemNames[i]);
                        if (StdItem != null)
                        {
                            UserItem = new TUserItem();
                            if (userEngine.CopyToUserItemFromName(playObject.m_UseItemNames[i], ref UserItem))
                            {
                                if (HotPathValueSets.IsEquipmentValueMode(StdItem.StdMode))
                                {
                                    if (StdItem.Shape == 130 || StdItem.Shape == 131 || StdItem.Shape == 132)
                                    {
                                        //M2Share.UserEngine.GetUnknowItemValue(UserItem);
                                    }
                                }

                                playObject.m_UseItems[i] = UserItem;
                            }
                            else
                            {
                                AddWarning("UseItems 中装备生成失败: " + playObject.m_UseItemNames[i]);
                            }
                        }
                        else
                        {
                            AddWarning("UseItems 中未找到装备: " + playObject.m_UseItemNames[i]);
                        }
                    }
                }
            }

            playObject.ApplySharedRobotCoreBehaviorConfig(
                LoadRobotCoreBehaviorConfig(playObject.GetSharedRobotCoreBehaviorConfig()));

            playObject.m_nAIConfigWarningCount = _warnings.Count;
            playObject.m_sAIConfigLoadMessage = _warnings.Count == 0
                ? "假人配置已应用: " + SourceFileName
                : "假人配置已应用但存在诊断: " + string.Join("；", _warnings.Take(5));
        }

        private bool ReadBoolDiagnostic(string section, string key, bool defValue)
        {
            var raw = ReadString(section, key, null);
            if (string.IsNullOrWhiteSpace(raw))
            {
                return defValue;
            }

            var value = raw.Trim();
            if (string.Equals(value, "是", StringComparison.OrdinalIgnoreCase)
                || string.Equals(value, "YES", StringComparison.OrdinalIgnoreCase)
                || string.Equals(value, "TRUE", StringComparison.OrdinalIgnoreCase)
                || value == "1")
            {
                return true;
            }

            if (string.Equals(value, "否", StringComparison.OrdinalIgnoreCase)
                || string.Equals(value, "NO", StringComparison.OrdinalIgnoreCase)
                || string.Equals(value, "FALSE", StringComparison.OrdinalIgnoreCase)
                || value == "0")
            {
                return false;
            }

            AddWarning(section + "." + key + " 布尔值非法，已使用默认值 " + defValue + ": " + value);
            return defValue;
        }

        private int ReadIntClamped(string section, string key, int defValue, int minValue, int maxValue)
        {
            var raw = ReadString(section, key, null);
            if (string.IsNullOrWhiteSpace(raw))
            {
                return defValue;
            }

            if (!int.TryParse(raw.Trim(), out var value))
            {
                AddWarning(section + "." + key + " 整数值非法，已使用默认值 " + defValue + ": " + raw.Trim());
                return defValue;
            }

            if (value < minValue)
            {
                AddWarning(section + "." + key + " 小于允许范围，已钳制为 " + minValue + ": " + value);
                return minValue;
            }

            if (value > maxValue)
            {
                AddWarning(section + "." + key + " 大于允许范围，已钳制为 " + maxValue + ": " + value);
                return maxValue;
            }

            return value;
        }

        private PlayGender ReadGender(string section, string key, PlayGender defValue)
        {
            var raw = ReadString(section, key, null);
            if (string.IsNullOrWhiteSpace(raw))
            {
                return defValue;
            }

            var value = raw.Trim();
            if (value == "0"
                || string.Equals(value, "男", StringComparison.OrdinalIgnoreCase)
                || string.Equals(value, "Man", StringComparison.OrdinalIgnoreCase)
                || string.Equals(value, "Male", StringComparison.OrdinalIgnoreCase))
            {
                return PlayGender.Man;
            }

            if (value == "1"
                || string.Equals(value, "女", StringComparison.OrdinalIgnoreCase)
                || string.Equals(value, "Woman", StringComparison.OrdinalIgnoreCase)
                || string.Equals(value, "WoMan", StringComparison.OrdinalIgnoreCase)
                || string.Equals(value, "Female", StringComparison.OrdinalIgnoreCase))
            {
                return PlayGender.WoMan;
            }

            if (Enum.TryParse<PlayGender>(value, ignoreCase: true, out var gender)
                && Enum.IsDefined(typeof(PlayGender), gender))
            {
                return gender;
            }

            AddWarning(section + "." + key + " 性别值非法，已使用默认值 " + (byte)defValue + ": " + value);
            return defValue;
        }

        private static IEnumerable<string> SplitListValues(string value)
        {
            return (value ?? string.Empty)
                .Split(new[] { '|', '\\', '/', ',' }, StringSplitOptions.RemoveEmptyEntries)
                .Select(item => item.Trim())
                .Where(item => item.Length > 0);
        }

        private void AddWarning(string message)
        {
            if (!string.IsNullOrWhiteSpace(message))
            {
                _warnings.Add(message);
            }
        }
    }
}
