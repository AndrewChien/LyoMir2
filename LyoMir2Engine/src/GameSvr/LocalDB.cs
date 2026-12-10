using System.Text.Json;
using GameSvr.Scripting;
using SystemModule;
using SystemModule.Common;

namespace GameSvr
{
    public class TDefineInfo
    {
        public string sName;
        public string sText;
    }

    public class TQDDinfo
    {
        public int n00;
        public string s04;
        public List<string> sList;
    }

    public class LocalDB
    {
        private const int MarketGoodsMagic = 0x4D534750;
        private const int MarketPricesMagic = 0x4D505243;
        private const int MarketRecordVersion = 1;
        private static readonly JsonSerializerOptions UpgradeWeaponJsonOptions = new JsonSerializerOptions
        {
            IncludeFields = true
        };
        private static readonly System.Text.UTF8Encoding UpgradeWeaponFileEncoding = new System.Text.UTF8Encoding(false);

        public bool LoadAdminList()
        {
            var sLineText = string.Empty;
            var sIPaddr = string.Empty;
            var sCharName = string.Empty;
            var sData = string.Empty;
            TAdminInfo AdminInfo;
            string sfilename = Path.Combine(M2Share.sConfigPath, M2Share.g_Config.sEnvirDir, "AdminList.txt");
            if (!File.Exists(sfilename))
            {
                return false;
            }
            M2Share.UserEngine.m_AdminList.Clear();
            using var LoadList = new StringList();
            LoadList.LoadFromFile(sfilename);
            for (var i = 0; i < LoadList.Count; i++)
            {
                sLineText = LoadList[i];
                var nLv = -1;
                if (sLineText != "" && sLineText[0] != ';')
                {
                    if (sLineText[0] == '*')
                    {
                        nLv = 10;
                    }
                    else if (sLineText[0] == '1')
                    {
                        nLv = 9;
                    }
                    else if (sLineText[0] == '2')
                    {
                        nLv = 8;
                    }
                    else if (sLineText[0] == '3')
                    {
                        nLv = 7;
                    }
                    else if (sLineText[0] == '4')
                    {
                        nLv = 6;
                    }
                    else if (sLineText[0] == '5')
                    {
                        nLv = 5;
                    }
                    else if (sLineText[0] == '6')
                    {
                        nLv = 4;
                    }
                    else if (sLineText[0] == '7')
                    {
                        nLv = 3;
                    }
                    else if (sLineText[0] == '8')
                    {
                        nLv = 2;
                    }
                    else if (sLineText[0] == '9')
                    {
                        nLv = 1;
                    }

                    if (nLv > 0)
                    {
                        sLineText = HUtil32.GetValidStrCap(sLineText, ref sData, new[] { "/", "\\", " ", "\t" });
                        sLineText = HUtil32.GetValidStrCap(sLineText, ref sCharName, new[] { "/", "\\", " ", "\t" });
                        sLineText = HUtil32.GetValidStrCap(sLineText, ref sIPaddr, new[] { "/", "\\", " ", "\t" });
                        if (string.IsNullOrEmpty(sCharName) || sIPaddr == "")
                        {
                            continue;
                        }
                        AdminInfo = new TAdminInfo
                        {
                            nLv = nLv,
                            sChrName = sCharName,
                            sIPaddr = sIPaddr
                        };
                        M2Share.UserEngine.m_AdminList.Add(AdminInfo);
                    }
                }
            }
            return true;
        }

        public void LoadGuardList()
        {
            try
            {
                var s14 = string.Empty;
                var s1C = string.Empty;
                var s20 = string.Empty;
                var s24 = string.Empty;
                var s28 = string.Empty;
                var s2C = string.Empty;
                StringList tGuardList;
                TBaseObject tGuard;
                var sfilename = Path.Combine(M2Share.sConfigPath, M2Share.g_Config.sEnvirDir, "GuardList.txt");
                if (File.Exists(sfilename))
                {
                    tGuardList = new StringList();
                    tGuardList.LoadFromFile(sfilename);
                    for (var i = 0; i < tGuardList.Count; i++)
                    {
                        s14 = tGuardList[i];
                        if (!string.IsNullOrEmpty(s14) && s14[0] != ';')
                        {
                            s14 = HUtil32.GetValidStrCap(s14, ref s1C, new[] { " " });
                            if (!string.IsNullOrEmpty(s1C) && s1C[0] == '\"')
                            {
                                HUtil32.ArrestStringEx(s1C, '\"', '\"', ref s1C);
                            }
                            s14 = HUtil32.GetValidStr3(s14, ref s20, new[] { ' ' });
                            s14 = HUtil32.GetValidStr3(s14, ref s24, new[] { ' ', ',' });
                            s14 = HUtil32.GetValidStr3(s14, ref s28, new[] { ' ', ',', ':' });
                            s14 = HUtil32.GetValidStr3(s14, ref s2C, new[] { ' ', ':' });
                            if (!string.IsNullOrEmpty(s1C) && s20 != "" && s2C != "")
                            {
                                tGuard = M2Share.UserEngine.RegenMonsterByName(s20, (short)HUtil32.Str_ToInt(s24, 0), (short)HUtil32.Str_ToInt(s28, 0), s1C);
                                if (tGuard != null)
                                {
                                    tGuard.m_btDirection = (byte)HUtil32.Str_ToInt(s2C, 0);
                                }
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine(ex.StackTrace);
            }
        }

        /// <summary>
        /// 炼药列表
        /// </summary>
        public void LoadMakeItem()
        {
            int nItemCount;
            var sLine = string.Empty;
            var sSubName = string.Empty;
            var sItemName = string.Empty;
            var sItemCount = string.Empty;
            IList<TMakeItem> List28 = null;
            int recipeAmount = 1;
            int recipeChance = 100;

            M2Share.g_MakeItemList.Clear();

            if (TryLoadMakeItemFromCSharp())
            {
                return;
            }

            var sFileName = Path.Combine(M2Share.sConfigPath, M2Share.g_Config.sEnvirDir, "MakeItem.txt");
            if (File.Exists(sFileName))
            {
                if (!GameSvr.Scripting.ScriptModePolicy.CanRunTxtScript("MakeItem"))
                {
                    GameSvr.Scripting.TxtUsageTracker.RecordBlockedRead(sFileName, "LocalDB.LoadMakeItem");
                    M2Share.MainOutMessage("[Scripts] 当前模式为仅 C#，跳过 MakeItem.txt。");
                    return;
                }

                GameSvr.Scripting.TxtUsageTracker.RecordRead(sFileName, "LocalDB.LoadMakeItem");
                using var LoadList = new StringList();
                LoadList.LoadFromFile(sFileName);
                for (var i = 0; i < LoadList.Count; i++)
                {
                    sLine = LoadList[i].Trim();
                    if (string.IsNullOrEmpty(sLine) || sLine.StartsWith(";"))
                    {
                        continue;
                    }
                    if (sLine.StartsWith("["))
                    {
                        if (List28 != null)
                        {
                            M2Share.g_MakeItemList[sItemName] = List28;
                        }
                        List28 = new List<TMakeItem>();
                        HUtil32.ArrestStringEx(sLine, '[', ']', ref sItemName);
                        ParseMakeItemHeader(sLine, out recipeAmount, out recipeChance);
                    }
                    else
                    {
                        if (List28 != null)
                        {
                            sLine = HUtil32.GetValidStr3(sLine, ref sSubName, new[] { " ", "\t" });
                            sLine = HUtil32.GetValidStr3(sLine, ref sItemCount, new[] { " ", "\t" });
                            nItemCount = HUtil32.Str_ToInt(sItemCount.Trim(), 1);
                            var failDisappear = HUtil32.Str_ToInt(sLine.Trim(), 0) > 0 ? 1 : 0;
                            List28.Add(new TMakeItem()
                            {
                                ItemName = sSubName,
                                ItemCount = nItemCount,
                                RecipeAmount = recipeAmount,
                                RecipeChance = recipeChance,
                                FailDisappear = failDisappear
                            });
                        }
                    }
                }
                if (List28 != null)
                {
                    M2Share.g_MakeItemList[sItemName] = List28;
                }
            }
        }

        private static void ParseMakeItemHeader(string line, out int recipeAmount, out int recipeChance)
        {
            recipeAmount = 1;
            recipeChance = 100;
            if (string.IsNullOrEmpty(line))
            {
                return;
            }

            var closeIndex = line.IndexOf(']');
            if (closeIndex < 0 || closeIndex >= line.Length - 1)
            {
                return;
            }

            var headerArgs = line.Substring(closeIndex + 1).Trim();
            if (string.IsNullOrEmpty(headerArgs))
            {
                return;
            }

            var amountText = string.Empty;
            headerArgs = HUtil32.GetValidStr3(headerArgs, ref amountText, new[] { " ", "\t" });
            recipeAmount = Math.Max(1, HUtil32.Str_ToInt(amountText.Trim(), 1));

            var chanceText = string.Empty;
            HUtil32.GetValidStr3(headerArgs, ref chanceText, new[] { " ", "\t" });
            recipeChance = Math.Max(0, HUtil32.Str_ToInt(chanceText.Trim(), 100));
        }

        private bool TryLoadMakeItemFromCSharp()
        {
            if (!ScriptModePolicy.ShouldRunCSharp())
            {
                return false;
            }

            var registry = M2Share.CSharpScriptManager?.CurrentRegistry;
            if (registry == null || registry.Recipes.Count <= 0)
            {
                return false;
            }

            var provider = new CSharpRecipeProvider(registry.Recipes.Definitions);
            var makeItems = provider.BuildMakeItemList();
            if (makeItems.Count <= 0)
            {
                return false;
            }

            foreach (var item in makeItems)
            {
                M2Share.g_MakeItemList[item.Key] = item.Value;
            }

            M2Share.MainOutMessage("[CSharpScripts] 已从 C# RecipeDefinition 加载炼制配方: " + makeItems.Count);
            return true;
        }

        private void QFunctionNPC()
        {
            try
            {
                var sScriptFile = Path.Combine(M2Share.sConfigPath, M2Share.g_Config.sEnvirDir, M2Share.sMarket_Def, "QFunction-0.txt");
                if (!File.Exists(sScriptFile)
                    && !HasCSharpNpcPage(M2Share.sMarket_Def + "/QFunction-0", M2Share.sMAIN)
                    && !HasCSharpNpcPage(M2Share.sMarket_Def + "/QFunction-0", "@Startup")
                    && !HasCSharpNpcPage(M2Share.sMarket_Def + "/QFunction-0", "[@_UseItem(1)]"))
                {
                    M2Share.g_FunctionNPC = null;
                    M2Share.MainOutMessage("[Scripts] 当前模式为" + ScriptModePolicy.GetCurrentDisplayName() + "，未创建功能脚本入口: Market_Def/QFunction-0");
                    return;
                }

                M2Share.g_FunctionNPC = new Merchant
                {
                    m_sMapName = "0",
                    m_nCurrX = 0,
                    m_nCurrY = 0,
                    m_sCharName = "QFunction",
                    m_nFlag = 0,
                    m_wAppr = 0,
                    m_sFilePath = M2Share.sMarket_Def,
                    m_sScript = "QFunction",
                    m_boIsHide = true,
                    m_boIsQuest = false,
                    m_boMapQuestRuntime = true
                };
                M2Share.UserEngine.AddMerchant(M2Share.g_FunctionNPC);
            }
            catch
            {
                M2Share.g_FunctionNPC = null;
            }
        }

        private void QMangeNPC()
        {
            try
            {
                var sScriptFile = Path.Combine(M2Share.sConfigPath, M2Share.g_Config.sEnvirDir, "MapQuest_def", "QManage.txt");
                if (!File.Exists(sScriptFile) && !HasCSharpNpcPage("MapQuest_def/QManage", M2Share.sMAIN))
                {
                    M2Share.g_ManageNPC = null;
                    M2Share.MainOutMessage("[Scripts] 当前模式为" + ScriptModePolicy.GetCurrentDisplayName() + "，未创建登录脚本入口: MapQuest_def/QManage");
                    return;
                }

                M2Share.g_ManageNPC = new Merchant
                {
                    m_sMapName = "0",
                    m_nCurrX = 0,
                    m_nCurrY = 0,
                    m_sCharName = "QManage",
                    m_nFlag = 0,
                    m_wAppr = 0,
                    m_sFilePath = "MapQuest_def",
                    m_boIsHide = true,
                    m_boIsQuest = false,
                    m_boMapQuestRuntime = true
                };
                M2Share.UserEngine.QuestNPCList.Add(M2Share.g_ManageNPC);
            }
            catch
            {
                M2Share.g_ManageNPC = null;
            }
        }

        private void RobotNPC()
        {
            try
            {
                var sScriptFile = Path.Combine(M2Share.sConfigPath, M2Share.g_Config.sEnvirDir, "Robot_def", "RobotManage.txt");
                if (!File.Exists(sScriptFile) && !HasCSharpNpcPage("Robot_def/RobotManage", M2Share.sMAIN))
                {
                    M2Share.g_RobotNPC = null;
                    M2Share.MainOutMessage("[Scripts] 当前模式为" + ScriptModePolicy.GetCurrentDisplayName() + "，未创建机器人脚本入口: Robot_def/RobotManage");
                    return;
                }

                M2Share.g_RobotNPC = new Merchant
                {
                    m_sMapName = "0",
                    m_nCurrX = 0,
                    m_nCurrY = 0,
                    m_sCharName = "RobotManage",
                    m_nFlag = 0,
                    m_wAppr = 0,
                    m_sFilePath = "Robot_def",
                    m_boIsHide = true,
                    m_boIsQuest = false,
                    m_boMapQuestRuntime = true
                };
                M2Share.UserEngine.QuestNPCList.Add(M2Share.g_RobotNPC);
            }
            catch
            {
                M2Share.g_RobotNPC = null;
            }
        }

        private static bool HasCSharpNpcPage(string npcFileName, string pageKey)
        {
            if (!ScriptModePolicy.ShouldRunCSharp() || M2Share.CSharpScriptManager == null || !M2Share.CSharpScriptManager.Enabled)
            {
                return false;
            }

            var normalizedPageKey = GameSvr.Scripting.NpcPageKeys.NormalizePageKey(pageKey);
            foreach (var alias in GameSvr.Scripting.NpcFileNameAliases.Enumerate(npcFileName))
            {
                if (M2Share.CSharpScriptManager.HasRegisteredKey(GameSvr.Scripting.ScriptHookKeys.OnNpcPage(alias, normalizedPageKey)))
                {
                    return true;
                }
            }

            return false;
        }

        public int LoadMapQuest()
        {
            var result = 1;
            var sMap = string.Empty;
            var s1C = string.Empty;
            var s20 = string.Empty;
            var sMonName = string.Empty;
            var sItem = string.Empty;
            var sQuest = string.Empty;
            var s30 = string.Empty;
            var s34 = string.Empty;

            ClearMapQuestRuntimeState();

            if (TryLoadMapQuestFromCSharp(out result))
            {
                QMangeNPC();
                QFunctionNPC();
                RobotNPC();
                return result;
            }

            var sFileName = Path.Combine(M2Share.sConfigPath, M2Share.g_Config.sEnvirDir, "MapQuest.txt");
            if (!GameSvr.Scripting.ScriptModePolicy.CanRunTxtScript("MapQuest"))
            {
                GameSvr.Scripting.TxtUsageTracker.RecordBlockedRead(sFileName, "LocalDB.LoadMapQuest");
                M2Share.MainOutMessage("[Scripts] 当前模式为仅 C#，跳过 MapQuest.txt。");
                QMangeNPC();
                QFunctionNPC();
                RobotNPC();
                return result;
            }

            if (File.Exists(sFileName))
            {
                GameSvr.Scripting.TxtUsageTracker.RecordRead(sFileName, "LocalDB.LoadMapQuest");
                var tMapQuestList = new StringList();
                tMapQuestList.LoadFromFile(sFileName);
                for (var i = 0; i < tMapQuestList.Count; i++)
                {
                    var tStr = tMapQuestList[i];
                    if (!string.IsNullOrEmpty(tStr) && tStr[0] != ';')
                    {
                        tStr = HUtil32.GetValidStr3(tStr, ref sMap, new[] { " ", "\t" });
                        tStr = HUtil32.GetValidStr3(tStr, ref s1C, new[] { " ", "\t" });
                        tStr = HUtil32.GetValidStr3(tStr, ref s20, new[] { " ", "\t" });
                        tStr = HUtil32.GetValidStr3(tStr, ref sMonName, new[] { " ", "\t" });
                        if (!string.IsNullOrEmpty(sMonName) && sMonName[0] == '\"')
                        {
                            HUtil32.ArrestStringEx(sMonName, "\"", "\"", ref sMonName);
                        }
                        tStr = HUtil32.GetValidStr3(tStr, ref sItem, new[] { " ", "\t" });
                        if (sItem != "" && sItem[0] == '\"')
                        {
                            HUtil32.ArrestStringEx(sItem, "\"", "\"", ref sItem);
                        }
                        tStr = HUtil32.GetValidStr3(tStr, ref sQuest, new[] { " ", "\t" });
                        tStr = HUtil32.GetValidStr3(tStr, ref s30, new[] { " ", "\t" });
                        if (!string.IsNullOrEmpty(sMap) && !string.IsNullOrEmpty(sMonName) && !string.IsNullOrEmpty(sQuest))
                        {
                            var Map = M2Share.MapManager.FindMap(sMap);
                            if (Map != null)
                            {
                                HUtil32.ArrestStringEx(s1C, "[", "]", ref s34);
                                var n38 = HUtil32.Str_ToInt(s34, 0);
                                var n3C = HUtil32.Str_ToInt(s20, 0);
                                bool boGrouped = HUtil32.CompareLStr(s30, "GROUP", "GROUP".Length);
                                if (!Map.CreateQuest(n38, n3C, sMonName, sItem, sQuest, boGrouped))
                                {
                                    result = -i;
                                }
                            }
                            else
                            {
                                result = -i;
                            }
                        }
                        else
                        {
                            result = -i;
                        }
                    }
                }
            }
            QMangeNPC();
            QFunctionNPC();
            RobotNPC();
            return result;
        }

        private static void ClearMapQuestRuntimeState()
        {
            if (M2Share.MapManager != null)
            {
                foreach (var map in M2Share.MapManager.Maps)
                {
                    map?.m_QuestList?.Clear();
                }
            }

            var functionNpc = M2Share.g_FunctionNPC;
            if (functionNpc != null && functionNpc.m_boMapQuestRuntime && M2Share.UserEngine?.m_MerchantList != null)
            {
                for (var i = M2Share.UserEngine.m_MerchantList.Count - 1; i >= 0; i--)
                {
                    if (ReferenceEquals(M2Share.UserEngine.m_MerchantList[i], functionNpc))
                    {
                        M2Share.UserEngine.m_MerchantList.RemoveAt(i);
                    }
                }
            }

            var questNpcList = M2Share.UserEngine?.QuestNPCList;
            if (questNpcList == null)
            {
                M2Share.g_FunctionNPC = null;
                return;
            }

            for (var i = questNpcList.Count - 1; i >= 0; i--)
            {
                var npc = questNpcList[i];
                if (npc == null)
                {
                    continue;
                }

                if (npc.m_boMapQuestRuntime
                    || ReferenceEquals(npc, M2Share.g_ManageNPC)
                    || ReferenceEquals(npc, M2Share.g_RobotNPC))
                {
                    questNpcList.RemoveAt(i);
                }
            }

            M2Share.g_ManageNPC = null;
            M2Share.g_RobotNPC = null;
            M2Share.g_FunctionNPC = null;
        }

        private static bool TryLoadMapQuestFromCSharp(out int result)
        {
            result = 1;

            if (!ScriptModePolicy.ShouldRunCSharp())
            {
                return false;
            }

            if (M2Share.CSharpScriptManager == null)
            {
                return false;
            }

            if (!GameSvr.Scripting.CSharpMapQuestProvider.TryLoad(
                M2Share.CSharpScriptManager.CurrentRegistry?.MapQuests,
                out var entries,
                out var error))
            {
                if (!string.IsNullOrWhiteSpace(error))
                {
                    M2Share.MainOutMessage("[CSharpScripts] C# MapQuest 构建失败: " + error);
                }

                return false;
            }

            for (var i = 0; i < entries.Count; i++)
            {
                var entry = entries[i];
                var map = M2Share.MapManager.FindMap(entry.MapName.Trim());
                if (map == null)
                {
                    result = -i;
                    M2Share.MainOutMessage("[CSharpScripts] C# MapQuest 地图不存在: map="
                        + entry.MapName
                        + " quest="
                        + entry.QuestScriptName);
                    continue;
                }

                if (!map.CreateQuest(
                    entry.Flag,
                    entry.Value,
                    entry.MonsterName,
                    entry.ItemName,
                    entry.QuestScriptName,
                    entry.Grouped))
                {
                    result = -i;
                }
            }

            M2Share.MainOutMessage("[CSharpScripts] 使用 C# MapQuest 定义: " + entries.Count);
            return true;
        }

        public void LoadMerchant()
        {
            var sLineText = string.Empty;
            var sScript = string.Empty;
            var sMapName = string.Empty;
            var sX = string.Empty;
            var sY = string.Empty;
            var sName = string.Empty;
            var sFlag = string.Empty;
            var sAppr = string.Empty;
            var sIsCalste = string.Empty;
            var sCanMove = string.Empty;
            var sMoveTime = string.Empty;
            var sFileName = Path.Combine(M2Share.sConfigPath, M2Share.g_Config.sEnvirDir, "Merchant.txt");
            if (File.Exists(sFileName))
            {
                var tMerchantList = new StringList();
                tMerchantList.LoadFromFile(sFileName);
                for (var i = 0; i < tMerchantList.Count; i++)
                {
                    sLineText = tMerchantList[i].Trim();
                    if (sLineText != "" && sLineText[0] != ';')
                    {
                        sLineText = HUtil32.GetValidStr3(sLineText, ref sScript, new[] { " ", "\t" });
                        sLineText = HUtil32.GetValidStr3(sLineText, ref sMapName, new[] { " ", "\t" });
                        sLineText = HUtil32.GetValidStr3(sLineText, ref sX, new[] { " ", "\t" });
                        sLineText = HUtil32.GetValidStr3(sLineText, ref sY, new[] { " ", "\t" });
                        sLineText = HUtil32.GetValidStr3(sLineText, ref sName, new[] { " ", "\t" });
                        if (!string.IsNullOrEmpty(sName) && sName[0] == '\"')
                        {
                            HUtil32.ArrestStringEx(sName, '\"', '\"', ref sName);
                        }
                        sLineText = HUtil32.GetValidStr3(sLineText, ref sFlag, new[] { " ", "\t" });
                        sLineText = HUtil32.GetValidStr3(sLineText, ref sAppr, new[] { " ", "\t" });
                        sLineText = HUtil32.GetValidStr3(sLineText, ref sIsCalste, new[] { " ", "\t" });
                        sLineText = HUtil32.GetValidStr3(sLineText, ref sCanMove, new[] { " ", "\t" });
                        sLineText = HUtil32.GetValidStr3(sLineText, ref sMoveTime, new[] { " ", "\t" });
                        if (sScript != "" && sMapName != "" && sAppr != "")
                        {
                            var tMerchantNPC = new Merchant
                            {
                                m_sScript = sScript,
                                m_sMapName = sMapName,
                                m_nCurrX = (short)HUtil32.Str_ToInt(sX, 0),
                                m_nCurrY = (short)HUtil32.Str_ToInt(sY, 0),
                                m_sCharName = sName,
                                m_nFlag = (short)HUtil32.Str_ToInt(sFlag, 0),
                                m_wAppr = (ushort)HUtil32.Str_ToInt(sAppr, 0),
                                m_dwMoveTime = HUtil32.Str_ToInt(sMoveTime, 0)
                            };
                            if (HUtil32.Str_ToInt(sIsCalste, 0) != 0)
                            {
                                tMerchantNPC.m_boCastle = true;
                            }
                            if (HUtil32.Str_ToInt(sCanMove, 0) != 0 && tMerchantNPC.m_dwMoveTime > 0)
                            {
                                tMerchantNPC.m_boCanMove = true;
                            }
                            M2Share.UserEngine.AddMerchant(tMerchantNPC);
                        }
                    }
                }
            }
        }

        private void LoadMonGen_LoadMapGen(StringList MonGenList, string sFileName)
        {
            var sFileDir = Path.Combine(M2Share.sConfigPath, M2Share.g_Config.sEnvirDir, "MonGen");
            if (!Directory.Exists(sFileDir))
            {
                Directory.CreateDirectory(sFileDir);
            }
            var sFilePatchName = sFileDir + sFileName;
            if (!File.Exists(sFilePatchName)) return;
            using var LoadList = new StringList();
            LoadList.LoadFromFile(sFilePatchName);
            for (var i = 0; i < LoadList.Count; i++)
            {
                MonGenList.Add(LoadList[i]);
            }
        }

        public int LoadMonGen()
        {
            if (ScriptModePolicy.ShouldRunCSharp()
                && M2Share.CSharpScriptManager?.CurrentRegistry?.TextFiles.TryGet("MonGen/MonGen", out var csharpMonGenFile) == true
                && csharpMonGenFile != null)
            {
                var loadList = new StringList(csharpMonGenFile.Lines.Count);
                for (var i = 0; i < csharpMonGenFile.Lines.Count; i++)
                {
                    loadList.AppendText(csharpMonGenFile.Lines[i]);
                }

                return LoadMonGenCore(loadList);
            }

            if (ScriptModePolicy.ShouldRunCSharp())
            {
                M2Share.MainOutMessage("[Scripts] 当前模式为仅 C#，缺少 C# MonGen/MonGen，已阻断磁盘 MonGen.txt 回落。");
                return 0;
            }

            var sLineText = string.Empty;
            var sData = string.Empty;
            var sFileName = Path.Combine(M2Share.sConfigPath, M2Share.g_Config.sEnvirDir, "MonGen.txt");
            if (File.Exists(sFileName))
            {
                using var LoadList = new StringList();
                LoadList.LoadFromFile(sFileName);
                return LoadMonGenCore(LoadList);
            }

            return 0;
        }

        public int LoadMonGenFile(string fileName, out int monGenCount)
        {
            monGenCount = 0;
            var normalizedFileName = NormalizeMonGenFileName(fileName);
            if (string.IsNullOrWhiteSpace(normalizedFileName))
            {
                return 0;
            }

            var monGenDir = Path.Combine(M2Share.sConfigPath, M2Share.g_Config.sEnvirDir, "MonGen");
            Directory.CreateDirectory(monGenDir);
            var fullPath = GetMonGenFullPath(monGenDir, normalizedFileName);
            if (string.IsNullOrWhiteSpace(fullPath) || !File.Exists(fullPath))
            {
                return 0;
            }

            var loadedMonGens = new List<MonGenInfo>();
            var visitedFiles = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            if (!LoadMonGenFileRecursive(fullPath, monGenDir, loadedMonGens, visitedFiles))
            {
                return 0;
            }

            if (loadedMonGens.Count <= 0)
            {
                return 1;
            }

            var insertIndex = GetRuntimeMonGenInsertIndex();
            for (var i = 0; i < loadedMonGens.Count; i++)
            {
                M2Share.UserEngine.m_MonGenList.Insert(insertIndex + i, loadedMonGens[i]);
                monGenCount += loadedMonGens[i].nCount;
            }

            return 1;
        }

        private int LoadMonGenCore(StringList LoadList)
        {
            var sLineText = string.Empty;
            int i;
            var result = 0;
            if (LoadList == null)
            {
                return 0;
            }
            i = 0;
            while (true)
            {
                if (i >= LoadList.Count)
                {
                    break;
                }
                if (HUtil32.CompareLStr("loadgen", LoadList[i], "loadgen".Length))
                {
                    var sMapGenFile = HUtil32.GetValidStr3(LoadList[i], ref sLineText, new[] { " ", "\t" });
                    LoadList.RemoveAt(i);
                    if (sMapGenFile != "")
                    {
                        LoadMonGen_LoadMapGen(LoadList, sMapGenFile);
                    }
                }
                i++;
            }
            for (i = 0; i < LoadList.Count; i++)
            {
                sLineText = LoadList[i];
                if (TryParseMonGenLine(sLineText, out var MonGenInfo))
                {
                    M2Share.UserEngine.m_MonGenList.Add(MonGenInfo);
                }
            }
            var tailMonGenInfo = new MonGenInfo
            {
                CertList = new LegacySpatialOrderList<TBaseObject>(LegacySpatialOrder.SetCertificate),
                Envir = null
            };
            M2Share.UserEngine.m_MonGenList.Add(tailMonGenInfo);
            result = 1;
            return result;
        }

        private bool LoadMonGenFileRecursive(string fullPath, string baseDir, IList<MonGenInfo> loadList, ISet<string> visitedFiles)
        {
            if (!visitedFiles.Add(fullPath))
            {
                return true;
            }

            using var monGenList = new StringList();
            monGenList.LoadFromFile(fullPath);
            for (var i = 0; i < monGenList.Count; i++)
            {
                var lineText = monGenList[i]?.Trim();
                if (string.IsNullOrEmpty(lineText) || lineText[0] == ';')
                {
                    continue;
                }

                if (HUtil32.CompareLStr("loadgen", lineText, "loadgen".Length))
                {
                    var command = string.Empty;
                    var includeFile = HUtil32.GetValidStr3(lineText, ref command, new[] { " ", "\t" }).Trim();
                    var includePath = GetMonGenFullPath(baseDir, NormalizeMonGenFileName(includeFile));
                    if (!string.IsNullOrWhiteSpace(includePath) && File.Exists(includePath))
                    {
                        if (!LoadMonGenFileRecursive(includePath, baseDir, loadList, visitedFiles))
                        {
                            return false;
                        }
                    }
                    continue;
                }

                if (TryParseMonGenLine(lineText, out var monGenInfo))
                {
                    loadList.Add(monGenInfo);
                }
            }

            return true;
        }

        private static string NormalizeMonGenFileName(string fileName)
        {
            fileName = fileName?.Trim() ?? string.Empty;
            if (fileName.StartsWith('\"') && fileName.EndsWith('\"') && fileName.Length > 1)
            {
                fileName = fileName[1..^1];
            }

            fileName = fileName.Replace('/', Path.DirectorySeparatorChar).Replace('\\', Path.DirectorySeparatorChar);
            while (fileName.StartsWith(Path.DirectorySeparatorChar))
            {
                fileName = fileName[1..];
            }

            return fileName;
        }

        private static string GetMonGenFullPath(string baseDir, string fileName)
        {
            var fullPath = Path.GetFullPath(Path.Combine(baseDir, fileName));
            var rootPath = Path.GetFullPath(baseDir);
            if (!rootPath.EndsWith(Path.DirectorySeparatorChar))
            {
                rootPath += Path.DirectorySeparatorChar;
            }

            if (fullPath.Length <= rootPath.Length || !fullPath.StartsWith(rootPath, StringComparison.OrdinalIgnoreCase))
            {
                return string.Empty;
            }

            return fullPath;
        }

        private static bool TryParseMonGenLine(string lineText, out MonGenInfo MonGenInfo)
        {
            MonGenInfo = null;
            if (string.IsNullOrEmpty(lineText) || lineText[0] == ';')
            {
                return false;
            }

            var sData = string.Empty;
            lineText = HUtil32.GetValidStr3(lineText, ref sData, new[] { " ", "\t" });
            var mapName = sData;
            lineText = HUtil32.GetValidStr3(lineText, ref sData, new[] { " ", "\t" });
            var mapX = HUtil32.Str_ToInt(sData, 0);
            lineText = HUtil32.GetValidStr3(lineText, ref sData, new[] { " ", "\t" });
            var mapY = HUtil32.Str_ToInt(sData, 0);
            lineText = HUtil32.GetValidStrCap(lineText, ref sData, new[] { " ", "\t" });
            if (!string.IsNullOrEmpty(sData) && sData[0] == '\"')
            {
                HUtil32.ArrestStringEx(sData, "\"", "\"", ref sData);
            }
            var monName = sData;
            lineText = HUtil32.GetValidStr3(lineText, ref sData, new[] { " ", "\t" });
            var range = HUtil32.Str_ToInt(sData, 0);
            lineText = HUtil32.GetValidStr3(lineText, ref sData, new[] { " ", "\t" });
            var count = HUtil32.Str_ToInt(sData, 0);
            lineText = HUtil32.GetValidStr3(lineText, ref sData, new[] { " ", "\t" });
            var zenTime = HUtil32.Str_ToInt(sData, -1) * 60 * 1000;
            lineText = HUtil32.GetValidStr3(lineText, ref sData, new[] { " ", "\t" });
            var missionGenRate = HUtil32.Str_ToInt(sData, 0);
            var scriptTriggerLabel = GetMonGenScriptTriggerLabel(lineText);
            if (string.IsNullOrEmpty(mapName) || string.IsNullOrEmpty(monName) || zenTime == 0 || M2Share.MapManager.GetMapInfo(M2Share.nServerIndex, mapName) == null)
            {
                return false;
            }

            var envir = M2Share.MapManager.FindMap(mapName);
            if (envir == null)
            {
                return false;
            }

            MonGenInfo = new MonGenInfo
            {
                sMapName = mapName,
                nX = mapX,
                nY = mapY,
                sMonName = monName,
                nRange = range,
                nCount = count,
                dwZenTime = zenTime,
                nMissionGenRate = missionGenRate,
                sScriptTriggerLabel = scriptTriggerLabel,
                CertList = new LegacySpatialOrderList<TBaseObject>(LegacySpatialOrder.SetCertificate),
                Envir = envir
            };
            return true;
        }

        private static string GetMonGenScriptTriggerLabel(string lineText)
        {
            if (string.IsNullOrWhiteSpace(lineText))
            {
                return string.Empty;
            }

            var sData = string.Empty;
            while (!string.IsNullOrWhiteSpace(lineText))
            {
                lineText = HUtil32.GetValidStr3(lineText, ref sData, new[] { " ", "\t" });
                var token = sData.Trim();
                if (token.Length == 0)
                {
                    continue;
                }

                if (token[0] == ';' || token.StartsWith("--", StringComparison.Ordinal))
                {
                    return string.Empty;
                }

                if (token[0] == '@' && token.Length > 1)
                {
                    return token;
                }
            }

            return string.Empty;
        }

        private static int GetRuntimeMonGenInsertIndex()
        {
            var monGenList = M2Share.UserEngine.m_MonGenList;
            if (monGenList.Count <= 0)
            {
                return 0;
            }

            var tail = monGenList[^1];
            return tail != null && string.IsNullOrEmpty(tail.sMonName) ? monGenList.Count - 1 : monGenList.Count;
        }

        public int LoadMonitems(string MonName, ref IList<TMonItem> ItemList)
        {
            if (ScriptModePolicy.ShouldRunCSharp() && M2Share.CSharpScriptManager != null)
            {
                if (GameSvr.Scripting.CSharpDropTableProvider.TryLoad(
                    M2Share.CSharpScriptManager.CurrentRegistry?.Drops,
                    MonName,
                    out var csharpItems,
                    out var resolvedKey,
                    out var csharpError))
                {
                    if (ItemList != null)
                    {
                        for (var i = 0; i < ItemList.Count; i++)
                        {
                            ItemList[i] = null;
                        }
                        ItemList.Clear();
                    }

                    ItemList = csharpItems;
                    if (!string.IsNullOrWhiteSpace(resolvedKey))
                    {
                        M2Share.MainOutMessage("[CSharpScripts] 使用 C# 掉落表: " + resolvedKey + " entries=" + ItemList.Count);
                    }
                    return ItemList.Count;
                }

                if (!string.IsNullOrWhiteSpace(csharpError))
                {
                    M2Share.MainOutMessage("[CSharpScripts] C# 掉落表构建失败: monster=" + MonName + " " + csharpError);
                }
            }

            var s24 = Path.Combine(M2Share.sConfigPath, M2Share.g_Config.sEnvirDir, "MonItems", $"{MonName}.txt");
            return LoadMonitemsFromPath(s24, "MonItems/" + MonName, string.Empty, ref ItemList);
        }

        public int LoadMonitemsFromFile(string fileName, string sectionName, ref IList<TMonItem> ItemList)
        {
            var resolvedFileName = ResolveMonitemsFileName(fileName);
            if (string.IsNullOrWhiteSpace(resolvedFileName))
            {
                return 0;
            }

            var logicKey = "MonItems/" + Path.GetFileNameWithoutExtension(resolvedFileName);
            return LoadMonitemsFromPath(resolvedFileName, logicKey, sectionName, ref ItemList);
        }

        private static int LoadMonitemsFromPath(string fileName, string logicKey, string sectionName, ref IList<TMonItem> ItemList)
        {
            var result = 0;
            if (File.Exists(fileName))
            {
                if (!GameSvr.Scripting.ScriptModePolicy.CanRunTxtScript(logicKey))
                {
                    GameSvr.Scripting.TxtUsageTracker.RecordBlockedRead(fileName, "LocalDB.LoadMonitems");
                    M2Share.MainOutMessage("[Scripts] 当前模式为仅 C#，跳过 MonItems txt: " + logicKey);
                    return result;
                }

                GameSvr.Scripting.TxtUsageTracker.RecordRead(fileName, "LocalDB.LoadMonitems");
                using var LoadList = new StringList();
                LoadList.LoadFromFile(fileName);
                var loadedItems = new List<TMonItem>();
                var requestedSection = NormalizeMonitemsSectionName(sectionName);
                var currentSection = string.Empty;
                for (var i = 0; i < LoadList.Count; i++)
                {
                    var line = (LoadList[i] ?? string.Empty).Trim();
                    if (string.IsNullOrEmpty(line) || line[0] == ';')
                    {
                        continue;
                    }

                    if (TryReadMonitemsSectionHeader(line, out var parsedSection))
                    {
                        currentSection = parsedSection;
                        continue;
                    }

                    if (!string.IsNullOrWhiteSpace(requestedSection)
                        && !string.Equals(currentSection, requestedSection, StringComparison.OrdinalIgnoreCase))
                    {
                        continue;
                    }

                    if (TryParseMonitemsLine(line, out var MonItem))
                    {
                        loadedItems.Add(MonItem);
                        result++;
                    }
                }

                ClearMonitems(ItemList);
                if (loadedItems.Count > 0)
                {
                    ItemList = loadedItems;
                }
            }
            return result;
        }

        private static bool TryParseMonitemsLine(string line, out TMonItem MonItem)
        {
            var s30 = string.Empty;
            var s28 = HUtil32.GetValidStr3(line, ref s30, new[] { " ", "/", "\t" });
            var n18 = HUtil32.Str_ToInt(s30, -1);
            s28 = HUtil32.GetValidStr3(s28, ref s30, new[] { " ", "/", "\t" });
            var n1C = HUtil32.Str_ToInt(s30, -1);
            s28 = HUtil32.GetValidStr3(s28, ref s30, new[] { " ", "\t" });
            if (s30 != "" && s30[0] == '\"')
            {
                HUtil32.ArrestStringEx(s30, "\"", "\"", ref s30);
            }

            var s2C = s30;
            s28 = HUtil32.GetValidStr3(s28, ref s30, new[] { " ", "\t" });
            var n20 = HUtil32.Str_ToInt(s30, 1);
            if (n18 > 0 && n1C > 0 && s2C != "")
            {
                MonItem = new TMonItem
                {
                    SelPoint = n18 - 1,
                    MaxPoint = n1C,
                    ItemName = s2C,
                    Count = n20
                };
                return true;
            }

            MonItem = null;
            return false;
        }

        private static bool TryReadMonitemsSectionHeader(string line, out string sectionName)
        {
            sectionName = string.Empty;
            if (string.IsNullOrWhiteSpace(line) || line[0] != '[')
            {
                return false;
            }

            var closeIndex = line.IndexOf(']');
            if (closeIndex <= 0)
            {
                return false;
            }

            sectionName = NormalizeMonitemsSectionName(line.Substring(1, closeIndex - 1));
            return true;
        }

        private static string NormalizeMonitemsSectionName(string sectionName)
        {
            var result = (sectionName ?? string.Empty).Trim();
            if (result.StartsWith("@", StringComparison.Ordinal))
            {
                result = result.Substring(1).Trim();
            }

            if (result.Length >= 2 && result[0] == '[' && result[^1] == ']')
            {
                result = result.Substring(1, result.Length - 2).Trim();
            }

            return result;
        }

        private static string ResolveMonitemsFileName(string fileName)
        {
            var normalized = (fileName ?? string.Empty).Trim().Trim('"');
            if (string.IsNullOrWhiteSpace(normalized) || Path.IsPathRooted(normalized))
            {
                return string.Empty;
            }

            normalized = normalized.Replace(Path.AltDirectorySeparatorChar, Path.DirectorySeparatorChar);
            var monItemsPrefix = "MonItems" + Path.DirectorySeparatorChar;
            if (normalized.StartsWith(monItemsPrefix, StringComparison.OrdinalIgnoreCase))
            {
                normalized = normalized.Substring(monItemsPrefix.Length);
            }

            if (string.IsNullOrWhiteSpace(Path.GetExtension(normalized)))
            {
                normalized += ".txt";
            }

            var baseDir = Path.GetFullPath(Path.Combine(M2Share.sConfigPath, M2Share.g_Config.sEnvirDir, "MonItems"));
            var fullPath = Path.GetFullPath(Path.Combine(baseDir, normalized));
            var baseDirWithSeparator = baseDir.EndsWith(Path.DirectorySeparatorChar)
                ? baseDir
                : baseDir + Path.DirectorySeparatorChar;
            return fullPath.StartsWith(baseDirWithSeparator, StringComparison.OrdinalIgnoreCase)
                ? fullPath
                : string.Empty;
        }

        private static void ClearMonitems(IList<TMonItem> ItemList)
        {
            if (ItemList == null)
            {
                return;
            }

            for (var i = 0; i < ItemList.Count; i++)
            {
                ItemList[i] = null;
            }

            ItemList.Clear();
        }

        public void LoadNpcs()
        {
            var s10 = string.Empty;
            var s18 = string.Empty;
            var s1C = string.Empty;
            var s20 = string.Empty;
            var s24 = string.Empty;
            var s28 = string.Empty;
            var s2C = string.Empty;
            var s30 = string.Empty;
            var s34 = string.Empty;
            var s38 = string.Empty;
            NormNpc NPC;
            string sFileName = Path.Combine(M2Share.sConfigPath, M2Share.g_Config.sEnvirDir, "Npcs.txt");
            if (File.Exists(sFileName))
            {
                using var LoadList = new StringList();
                LoadList.LoadFromFile(sFileName);
                for (var i = 0; i < LoadList.Count; i++)
                {
                    s18 = LoadList[i].Trim();
                    if (!string.IsNullOrEmpty(s18) && s18[0] != ';')
                    {
                        s18 = HUtil32.GetValidStrCap(s18, ref s20, new[] { " ", "\t" });
                        if (!string.IsNullOrEmpty(s20) && s20[0] == '\"')
                        {
                            HUtil32.ArrestStringEx(s20, "\"", "\"", ref s20);
                        }
                        s18 = HUtil32.GetValidStr3(s18, ref s24, new[] { " ", "\t" });
                        s18 = HUtil32.GetValidStr3(s18, ref s28, new[] { " ", "\t" });
                        s18 = HUtil32.GetValidStr3(s18, ref s2C, new[] { " ", "\t" });
                        s18 = HUtil32.GetValidStr3(s18, ref s30, new[] { " ", "\t" });
                        s18 = HUtil32.GetValidStr3(s18, ref s34, new[] { " ", "\t" });
                        s18 = HUtil32.GetValidStr3(s18, ref s38, new[] { " ", "\t" });
                        if (!string.IsNullOrEmpty(s20) && !string.IsNullOrEmpty(s28) && !string.IsNullOrEmpty(s38))
                        {
                            NPC = null;
                            switch (HUtil32.Str_ToInt(s24, 0))
                            {
                                case 0:
                                    NPC = new Merchant();
                                    break;
                                case 1:
                                    NPC = new TGuildOfficial();
                                    break;
                                case 2:
                                    NPC = new CastleOfficial();
                                    break;
                            }
                            if (NPC != null)
                            {
                                NPC.m_sMapName = s28;
                                NPC.m_nCurrX = (short)HUtil32.Str_ToInt(s2C, 0);
                                NPC.m_nCurrY = (short)HUtil32.Str_ToInt(s30, 0);
                                NPC.m_sCharName = s20;
                                NPC.m_nFlag = (short)HUtil32.Str_ToInt(s34, 0);
                                NPC.m_wAppr = (ushort)HUtil32.Str_ToInt(s38, 0);
                                M2Share.UserEngine.QuestNPCList.Add(NPC);

                            }
                        }
                    }
                }
            }
        }

        private string LoadQuestDiary_sub_48978C(int nIndex)
        {
            string result;
            if (nIndex >= 1000)
            {
                result = nIndex.ToString();
                return result;
            }
            if (nIndex >= 100)
            {
                result = nIndex.ToString() + '0';
                return result;
            }
            result = nIndex + "00";
            return result;
        }

        public int LoadQuestDiary()
        {
            int result = 1;
            IList<TQDDinfo> QDDinfoList;
            TQDDinfo QDDinfo;
            var s14 = string.Empty;
            var s18 = string.Empty;
            var s1C = string.Empty;
            var s20 = string.Empty;
            var bo2D = false;
            var nC = 1;
            M2Share.QuestDiaryList.Clear();
            if (ScriptModePolicy.ShouldRunCSharp() && M2Share.CSharpScriptManager != null)
            {
                if (GameSvr.Scripting.CSharpQuestProvider.TryLoad(M2Share.CSharpScriptManager.CurrentRegistry?.Quests, out var csharpQuestDiaryList, out var csharpError))
                {
                    for (var i = 0; i < csharpQuestDiaryList.Count; i++)
                    {
                        M2Share.QuestDiaryList.Add(csharpQuestDiaryList[i]);
                    }
                    M2Share.MainOutMessage("[CSharpScripts] 使用 C# QuestDiary 定义: " + csharpQuestDiaryList.Count);
                    return 1;
                }

                if (!string.IsNullOrWhiteSpace(csharpError))
                {
                    M2Share.MainOutMessage("[CSharpScripts] C# QuestDiary 构建失败: " + csharpError);
                }
            }
            while (true)
            {
                QDDinfoList = null;
                var questDiaryKey = LoadQuestDiary_sub_48978C(nC);
                s14 = Path.Combine(M2Share.sConfigPath, M2Share.g_Config.sEnvirDir, "QuestDiary", questDiaryKey + ".txt");
                if (File.Exists(s14))
                {
                    if (!GameSvr.Scripting.ScriptModePolicy.CanRunTxtScript("QuestDiary/" + questDiaryKey))
                    {
                        GameSvr.Scripting.TxtUsageTracker.RecordBlockedRead(s14, "LocalDB.LoadQuestDiary");
                        M2Share.MainOutMessage("[Scripts] 当前模式为仅 C#，跳过 QuestDiary txt: " + questDiaryKey);
                        M2Share.QuestDiaryList.Add(null);
                        nC++;
                        if (nC >= 105)
                        {
                            break;
                        }
                        continue;
                    }

                    GameSvr.Scripting.TxtUsageTracker.RecordRead(s14, "LocalDB.LoadQuestDiary");
                    s18 = string.Empty;
                    QDDinfo = null;
                    using var LoadList = new StringList();
                    LoadList.LoadFromFile(s14);
                    for (var i = 0; i < LoadList.Count; i++)
                    {
                        s1C = LoadList[i];
                        if (!string.IsNullOrEmpty(s1C) && s1C[0] != ';')
                        {
                            if (s1C[0] == '[' && s1C.Length > 2)
                            {
                                if (string.IsNullOrEmpty(s18))
                                {
                                    HUtil32.ArrestStringEx(s1C, '[', ']', ref s18);
                                    QDDinfoList = new List<TQDDinfo>();
                                    QDDinfo = new TQDDinfo
                                    {
                                        n00 = nC,
                                        s04 = s18,
                                        sList = new List<string>()
                                    };
                                    QDDinfoList.Add(QDDinfo);
                                    bo2D = true;
                                }
                                else
                                {
                                    if (s1C[0] != '@')
                                    {
                                        s1C = HUtil32.GetValidStr3(s1C, ref s20, new[] { " ", "\t" });
                                        HUtil32.ArrestStringEx(s20, "[", "]", ref s20);
                                        QDDinfo = new TQDDinfo
                                        {
                                            n00 = HUtil32.Str_ToInt(s20, 0),
                                            s04 = s1C,
                                            sList = new List<string>()
                                        };
                                        QDDinfoList.Add(QDDinfo);
                                        bo2D = true;
                                    }
                                    else
                                    {
                                        bo2D = false;
                                    }
                                }
                            }
                            else
                            {
                                if (bo2D)
                                {
                                    QDDinfo.sList.Add(s1C);
                                }
                            }
                        }
                    }
                }
                if (QDDinfoList != null)
                {
                    M2Share.QuestDiaryList.Add(QDDinfoList);
                }
                else
                {
                    M2Share.QuestDiaryList.Add(null);
                }
                nC++;
                if (nC >= 105)
                {
                    break;
                }
            }
            return result;
        }

        public void LoadStartPoint()
        {
            var tStr = string.Empty;
            var s18 = string.Empty;
            var s1C = string.Empty;
            var s20 = string.Empty;
            var s22 = string.Empty;
            var s24 = string.Empty;
            var s26 = string.Empty;
            var s28 = string.Empty;
            var s30 = string.Empty;
            TStartPoint StartPoint;
            var sFileName = Path.Combine(M2Share.sConfigPath, M2Share.g_Config.sEnvirDir, "StartPoint.txt");
            if (File.Exists(sFileName))
            {
                M2Share.StartPointList.Clear();
                using var LoadList = new StringList();
                LoadList.LoadFromFile(sFileName);
                for (var i = 0; i < LoadList.Count; i++)
                {
                    tStr = LoadList[i].Trim();
                    if (!string.IsNullOrEmpty(tStr) && tStr[0] != ';')
                    {
                        tStr = HUtil32.GetValidStr3(tStr, ref s18, new[] { " ", "\t" });
                        tStr = HUtil32.GetValidStr3(tStr, ref s1C, new[] { " ", "\t" });
                        tStr = HUtil32.GetValidStr3(tStr, ref s20, new[] { " ", "\t" });
                        tStr = HUtil32.GetValidStr3(tStr, ref s22, new[] { " ", "\t" });
                        tStr = HUtil32.GetValidStr3(tStr, ref s24, new[] { " ", "\t" });
                        tStr = HUtil32.GetValidStr3(tStr, ref s26, new[] { " ", "\t" });
                        tStr = HUtil32.GetValidStr3(tStr, ref s28, new[] { " ", "\t" });
                        tStr = HUtil32.GetValidStr3(tStr, ref s30, new[] { " ", "\t" });
                        if (s18 != "" && !string.IsNullOrEmpty(s1C) && s20 != "")
                        {
                            StartPoint = new TStartPoint
                            {
                                m_sMapName = s18,
                                m_nCurrX = (short)HUtil32.Str_ToInt(s1C, 0),
                                m_nCurrY = (short)HUtil32.Str_ToInt(s20, 0),
                                m_boNotAllowSay = Convert.ToBoolean(HUtil32.Str_ToInt(s22, 0)),
                                m_nRange = HUtil32.Str_ToInt(s24, 0),
                                m_nType = HUtil32.Str_ToInt(s26, 0),
                                m_nPkZone = HUtil32.Str_ToInt(s28, 0),
                                m_nPkFire = HUtil32.Str_ToInt(s30, 0)
                            };
                            M2Share.StartPointList.Add(StartPoint);
                        }
                    }
                }
            }
        }

        public int LoadUnbindList()
        {
            var result = 0;
            var tStr = string.Empty;
            var sData = string.Empty;
            var sItemName = string.Empty;
            int n10;
            var sFileName = Path.Combine(M2Share.sConfigPath, M2Share.g_Config.sEnvirDir, "UnbindList.txt");
            if (File.Exists(sFileName))
            {
                using var LoadList = new StringList();
                LoadList.LoadFromFile(sFileName);
                for (var i = 0; i < LoadList.Count; i++)
                {
                    tStr = LoadList[i];
                    if (!string.IsNullOrEmpty(tStr) && tStr[0] != ';')
                    {
                        tStr = HUtil32.GetValidStr3(tStr, ref sData, new[] { " ", "\t" });
                        tStr = HUtil32.GetValidStrCap(tStr, ref sItemName, new[] { " ", "\t" });
                        if (!string.IsNullOrEmpty(sItemName) && sItemName[0] == '\"')
                        {
                            HUtil32.ArrestStringEx(sItemName, "\"", "\"", ref sItemName);
                        }
                        n10 = HUtil32.Str_ToInt(sData, 0);
                        if (n10 > 0)
                        {
                            if (M2Share.g_UnbindList.ContainsKey(n10))
                            {
                                Console.WriteLine("重复解包物品[{0}]...", sItemName);
                                continue;
                            }
                            M2Share.g_UnbindList.Add(n10, sItemName);
                        }
                        else
                        {
                            result = -i;// 需要取负数
                            break;
                        }
                    }
                }
            }
            return result;
        }

        public int SaveGoodRecord(Merchant NPC, string sFile)
        {
            if (NPC == null)
            {
                return -1;
            }

            var sFileName = GetMarketFileName("Market_Saved", sFile, ".sav");
            try
            {
                using var stream = new FileStream(sFileName, FileMode.Create, FileAccess.Write, FileShare.Read);
                using var writer = new BinaryWriter(stream, System.Text.Encoding.UTF8, false);
                writer.Write(MarketGoodsMagic);
                writer.Write(MarketRecordVersion);
                var itemCount = 0;
                if (NPC.GoodsList != null)
                {
                    for (var i = 0; i < NPC.GoodsList.Count; i++)
                    {
                        var goods = NPC.GoodsList[i];
                        if (goods == null || goods.Count <= 0)
                        {
                            continue;
                        }

                        for (var j = 0; j < goods.Count; j++)
                        {
                            var userItem = goods[j];
                            if (userItem != null && userItem.wIndex > 0)
                            {
                                itemCount++;
                            }
                        }
                    }
                }

                writer.Write(itemCount);
                if (NPC.GoodsList != null)
                {
                    for (var i = 0; i < NPC.GoodsList.Count; i++)
                    {
                        var goods = NPC.GoodsList[i];
                        if (goods == null || goods.Count <= 0)
                        {
                            continue;
                        }

                        for (var j = 0; j < goods.Count; j++)
                        {
                            var userItem = goods[j];
                            if (userItem != null && userItem.wIndex > 0)
                            {
                                WriteMarketUserItem(writer, userItem);
                            }
                        }
                    }
                }

                return 1;
            }
            catch (Exception ex)
            {
                M2Share.ErrorMessage("[LocalDB] 保存商人商品记录失败: " + sFileName + " " + ex.Message);
                return -1;
            }
        }

        public int SaveGoodPriceRecord(Merchant NPC, string sFile)
        {
            if (NPC == null)
            {
                return -1;
            }

            var sFileName = GetMarketFileName("Market_Prices", sFile, ".prc");
            try
            {
                using var stream = new FileStream(sFileName, FileMode.Create, FileAccess.Write, FileShare.Read);
                using var writer = new BinaryWriter(stream, System.Text.Encoding.UTF8, false);
                writer.Write(MarketPricesMagic);
                writer.Write(MarketRecordVersion);
                var itemCount = 0;
                if (NPC.ItemPriceList != null)
                {
                    for (var i = 0; i < NPC.ItemPriceList.Count; i++)
                    {
                        var itemPrice = NPC.ItemPriceList[i];
                        if (itemPrice.wIndex > 0)
                        {
                            itemCount++;
                        }
                    }
                }

                writer.Write(itemCount);
                if (NPC.ItemPriceList != null)
                {
                    for (var i = 0; i < NPC.ItemPriceList.Count; i++)
                    {
                        var itemPrice = NPC.ItemPriceList[i];
                        if (itemPrice.wIndex > 0)
                        {
                            writer.Write(itemPrice.wIndex);
                            writer.Write(itemPrice.nPrice);
                        }
                    }
                }

                return 1;
            }
            catch (Exception ex)
            {
                M2Share.ErrorMessage("[LocalDB] 保存商人价格记录失败: " + sFileName + " " + ex.Message);
                return -1;
            }
        }

        public int LoadGoodRecord(Merchant NPC, string sFile)
        {
            if (NPC == null)
            {
                return -1;
            }

            var sFileName = GetMarketFileName("Market_Saved", sFile, ".sav");
            if (!File.Exists(sFileName))
            {
                return -1;
            }

            try
            {
                using var stream = new FileStream(sFileName, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
                using var reader = new BinaryReader(stream, System.Text.Encoding.UTF8, false);
                if (reader.ReadInt32() != MarketGoodsMagic)
                {
                    return -1;
                }

                if (reader.ReadInt32() != MarketRecordVersion)
                {
                    return -1;
                }

                var itemCount = reader.ReadInt32();
                NPC.GoodsList.Clear();
                IList<TUserItem> currentGoods = null;
                var currentIndex = -1;
                for (var i = 0; i < itemCount; i++)
                {
                    var userItem = ReadMarketUserItem(reader);
                    if (userItem == null || userItem.wIndex <= 0)
                    {
                        continue;
                    }

                    if (currentGoods == null || userItem.wIndex != currentIndex)
                    {
                        currentGoods = new List<TUserItem>();
                        NPC.GoodsList.Add(currentGoods);
                        currentIndex = userItem.wIndex;
                    }

                    currentGoods.Add(userItem);
                }

                return 1;
            }
            catch (Exception ex)
            {
                M2Share.ErrorMessage("[LocalDB] 读取商人商品记录失败: " + sFileName + " " + ex.Message);
                return -1;
            }
        }

        public int LoadGoodPriceRecord(Merchant NPC, string sFile)
        {
            if (NPC == null)
            {
                return -1;
            }

            var sFileName = GetMarketFileName("Market_Prices", sFile, ".prc");
            if (!File.Exists(sFileName))
            {
                return -1;
            }

            try
            {
                using var stream = new FileStream(sFileName, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
                using var reader = new BinaryReader(stream, System.Text.Encoding.UTF8, false);
                if (reader.ReadInt32() != MarketPricesMagic)
                {
                    return -1;
                }

                if (reader.ReadInt32() != MarketRecordVersion)
                {
                    return -1;
                }

                var itemCount = reader.ReadInt32();
                NPC.ItemPriceList.Clear();
                for (var i = 0; i < itemCount; i++)
                {
                var itemPrice = new TItemPrice
                    {
                        wIndex = (short)reader.ReadUInt16(),
                        nPrice = reader.ReadDouble()
                    };
                    if (itemPrice.wIndex > 0)
                    {
                        NPC.ItemPriceList.Add(itemPrice);
                    }
                }

                return 1;
            }
            catch (Exception ex)
            {
                M2Share.ErrorMessage("[LocalDB] 读取商人价格记录失败: " + sFileName + " " + ex.Message);
                return -1;
            }
        }

        private static string GetMarketFileName(string folderName, string sFile, string extension)
        {
            var sDirectory = Path.Combine(GetRuntimeEnvirRoot(), folderName);
            Directory.CreateDirectory(sDirectory);
            var relativeFile = (sFile ?? string.Empty)
                .Replace(Path.AltDirectorySeparatorChar, Path.DirectorySeparatorChar)
                .Replace(Path.DirectorySeparatorChar == '\\' ? '/' : '\\', Path.DirectorySeparatorChar);
            var sFileName = Path.Combine(sDirectory, relativeFile + extension);
            var parentDirectory = Path.GetDirectoryName(sFileName);
            if (!string.IsNullOrEmpty(parentDirectory))
            {
                Directory.CreateDirectory(parentDirectory);
            }

            return sFileName;
        }

        private static string GetRuntimeEnvirRoot()
        {
            var basePath = string.IsNullOrWhiteSpace(M2Share.sConfigPath)
                ? AppContext.BaseDirectory
                : M2Share.sConfigPath;
            var envirDir = string.IsNullOrWhiteSpace(M2Share.g_Config?.sEnvirDir)
                ? ".\\Envir\\"
                : M2Share.g_Config.sEnvirDir;
            return Path.GetFullPath(Path.Combine(basePath, envirDir));
        }

        private static void WriteMarketUserItem(BinaryWriter writer, TUserItem userItem)
        {
            writer.Write(userItem.MakeIndex);
            writer.Write(userItem.wIndex);
            writer.Write(userItem.Dura);
            writer.Write(userItem.DuraMax);
            writer.Write(userItem.btValue ?? Array.Empty<byte>());
        }

        private static TUserItem ReadMarketUserItem(BinaryReader reader)
        {
            var userItem = new TUserItem
            {
                MakeIndex = reader.ReadInt32(),
                wIndex = reader.ReadUInt16(),
                Dura = reader.ReadUInt16(),
                DuraMax = reader.ReadUInt16(),
                btValue = reader.ReadBytes(14)
            };
            return userItem;
        }
        public void ReLoadNpc()
        {
            var sFileName = Path.Combine(M2Share.sConfigPath, M2Share.g_Config.sEnvirDir, "Npcs.txt");
            if (!File.Exists(sFileName))
            {
                return;
            }

            for (var i = M2Share.UserEngine.QuestNPCList.Count - 1; i >= 0; i--)
            {
                var npc = M2Share.UserEngine.QuestNPCList[i];
                if (npc == null)
                {
                    continue;
                }

                if (!npc.m_boMapQuestRuntime
                    && !ReferenceEquals(npc, M2Share.g_ManageNPC)
                    && !ReferenceEquals(npc, M2Share.g_RobotNPC))
                {
                    M2Share.UserEngine.QuestNPCList.RemoveAt(i);
                }
            }

            LoadNpcs();
        }

        public void ReLoadMerchants()
        {
            int nX;
            int nY;
            var sScript = string.Empty;
            var sMapName = string.Empty;
            var sX = string.Empty;
            var sY = string.Empty;
            var sCharName = string.Empty;
            var sFlag = string.Empty;
            var sAppr = string.Empty;
            var sCastle = string.Empty;
            var sCanMove = string.Empty;
            var sMoveTime = string.Empty;
            Merchant Merchant;
            bool boNewNpc;
            var sFileName = Path.Combine(M2Share.sConfigPath, M2Share.g_Config.sEnvirDir, "Merchant.txt");
            if (!File.Exists(sFileName))
            {
                return;
            }
            for (var i = 0; i < M2Share.UserEngine.m_MerchantList.Count; i++)
            {
                Merchant = M2Share.UserEngine.m_MerchantList[i];
                if (Merchant != M2Share.g_FunctionNPC)
                {
                    Merchant.m_nFlag = -1;
                }
            }
            using var LoadList = new StringList();
            LoadList.LoadFromFile(sFileName);
            for (var i = 0; i < LoadList.Count; i++)
            {
                var sLineText = LoadList[i].Trim();
                if (sLineText != "" && sLineText[0] != ';')
                {
                    sLineText = HUtil32.GetValidStr3(sLineText, ref sScript, new[] { " ", "\t" });
                    sLineText = HUtil32.GetValidStr3(sLineText, ref sMapName, new[] { " ", "\t" });
                    sLineText = HUtil32.GetValidStr3(sLineText, ref sX, new[] { " ", "\t" });
                    sLineText = HUtil32.GetValidStr3(sLineText, ref sY, new[] { " ", "\t" });
                    sLineText = HUtil32.GetValidStr3(sLineText, ref sCharName, new[] { " ", "\t" });
                    if (sCharName != "" && sCharName[0] == '\"')
                    {
                        HUtil32.ArrestStringEx(sCharName, '\"', '\"', ref sCharName);
                    }
                    sLineText = HUtil32.GetValidStr3(sLineText, ref sFlag, new[] { " ", "\t" });
                    sLineText = HUtil32.GetValidStr3(sLineText, ref sAppr, new[] { " ", "\t" });
                    sLineText = HUtil32.GetValidStr3(sLineText, ref sCastle, new[] { " ", "\t" });
                    sLineText = HUtil32.GetValidStr3(sLineText, ref sCanMove, new[] { " ", "\t" });
                    sLineText = HUtil32.GetValidStr3(sLineText, ref sMoveTime, new[] { " ", "\t" });
                    nX = HUtil32.Str_ToInt(sX, 0);
                    nY = HUtil32.Str_ToInt(sY, 0);
                    boNewNpc = true;
                    for (var j = 0; j < M2Share.UserEngine.m_MerchantList.Count; j++)
                    {
                        Merchant = M2Share.UserEngine.m_MerchantList[j];
                        if (Merchant.m_sMapName == sMapName && Merchant.m_nCurrX == nX && Merchant.m_nCurrY == nY)
                        {
                            boNewNpc = false;
                            Merchant.m_sScript = sScript;
                            Merchant.m_sCharName = sCharName;
                            Merchant.m_nFlag = (short)HUtil32.Str_ToInt(sFlag, 0);
                            Merchant.m_wAppr = (ushort)HUtil32.Str_ToInt(sAppr, 0);
                            Merchant.m_dwMoveTime = HUtil32.Str_ToInt(sMoveTime, 0);
                            if (HUtil32.Str_ToInt(sCastle, 0) != 1)
                            {
                                Merchant.m_boCastle = true;
                            }
                            else
                            {
                                Merchant.m_boCastle = false;
                            }
                            if (HUtil32.Str_ToInt(sCanMove, 0) != 0 && Merchant.m_dwMoveTime > 0)
                            {
                                Merchant.m_boCanMove = true;
                            }
                            break;
                        }
                    }
                    if (boNewNpc)
                    {
                        Merchant = new Merchant
                        {
                            m_sMapName = sMapName
                        };
                        Merchant.m_PEnvir = M2Share.MapManager.FindMap(Merchant.m_sMapName);
                        if (Merchant.m_PEnvir != null)
                        {
                            Merchant.m_sScript = sScript;
                            Merchant.m_nCurrX = (short)nX;
                            Merchant.m_nCurrY = (short)nY;
                            Merchant.m_sCharName = sCharName;
                            Merchant.m_nFlag = (short)HUtil32.Str_ToInt(sFlag, 0);
                            Merchant.m_wAppr = (ushort)HUtil32.Str_ToInt(sAppr, 0);
                            Merchant.m_dwMoveTime = HUtil32.Str_ToInt(sMoveTime, 0);
                            if (HUtil32.Str_ToInt(sCastle, 0) != 1)
                            {
                                Merchant.m_boCastle = true;
                            }
                            else
                            {
                                Merchant.m_boCastle = false;
                            }
                            if (HUtil32.Str_ToInt(sCanMove, 0) != 0 && Merchant.m_dwMoveTime > 0)
                            {
                                Merchant.m_boCanMove = true;
                            }
                            M2Share.UserEngine.m_MerchantList.Add(Merchant);
                            Merchant.Initialize();
                        }
                    }
                }
            }
            for (var i = M2Share.UserEngine.m_MerchantList.Count - 1; i >= 0; i--)
            {
                Merchant = M2Share.UserEngine.m_MerchantList[i];
                if (Merchant.m_nFlag == -1)
                {
                    Merchant.m_boGhost = true;
                    Merchant.m_dwGhostTick = HUtil32.GetTickCount();
                    M2Share.UserEngine.m_MerchantList.RemoveAt(i);
                }
            }
        }

        public int LoadUpgradeWeaponRecord(string sNPCName, IList<TUpgradeInfo> DataList)
        {
            if (DataList == null)
            {
                return -1;
            }

            DataList.Clear();
            var sFileName = GetUpgradeWeaponRecordFileName(sNPCName);
            if (!File.Exists(sFileName))
            {
                return 0;
            }

            try
            {
                var json = File.ReadAllText(sFileName, UpgradeWeaponFileEncoding);
                var records = JsonSerializer.Deserialize<List<TUpgradeInfo>>(json, UpgradeWeaponJsonOptions) ?? new List<TUpgradeInfo>();
                for (var i = 0; i < records.Count; i++)
                {
                    DataList.Add(records[i]);
                }

                return DataList.Count > 0 ? 1 : 0;
            }
            catch (Exception ex)
            {
                M2Share.ErrorMessage("[LocalDB] 加载武器升级记录失败: " + sFileName + " " + ex.Message);
                return -1;
            }
        }

        public int SaveUpgradeWeaponRecord(string sNPCName, IList<TUpgradeInfo> DataList)
        {
            if (DataList == null)
            {
                return -1;
            }

            var sFileName = GetUpgradeWeaponRecordFileName(sNPCName);
            try
            {
                var directory = Path.GetDirectoryName(sFileName);
                if (!string.IsNullOrEmpty(directory) && !Directory.Exists(directory))
                {
                    Directory.CreateDirectory(directory);
                }

                var json = JsonSerializer.Serialize(DataList, UpgradeWeaponJsonOptions);
                File.WriteAllText(sFileName, json, UpgradeWeaponFileEncoding);
                return 1;
            }
            catch (Exception ex)
            {
                M2Share.ErrorMessage("[LocalDB] 保存武器升级记录失败: " + sFileName + " " + ex.Message);
                return -1;
            }
        }

        private static string GetUpgradeWeaponRecordFileName(string sNPCName)
        {
            var fileName = string.IsNullOrWhiteSpace(sNPCName) ? "UpgradeWeapon" : sNPCName;
            foreach (var invalidChar in Path.GetInvalidFileNameChars())
            {
                fileName = fileName.Replace(invalidChar, '_');
            }

            return Path.Combine(GetRuntimeEnvirRoot(), "Market_Saved", fileName + ".upg.json");
        }

    }
}
