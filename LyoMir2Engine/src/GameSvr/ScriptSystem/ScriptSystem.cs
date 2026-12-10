using System.Runtime.InteropServices;
using System.Text.RegularExpressions;
using SystemModule;
using SystemModule.Common;

using GameSvr.Scripting;

namespace GameSvr
{
    public class ScriptSystem
    {
        public int LoadNpcScript(NormNpc NPC, string sPatch, string sScritpName)
        {
            if (sPatch == "")
            {
                sPatch = M2Share.sNpc_def;
            }
            return LoadScriptFile(NPC, sPatch, sScritpName, false); ;
        }

        private bool LoadScriptFile_LoadCallScript(string logicKey, string sFileName, string sLabel, StringList List)
        {
            bool result = false;
            string sLine;
            if (!CSharpTextFileSource.TryLoadStringList(logicKey, "ScriptSystem.LoadCallScript", out var LoadStrList))
            {
                if (CSharpTextFileSource.ShouldBlockDiskRead(logicKey, "ScriptSystem.LoadCallScript", out _))
                {
                    TxtUsageTracker.RecordBlockedRead(sFileName, "ScriptSystem.LoadCallScript");
                    return false;
                }

                if (File.Exists(sFileName))
                {
                    TxtUsageTracker.RecordRead(sFileName, "ScriptSystem.LoadCallScript");
                    LoadStrList = new StringList();
                    LoadStrList.LoadFromFile(sFileName);
                }
            }

            if (LoadStrList == null)
            {
                return false;
            }

            sLabel = '[' + sLabel + ']';
            var bo1D = false;
            for (var i = 0; i < LoadStrList.Count; i++)
            {
                sLine = NormalizeTxtScriptLine(LoadStrList[i]);
                if (IsTxtScriptIgnoredLine(sLine))
                {
                    continue;
                }

                if (!bo1D)
                {
                    if (sLine[0] == '[' && string.Compare(sLine, sLabel, StringComparison.OrdinalIgnoreCase) == 0)
                    {
                        bo1D = true;
                        List.Add(sLine);
                    }
                }
                else if (sLine[0] != '{')
                {
                    if (sLine[0] == '}')
                    {
                        bo1D = false;
                        result = true;
                        break;
                    }

                    List.Add(sLine);
                }
            }

            return result;
        }

        private int GetScriptCallCount(string sText)
        {
            var match = Regex.Matches(sText, "#CALL", RegexOptions.IgnoreCase | RegexOptions.ExplicitCapture | RegexOptions.RightToLeft);
            return match.Count;
        }

        private string GetCallScriptPath(string path)
        {
            var sCallScriptFile = path;
            if (RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
            {
                if (sCallScriptFile.StartsWith("\\\\"))
                {
                    sCallScriptFile = sCallScriptFile.Remove(0, 2);
                }
                else if (sCallScriptFile.StartsWith("\\"))
                {
                    sCallScriptFile = sCallScriptFile.Remove(0, 1);
                }
            }
            else
            {
                if (sCallScriptFile.StartsWith("\\\\"))
                {
                    sCallScriptFile = sCallScriptFile.Remove(0, 2);
                }
                else if (sCallScriptFile.StartsWith("\\"))
                {
                    sCallScriptFile = sCallScriptFile.Remove(0, 1);
                }
                sCallScriptFile = sCallScriptFile.Replace("\\", "/");
            }

            return sCallScriptFile;
        }

        private readonly Dictionary<string, string> sCallScriptDict = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        private void LoadCallScript(ref StringList LoadList, ref bool success)
        {
            var s1C = string.Empty;
            var callList = new StringList();
            for (var i = 0; i < LoadList.Count; i++)
            {
                var sLine = NormalizeTxtScriptLine(LoadList[i]);
                if (IsTxtScriptIgnoredLine(sLine))
                {
                    continue;
                }

                var callLineIndex = callList.AppendText(sLine) - 1;
                if (!string.IsNullOrEmpty(sLine) && sLine[0] == '#' && HUtil32.CompareLStr(sLine, "#CALL", "#CALL".Length))
                {
                    sLine = HUtil32.ArrestStringEx(sLine, '[', ']', ref s1C);
                    var sCallScriptFile = GetCallScriptPath(s1C.Trim());
                    var s18 = sLine.Trim();
                    var sFileName = LegacyScriptKey.BuildFilePath("QuestDiary", sCallScriptFile);
                    var callLogicKey = BuildCallScriptLogicKey(sCallScriptFile);
                    if (sCallScriptDict.ContainsKey(sFileName))
                    {
                        callList[callLineIndex] = "#ACT";
                        callList.InsertText(callLineIndex + 1, "goto " + s18);
                        continue;
                    }
                    if (LoadScriptFile_LoadCallScript(callLogicKey, sFileName, s18, callList))
                    {
                        callList[callLineIndex] = "#ACT";
                        callList.InsertText(callLineIndex + 1, "goto " + s18);
                        if (!sCallScriptDict.ContainsKey(sFileName))
                        {
                            sCallScriptDict.Add(sFileName, s18);
                        }
                    }
                    else
                    {
                        M2Share.MainOutMessage("script error, load fail: " + sCallScriptFile + s18);
                    }
                }
            }
            LoadList = callList;
            var callCount = GetScriptCallCount(LoadList.Text);
            while (callCount <= 0)
            {
                success = true;
                break;
            }
        }

        private static string BuildCallScriptLogicKey(string callScriptFile)
        {
            return LegacyScriptKey.Build("QuestDiary", callScriptFile);
        }

        private string LoadScriptFile_LoadDefineInfo(StringList LoadList, IList<TDefineInfo> List)
        {
            var result = string.Empty;
            var s14 = string.Empty;
            var s28 = string.Empty;
            var s1C = string.Empty;
            var s20 = string.Empty;
            var s24 = string.Empty;
            TDefineInfo DefineInfo;
            StringList LoadStrList;
            for (var i = 0; i < LoadList.Count; i++)
            {
                s14 = NormalizeTxtScriptLine(LoadList[i]);
                if (IsTxtScriptIgnoredLine(s14))
                {
                    LoadList[i] = "";
                    continue;
                }

                if (s14 != "" && s14[0] == '#')
                {
                    if (HUtil32.CompareLStr(s14, "#SETHOME", "#SETHOME".Length))
                    {
                        result = HUtil32.GetValidStr3(s14, ref s1C, new[] { " ", "\t" }).Trim();
                        LoadList[i] = "";
                    }
                    if (HUtil32.CompareLStr(s14, "#DEFINE", "#DEFINE".Length))
                    {
                        s14 = HUtil32.GetValidStr3(s14, ref s1C, new[] { " ", "\t" });
                        s14 = HUtil32.GetValidStr3(s14, ref s20, new[] { " ", "\t" });
                        s14 = HUtil32.GetValidStr3(s14, ref s24, new[] { " ", "\t" });
                        DefineInfo = new TDefineInfo
                        {
                            sName = s20.ToUpper(),
                            sText = s24
                        };
                        List.Add(DefineInfo);
                        LoadList[i] = "";
                    }
                    if (HUtil32.CompareLStr(s14, "#INCLUDE", "#INCLUDE".Length))
                    {
                        s28 = HUtil32.GetValidStr3(s14, ref s1C, new[] { " ", "\t" }).Trim();
                        s28 = Path.Combine(M2Share.sConfigPath, M2Share.g_Config.sEnvirDir, "Defines", s28);
                        if (File.Exists(s28))
                        {
                            LoadStrList = new StringList();
                            LoadStrList.LoadFromFile(s28);
                            result = LoadScriptFile_LoadDefineInfo(LoadStrList, List);
                        }
                        else
                        {
                            M2Share.MainOutMessage("script error, load fail: " + s28);
                        }
                        LoadList[i] = "";
                    }
                }
            }
            return result;
        }

        private static bool TryNormalizeTxtCommandToken(ref string command, TxtEngineCommandKind kind, out string opName, out string opHName)
        {
            return TxtEngineCommandRegistry.TryNormalizeCommandToken(
                ref command,
                kind,
                out opName,
                out opHName,
                out _);
        }

        private static bool TryExtractNoSwitchAttackModeInlineParameter(ref string command, ref string firstParam, ref string rawParameterText)
        {
            var rawCommand = command?.Trim() ?? string.Empty;
            const string commandName = M2Share.sSC_NOSWITCHATTACKMODE;
            if (!rawCommand.StartsWith(commandName + "(", StringComparison.OrdinalIgnoreCase)
                || !rawCommand.EndsWith(")", StringComparison.Ordinal)
                || !string.IsNullOrWhiteSpace(firstParam))
            {
                return false;
            }

            var inlineParam = rawCommand.Substring(commandName.Length + 1, rawCommand.Length - commandName.Length - 2).Trim();
            command = commandName;
            firstParam = inlineParam;
            rawParameterText = inlineParam;
            return true;
        }

        private static void RecordTxtParserFailure(
            TxtEngineCommandKind kind,
            string rawCommand,
            string normalizedCommand,
            string prefix,
            params string[] parameters)
        {
            var reason = TxtEngineCommandRegistry.TryResolve(rawCommand, kind, out var resolution)
                && resolution.HasMetadata
                    ? "ParserRejectedRegisteredCommand"
                    : "UnknownCommand";

            TxtEngineCommandDiagnostics.RecordParserFailure(
                kind,
                rawCommand,
                normalizedCommand,
                prefix,
                reason,
                parameters);
        }

        private static string NormalizeTxtScriptLine(string line)
        {
            if (string.IsNullOrEmpty(line))
            {
                return string.Empty;
            }

            return line
                .Replace('\uFEFF', ' ')
                .Replace('\u00A0', ' ')
                .Replace('\u3000', ' ')
                .Replace('\u200B', ' ')
                .Trim();
        }

        private static string NormalizeTxtScriptLabelKey(string label)
        {
            return string.IsNullOrWhiteSpace(label)
                ? string.Empty
                : label.Trim().ToUpperInvariant();
        }

        private static bool IsTxtScriptIgnoredLine(string line)
        {
            var normalized = NormalizeTxtScriptLine(line);
            return normalized.Length == 0 || normalized[0] == ';' || normalized[0] == '/';
        }

        private static bool TryConsumeQuestConditionOrOperator(string line, out string conditionText)
        {
            conditionText = NormalizeTxtScriptLine(line);
            if (conditionText.Length == 0)
            {
                return false;
            }

            var command = string.Empty;
            var rest = HUtil32.GetValidStrCap(conditionText, ref command, new[] { " ", "\t" });
            if (!string.Equals(command, "OR", StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }

            conditionText = rest.Trim();
            return true;
        }

        private TScript LoadScriptFile_MakeNewScript(NormNpc NPC)
        {
            TScript ScriptInfo = new TScript
            {
                boQuest = false,
                RecordList = new Dictionary<string, TSayingRecord>(StringComparer.OrdinalIgnoreCase)
            };
            NPC.m_ScriptList.Add(ScriptInfo);
            return ScriptInfo;
        }

        private bool LoadScriptFile_QuestCondition(string sText, TQuestConditionInfo QuestConditionInfo)
        {
            var result = false;
            sText = NormalizeTxtScriptLine(sText);
            var sCmd = string.Empty;
            var sParam1 = string.Empty;
            var sParam2 = string.Empty;
            var sParam3 = string.Empty;
            var sParam4 = string.Empty;
            var sParam5 = string.Empty;
            var sParam6 = string.Empty;
            var sParam7 = string.Empty;
            var sParam8 = string.Empty;
            var nCMDCode = 0;
            sText = HUtil32.GetValidStrCap(sText, ref sCmd, new[] { " ", "\t" });
            var boNot = false;
            if (string.Equals(sCmd, "NOT", StringComparison.OrdinalIgnoreCase) || string.Equals(sCmd, "!", StringComparison.Ordinal))
            {
                boNot = true;
                sCmd = string.Empty;
                sText = HUtil32.GetValidStrCap(sText, ref sCmd, new[] { " ", "\t" });
            }
            else if (sCmd.Length > 1 && sCmd[0] == '!')
            {
                boNot = true;
                sCmd = sCmd.Substring(1);
            }
            sText = HUtil32.GetValidStrCap(sText, ref sParam1, new[] { " ", "\t" });
            sText = HUtil32.GetValidStrCap(sText, ref sParam2, new[] { " ", "\t" });
            sText = HUtil32.GetValidStrCap(sText, ref sParam3, new[] { " ", "\t" });
            sText = HUtil32.GetValidStrCap(sText, ref sParam4, new[] { " ", "\t" });
            sText = HUtil32.GetValidStrCap(sText, ref sParam5, new[] { " ", "\t" });
            sText = HUtil32.GetValidStrCap(sText, ref sParam6, new[] { " ", "\t" });
            sText = HUtil32.GetValidStrCap(sText, ref sParam7, new[] { " ", "\t" });
            sText = HUtil32.GetValidStrCap(sText, ref sParam8, new[] { " ", "\t" });
            var rawCommand = sCmd;
            if (TryNormalizeTxtCommandToken(ref sCmd, TxtEngineCommandKind.Condition, out var sOpName, out var sOpHName))
            {
                QuestConditionInfo.sOpName = sOpName;
                QuestConditionInfo.sOpHName = sOpHName;
            }
            if (string.Equals(sCmd, M2Share.sSC_CHECKPOSEGENDER, StringComparison.OrdinalIgnoreCase)
                && (string.Equals(rawCommand, M2Share.sMAN, StringComparison.OrdinalIgnoreCase)
                    || string.Equals(rawCommand, "WOMAN", StringComparison.OrdinalIgnoreCase)))
            {
                sParam1 = rawCommand.ToUpperInvariant();
            }
            if (string.Equals(sCmd, M2Share.sGENDER, StringComparison.OrdinalIgnoreCase)
                && string.Equals(rawCommand, "GENDERMAN", StringComparison.OrdinalIgnoreCase)
                && string.IsNullOrWhiteSpace(sParam1))
            {
                sParam1 = M2Share.sMAN;
            }
            if (string.Equals(rawCommand, M2Share.sSC_CHECKCASTLEDOOROPEN, StringComparison.OrdinalIgnoreCase)
                && string.IsNullOrWhiteSpace(sParam1))
            {
                sParam1 = "打开";
            }
            QuestConditionInfo.boNot = boNot;
            sCmd = sCmd.ToUpper();
            switch (sCmd)
            {
                case M2Share.sCHECK:
                    {
                        nCMDCode = M2Share.nCHECK;
                        HUtil32.ArrestStringEx(sParam1, "[", "]", ref sParam1);
                        if (!IsQuestFlagListParameter(sParam1))
                        {
                            nCMDCode = 0;
                        }
                        if (!HUtil32.IsStringNumber(sParam2))
                        {
                            nCMDCode = 0;
                        }
                        goto L001;
                    }
                case M2Share.sCHECKOPEN:
                    {
                        nCMDCode = M2Share.nCHECKOPEN;
                        HUtil32.ArrestStringEx(sParam1, "[", "]", ref sParam1);
                        if (!HUtil32.IsStringNumber(sParam1))
                        {
                            nCMDCode = 0;
                        }
                        if (!HUtil32.IsStringNumber(sParam2))
                        {
                            nCMDCode = 0;
                        }
                        goto L001;
                    }
                case M2Share.sCHECKUNIT:
                    {
                        nCMDCode = M2Share.nCHECKUNIT;
                        HUtil32.ArrestStringEx(sParam1, "[", "]", ref sParam1);
                        if (!HUtil32.IsStringNumber(sParam1))
                        {
                            nCMDCode = 0;
                        }
                        if (!HUtil32.IsStringNumber(sParam2))
                        {
                            nCMDCode = 0;
                        }
                        goto L001;
                    }
                case M2Share.sCHECKPKPOINT:
                    nCMDCode = M2Share.nCHECKPKPOINT;
                    goto L001;
                case M2Share.sCHECKGOLD:
                    nCMDCode = M2Share.nCHECKGOLD;
                    goto L001;
                case M2Share.sCHECKLEVEL:
                    nCMDCode = M2Share.nCHECKLEVEL;
                    goto L001;
                case M2Share.sCHECKJOB:
                    nCMDCode = M2Share.nCHECKJOB;
                    goto L001;
                case M2Share.sRANDOM:
                    nCMDCode = M2Share.nRANDOM;
                    goto L001;
                case M2Share.sSC_RANDOMEX:
                    nCMDCode = M2Share.nSC_RANDOMEX;
                    goto L001;
                case M2Share.sSC_PRINTUSETIME:
                    nCMDCode = M2Share.nSC_PRINTUSETIME;
                    goto L001;
                case M2Share.sCHECKITEM:
                    nCMDCode = M2Share.nCHECKITEM;
                    goto L001;
                case M2Share.sSC_CHECKITEMS:
                    nCMDCode = M2Share.nSC_CHECKITEMS;
                    goto L001;
                case M2Share.sSC_CHECKBAGITEMS:
                    nCMDCode = M2Share.nSC_CHECKBAGITEMS;
                    goto L001;
                case M2Share.sSC_CACHECHECKBAGITEMS:
                    nCMDCode = M2Share.nSC_CACHECHECKBAGITEMS;
                    goto L001;
                case M2Share.sGENDER:
                    nCMDCode = M2Share.nGENDER;
                    goto L001;
                case M2Share.sCHECKBAGGAGE:
                    nCMDCode = M2Share.nCHECKBAGGAGE;
                    goto L001;
                case M2Share.sCHECKNAMELIST:
                    nCMDCode = M2Share.nCHECKNAMELIST;
                    goto L001;
                case M2Share.sSC_HASGUILD:
                    nCMDCode = M2Share.nSC_HASGUILD;
                    goto L001;
                case M2Share.sSC_ISGUILDMASTER:
                    nCMDCode = M2Share.nSC_ISGUILDMASTER;
                    goto L001;
                case M2Share.sSC_CHECKCASTLEMASTER:
                    nCMDCode = M2Share.nSC_CHECKCASTLEMASTER;
                    goto L001;
                case M2Share.sSC_ISNEWHUMAN:
                    nCMDCode = M2Share.nSC_ISNEWHUMAN;
                    goto L001;
                case M2Share.sSC_CHECKMEMBERTYPE:
                    nCMDCode = M2Share.nSC_CHECKMEMBERTYPE;
                    goto L001;
                case M2Share.sSC_CHECKMEMBERLEVEL:
                    nCMDCode = M2Share.nSC_CHECKMEMBERLEVEL;
                    goto L001;
                case M2Share.sSC_CHECKGAMEGOLD:
                    nCMDCode = M2Share.nSC_CHECKGAMEGOLD;
                    goto L001;
                case M2Share.sSC_CHECKGAMEPOINT:
                    nCMDCode = M2Share.nSC_CHECKGAMEPOINT;
                    goto L001;
                case M2Share.sSC_CHECKNATIONCREDIT:
                case M2Share.sSC_CHECKGAMEGLORY:
                    nCMDCode = M2Share.nSC_CHECKGAMEGLORY;
                    goto L001;
                case M2Share.sSC_CHECKNATION:
                    nCMDCode = M2Share.nSC_CHECKNATION;
                    goto L001;
                case M2Share.sSC_CHECKNATIONHUMCOUNT:
                    nCMDCode = M2Share.nSC_CHECKNATIONHUMCOUNT;
                    goto L001;
                case M2Share.sSC_CHECKNATIONNAMEEXISTS:
                    nCMDCode = M2Share.nSC_CHECKNATIONNAMEEXISTS;
                    goto L001;
                case M2Share.sSC_ISNATIONKING:
                    nCMDCode = M2Share.nSC_ISNATIONKING;
                    goto L001;
                case M2Share.sSC_CHECKNAMELISTPOSITION:
                    nCMDCode = M2Share.nSC_CHECKNAMELISTPOSITION;
                    goto L001;
                case M2Share.sSC_CHECKGUILDLIST:
                    nCMDCode = M2Share.nSC_CHECKGUILDLIST;
                    goto L001;
                case M2Share.sSC_CHECKRENEWLEVEL:
                    nCMDCode = M2Share.nSC_CHECKRENEWLEVEL;
                    goto L001;
                case M2Share.sSC_CHECKSLAVELEVEL:
                    nCMDCode = M2Share.nSC_CHECKSLAVELEVEL;
                    goto L001;
                case M2Share.sSC_CHECKSLAVENAME:
                    nCMDCode = M2Share.nSC_CHECKSLAVENAME;
                    goto L001;
                case M2Share.sSC_CHECKCREDITPOINT:
                    nCMDCode = M2Share.nSC_CHECKCREDITPOINT;
                    goto L001;
                case M2Share.sSC_CHECKFAME:
                    nCMDCode = M2Share.nSC_CHECKFAME;
                    goto L001;
                case M2Share.sSC_CHECKOFGUILD:
                    nCMDCode = M2Share.nSC_CHECKOFGUILD;
                    goto L001;
                case M2Share.sSC_CHECKPAYMENT:
                    nCMDCode = M2Share.nSC_CHECKPAYMENT;
                    goto L001;
                case M2Share.sSC_CHECKUSEITEM:
                    nCMDCode = M2Share.nSC_CHECKUSEITEM;
                    goto L001;
                case M2Share.sSC_CHECKBAGSIZE:
                    nCMDCode = M2Share.nSC_CHECKBAGSIZE;
                    goto L001;
                case M2Share.sSC_CHECKLISTCOUNT:
                    nCMDCode = M2Share.nSC_CHECKLISTCOUNT;
                    goto L001;
                case M2Share.sSC_CHECKHEROGROUP:
                    nCMDCode = M2Share.nSC_CHECKHEROGROUP;
                    goto L001;
                case M2Share.sSC_CHECKHEROLOYAL:
                    nCMDCode = M2Share.nSC_CHECKHEROLOYAL;
                    goto L001;
                case M2Share.sSC_CHECKANGRYVALUE:
                    nCMDCode = M2Share.nSC_CHECKANGRYVALUE;
                    goto L001;
                case M2Share.sSC_CHECKBAGITEMCOUNTEX:
                    nCMDCode = M2Share.nSC_CHECKBAGITEMCOUNTEX;
                    goto L001;
                case M2Share.sSC_CHECKBOXITEMCOUNT:
                    nCMDCode = M2Share.nSC_CHECKBOXITEMCOUNT;
                    goto L001;
                case M2Share.sSC_CHECKCLIENTHEIGHT:
                    nCMDCode = M2Share.nSC_CHECKCLIENTHEIGHT;
                    goto L001;
                case M2Share.sSC_CHECKCLIENTWIDTH:
                    nCMDCode = M2Share.nSC_CHECKCLIENTWIDTH;
                    goto L001;
                case M2Share.sSC_CHECKHEROONLINE:
                    nCMDCode = M2Share.nSC_CHECKHEROONLINE;
                    goto L001;
                case M2Share.sSC_CHECKSHOWGODBLESS:
                    nCMDCode = M2Share.nSC_CHECKSHOWGODBLESS;
                    goto L001;
                case M2Share.sSC_CHECKOPENGODBLESS:
                    nCMDCode = M2Share.nSC_CHECKOPENGODBLESS;
                    goto L001;
                case M2Share.sSC_CHECKHEROPKPOINT:
                    nCMDCode = M2Share.nSC_CHECKHEROPKPOINT;
                    goto L001;
                case M2Share.sSC_CHECKHEROJOB:
                    nCMDCode = M2Share.nSC_CHECKHEROJOB;
                    goto L001;
                case M2Share.sSC_CHECKHEROLEVEL:
                    nCMDCode = M2Share.nSC_CHECKHEROLEVEL;
                    goto L001;
                case M2Share.sSC_CHECKASSESSHERO:
                    nCMDCode = M2Share.nSC_CHECKASSESSHERO;
                    goto L001;
                case M2Share.sSC_CHECKDEPUTYHERO:
                    nCMDCode = M2Share.nSC_CHECKDEPUTYHERO;
                    goto L001;
                case M2Share.sSC_CHECKHEROAUTOPRACTICE:
                    nCMDCode = M2Share.nSC_CHECKHEROAUTOPRACTICE;
                    goto L001;
                case M2Share.sSC_CHECKCURRTARGETSLAVE:
                    nCMDCode = M2Share.nSC_CHECKCURRTARGETSLAVE;
                    goto L001;
                case M2Share.sSC_CHECKHUMBAG:
                    nCMDCode = M2Share.nSC_CHECKHUMBAG;
                    goto L001;
                case M2Share.sSC_CHECKDUMMYCOUNT:
                    nCMDCode = M2Share.nSC_CHECKDUMMYCOUNT;
                    goto L001;
                case M2Share.sSC_CHECKMAPDUMMYCOUNT:
                    nCMDCode = M2Share.nSC_CHECKMAPDUMMYCOUNT;
                    goto L001;
                case M2Share.sSC_CHECKDC:
                    nCMDCode = M2Share.nSC_CHECKDC;
                    goto L001;
                case M2Share.sSC_CHECKMC:
                    nCMDCode = M2Share.nSC_CHECKMC;
                    goto L001;
                case M2Share.sSC_CHECKSC:
                    nCMDCode = M2Share.nSC_CHECKSC;
                    goto L001;
                case M2Share.sSC_CHECKHP:
                    nCMDCode = M2Share.nSC_CHECKHP;
                    goto L001;
                case M2Share.sSC_CHECKHPPER:
                    nCMDCode = M2Share.nSC_CHECKHPPER;
                    goto L001;
                case M2Share.sSC_CHECKMP:
                    nCMDCode = M2Share.nSC_CHECKMP;
                    goto L001;
                case M2Share.sSC_CHECKMPPER:
                    nCMDCode = M2Share.nSC_CHECKMPPER;
                    goto L001;
                case M2Share.sSC_CHECKITEMTYPE:
                    nCMDCode = M2Share.nSC_CHECKITEMTYPE;
                    goto L001;
                case M2Share.sSC_CHECKWEAPONLEVEL:
                    nCMDCode = M2Share.nSC_CHECKWEAPONLEVEL;
                    goto L001;
                case M2Share.sSC_CHECKREFINEWEAPON:
                    nCMDCode = M2Share.nSC_CHECKREFINEWEAPON;
                    goto L001;
                case M2Share.sSC_CHECKEXP:
                    nCMDCode = M2Share.nSC_CHECKEXP;
                    goto L001;
                case M2Share.sSC_CHECKCASTLEGOLD:
                    nCMDCode = M2Share.nSC_CHECKCASTLEGOLD;
                    goto L001;
                case M2Share.sSC_PASSWORDERRORCOUNT:
                    nCMDCode = M2Share.nSC_PASSWORDERRORCOUNT;
                    goto L001;
                case M2Share.sSC_ISLOCKPASSWORD:
                    nCMDCode = M2Share.nSC_ISLOCKPASSWORD;
                    goto L001;
                case M2Share.sSC_ISLOCKSTORAGE:
                    nCMDCode = M2Share.nSC_ISLOCKSTORAGE;
                    goto L001;
                case M2Share.sSC_CHECKBUILDPOINT:
                    nCMDCode = M2Share.nSC_CHECKBUILDPOINT;
                    goto L001;
                case M2Share.sSC_CHECKAURAEPOINT:
                    nCMDCode = M2Share.nSC_CHECKAURAEPOINT;
                    goto L001;
                case M2Share.sSC_CHECKSTABILITYPOINT:
                    nCMDCode = M2Share.nSC_CHECKSTABILITYPOINT;
                    goto L001;
                case M2Share.sSC_CHECKFLOURISHPOINT:
                    nCMDCode = M2Share.nSC_CHECKFLOURISHPOINT;
                    goto L001;
                case M2Share.sSC_CHECKCONTRIBUTION:
                    nCMDCode = M2Share.nSC_CHECKCONTRIBUTION;
                    goto L001;
                case M2Share.sSC_CHECKRANGEMONCOUNT:
                    nCMDCode = M2Share.nSC_CHECKRANGEMONCOUNT;
                    goto L001;
                case M2Share.sSC_CHECKSTOPM2MAKEMON:
                    nCMDCode = M2Share.nSC_CHECKSTOPM2MAKEMON;
                    goto L001;
                case M2Share.sSC_CHECKVARINLIST:
                    nCMDCode = M2Share.nSC_CHECKVARINLIST;
                    goto L001;
                case M2Share.sSC_CHECKLISTALLDIGIT:
                    nCMDCode = M2Share.nSC_CHECKLISTALLDIGIT;
                    goto L001;
                case M2Share.sSC_CHECKSHOPSTALLSTATUS:
                    nCMDCode = M2Share.nSC_CHECKSHOPSTALLSTATUS;
                    goto L001;
                case M2Share.sSC_CHECKMYSHOP:
                    nCMDCode = M2Share.nSC_CHECKMYSHOP;
                    goto L001;
                case M2Share.sSC_CANMOVEECTYPE:
                    nCMDCode = M2Share.nSC_CANMOVEECTYPE;
                    goto L001;
                case M2Share.sSC_CHECKSHOPNAME:
                    nCMDCode = M2Share.nSC_CHECKSHOPNAME;
                    goto L001;
                case M2Share.sSC_CHECKSELFRANKNO:
                    nCMDCode = M2Share.nSC_CHECKSELFRANKNO;
                    goto L001;
                case M2Share.sSC_CHECKDICTALLDIGIT:
                    nCMDCode = M2Share.nSC_CHECKDICTALLDIGIT;
                    goto L001;
                case M2Share.sSC_CHECKFENGHAO:
                    nCMDCode = M2Share.nSC_CHECKFENGHAO;
                    goto L001;
                case M2Share.sSC_CHECKSCRIPTPARAM:
                    nCMDCode = M2Share.nSC_CHECKSCRIPTPARAM;
                    goto L001;
                case M2Share.sSC_CHECKFULLBEAD:
                    nCMDCode = M2Share.nSC_CHECKFULLBEAD;
                    goto L001;
                case M2Share.sSC_CHECKINDICT:
                    nCMDCode = M2Share.nSC_CHECKINDICT;
                    goto L001;
                case M2Share.sSC_CHECKRANGEMAPMAGICEVENTCOUNT:
                    nCMDCode = M2Share.nSC_CHECKRANGEMAPMAGICEVENTCOUNT;
                    goto L001;
                case M2Share.sSC_CHECKITEMADDVALUE:
                    nCMDCode = M2Share.nSC_CHECKITEMADDVALUE;
                    goto L001;
                case M2Share.sSC_CHECKITEMFLUTEINDEXHASSTONE:
                    nCMDCode = M2Share.nSC_CHECKITEMFLUTEINDEXHASSTONE;
                    goto L001;
                case M2Share.sSC_CHECKNEWITEMVALUE:
                    nCMDCode = M2Share.nSC_CHECKNEWITEMVALUE;
                    goto L001;
                case M2Share.sSC_CHECKCUSTOMITEMVALUE:
                    nCMDCode = M2Share.nSC_CHECKCUSTOMITEMVALUE;
                    goto L001;
                case M2Share.sSC_GETCUSTOMITEMVALUE:
                    nCMDCode = M2Share.nSC_GETCUSTOMITEMVALUE;
                    goto L001;
                case M2Share.sSC_CHECKCUSTOMITEMPROGRESSBARVALUE:
                    nCMDCode = M2Share.nSC_CHECKCUSTOMITEMPROGRESSBARVALUE;
                    goto L001;
                case M2Share.sSC_GETCUSTOMITEMPROGRESSBARVALUE:
                    nCMDCode = M2Share.nSC_GETCUSTOMITEMPROGRESSBARVALUE;
                    goto L001;
                case M2Share.sSC_GETNEWITEMVALUE:
                    nCMDCode = M2Share.nSC_GETNEWITEMVALUE;
                    goto L001;
                case M2Share.sSC_CHECKINMAPRANGE:
                    nCMDCode = M2Share.nSC_CHECKINMAPRANGE;
                    goto L001;
                case M2Share.sSC_CHECKINMINIMAP:
                    nCMDCode = M2Share.nSC_CHECKINMINIMAP;
                    goto L001;
                case M2Share.sSC_CASTLECHANGEDAY:
                    nCMDCode = M2Share.nSC_CASTLECHANGEDAY;
                    goto L001;
                case M2Share.sSC_CASTLEWARDAY:
                    nCMDCode = M2Share.nSC_CASTLEWARDAY;
                    goto L001;
                case M2Share.sSC_ONLINELONGMIN:
                    nCMDCode = M2Share.nSC_ONLINELONGMIN;
                    goto L001;
                case M2Share.sSC_CHECKGUILDCHIEFITEMCOUNT:
                    nCMDCode = M2Share.nSC_CHECKGUILDCHIEFITEMCOUNT;
                    goto L001;
                case M2Share.sSC_CHECKNAMEDATELIST:
                    nCMDCode = M2Share.nSC_CHECKNAMEDATELIST;
                    goto L001;
                case M2Share.sSC_CHECKNAMEDATETIMELIST:
                    nCMDCode = M2Share.nSC_CHECKNAMEDATETIMELIST;
                    goto L001;
                case M2Share.sSC_CHECKGUILDMEMBER:
                    nCMDCode = M2Share.nSC_CHECKGUILDMEMBER;
                    goto L001;
                case M2Share.sSC_CHECKGUILDNAMEDATELIST:
                    nCMDCode = M2Share.nSC_CHECKGUILDNAMEDATELIST;
                    goto L001;
                case M2Share.sSC_CHECKMAPHUMANCOUNT:
                    nCMDCode = M2Share.nSC_CHECKMAPHUMANCOUNT;
                    goto L001;
                case M2Share.sSC_CHECKRANGEHUMCOUNT:
                    nCMDCode = M2Share.nSC_CHECKRANGEHUMCOUNT;
                    goto L001;
                case M2Share.sSC_CHECKBATTLESTATUS:
                    nCMDCode = M2Share.nSC_CHECKBATTLESTATUS;
                    goto L001;
                case M2Share.sSC_CHECKSELFSTATUS:
                    nCMDCode = M2Share.nSC_CHECKSELFSTATUS;
                    goto L001;
                case M2Share.sSC_CHECKSHIELDSTATEOPEN:
                    nCMDCode = M2Share.nSC_CHECKSHIELDSTATEOPEN;
                    goto L001;
                case M2Share.sSC_CHECKSLAVEINRANGE:
                    nCMDCode = M2Share.nSC_CHECKSLAVEINRANGE;
                    goto L001;
                case M2Share.sSC_CHECKSTATEVALUE:
                    nCMDCode = M2Share.nSC_CHECKSTATEVALUE;
                    goto L001;
                case M2Share.sSC_CHECKSUCKDAMAGE:
                    nCMDCode = M2Share.nSC_CHECKSUCKDAMAGE;
                    goto L001;
                case M2Share.sSC_CHECKHEROSUCKDAMAGE:
                    nCMDCode = M2Share.nSC_CHECKHEROSUCKDAMAGE;
                    goto L001;
                case M2Share.sSC_CHECKUPGRADEITEMNAME:
                    nCMDCode = M2Share.nSC_CHECKUPGRADEITEMNAME;
                    goto L001;
                case M2Share.sSC_FINDMONPOINT:
                    nCMDCode = M2Share.nSC_FINDMONPOINT;
                    goto L001;
                case M2Share.sSC_GETGUILDMEMBERCOUNT:
                    nCMDCode = M2Share.nSC_GETGUILDMEMBERCOUNT;
                    goto L001;
                case M2Share.sSC_CHECKMAPMONCOUNT:
                    nCMDCode = M2Share.nSC_CHECKMAPMONCOUNT;
                    goto L001;
                case M2Share.sSC_CHECKMAPSAMEMONCOUNT:
                    nCMDCode = M2Share.nSC_CHECKMAPSAMEMONCOUNT;
                    goto L001;
                case M2Share.sSC_CHECKVAR:
                    nCMDCode = M2Share.nSC_CHECKVAR;
                    goto L001;
                case M2Share.sSC_CHECKSERVER:
                    nCMDCode = M2Share.nSC_CHECKSERVER;
                    goto L001;
                case M2Share.sSC_CHECKSERVERNAME:
                    nCMDCode = M2Share.nSC_CHECKSERVERNAME;
                    goto L001;
                case M2Share.sSC_ISATTACKGUILD:
                    nCMDCode = M2Share.nSC_ISATTACKGUILD;
                    goto L001;
                case M2Share.sSC_ISDEFENSEGUILD:
                    nCMDCode = M2Share.nSC_ISDEFENSEGUILD;
                    goto L001;
                case M2Share.sSC_CANPROPOSECASTLEWAR:
                    nCMDCode = M2Share.nSC_CANPROPOSECASTLEWAR;
                    goto L001;
                case M2Share.sSC_ISONCASTLEWAR:
                    nCMDCode = M2Share.nSC_ISONCASTLEWAR;
                    goto L001;
                case M2Share.sSC_ISONREADYCASTLEWAR:
                    nCMDCode = M2Share.nSC_ISONREADYCASTLEWAR;
                    goto L001;
                case M2Share.sSC_ISATTACKALLYGUILD:
                    nCMDCode = M2Share.nSC_ISATTACKALLYGUILD;
                    goto L001;
                case M2Share.sSC_ISDEFENSEALLYGUILD:
                    nCMDCode = M2Share.nSC_ISDEFENSEALLYGUILD;
                    goto L001;
                case M2Share.sSC_ISCASTLEGUILD:
                    nCMDCode = M2Share.nSC_ISCASTLEGUILD;
                    goto L001;
                case M2Share.sSC_CHECKCASTLEDOOR:
                case M2Share.sSC_CHECKCASTLEDOOROPEN:
                    nCMDCode = M2Share.nSC_CHECKCASTLEDOOR;
                    goto L001;
                case M2Share.sSC_ISSYSOP:
                    nCMDCode = M2Share.nSC_ISSYSOP;
                    goto L001;
                case M2Share.sSC_ISADMIN:
                    nCMDCode = M2Share.nSC_ISADMIN;
                    goto L001;
                case M2Share.sSC_CHECKGROUPCOUNT:
                    nCMDCode = M2Share.nSC_CHECKGROUPCOUNT;
                    goto L001;
                case M2Share.sSC_TESTTEAM:
                    nCMDCode = M2Share.nSC_TESTTEAM;
                    goto L001;
                case M2Share.sSC_STARTDAILYQUEST:
                    nCMDCode = M2Share.nSC_STARTDAILYQUEST;
                    goto L001;
                case M2Share.sSC_CHECKDAILYQUEST:
                    nCMDCode = M2Share.nSC_CHECKDAILYQUEST;
                    goto L001;
                case M2Share.sSC_CHECKWEAPONATOM:
                    nCMDCode = M2Share.nSC_CHECKWEAPONATOM;
                    goto L001;
                case M2Share.sSC_CHECKWEAPONMCTYPE:
                    nCMDCode = M2Share.nSC_CHECKWEAPONMCTYPE;
                    goto L001;
                case M2Share.sSC_CHECKREFINEITEM:
                    nCMDCode = M2Share.nSC_CHECKREFINEITEM;
                    goto L001;
                case M2Share.sSC_HASWEAPONATOM:
                    nCMDCode = M2Share.nSC_HASWEAPONATOM;
                    goto L001;
                case M2Share.sSC_CANHAVESHOOTER:
                    nCMDCode = M2Share.nSC_CANHAVESHOOTER;
                    goto L001;
                case M2Share.sSC_CHECKSHOOTER:
                    nCMDCode = M2Share.nSC_CHECKSHOOTER;
                    goto L001;
                case M2Share.sSC_CHECKSAVEDSHOOTER:
                    nCMDCode = M2Share.nSC_CHECKSAVEDSHOOTER;
                    goto L001;
                case M2Share.sSC_CANCHARGESHOOTER:
                    nCMDCode = M2Share.nSC_CANCHARGESHOOTER;
                    goto L001;
                case M2Share.sSC_CHECKGMETERM:
                    nCMDCode = M2Share.nSC_CHECKGMETERM;
                    goto L001;
                case M2Share.sSC_CHECKOPENGME:
                    nCMDCode = M2Share.nSC_CHECKOPENGME;
                    goto L001;
                case M2Share.sSC_CHECKENTERGMEMAP:
                    nCMDCode = M2Share.nSC_CHECKENTERGMEMAP;
                    goto L001;
                case M2Share.sSC_CHECKACCESSORY:
                    nCMDCode = M2Share.nSC_CHECKACCESSORY;
                    goto L001;
                case M2Share.sSC_CHECKARMOR:
                    nCMDCode = M2Share.nSC_CHECKARMOR;
                    goto L001;
                case M2Share.sSC_ONERROR:
                    nCMDCode = M2Share.nSC_ONERROR;
                    goto L001;
                case M2Share.sCHECKACCOUNTLIST:
                    nCMDCode = M2Share.nCHECKACCOUNTLIST;
                    goto L001;
                case M2Share.sCHECKIPLIST:
                    nCMDCode = M2Share.nCHECKIPLIST;
                    goto L001;
                case M2Share.sCHECKBBCOUNT:
                    nCMDCode = M2Share.nCHECKBBCOUNT;
                    goto L001;
            }

            if (sCmd == M2Share.sCHECKCREDITPOINT)
            {
                nCMDCode = M2Share.nCHECKCREDITPOINT;
                goto L001;
            }
            if (sCmd == M2Share.sCHECKUSERDATE)
            {
                nCMDCode = M2Share.nCHECKUSERDATE;
                goto L001;
            }
            if (sCmd == M2Share.sSC_CHECKPUTITEMTYPE)
            {
                nCMDCode = M2Share.nSC_CHECKDLGITEMTYPE;
                goto L001;
            }
            if (sCmd == "CHECKRANGEMONCOUNTEX")
            {
                nCMDCode = M2Share.nSC_CHECKRANGEMONCOUNT;
                goto L001;
            }
            if (sCmd == M2Share.sSC_CHECKHUMINRANGE)
            {
                nCMDCode = M2Share.nSC_CHECKINMAPRANGE;
                goto L001;
            }
            if (sCmd == M2Share.sSC_CHECKOFFLINE)
            {
                nCMDCode = M2Share.nSC_ISOFFLINEMODE;
                goto L001;
            }
            if (sCmd == "CHECKGAMEDIAMOND")
            {
                nCMDCode = M2Share.nSC_CHECKGAMEGOLD;
                goto L001;
            }
            if (sCmd == "CHECKGAMEGIRD" || sCmd == "CHECKGAMEGOLDEX")
            {
                nCMDCode = M2Share.nSC_CHECKGAMEPOINT;
                goto L001;
            }
            if (sCmd == M2Share.sSC_CHECKMAGIC || sCmd == M2Share.sSC_CHECKMAGICNAME)
            {
                nCMDCode = M2Share.nSC_CHECKMAGIC;
                goto L001;
            }
            if (sCmd == M2Share.sSC_CHECKGROUPMEMBERCOUNT)
            {
                nCMDCode = M2Share.nSC_CHECKGROUPCOUNT;
                goto L001;
            }
            if (sCmd == "CHECKITEMLIMIT")
            {
                nCMDCode = M2Share.nSC_CHECKITEMLIMIT;
                goto L001;
            }
            if (sCmd == "CHECKITEMLIMITCOUNT")
            {
                nCMDCode = M2Share.nSC_CHECKITEMLIMITCOUNT;
                goto L001;
            }
            if (sCmd == "GETDUELMAP")
            {
                nCMDCode = M2Share.nSC_GETDUELMAP;
                goto L001;
            }
            if (sCmd == "CHECKMAPDUELING")
            {
                nCMDCode = M2Share.nSC_CHECKMAPDUELING;
                goto L001;
            }
            if (sCmd == "CHECKHUMDUELING")
            {
                nCMDCode = M2Share.nSC_CHECKHUMDUELING;
                goto L001;
            }
            if (sCmd == M2Share.sSC_CHECKHAVEHERO || sCmd == M2Share.sSC_HAVEHERO || sCmd == M2Share.sSC_HAVHERO)
            {
                nCMDCode = M2Share.nSC_CHECKHEROGROUP;
                goto L001;
            }
            if (sCmd == M2Share.sDAYTIME)
            {
                nCMDCode = M2Share.nDAYTIME;
                goto L001;
            }
            if (sCmd == M2Share.sCHECKITEMW)
            {
                nCMDCode = M2Share.nCHECKITEMW;
                goto L001;
            }
            if (sCmd == M2Share.sSC_CHECKITEMWLOOKS)
            {
                nCMDCode = M2Share.nSC_CHECKITEMWLOOKS;
                goto L001;
            }
            if (sCmd == M2Share.sISTAKEITEM)
            {
                nCMDCode = M2Share.nISTAKEITEM;
                goto L001;
            }
            if (sCmd == M2Share.sCHECKDURA)
            {
                nCMDCode = M2Share.nCHECKDURA;
                goto L001;
            }
            if (sCmd == M2Share.sCHECKDURAEVA)
            {
                nCMDCode = M2Share.nCHECKDURAEVA;
                goto L001;
            }
            if (sCmd == M2Share.sDAYOFWEEK)
            {
                nCMDCode = M2Share.nDAYOFWEEK;
                goto L001;
            }
            if (sCmd == M2Share.sHOUR)
            {
                nCMDCode = M2Share.nHOUR;
                goto L001;
            }
            if (sCmd == M2Share.sMIN)
            {
                nCMDCode = M2Share.nMIN;
                goto L001;
            }
            if (sCmd == M2Share.sCHECKLUCKYPOINT)
            {
                nCMDCode = M2Share.nCHECKLUCKYPOINT;
                goto L001;
            }
            if (sCmd == M2Share.sSC_CHECKLUCKPOINT || sCmd == M2Share.sSC_CHECKLUCKPOINTY)
            {
                nCMDCode = M2Share.nSC_CHECKLUCKPOINT;
                goto L001;
            }
            if (sCmd == M2Share.sCHECKMONMAP)
            {
                nCMDCode = M2Share.nCHECKMONMAP;
                goto L001;
            }
            if (sCmd == M2Share.sCHECKMONAREA)
            {
                nCMDCode = M2Share.nCHECKMONAREA;
                goto L001;
            }
            if (sCmd == M2Share.sCHECKHUM)
            {
                nCMDCode = M2Share.nCHECKHUM;
                goto L001;
            }
            if (sCmd == M2Share.sEQUAL)
            {
                nCMDCode = M2Share.nEQUAL;
                goto L001;
            }
            if (sCmd == M2Share.sSC_ELARGE)
            {
                nCMDCode = M2Share.nSC_ELARGE;
                goto L001;
            }
            if (sCmd == M2Share.sLARGE)
            {
                nCMDCode = M2Share.nLARGE;
                goto L001;
            }
            if (sCmd == M2Share.sSC_ESMALL)
            {
                nCMDCode = M2Share.nSC_ESMALL;
                goto L001;
            }
            if (sCmd == M2Share.sSMALL)
            {
                nCMDCode = M2Share.nSMALL;
                goto L001;
            }
            if (sCmd == M2Share.sSC_CHECKPOSEDIR)
            {
                nCMDCode = M2Share.nSC_CHECKPOSEDIR;
                goto L001;
            }
            if (sCmd == M2Share.sSC_CHECKPOSELEVEL)
            {
                nCMDCode = M2Share.nSC_CHECKPOSELEVEL;
                goto L001;
            }
            if (sCmd == M2Share.sSC_CHECKPOSEGENDER)
            {
                nCMDCode = M2Share.nSC_CHECKPOSEGENDER;
                goto L001;
            }
            if (sCmd == M2Share.sSC_CHECKPOSEACTOR)
            {
                nCMDCode = M2Share.nSC_CHECKPOSEACTOR;
                goto L001;
            }
            if (sCmd == M2Share.sSC_CHECKLEVELEX)
            {
                nCMDCode = M2Share.nSC_CHECKLEVELEX;
                goto L001;
            }
            if (sCmd == M2Share.sSC_CHECKBONUS)
            {
                nCMDCode = M2Share.nSC_CHECKBONUSPOINT;
                goto L001;
            }
            if (sCmd == M2Share.sSC_CHECKBONUSPOINT)
            {
                nCMDCode = M2Share.nSC_CHECKBONUSPOINT;
                goto L001;
            }
            if (sCmd == M2Share.sSC_CHECKMARRIAGE)
            {
                nCMDCode = M2Share.nSC_CHECKMARRY;
                goto L001;
            }
            if (sCmd == M2Share.sSC_CHECKMARRY)
            {
                nCMDCode = M2Share.nSC_CHECKMARRY;
                goto L001;
            }
            if (sCmd == M2Share.sSC_CHECKDEARONLINE)
            {
                nCMDCode = M2Share.nSC_CHECKDEARONLINE;
                goto L001;
            }
            if (sCmd == M2Share.sSC_CHECKDEARONMAP)
            {
                nCMDCode = M2Share.nSC_CHECKDEARONMAP;
                goto L001;
            }
            if (sCmd == M2Share.sSC_CHECKMARRIAGERING)
            {
                nCMDCode = M2Share.nSC_CHECKMARRIAGERING;
                goto L001;
            }
            if (sCmd == M2Share.sSC_CHECKPOSEMARRY)
            {
                nCMDCode = M2Share.nSC_CHECKPOSEMARRY;
                goto L001;
            }
            if (sCmd == M2Share.sSC_CHECKMARRYCOUNT)
            {
                nCMDCode = M2Share.nSC_CHECKMARRYCOUNT;
                goto L001;
            }
            if (sCmd == M2Share.sSC_CHECKMASTER)
            {
                nCMDCode = M2Share.nSC_CHECKMASTER;
                goto L001;
            }
            if (sCmd == M2Share.sSC_HAVEMASTER)
            {
                nCMDCode = M2Share.nSC_HAVEMASTER;
                goto L001;
            }
            if (sCmd == M2Share.sSC_CHECKPOSEMASTER)
            {
                nCMDCode = M2Share.nSC_CHECKPOSEMASTER;
                goto L001;
            }
            if (sCmd == M2Share.sSC_CHECKPOSEISPRENTICE)
            {
                nCMDCode = M2Share.nSC_CHECKPOSEISPRENTICE;
                goto L001;
            }
            if (sCmd == M2Share.sSC_POSEHAVEMASTER)
            {
                nCMDCode = M2Share.nSC_POSEHAVEMASTER;
                goto L001;
            }
            if (sCmd == M2Share.sSC_CHECKISMASTER)
            {
                nCMDCode = M2Share.nSC_CHECKISMASTER;
                goto L001;
            }
            if (sCmd == M2Share.sSC_CHECKISPRENTICE)
            {
                nCMDCode = M2Share.nSC_CHECKISPRENTICE;
                goto L001;
            }
            if (sCmd == M2Share.sSC_CHECKMASTERONLINE)
            {
                nCMDCode = M2Share.nSC_CHECKMASTERONLINE;
                goto L001;
            }
            if (sCmd == M2Share.sSC_CHECKMASTERONMAP)
            {
                nCMDCode = M2Share.nSC_CHECKMASTERONMAP;
                goto L001;
            }
            if (sCmd == M2Share.sSC_CHECKOPENLASTSKILL)
            {
                nCMDCode = M2Share.nSC_CHECKOPENLASTSKILL;
                goto L001;
            }
            if (sCmd == M2Share.sSC_CHECKREADSKILLNG)
            {
                nCMDCode = M2Share.nSC_CHECKREADSKILLNG;
                goto L001;
            }
            if (sCmd == M2Share.sSC_CHECKNUMOFKICK)
            {
                nCMDCode = M2Share.nSC_CHECKNUMOFKICK;
                goto L001;
            }
            if (sCmd == M2Share.sSC_CHECKPOSEISMASTER)
            {
                nCMDCode = M2Share.nSC_CHECKPOSEISMASTER;
                goto L001;
            }
            if (sCmd == M2Share.sSC_CHECKNAMEIPLIST)
            {
                nCMDCode = M2Share.nSC_CHECKNAMEIPLIST;
                goto L001;
            }
            if (sCmd == M2Share.sSC_CHECKACCOUNTIPLIST)
            {
                nCMDCode = M2Share.nSC_CHECKACCOUNTIPLIST;
                goto L001;
            }
            if (sCmd == M2Share.sSC_CHECKSLAVECOUNT)
            {
                nCMDCode = M2Share.nSC_CHECKSLAVECOUNT;
                goto L001;
            }
            if (sCmd == M2Share.sSC_CHECKPOS)
            {
                nCMDCode = M2Share.nSC_CHECKPOS;
                goto L001;
            }
            if (sCmd == M2Share.sSC_CHECKMAP)
            {
                nCMDCode = M2Share.nSC_CHECKMAP;
                goto L001;
            }
            if (sCmd == M2Share.sSC_CHECKMAPNAME)
            {
                nCMDCode = M2Share.nSC_CHECKMAPNAME;
                goto L001;
            }
            if (sCmd == M2Share.sSC_CHECKDEATH)
            {
                nCMDCode = M2Share.nSC_CHECKDEATH;
                goto L001;
            }
            if (sCmd == M2Share.sSC_CHECKINCURRRECT)
            {
                nCMDCode = M2Share.nSC_CHECKINCURRRECT;
                goto L001;
            }
            if (sCmd == M2Share.sSC_INCASTLEWARAREA || sCmd == M2Share.sSC_CHECKCASTLEWARAREA || sCmd == M2Share.sSC_CHECKINWARAREA)
            {
                nCMDCode = M2Share.nSC_INCASTLEWARAREA;
                goto L001;
            }
            if (sCmd == M2Share.sSC_CHECKRECALL)
            {
                nCMDCode = M2Share.nSC_CHECKRECALL;
                goto L001;
            }
            if (sCmd == M2Share.sSC_ISUNDERWAR || sCmd == M2Share.sSC_CHECKUNDERWAR)
            {
                nCMDCode = M2Share.nSC_ISUNDERWAR;
                goto L001;
            }
            if (sCmd == M2Share.sSC_CHECKGUILDMEMBERMAXLIMIT || sCmd == M2Share.sSC_CHECKGUILDMEMBERMAXLIMITCOUNT)
            {
                nCMDCode = M2Share.nSC_CHECKGUILDMEMBERMAXLIMIT;
                goto L001;
            }
            if (sCmd == M2Share.sSC_CHECKGUILDMEMBERCOUNT)
            {
                nCMDCode = M2Share.nSC_CHECKGUILDMEMBERCOUNT;
                goto L001;
            }
            if (sCmd == M2Share.sSC_GETGUILDMEMBERCOUNT)
            {
                nCMDCode = M2Share.nSC_GETGUILDMEMBERCOUNT;
                goto L001;
            }
            if (sCmd == M2Share.sSC_CHECKMAPMOVE)
            {
                nCMDCode = M2Share.nSC_CHECKMAPMOVE;
                goto L001;
            }
            if (sCmd == M2Share.sSC_CHECKCURRTARGETRACE)
            {
                nCMDCode = M2Share.nSC_CHECKCURRTARGETRACE;
                goto L001;
            }
            if (sCmd == M2Share.sSC_CHECKHITMONNAME)
            {
                nCMDCode = M2Share.nSC_CHECKHITMONNAME;
                goto L001;
            }
            if (sCmd == M2Share.sSC_CHECKPKPOINTEX)
            {
                nCMDCode = M2Share.nSC_CHECKPKPOINTEX;
                goto L001;
            }
            if (sCmd == M2Share.sSC_CHECKSKILL)
            {
                nCMDCode = M2Share.nSC_CHECKSKILL;
                goto L001;
            }
            if (sCmd == M2Share.sSC_CHECKTRANPOINT)
            {
                nCMDCode = M2Share.nSC_CHECKTRANPOINT;
                goto L001;
            }
            if (sCmd == M2Share.sSC_INDEXOF)
            {
                nCMDCode = M2Share.nSC_INDEXOF;
                goto L001;
            }
            if (sCmd == M2Share.sSC_REVIVESLAVE)
            {
                nCMDCode = M2Share.nSC_REVIVESLAVE;
                goto L001;
            }
            if (sCmd == M2Share.sSC_CHKMAGICLEVEL || sCmd == M2Share.sSC_CHECKMAGICLVL)
            {
                nCMDCode = M2Share.nSC_CHECKMAGICLVL;
                goto L001;
            }
            if (sCmd == M2Share.sSC_CHECKMONRECALL)
            {
                nCMDCode = M2Share.nSC_CHECKMONRECALL;
                goto L001;
            }
            if (sCmd == M2Share.sSC_CHECKHORSE)
            {
                nCMDCode = M2Share.nSC_CHECKHORSE;
                goto L001;
            }
            if (sCmd == M2Share.sSC_CHECKRIDING || sCmd == M2Share.sSC_CHECKONHORSE)
            {
                nCMDCode = M2Share.nSC_CHECKRIDING;
                goto L001;
            }
            if (sCmd == M2Share.sSC_CHECKGROUPCLASS)
            {
                nCMDCode = M2Share.nSC_CHECKGROUPCLASS;
                goto L001;
            }
            if (sCmd == M2Share.sSC_ISGROUPMASTER || sCmd == M2Share.sSC_CHECKGROUPLEADER)
            {
                nCMDCode = M2Share.nSC_ISGROUPMASTER;
                goto L001;
            }
            if (sCmd == M2Share.sSC_ISHIGH)
            {
                nCMDCode = M2Share.nSC_ISHIGH;
                goto L001;
            }
            if (sCmd == M2Share.sSC_CHECKONLINE)
            {
                nCMDCode = M2Share.nSC_CHECKONLINE;
                goto L001;
            }
            if (sCmd == M2Share.sSC_CHECKONLINEPLAYCOUNT)
            {
                nCMDCode = M2Share.nSC_CHECKONLINEPLAYCOUNT;
                goto L001;
            }
            if (sCmd == M2Share.sSC_COMPARETEXT)
            {
                nCMDCode = M2Share.nSC_COMPARETEXT;
                goto L001;
            }
            if (sCmd == M2Share.sSC_CHECKCONTAINSTEXT)
            {
                nCMDCode = M2Share.nSC_CHECKCONTAINSTEXT;
                goto L001;
            }
            if (sCmd == M2Share.sSC_CHECKCONTAINSTEXTLIST)
            {
                nCMDCode = M2Share.nSC_CHECKCONTAINSTEXTLIST;
                goto L001;
            }
            if (sCmd == M2Share.sSC_CHECKCONTAINSTEXTLISTEX)
            {
                nCMDCode = M2Share.nSC_CHECKCONTAINSTEXTLISTEX;
                goto L001;
            }
            if (sCmd == M2Share.sSC_CHECKTEXTLIST)
            {
                nCMDCode = M2Share.nSC_CHECKTEXTLIST;
                goto L001;
            }
            if (sCmd == M2Share.sSC_GETSTRINGPOSEX)
            {
                nCMDCode = M2Share.nSC_GETSTRINGPOSEX;
                goto L001;
            }
            if (sCmd == M2Share.sSC_CACHEGETSTRINGPOSEX)
            {
                nCMDCode = M2Share.nSC_CACHEGETSTRINGPOSEX;
                goto L001;
            }
            if (sCmd == M2Share.sSC_CHECKTEXTLENGTH || sCmd == M2Share.sSC_CHECKSTRINGLENGTH)
            {
                nCMDCode = M2Share.nSC_CHECKTEXTLENGTH;
                goto L001;
            }
            if (sCmd == M2Share.sSC_CHECKDLGITEMTYPE)
            {
                nCMDCode = M2Share.nSC_CHECKDLGITEMTYPE;
                goto L001;
            }
            if (sCmd == M2Share.sSC_CHECKITEMSTATE)
            {
                nCMDCode = M2Share.nSC_CHECKITEMSTATE;
                goto L001;
            }
            if (sCmd == M2Share.sSC_CHECKCANUSEITEM)
            {
                nCMDCode = M2Share.nSC_CHECKCANUSEITEM;
                goto L001;
            }
            if (sCmd == M2Share.sSC_CHECKITEMBIND)
            {
                nCMDCode = M2Share.nSC_CHECKITEMBIND;
                goto L001;
            }
            if (sCmd == M2Share.sSC_CHECKUSEITEMBIND)
            {
                nCMDCode = M2Share.nSC_CHECKUSEITEMBIND;
                goto L001;
            }
            if (sCmd == M2Share.sSC_CHECKITEMUPGRADECOUNT || sCmd == M2Share.sSC_CHECKITEMTRAININGCOUNT || sCmd == M2Share.sSC_CHECKUPGRADECOUNT || sCmd == M2Share.sSC_CHECKUPGRADEITEMS)
            {
                nCMDCode = M2Share.nSC_CHECKUSEITEMSTARSLEVEL;
                goto L001;
            }
            if (sCmd == M2Share.sSC_CHECKUSEITEMSTARSLEVEL)
            {
                nCMDCode = M2Share.nSC_CHECKUSEITEMSTARSLEVEL;
                goto L001;
            }
            if (sCmd == M2Share.sSC_CHECKITEMNEWADDVALUE)
            {
                nCMDCode = M2Share.nSC_CHECKITEMNEWADDVALUE;
                goto L001;
            }
            if (sCmd == M2Share.sSC_CHECKITEMNEWADDVALUECOUNT)
            {
                nCMDCode = M2Share.nSC_CHECKITEMNEWADDVALUECOUNT;
                goto L001;
            }
            if (sCmd == M2Share.sSC_CHECKBAGITEMSTARSLEVEL)
            {
                nCMDCode = M2Share.nSC_CHECKBAGITEMSTARSLEVEL;
                goto L001;
            }
            if (sCmd == M2Share.sSC_CHECKBAGITEMINLIST)
            {
                nCMDCode = M2Share.nSC_CHECKBAGITEMINLIST;
                goto L001;
            }
            if (sCmd == M2Share.sSC_CHECKIPUTTEM)
            {
                nCMDCode = M2Share.nSC_CHECKIPUTTEM;
                goto L001;
            }
            if (sCmd == M2Share.sSC_CHECKMEMORYITEM)
            {
                nCMDCode = M2Share.nSC_CHECKMEMORYITEM;
                goto L001;
            }
            if (sCmd == M2Share.sSC_CHECKITEMADDVALUEEX)
            {
                nCMDCode = M2Share.nSC_CHECKITEMADDVALUEEX;
                goto L001;
            }
            if (sCmd == M2Share.sSC_CHECKMINE)
            {
                nCMDCode = M2Share.nSC_CHECKMINE;
                goto L001;
            }
            if (sCmd == M2Share.sSC_TAKEMINE)
            {
                nCMDCode = M2Share.nSC_TAKEMINE;
                goto L001;
            }
            if (sCmd == M2Share.sSC_CHECKFOUNDRYITEM)
            {
                nCMDCode = M2Share.nSC_CHECKFOUNDRYITEM;
                goto L001;
            }
            if (sCmd == M2Share.sSC_CHECKITEMNAMECOLOR)
            {
                nCMDCode = M2Share.nSC_CHECKITEMNAMECOLOR;
                goto L001;
            }
            if (sCmd == M2Share.sSC_CHECKITEMDURA)
            {
                nCMDCode = M2Share.nSC_CHECKITEMDURA;
                goto L001;
            }
            if (sCmd == M2Share.sSC_CHECKTAKEONITEM)
            {
                nCMDCode = M2Share.nSC_CHECKTAKEONITEM;
                goto L001;
            }
            if (sCmd == M2Share.sSC_CHECKTAKEOFFITEM)
            {
                nCMDCode = M2Share.nSC_CHECKTAKEOFFITEM;
                goto L001;
            }
            if (sCmd == M2Share.sSC_CHECKDLGITEMADDVALUE)
            {
                nCMDCode = M2Share.nSC_CHECKDLGITEMADDVALUE;
                goto L001;
            }
            if (sCmd == M2Share.sSC_CHECKDLGITEMNAME)
            {
                nCMDCode = M2Share.nSC_CHECKDLGITEMNAME;
                goto L001;
            }
            if (sCmd == M2Share.sSC_ISDUPMODE)
            {
                nCMDCode = M2Share.nSC_ISDUPMODE;
                goto L001;
            }
            if (sCmd == M2Share.sSC_MAPHUMISSAMEGUILD)
            {
                nCMDCode = M2Share.nSC_MAPHUMISSAMEGUILD;
                goto L001;
            }
            if (sCmd == M2Share.sSC_ISSAMEGUILDONMAP)
            {
                nCMDCode = M2Share.nSC_ISSAMEGUILDONMAP;
                goto L001;
            }
            if (sCmd == M2Share.sSC_MONTHOFYEAR)
            {
                nCMDCode = M2Share.nSC_MONTHOFYEAR;
                goto L001;
            }
            if (sCmd == M2Share.sSC_DAYOFMONTH)
            {
                nCMDCode = M2Share.nSC_DAYOFMONTH;
                goto L001;
            }
            if (sCmd == M2Share.sSC_ISDUMMY)
            {
                nCMDCode = M2Share.nSC_ISDUMMY;
                goto L001;
            }
            if (sCmd == M2Share.sSC_ISAI)
            {
                nCMDCode = M2Share.nSC_ISAI;
                goto L001;
            }
            if (sCmd == M2Share.sSC_ISOFFLINEMODE)
            {
                nCMDCode = M2Share.nSC_ISOFFLINEMODE;
                goto L001;
            }
            if (sCmd == M2Share.sSC_CHECKATTACKMODE)
            {
                nCMDCode = M2Share.nSC_CHECKATTACKMODE;
                goto L001;
            }
            if (sCmd == M2Share.sCheckDiemon)
            {
                nCMDCode = M2Share.nCheckDiemon;
                goto L001;
            }
            if (sCmd == M2Share.scheckkillplaymon)
            {
                nCMDCode = M2Share.ncheckkillplaymon;
                goto L001;
            }
            if (sCmd == M2Share.sSC_CHECKRANDOMNO)
            {
                nCMDCode = M2Share.nSC_CHECKRANDOMNO;
                goto L001;
            }
            if (sCmd == M2Share.sSC_CANVERIFYCODE)
            {
                nCMDCode = M2Share.nSC_CANVERIFYCODE;
                goto L001;
            }
            if (sCmd == M2Share.sSC_CHECKVERIFYCODE)
            {
                nCMDCode = M2Share.nSC_CHECKVERIFYCODE;
                goto L001;
            }
            if (sCmd == M2Share.sSC_CHECKISONMAP || sCmd == M2Share.sSC_ISONMAP)
            {
                nCMDCode = M2Share.nSC_CHECKISONMAP;
                goto L001;
            }
            if (sCmd == M2Share.sSC_CHECKSIGNMAP)
            {
                nCMDCode = M2Share.nSC_CHECKSIGNMAP;
                goto L001;
            }
            if (sCmd == M2Share.sSC_CHECKMASKED)
            {
                nCMDCode = M2Share.nSC_CHECKMASKED;
                goto L001;
            }
            if (sCmd == M2Share.sSC_ISSPACELOCK)
            {
                nCMDCode = M2Share.nSC_ISLOCKSTORAGE;
                goto L001;
            }
            if (sCmd == M2Share.sSC_CHECKKILLSLAVENAME)
            {
                nCMDCode = M2Share.nSC_CHECKKILLSLAVENAME;
                goto L001;
            }
            if (sCmd == M2Share.sSC_CHECKSTATIONTIME)
            {
                nCMDCode = M2Share.nSC_CHECKSTATIONTIME;
                goto L001;
            }
            if (sCmd == M2Share.sSC_CHECKRANGEROUPCOUNT)
            {
                nCMDCode = M2Share.nSC_CHECKRANGEROUPCOUNT;
                goto L001;
            }
            if (sCmd == M2Share.sSC_CHECKSLAVERANGE)
            {
                nCMDCode = M2Share.nSC_CHECKSLAVERANGE;
                goto L001;
            }
            // 检测是否安全区
            if (sCmd == M2Share.sSC_CHECKINSAFEZONE || sCmd == M2Share.sSC_INSAFEZONE)
            {
                nCMDCode = M2Share.nSC_CHECKINSAFEZONE;
                goto L001;
            }
            if (sCmd == M2Share.sSC_KILLBYHUM)
            {
                nCMDCode = M2Share.nSC_KILLBYHUM;
                goto L001;
            }
            if (sCmd == M2Share.sSC_CHECKKILLBYHUM)
            {
                nCMDCode = M2Share.nSC_CHECKKILLBYHUM;
                goto L001;
            }
            if (sCmd == M2Share.sSC_KILLBYMON)
            {
                nCMDCode = M2Share.nSC_KILLBYMON;
                goto L001;
            }
            // 增加挂机
            if (sCmd == M2Share.sSC_OffLine)
            {
                nCMDCode = M2Share.nSC_OffLine;
                goto L001;
            }
            // 增加脚本特修所有装备命令
            if (sCmd == M2Share.sSC_REPAIRALL)
            {
                nCMDCode = M2Share.nSC_REPAIRALL;
                goto L001;
            }
            // 刷新包裹物品命令
            if (sCmd == M2Share.sSC_QUERYBAGITEMS || sCmd == M2Share.sSC_REFRESHBAG)
            {
                nCMDCode = M2Share.nSC_QUERYBAGITEMS;
                goto L001;
            }
            if (sCmd == M2Share.sSC_SETRANDOMNO)
            {
                nCMDCode = M2Share.nSC_SETRANDOMNO;
                goto L001;
            }
            if (sCmd == M2Share.sSC_DELAYGOTO || sCmd == "DELAYCALL")
            {
                nCMDCode = M2Share.nSC_DELAYGOTO;
                goto L001;
            }
            if (sCmd == M2Share.sSCHECKDEATHPLAYMON)
            {
                nCMDCode = M2Share.nSCHECKDEATHPLAYMON;
                goto L001;
            }
            if (sCmd == M2Share.sSCHECKKILLMOBNAME)
            {
                nCMDCode = M2Share.nSCHECKKILLMOBNAME;
                goto L001;
            }
        // ------------------------------
        L001:
            if (nCMDCode > 0)
            {
                QuestConditionInfo.nCmdCode = nCMDCode;
                QuestConditionInfo.CommandName = sCmd;
                if (sParam1 != "" && sParam1[0] == '\"')
                {
                    HUtil32.ArrestStringEx(sParam1, '\"', '\"', ref sParam1);
                }
                if (sParam2 != "" && sParam2[0] == '\"')
                {
                    HUtil32.ArrestStringEx(sParam2, '\"', '\"', ref sParam2);
                }
                if (sParam3 != "" && sParam3[0] == '\"')
                {
                    HUtil32.ArrestStringEx(sParam3, '\"', '\"', ref sParam3);
                }
                if (sParam4 != "" && sParam4[0] == '\"')
                {
                    HUtil32.ArrestStringEx(sParam4, '\"', '\"', ref sParam4);
                }
                if (sParam5 != "" && sParam5[0] == '\"')
                {
                    HUtil32.ArrestStringEx(sParam5, '\"', '\"', ref sParam5);
                }
                if (sParam6 != "" && sParam6[0] == '\"')
                {
                    HUtil32.ArrestStringEx(sParam6, '\"', '\"', ref sParam6);
                }
                if (sParam7 != "" && sParam7[0] == '\"')
                {
                    HUtil32.ArrestStringEx(sParam7, '\"', '\"', ref sParam7);
                }
                if (sParam8 != "" && sParam8[0] == '\"')
                {
                    HUtil32.ArrestStringEx(sParam8, '\"', '\"', ref sParam8);
                }
                QuestConditionInfo.sParam1 = sParam1;
                QuestConditionInfo.sParam2 = sParam2;
                QuestConditionInfo.sParam3 = sParam3;
                QuestConditionInfo.sParam4 = sParam4;
                QuestConditionInfo.sParam5 = sParam5;
                QuestConditionInfo.sParam6 = sParam6;
                QuestConditionInfo.sParam7 = sParam7;
                QuestConditionInfo.sParam8 = sParam8;
                if (HUtil32.IsStringNumber(sParam1))
                {
                    QuestConditionInfo.nParam1 = HUtil32.Str_ToInt(sParam1, 0);
                }
                if (HUtil32.IsStringNumber(sParam2))
                {
                    QuestConditionInfo.nParam2 = HUtil32.Str_ToInt(sParam2, 0);
                }
                if (HUtil32.IsStringNumber(sParam3))
                {
                    QuestConditionInfo.nParam3 = HUtil32.Str_ToInt(sParam3, 0);
                }
                if (HUtil32.IsStringNumber(sParam4))
                {
                    QuestConditionInfo.nParam4 = HUtil32.Str_ToInt(sParam4, 0);
                }
                if (HUtil32.IsStringNumber(sParam5))
                {
                    QuestConditionInfo.nParam5 = HUtil32.Str_ToInt(sParam5, 0);
                }
                if (HUtil32.IsStringNumber(sParam6))
                {
                    QuestConditionInfo.nParam6 = HUtil32.Str_ToInt(sParam6, 0);
                }
                if (HUtil32.IsStringNumber(sParam7))
                {
                    QuestConditionInfo.nParam7 = HUtil32.Str_ToInt(sParam7, 0);
                }
                if (HUtil32.IsStringNumber(sParam8))
                {
                    QuestConditionInfo.nParam8 = HUtil32.Str_ToInt(sParam8, 0);
                }
                ScriptVariableAccess.Prepare(QuestConditionInfo);
                result = true;
            }
            if (!result)
            {
                RecordTxtParserFailure(
                    TxtEngineCommandKind.Condition,
                    rawCommand,
                    sCmd,
                    QuestConditionInfo.sOpName,
                    sParam1,
                    sParam2,
                    sParam3,
                    sParam4,
                    sParam5,
                    sParam6,
                    sParam7,
                    sParam8);
            }
            return result;
        }

        private static bool IsQuestFlagListParameter(string value)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                return false;
            }

            var segments = value.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            if (segments.Length == 0)
            {
                return false;
            }

            foreach (var segment in segments)
            {
                if (segment.Contains("<$", StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                var rangeParts = segment.Split('-', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
                if (rangeParts.Length == 1)
                {
                    if (!HUtil32.IsStringNumber(rangeParts[0]))
                    {
                        return false;
                    }

                    continue;
                }

                if (rangeParts.Length != 2
                    || !HUtil32.IsStringNumber(rangeParts[0])
                    || !HUtil32.IsStringNumber(rangeParts[1]))
                {
                    return false;
                }
            }

            return true;
        }

        private static bool IsNumberOrVariableParameter(string value)
        {
            return !string.IsNullOrWhiteSpace(value)
                && (HUtil32.IsStringNumber(value)
                    || value.Contains("<$", StringComparison.OrdinalIgnoreCase));
        }

        private bool LoadScriptFile_QuestAction(string sText, TQuestActionInfo QuestActionInfo)
        {
            sText = NormalizeTxtScriptLine(sText);
            var rawActionText = sText;
            var sCmd = string.Empty;
            var sParam1 = string.Empty;
            var sParam2 = string.Empty;
            var sParam3 = string.Empty;
            var sParam4 = string.Empty;
            var sParam5 = string.Empty;
            var sParam6 = string.Empty;
            var sParam7 = string.Empty;
            var sParam8 = string.Empty;
            var sParam9 = string.Empty;
            int nCMDCode;
            var result = false;
            sText = HUtil32.GetValidStrCap(sText, ref sCmd, new[] { " ", "\t" });
            sText = HUtil32.GetValidStrCap(sText, ref sParam1, new[] { " ", "\t" });
            sText = HUtil32.GetValidStrCap(sText, ref sParam2, new[] { " ", "\t" });
            sText = HUtil32.GetValidStrCap(sText, ref sParam3, new[] { " ", "\t" });
            sText = HUtil32.GetValidStrCap(sText, ref sParam4, new[] { " ", "\t" });
            sText = HUtil32.GetValidStrCap(sText, ref sParam5, new[] { " ", "\t" });
            sText = HUtil32.GetValidStrCap(sText, ref sParam6, new[] { " ", "\t" });
            sText = HUtil32.GetValidStrCap(sText, ref sParam7, new[] { " ", "\t" });
            sText = HUtil32.GetValidStrCap(sText, ref sParam8, new[] { " ", "\t" });
            sText = HUtil32.GetValidStrCap(sText, ref sParam9, new[] { " ", "\t" });
            var rawCommand = sCmd;
            var rawParameterText = string.Empty;
            var firstSeparatorIndex = rawActionText.IndexOfAny(new[] { ' ', '\t' });
            if (firstSeparatorIndex >= 0)
            {
                rawParameterText = rawActionText.Substring(firstSeparatorIndex + 1).TrimStart(' ', '\t');
            }

            if (TryNormalizeTxtCommandToken(ref sCmd, TxtEngineCommandKind.Execution, out var sOpName, out var sOpHName))
            {
                QuestActionInfo.sOpName = sOpName;
                QuestActionInfo.sOpHName = sOpHName;
            }
            if (TryExtractNoSwitchAttackModeInlineParameter(ref sCmd, ref sParam1, ref rawParameterText))
            {
                QuestActionInfo.sOpName = string.Empty;
                QuestActionInfo.sOpHName = string.Empty;
            }
            sCmd = sCmd.ToUpper();
            nCMDCode = 0;
            switch (sCmd)
            {
                case M2Share.sSET:
                    {
                        nCMDCode = M2Share.nSET;
                        HUtil32.ArrestStringEx(sParam1, '[', ']', ref sParam1);
                        if (!IsQuestFlagListParameter(sParam1))
                        {
                            nCMDCode = 0;
                        }
                        if (!IsNumberOrVariableParameter(sParam2))
                        {
                            nCMDCode = 0;
                        }
                        break;
                    }
                case M2Share.sRESET:
                    {
                        nCMDCode = M2Share.nRESET;
                        HUtil32.ArrestStringEx(sParam1, '[', ']', ref sParam1);
                        if (!IsNumberOrVariableParameter(sParam1))
                        {
                            nCMDCode = 0;
                        }
                        if (!IsNumberOrVariableParameter(sParam2))
                        {
                            nCMDCode = 0;
                        }
                        break;
                    }
                case M2Share.sSETOPEN:
                    {
                        nCMDCode = M2Share.nSETOPEN;
                        HUtil32.ArrestStringEx(sParam1, '[', ']', ref sParam1);
                        if (!HUtil32.IsStringNumber(sParam1))
                        {
                            nCMDCode = 0;
                        }
                        if (!HUtil32.IsStringNumber(sParam2))
                        {
                            nCMDCode = 0;
                        }
                        break;
                    }
                case M2Share.sSETUNIT:
                    {
                        nCMDCode = M2Share.nSETUNIT;
                        HUtil32.ArrestStringEx(sParam1, '[', ']', ref sParam1);
                        if (!HUtil32.IsStringNumber(sParam1))
                        {
                            nCMDCode = 0;
                        }
                        if (!HUtil32.IsStringNumber(sParam2))
                        {
                            nCMDCode = 0;
                        }
                        break;
                    }
                case M2Share.sRESETUNIT:
                    {
                        nCMDCode = M2Share.nRESETUNIT;
                        HUtil32.ArrestStringEx(sParam1, '[', ']', ref sParam1);
                        if (!HUtil32.IsStringNumber(sParam1))
                        {
                            nCMDCode = 0;
                        }
                        if (!HUtil32.IsStringNumber(sParam2))
                        {
                            nCMDCode = 0;
                        }

                        break;
                    }
                case M2Share.sTAKE:
                    nCMDCode = M2Share.nTAKE;
                    goto L001;
                case M2Share.sSC_GIVE:
                case M2Share.sSC_GIVEEX:
                    nCMDCode = M2Share.nSC_GIVE;
                    goto L001;
                case M2Share.sSC_GIVEONGROUND:
                    nCMDCode = M2Share.nSC_GIVEONGROUND;
                    goto L001;
                case M2Share.sSC_SETITEMSTATE:
                    nCMDCode = M2Share.nSC_SETITEMSTATE;
                    goto L001;
                case M2Share.sSC_GIVESTATEITEM:
                    nCMDCode = M2Share.nSC_GIVESTATEITEM;
                    goto L001;
                case M2Share.sCLOSE:
                    nCMDCode = M2Share.nCLOSE;
                    goto L001;
                case M2Share.sBREAK:
                case M2Share.sSC_RETURN:
                    nCMDCode = M2Share.nBREAK;
                    goto L001;
                case M2Share.sGOTO:
                    nCMDCode = M2Share.nGOTO;
                    goto L001;
                case M2Share.sSC_WHILE:
                    nCMDCode = M2Share.nSC_WHILE;
                    goto L001;
                case M2Share.sSC_ENDWHILE:
                    nCMDCode = M2Share.nSC_ENDWHILE;
                    goto L001;
                case M2Share.sSC_LOOPGOTO:
                    nCMDCode = M2Share.nSC_LOOPGOTO;
                    goto L001;
                case M2Share.sSC_ENDLOOP:
                    nCMDCode = M2Share.nSC_ENDLOOP;
                    goto L001;
                case M2Share.sADDNAMELIST:
                    nCMDCode = M2Share.nADDNAMELIST;
                    goto L001;
                case M2Share.sSC_ADDCACHENAMELIST:
                    nCMDCode = M2Share.nSC_ADDCACHENAMELIST;
                    goto L001;
                case M2Share.sSC_ADDMAXWEIGHT:
                    nCMDCode = M2Share.nSC_ADDMAXWEIGHT;
                    goto L001;
                case M2Share.sSC_ADDHUMNEWVALUE:
                    nCMDCode = M2Share.nSC_ADDHUMNEWVALUE;
                    goto L001;
                case M2Share.sSC_CLEARHUMGROUPITEMRATES:
                    nCMDCode = M2Share.nSC_CLEARHUMGROUPITEMRATES;
                    goto L001;
                case M2Share.sSC_GETHUMGROUPITEMRATE:
                    nCMDCode = M2Share.nSC_GETHUMGROUPITEMRATE;
                    goto L001;
                case M2Share.sSC_GETHUMVAR:
                    nCMDCode = M2Share.nSC_GETHUMVAR;
                    goto L001;
                case M2Share.sSC_SETHUMVAR:
                    nCMDCode = M2Share.nSC_SETHUMVAR;
                    goto L001;
                case M2Share.sSC_GETINSURANCECOUNTXX:
                    nCMDCode = M2Share.nSC_GETINSURANCECOUNTXX;
                    goto L001;
                case M2Share.sSC_SETINSURANCECOUNTXX:
                    nCMDCode = M2Share.nSC_SETINSURANCECOUNTXX;
                    goto L001;
                case M2Share.sSC_GETITEMADDBYTE:
                    nCMDCode = M2Share.nSC_GETITEMADDBYTE;
                    goto L001;
                case M2Share.sSC_GETITEMADDINT:
                    nCMDCode = M2Share.nSC_GETITEMADDINT;
                    goto L001;
                case M2Share.sSC_GETITEMADDTEXT:
                    nCMDCode = M2Share.nSC_GETITEMADDTEXT;
                    goto L001;
                case M2Share.sSC_SETITEMADDBYTE:
                    nCMDCode = M2Share.nSC_SETITEMADDBYTE;
                    goto L001;
                case M2Share.sSC_SETITEMADDINT:
                    nCMDCode = M2Share.nSC_SETITEMADDINT;
                    goto L001;
                case M2Share.sSC_SETITEMADDTEXT:
                    nCMDCode = M2Share.nSC_SETITEMADDTEXT;
                    goto L001;
                case M2Share.sSC_ITEMADDSTONE:
                    nCMDCode = M2Share.nSC_ITEMADDSTONE;
                    goto L001;
                case M2Share.sSC_ITEMDELSTONE:
                    nCMDCode = M2Share.nSC_ITEMDELSTONE;
                    goto L001;
                case M2Share.sSC_ITEMOFFSTONE:
                    nCMDCode = M2Share.nSC_ITEMOFFSTONE;
                    goto L001;
                case M2Share.sSC_SETITEMEFFECT:
                    nCMDCode = M2Share.nSC_SETITEMEFFECT;
                    goto L001;
                case M2Share.sSC_SETITEMWINDOWEFFECTINDEX:
                    nCMDCode = M2Share.nSC_SETITEMWINDOWEFFECTINDEX;
                    goto L001;
                case M2Share.sSC_TAKEBAGITEM:
                    nCMDCode = M2Share.nSC_TAKEBAGITEM;
                    goto L001;
                case M2Share.sSC_TAKEBAGITEMCOLOR:
                    nCMDCode = M2Share.nSC_TAKEBAGITEMCOLOR;
                    goto L001;
                case M2Share.sSC_TAKEBAGITEMEX:
                    nCMDCode = M2Share.nSC_TAKEBAGITEMEX;
                    goto L001;
                case M2Share.sSC_SETITEMLOOKS:
                    nCMDCode = M2Share.nSC_SETITEMLOOKS;
                    goto L001;
                case M2Share.sSC_SETITEMSHAPE:
                    nCMDCode = M2Share.nSC_SETITEMSHAPE;
                    goto L001;
                case M2Share.sSC_SETMINIMAPRANGE:
                    nCMDCode = M2Share.nSC_SETMINIMAPRANGE;
                    goto L001;
                case M2Share.sSC_SETNEXTDAMAGE:
                    nCMDCode = M2Share.nSC_SETNEXTDAMAGE;
                    goto L001;
                case M2Share.sSC_SETIGNORETARGETDEFENSE:
                    nCMDCode = M2Share.nSC_SETIGNORETARGETDEFENSE;
                    goto L001;
                case M2Share.sSC_SETSUCKDAMAGE:
                    nCMDCode = M2Share.nSC_SETSUCKDAMAGE;
                    goto L001;
                case M2Share.sSC_STRUCKDAMAGEABSORB:
                    nCMDCode = M2Share.nSC_STRUCKDAMAGEABSORB;
                    goto L001;
                case M2Share.sSC_SETSPACEMOTAEBO:
                    nCMDCode = M2Share.nSC_SETSPACEMOTAEBO;
                    goto L001;
                case M2Share.sSC_SETHEROSUCKDAMAGE:
                    nCMDCode = M2Share.nSC_SETHEROSUCKDAMAGE;
                    goto L001;
                case M2Share.sSC_SETREBORN:
                    nCMDCode = M2Share.nSC_SETREBORN;
                    goto L001;
                case M2Share.sSC_CLICKNPC:
                    nCMDCode = M2Share.nSC_CLICKNPC;
                    goto L001;
                case M2Share.sSC_CLICKNPCLOCAL:
                    nCMDCode = M2Share.nSC_CLICKNPCLOCAL;
                    goto L001;
                case M2Share.sSC_ADDTOLIST:
                    nCMDCode = M2Share.nSC_ADDTOLIST;
                    goto L001;
                case M2Share.sSC_GETLISTVARCOUNT:
                    nCMDCode = M2Share.nSC_GETLISTVARCOUNT;
                    goto L001;
                case M2Share.sSC_GETLISTVARINDEX:
                    nCMDCode = M2Share.nSC_GETLISTVARINDEX;
                    goto L001;
                case M2Share.sSC_GETDICTKEYCOUNT:
                    nCMDCode = M2Share.nSC_GETDICTKEYCOUNT;
                    goto L001;
                case M2Share.sSC_GETDICTMAXVALUE:
                    nCMDCode = M2Share.nSC_GETDICTMAXVALUE;
                    goto L001;
                case M2Share.sSC_GETDICTMINVALUE:
                    nCMDCode = M2Share.nSC_GETDICTMINVALUE;
                    goto L001;
                case M2Share.sSC_GETDICTITEMS:
                    nCMDCode = M2Share.nSC_GETDICTITEMS;
                    goto L001;
                case M2Share.sSC_FINDNPCPOINT:
                    nCMDCode = M2Share.nSC_FINDNPCPOINT;
                    goto L001;
                case M2Share.sSC_GETRANKLEVELBYNAME:
                    nCMDCode = M2Share.nSC_GETRANKLEVELBYNAME;
                    goto L001;
                case M2Share.sSC_GETRANKLEVELBYNO:
                    nCMDCode = M2Share.nSC_GETRANKLEVELBYNO;
                    goto L001;
                case M2Share.sSC_GETRANKNAMEBYNO:
                    nCMDCode = M2Share.nSC_GETRANKNAMEBYNO;
                    goto L001;
                case M2Share.sSC_GETRANKNOBYNAME:
                    nCMDCode = M2Share.nSC_GETRANKNOBYNAME;
                    goto L001;
                case M2Share.sSC_GETFENGHAOREMAININGTIME:
                    nCMDCode = M2Share.nSC_GETFENGHAOREMAININGTIME;
                    goto L001;
                case M2Share.sSC_GIVEFENGHAO:
                    nCMDCode = M2Share.nSC_GIVEFENGHAO;
                    goto L001;
                case M2Share.sSC_RECYCFENGHAO:
                    nCMDCode = M2Share.nSC_RECYCFENGHAO;
                    goto L001;
                case M2Share.sSC_EXTRACTLIST:
                    nCMDCode = M2Share.nSC_EXTRACTLIST;
                    goto L001;
                case M2Share.sSC_INSERTTOLIST:
                    nCMDCode = M2Share.nSC_INSERTTOLIST;
                    goto L001;
                case M2Share.sSC_REMOVELISTBYINDEX:
                    nCMDCode = M2Share.nSC_REMOVELISTBYINDEX;
                    goto L001;
                case M2Share.sSC_REMOVELISTBYCONTENT:
                    nCMDCode = M2Share.nSC_REMOVELISTBYCONTENT;
                    goto L001;
                case M2Share.sSC_REPLACELISTBYCONTENT:
                    nCMDCode = M2Share.nSC_REPLACELISTBYCONTENT;
                    goto L001;
                case M2Share.sSC_REPLACELISTBYINDEX:
                    nCMDCode = M2Share.nSC_REPLACELISTBYINDEX;
                    goto L001;
                case M2Share.sSC_REVERSELIST:
                    nCMDCode = M2Share.nSC_REVERSELIST;
                    goto L001;
                case M2Share.sSC_SORTLIST:
                    nCMDCode = M2Share.nSC_SORTLIST;
                    goto L001;
                case M2Share.sSC_GETLISTMAXVAR:
                    nCMDCode = M2Share.nSC_GETLISTMAXVAR;
                    goto L001;
                case M2Share.sSC_GETLISTMINVAR:
                    nCMDCode = M2Share.nSC_GETLISTMINVAR;
                    goto L001;
                case M2Share.sSC_BAGITEMTOSTORAGE:
                    nCMDCode = M2Share.nSC_BAGITEMTOSTORAGE;
                    goto L001;
                case M2Share.sSC_BAGITEMTOSTORAGEIDX:
                    nCMDCode = M2Share.nSC_BAGITEMTOSTORAGEIDX;
                    goto L001;
                case M2Share.sSC_BAGITEMTOSTORAGEMAKEINDEX:
                    nCMDCode = M2Share.nSC_BAGITEMTOSTORAGEMAKEINDEX;
                    goto L001;
                case M2Share.sSC_BAGITEMTOSTORAGEMAKEINDX:
                    nCMDCode = M2Share.nSC_BAGITEMTOSTORAGEMAKEINDX;
                    goto L001;
                case M2Share.sSC_CLEARSTORAGEITEM:
                    nCMDCode = M2Share.nSC_CLEARSTORAGEITEM;
                    goto L001;
                case M2Share.sSC_GETSTORAGEITEMCOUNT:
                    nCMDCode = M2Share.nSC_GETSTORAGEITEMCOUNT;
                    goto L001;
                case M2Share.sSC_GETITEMCOUNT:
                    nCMDCode = M2Share.nSC_GETITEMCOUNT;
                    goto L001;
                case M2Share.sSC_DELSTORAGEITEM:
                    nCMDCode = M2Share.nSC_DELSTORAGEITEM;
                    goto L001;
                case M2Share.sSC_GETMAPMONCOUNT:
                    nCMDCode = M2Share.nSC_GETMAPMONCOUNT;
                    goto L001;
                case M2Share.sSC_CHECKMAPMONINFO:
                    nCMDCode = M2Share.nSC_CHECKMAPMONINFO;
                    goto L001;
                case M2Share.sSC_GETMAPHUMANCOUNT:
                    nCMDCode = M2Share.nSC_GETMAPHUMANCOUNT;
                    goto L001;
                case M2Share.sSC_GETMAPHUMCOUNT:
                    nCMDCode = M2Share.nSC_GETMAPHUMCOUNT;
                    goto L001;
                case M2Share.sSC_CANCELHEROFORCEPEACEMODE:
                    nCMDCode = M2Share.nSC_CANCELHEROFORCEPEACEMODE;
                    goto L001;
                case M2Share.sSC_VERIFYCODE:
                    nCMDCode = M2Share.nSC_VERIFYCODE;
                    goto L001;
                case M2Share.sSC_CHANGEAPPR:
                    nCMDCode = M2Share.nSC_CHANGEAPPR;
                    goto L001;
                case M2Share.sSC_CHANGEDAMAGEVALUE:
                    nCMDCode = M2Share.nSC_CHANGEDAMAGEVALUE;
                    goto L001;
                case M2Share.sSC_CHANGEHEROLOYAL:
                    nCMDCode = M2Share.nSC_CHANGEHEROLOYAL;
                    goto L001;
                case M2Share.sSC_SETANGRYVALUE:
                    nCMDCode = M2Share.nSC_SETANGRYVALUE;
                    goto L001;
                case M2Share.sSC_DECADDANGRYVALUETIME:
                    nCMDCode = M2Share.nSC_DECADDANGRYVALUETIME;
                    goto L001;
                case M2Share.sSC_AUTOTAKEONITEMEX:
                    nCMDCode = M2Share.nSC_AUTOTAKEONITEMEX;
                    goto L001;
                case M2Share.sSC_CHANGEBMZ:
                    nCMDCode = M2Share.nSC_CHANGEBMZ;
                    goto L001;
                case M2Share.sSC_CHANGEDRESSEFFECT:
                    nCMDCode = M2Share.nSC_CHANGEDRESSEFFECT;
                    goto L001;
                case M2Share.sSC_CHANGEHEROJOB:
                    nCMDCode = M2Share.nSC_CHANGEHEROJOB;
                    goto L001;
                case M2Share.sSC_CHANGEHEROLEVEL:
                    nCMDCode = M2Share.nSC_CHANGEHEROLEVEL;
                    goto L001;
                case M2Share.sSC_CHANGEHEROPKPOINT:
                    nCMDCode = M2Share.nSC_CHANGEHEROPKPOINT;
                    goto L001;
                case M2Share.sGETDUMMYNAME:
                    nCMDCode = M2Share.nGETDUMMYNAME;
                    goto L001;
                case M2Share.sDELNAMELIST:
                    nCMDCode = M2Share.nDELNAMELIST;
                    goto L001;
                case M2Share.sSC_DELCACHENAMELIST:
                    nCMDCode = M2Share.nSC_DELCACHENAMELIST;
                    goto L001;
                case M2Share.sADDGUILDLIST:
                    nCMDCode = M2Share.nADDGUILDLIST;
                    goto L001;
                case M2Share.sDELGUILDLIST:
                    nCMDCode = M2Share.nDELGUILDLIST;
                    goto L001;
                case M2Share.sSC_LINEMSG:
                    nCMDCode = M2Share.nSC_LINEMSG;
                    goto L001;
                case M2Share.sADDACCOUNTLIST:
                    nCMDCode = M2Share.nADDACCOUNTLIST;
                    goto L001;
                case M2Share.sDELACCOUNTLIST:
                    nCMDCode = M2Share.nDELACCOUNTLIST;
                    goto L001;
                case M2Share.sADDIPLIST:
                    nCMDCode = M2Share.nADDIPLIST;
                    goto L001;
                case M2Share.sDELIPLIST:
                    nCMDCode = M2Share.nDELIPLIST;
                    goto L001;
                case M2Share.sSENDMSG:
                    nCMDCode = M2Share.nSENDMSG;
                    goto L001;
                case M2Share.sCHANGEMODE:
                    nCMDCode = M2Share.nCHANGEMODE;
                    nCMDCode = M2Share.nSC_CHANGEMODE;
                    goto L001;
                case M2Share.sSC_CHANGEMODEEX:
                    nCMDCode = M2Share.nSC_CHANGEMODEEX;
                    goto L001;
                case M2Share.sSC_THROUGHHUM:
                    nCMDCode = M2Share.nSC_THROUGHHUM;
                    goto L001;
                case M2Share.sSC_STARTTAKEGOLD:
                    nCMDCode = M2Share.nSC_STARTTAKEGOLD;
                    goto L001;
                case M2Share.sPKPOINT:
                    nCMDCode = M2Share.nPKPOINT;
                    goto L001;
                case M2Share.sCHANGEXP:
                    nCMDCode = M2Share.nCHANGEXP;
                    goto L001;
                case M2Share.sSC_RECALLMOBEX2:
                    nCMDCode = M2Share.nSC_RECALLMOBEX2;
                    goto L001;
                case M2Share.sSC_RECALLSELF:
                    nCMDCode = M2Share.nSC_RECALLSELF;
                    goto L001;
                case M2Share.sSC_RECTMAPEFFECT:
                    nCMDCode = M2Share.nSC_RECTMAPEFFECT;
                    goto L001;
                case M2Share.sSC_DELMAPEFFECT:
                    nCMDCode = M2Share.nSC_DELMAPEFFECT;
                    goto L001;
                case M2Share.sSC_MAPEFFECT:
                    nCMDCode = M2Share.nSC_MAPEFFECT;
                    goto L001;
                case M2Share.sSC_SELFMAPEFFECT:
                    nCMDCode = M2Share.nSC_SELFMAPEFFECT;
                    goto L001;
                case "RELASESEMAGIC":
                case M2Share.sSC_RELEASEMAGIC:
                    nCMDCode = M2Share.nSC_RELEASEMAGIC;
                    goto L001;
                case M2Share.sSC_RELEASEMAGICEX:
                    nCMDCode = M2Share.nSC_RELEASEMAGICEX;
                    goto L001;
                case M2Share.sSC_RANGEHARM:
                    nCMDCode = M2Share.nSC_RANGEHARM;
                    goto L001;
                case M2Share.sSC_RANGEHARMEX:
                    nCMDCode = M2Share.nSC_RANGEHARMEX;
                    goto L001;
                case M2Share.sSC_FILTERGLOBALMSG:
                    nCMDCode = M2Share.nSC_FILTERGLOBALMSG;
                    goto L001;
                case M2Share.sSC_RECALLMOB:
                    nCMDCode = M2Share.nSC_RECALLMOB;
                    goto L001;
                case M2Share.sSC_RECALLMOBEX:
                    nCMDCode = M2Share.nSC_RECALLMOBEX;
                    goto L001;
                case M2Share.sTAKEW:
                case "TAKEWEX":
                    nCMDCode = M2Share.nTAKEW;
                    goto L001;
                case M2Share.sTIMERECALL:
                    nCMDCode = M2Share.nTIMERECALL;
                    goto L001;
                case M2Share.sSC_PARAM1:
                    nCMDCode = M2Share.nSC_PARAM1;
                    goto L001;
                case M2Share.sSC_PARAM2:
                    nCMDCode = M2Share.nSC_PARAM2;
                    goto L001;
                case M2Share.sSC_PARAM3:
                    nCMDCode = M2Share.nSC_PARAM3;
                    goto L001;
                case M2Share.sSC_PARAM4:
                    nCMDCode = M2Share.nSC_PARAM4;
                    goto L001;
                case M2Share.sSC_PARAM5:
                    nCMDCode = M2Share.nSC_PARAM5;
                    goto L001;
                case M2Share.sSC_PARAM6:
                    nCMDCode = M2Share.nSC_PARAM6;
                    goto L001;
                case M2Share.sSC_PARAM7:
                    nCMDCode = M2Share.nSC_PARAM7;
                    goto L001;
                case M2Share.sSC_PARAM8:
                    nCMDCode = M2Share.nSC_PARAM8;
                    goto L001;
                case M2Share.sSC_PARAM9:
                    nCMDCode = M2Share.nSC_PARAM9;
                    goto L001;
                case M2Share.sSC_EXEACTION:
                    nCMDCode = M2Share.nSC_EXEACTION;
                    goto L001;
                case M2Share.sMAPMOVE:
                    nCMDCode = M2Share.nMAPMOVE;
                    goto L001;
                case M2Share.sMAP:
                    nCMDCode = M2Share.nMAP;
                    goto L001;
                case M2Share.sTAKECHECKITEM:
                    nCMDCode = M2Share.nTAKECHECKITEM;
                    goto L001;
                case M2Share.sMONGEN:
                    nCMDCode = M2Share.nMONGEN;
                    goto L001;
                case M2Share.sSC_MONGENP:
                    nCMDCode = M2Share.nSC_MONGENP;
                    goto L001;
                case M2Share.sMONCLEAR:
                    nCMDCode = M2Share.nMONCLEAR;
                    goto L001;
                case M2Share.sMOV:
                    nCMDCode = M2Share.nMOV;
                    goto L001;
                case M2Share.sINC:
                    nCMDCode = M2Share.nINC;
                    goto L001;
                case M2Share.sDEC:
                    nCMDCode = M2Share.nDEC;
                    goto L001;
                case M2Share.sSUM:
                    nCMDCode = M2Share.nSUM;
                    goto L001;
                //变量运算
                //除法
                case M2Share.sSC_DIV:
                    nCMDCode = M2Share.nSC_DIV;
                    goto L001;
                //除法
                case M2Share.sSC_MUL:
                    nCMDCode = M2Share.nSC_MUL;
                    goto L001;
                //除法
                case M2Share.sSC_PERCENT:
                    nCMDCode = M2Share.nSC_PERCENT;
                    goto L001;
                case M2Share.sSC_CALCPERCENT:
                    nCMDCode = M2Share.nSC_CALCPERCENT;
                    goto L001;
                case M2Share.sTHROWITEM:
                case M2Share.sDROPITEMMAP:
                    nCMDCode = M2Share.nTHROWITEM;
                    goto L001;
                case M2Share.sSC_SETTHROWITEMFROM:
                    nCMDCode = M2Share.nSC_SETTHROWITEMFROM;
                    goto L001;
                case M2Share.sBREAKTIMERECALL:
                    nCMDCode = M2Share.nBREAKTIMERECALL;
                    goto L001;
                case M2Share.sMOVR:
                    nCMDCode = M2Share.nMOVR;
                    goto L001;
                case M2Share.sEXCHANGEMAP:
                    nCMDCode = M2Share.nEXCHANGEMAP;
                    goto L001;
                case M2Share.sRECALLMAP:
                    nCMDCode = M2Share.nRECALLMAP;
                    goto L001;
                case M2Share.sADDBATCH:
                    nCMDCode = M2Share.nADDBATCH;
                    goto L001;
                case M2Share.sSC_CLEARPATH:
                case "DELMAPROUTE":
                    nCMDCode = M2Share.nSC_CLEARPATH;
                    goto L001;
                case M2Share.sSC_ADDPATH:
                case "ADDMAPROUTE":
                    nCMDCode = M2Share.nSC_ADDPATH;
                    goto L001;
                case M2Share.sSC_APPLYPATH:
                case "SETMAPROUTE":
                    nCMDCode = M2Share.nSC_APPLYPATH;
                    goto L001;
                case M2Share.sSC_MAPSPELL:
                    nCMDCode = M2Share.nSC_MAPSPELL;
                    goto L001;
                case M2Share.sSC_SPELL:
                    nCMDCode = M2Share.nSC_SPELL;
                    goto L001;
                case M2Share.sSC_ADDMAPMAGICEVENT:
                    nCMDCode = M2Share.nSC_ADDMAPMAGICEVENT;
                    goto L001;
                case M2Share.sSC_RANDOMADDMAPMAGICEVENT:
                    nCMDCode = M2Share.nSC_RANDOMADDMAPMAGICEVENT;
                    goto L001;
                case M2Share.sSC_PASTEMAP:
                case "CHANGEMAPDESC":
                    nCMDCode = M2Share.nSC_PASTEMAP;
                    goto L001;
                case M2Share.sSC_LOADGEN:
                    nCMDCode = M2Share.nSC_LOADGEN;
                    goto L001;
                case M2Share.sBATCHDELAY:
                    nCMDCode = M2Share.nBATCHDELAY;
                    goto L001;
                case M2Share.sBATCHMOVE:
                    nCMDCode = M2Share.nBATCHMOVE;
                    goto L001;
                case M2Share.sPLAYDICE:
                    nCMDCode = M2Share.nPLAYDICE;
                    goto L001;
                case M2Share.sGOQUEST:
                    nCMDCode = M2Share.nGOQUEST;
                    goto L001;
                case M2Share.sENDQUEST:
                    nCMDCode = M2Share.nENDQUEST;
                    goto L001;
                case M2Share.sSC_HAIRCOLOR:
                    nCMDCode = M2Share.nSC_HAIRCOLOR;
                    goto L001;
                case M2Share.sSC_WEARCOLOR:
                    nCMDCode = M2Share.nSC_WEARCOLOR;
                    goto L001;
                case M2Share.sSC_HAIRSTYLE:
                    nCMDCode = M2Share.nSC_HAIRSTYLE;
                    goto L001;
                case M2Share.sSC_MONRECALL:
                    nCMDCode = M2Share.nSC_MONRECALL;
                    goto L001;
                case M2Share.sSC_HORSECALL:
                    nCMDCode = M2Share.nSC_HORSECALL;
                    goto L001;
                case "MOVEDATA":
                case "MOVEX":
                    nCMDCode = M2Share.nMOV;
                    goto L001;
                case M2Share.sSC_ADDLINELIST:
                    nCMDCode = M2Share.nSC_ADDLINELIST;
                    goto L001;
                case "DELLINELIST":
                    nCMDCode = M2Share.nSC_DELLINELIST;
                    goto L001;
                case "SENDSCROLLMSG":
                    nCMDCode = M2Share.nSC_SENDSCROLLMSG;
                    goto L001;
                case M2Share.sSC_SENDCENTERMSG:
                    nCMDCode = M2Share.nSC_SENDCENTERMSG;
                    goto L001;
                case M2Share.sSC_SENDNEWLINEMSG:
                    nCMDCode = M2Share.nSC_SENDNEWLINEMSG;
                    goto L001;
                case M2Share.sSC_SENDCLIENTTITLEMSG:
                    nCMDCode = M2Share.nSC_SENDCLIENTTITLEMSG;
                    goto L001;
                case M2Share.sSC_SENDTOPCHATBOARDMSG:
                    nCMDCode = M2Share.nSC_SENDTOPCHATBOARDMSG;
                    goto L001;
                case M2Share.sSC_SENDMOVEHINTMSG:
                    nCMDCode = M2Share.nSC_SENDMOVEHINTMSG;
                    goto L001;
                case M2Share.sSC_PREVIEWMONDROPITEM:
                    nCMDCode = M2Share.nSC_PREVIEWMONDROPITEM;
                    goto L001;
                case M2Share.sSC_PREVIEWMONDROPITEMREFRESH:
                    nCMDCode = M2Share.nSC_PREVIEWMONDROPITEMREFRESH;
                    goto L001;
                case M2Share.sSC_SHOWCUSTOMBUTTON:
                    nCMDCode = M2Share.nSC_SHOWCUSTOMBUTTON;
                    goto L001;
                case M2Share.sSC_ADDNUMBERBUTTON:
                    nCMDCode = M2Share.nSC_ADDNUMBERBUTTON;
                    goto L001;
                case M2Share.sSC_DELNUMBERBUTTON:
                    nCMDCode = M2Share.nSC_DELNUMBERBUTTON;
                    goto L001;
                case M2Share.sSC_ADDBUTTON:
                    nCMDCode = M2Share.nSC_ADDBUTTON;
                    goto L001;
                case M2Share.sSC_DELBUTTON:
                    nCMDCode = M2Share.nSC_DELBUTTON;
                    goto L001;
                case M2Share.sSC_SHOWPHANTOM:
                    nCMDCode = M2Share.nSC_SHOWPHANTOM;
                    goto L001;
                case M2Share.sSC_MAPTOGGLE:
                    nCMDCode = M2Share.nSC_MAPTOGGLE;
                    goto L001;
                case M2Share.sSC_ADDARRBUTTON:
                    nCMDCode = M2Share.nSC_ADDARRBUTTON;
                    goto L001;
                case M2Share.sSC_SETCLIENTBUFF:
                    nCMDCode = M2Share.nSC_SETCLIENTBUFF;
                    goto L001;
                case M2Share.sSC_CLOSECLIENTBUFF:
                    nCMDCode = M2Share.nSC_CLOSECLIENTBUFF;
                    goto L001;
                case M2Share.sSC_SHOWCLIENTBUFF:
                    nCMDCode = M2Share.nSC_SHOWCLIENTBUFF;
                    goto L001;
                case M2Share.sSC_SETARRBUFF:
                    nCMDCode = M2Share.nSC_SETARRBUFF;
                    goto L001;
                case M2Share.sSC_CLOSEARRBUFF:
                    nCMDCode = M2Share.nSC_CLOSEARRBUFF;
                    goto L001;
                case M2Share.sSC_SHOWARRBUFF:
                    nCMDCode = M2Share.nSC_SHOWARRBUFF;
                    goto L001;
                case M2Share.sSC_CHANGEBODYSIZE:
                    nCMDCode = M2Share.nSC_CHANGEBODYSIZE;
                    goto L001;
                case M2Share.sSC_CHANGEGAMEPETBODYSIZE:
                    nCMDCode = M2Share.nSC_CHANGEGAMEPETBODYSIZE;
                    goto L001;
                case M2Share.sSC_CHANGEMAPMONBODYSIZE:
                    nCMDCode = M2Share.nSC_CHANGEMAPMONBODYSIZE;
                    goto L001;
                case M2Share.sSC_CHANGESLAVEBODYSIZE:
                    nCMDCode = M2Share.nSC_CHANGESLAVEBODYSIZE;
                    goto L001;
                case M2Share.sSC_SETTEMPDBMODE:
                    nCMDCode = M2Share.nSC_SETTEMPDBMODE;
                    goto L001;
                case M2Share.sSC_SETSHADOWSHOW:
                    nCMDCode = M2Share.nSC_SETSHADOWSHOW;
                    goto L001;
                case M2Share.sSC_SETTARGET:
                    nCMDCode = M2Share.nSC_SETTARGET;
                    goto L001;
                case M2Share.sSC_SETCURRTARGET:
                    nCMDCode = M2Share.nSC_SETCURRTARGET;
                    goto L001;
                case M2Share.sSC_DOTAUNT:
                    nCMDCode = M2Share.nSC_DOTAUNT;
                    goto L001;
                case M2Share.sSC_SYSMSG:
                    nCMDCode = M2Share.nSC_SYSMSG;
                    goto L001;
                case M2Share.sSC_EVENTMSG:
                    nCMDCode = M2Share.nSC_EVENTMSG;
                    goto L001;
                case M2Share.sSC_SOUNDMSG:
                    nCMDCode = M2Share.nSC_SOUNDMSG;
                    goto L001;
                case M2Share.sSC_SPEAK:
                    nCMDCode = M2Share.nSC_SPEAK;
                    goto L001;
                case M2Share.sSC_SENDCMD:
                    nCMDCode = M2Share.nSC_SENDCMD;
                    goto L001;
                case M2Share.sSC_INCFAME:
                    nCMDCode = M2Share.nSC_INCFAME;
                    goto L001;
                case M2Share.sSC_DECFAME:
                    nCMDCode = M2Share.nSC_DECFAME;
                    goto L001;
                case M2Share.sSC_SENDCOLORMSG:
                case "GUILDNOTICEMSG":
                    nCMDCode = M2Share.nSC_SENDCOLORMSG;
                    goto L001;
                case "WEBBROWSER":
                    nCMDCode = M2Share.nSC_WEBBROWSER;
                    goto L001;
                case M2Share.sSC_WEBBROWSERTEST:
                    nCMDCode = M2Share.nSC_WEBBROWSERTEST;
                    goto L001;
                case M2Share.sSC_GUIDE:
                    nCMDCode = M2Share.nSC_GUIDE;
                    goto L001;
                case M2Share.sSC_OPENBIGDIALOGBOX:
                case "OPENMERCHANTBIGDLG":
                    nCMDCode = M2Share.nSC_OPENBIGDIALOGBOX;
                    goto L001;
                case M2Share.sSC_CLOSEBIGDIALOGBOX:
                case "CLOSEMERCHANTBIGDLG":
                    nCMDCode = M2Share.nSC_CLOSEBIGDIALOGBOX;
                    goto L001;
                case M2Share.sSC_CHANGERECOMMENDGAMEGOLD:
                case "CHANGEHUMCREDITEX":
                case "CHANGENATIONCREDIT":
                case "GAMEGLORY":
                    nCMDCode = M2Share.nSC_CHANGERECOMMENDGAMEGOLD;
                    goto L001;
                case M2Share.sSC_CHANGENEWSTATUS:
                case "MAKEPOSION":
                case "MAKEPOISON":
                    nCMDCode = M2Share.nSC_CHANGENEWSTATUS;
                    goto L001;
                case M2Share.sSC_CHANGESTATE:
                    nCMDCode = M2Share.nSC_CHANGESTATE;
                    goto L001;
                case M2Share.sSC_TESTSTATUS:
                    nCMDCode = M2Share.nSC_TESTSTATUS;
                    goto L001;
                case M2Share.sSC_DETOXIFCATION:
                    nCMDCode = M2Share.nSC_DETOXIFCATION;
                    goto L001;
                case M2Share.sSC_USEBONUSPOINT:
                    nCMDCode = M2Share.nSC_USEBONUSPOINT;
                    goto L001;
                case M2Share.sSC_CHANGEHUMABILITY:
                    nCMDCode = M2Share.nSC_CHANGEHUMABILITY;
                    goto L001;
                case M2Share.sSC_CHANGEHUMABILITYEX:
                    nCMDCode = M2Share.nSC_CHANGEHUMABILITYEX;
                    goto L001;
                case M2Share.sSC_CHANGEHUMABILITYPERCENTAGE:
                    nCMDCode = M2Share.nSC_CHANGEHUMABILITYPERCENTAGE;
                    goto L001;
                case M2Share.sSC_LOCKUPDATEABIL:
                    nCMDCode = M2Share.nSC_LOCKUPDATEABIL;
                    goto L001;
                case M2Share.sSC_UPDATEABIL:
                    nCMDCode = M2Share.nSC_UPDATEABIL;
                    goto L001;
                case M2Share.sSC_CHANGEHUMGROUPITEMRATE:
                    nCMDCode = M2Share.nSC_CHANGEHUMGROUPITEMRATE;
                    goto L001;
                case M2Share.sSC_CHANGETRANPOINT:
                    nCMDCode = M2Share.nSC_CHANGETRANPOINT;
                    goto L001;
                case "RECALLHERO":
                    nCMDCode = M2Share.nSC_RECALLHERO;
                    goto L001;
                case M2Share.sSC_CREATEHERO:
                    nCMDCode = M2Share.nSC_CREATEHERO;
                    goto L001;
                case M2Share.sSC_DELETEHERO:
                    nCMDCode = M2Share.nSC_DELETEHERO;
                    goto L001;
                case M2Share.sSC_ASSESSMENTHERO:
                    nCMDCode = M2Share.nSC_ASSESSMENTHERO;
                    goto L001;
                case M2Share.sSC_GETHERO:
                    nCMDCode = M2Share.nSC_GETHERO;
                    goto L001;
                case M2Share.sSC_SAVEHERO:
                    nCMDCode = M2Share.nSC_SAVEHERO;
                    goto L001;
                case M2Share.sSC_TAKEHERO:
                    nCMDCode = M2Share.nSC_TAKEHERO;
                    goto L001;
                case M2Share.sSC_OPENHEROAUTOPRACTICE:
                    nCMDCode = M2Share.nSC_OPENHEROAUTOPRACTICE;
                    goto L001;
                case M2Share.sSC_STOPHEROAUTOPRACTICE:
                    nCMDCode = M2Share.nSC_STOPHEROAUTOPRACTICE;
                    goto L001;
                case M2Share.sSC_TAKEPOSW:
                    nCMDCode = M2Share.nSC_TAKEPOSW;
                    goto L001;
                case "CHANGEATTATCKMODE":
                case "CHANGEATTACKMODE":
                case M2Share.sSC_SETHUMATTACKMODE:
                    nCMDCode = M2Share.nSC_CHANGEATTATCKMODE;
                    goto L001;
                case M2Share.sSC_NOSWITCHATTACKMODE:
                    nCMDCode = M2Share.nSC_NOSWITCHATTACKMODE;
                    goto L001;
                case M2Share.sSC_INTTOSTR:
                    nCMDCode = M2Share.nSC_INTTOSTR;
                    goto L001;
                case M2Share.sSC_STRTOINT:
                    nCMDCode = M2Share.nSC_STRTOINT;
                    goto L001;
                case M2Share.sSC_ENCODETEXT:
                    nCMDCode = M2Share.nSC_ENCODETEXT;
                    goto L001;
                case M2Share.sSC_DECODETEXT:
                    nCMDCode = M2Share.nSC_DECODETEXT;
                    goto L001;
                case M2Share.sSC_TEXTLENGTH:
                    nCMDCode = M2Share.nSC_TEXTLENGTH;
                    goto L001;
                case M2Share.sSC_TEXTREPLACE:
                    nCMDCode = M2Share.nSC_TEXTREPLACE;
                    goto L001;
                case M2Share.sSC_TEXTLENGTHW:
                    nCMDCode = M2Share.nSC_TEXTLENGTHW;
                    goto L001;
                case M2Share.sSC_TEXTPOS:
                    nCMDCode = M2Share.nSC_TEXTPOS;
                    goto L001;
                case M2Share.sSC_TEXTPOSW:
                    nCMDCode = M2Share.nSC_TEXTPOSW;
                    goto L001;
                case M2Share.sSC_TEXTCOPY:
                    nCMDCode = M2Share.nSC_TEXTCOPY;
                    goto L001;
                case M2Share.sSC_TEXTCOPYW:
                    nCMDCode = M2Share.nSC_TEXTCOPYW;
                    goto L001;
                case M2Share.sSC_ADDSTR:
                    nCMDCode = M2Share.nSC_ADDSTR;
                    goto L001;
                case M2Share.sSC_FORMATSTR:
                    nCMDCode = M2Share.nSC_FORMATSTR;
                    goto L001;
                case M2Share.sSC_GIVEEXP:
                    nCMDCode = M2Share.nSC_GIVEEXP;
                    goto L001;
                case M2Share.sSC_GIVEEXPMAP:
                    nCMDCode = M2Share.nSC_GIVEEXPMAP;
                    goto L001;
                case M2Share.sSC_GETSTRINGPOS:
                    nCMDCode = M2Share.nSC_GETSTRINGPOS;
                    goto L001;
                case M2Share.sSC_GETSTRINGPOSEX:
                    nCMDCode = M2Share.nSC_GETSTRINGPOSEX;
                    goto L001;
                case M2Share.sSC_CACHEGETSTRINGPOSEX:
                    nCMDCode = M2Share.nSC_CACHEGETSTRINGPOSEX;
                    goto L001;
                case M2Share.sSC_SETSTRINGBLANK:
                    nCMDCode = M2Share.nSC_SETSTRINGBLANK;
                    goto L001;
                case M2Share.sSC_CLEARVAR:
                    nCMDCode = M2Share.nSC_CLEARVAR;
                    goto L001;
                case M2Share.sSC_CLEARVARP:
                    nCMDCode = M2Share.nSC_CLEARVARP;
                    goto L001;
                case M2Share.sSC_ANSIREPLACETEXT:
                    nCMDCode = M2Share.nSC_ANSIREPLACETEXT;
                    goto L001;
                case M2Share.sSC_GETRANDOMTEXT:
                    nCMDCode = M2Share.nSC_GETRANDOMTEXT;
                    goto L001;
                case M2Share.sSC_READRANDOMSTR:
                case "READRANDOMLINE":
                case "GETRANDOMLINETEXT":
                    nCMDCode = M2Share.nSC_READRANDOMSTR;
                    goto L001;
                case M2Share.sSC_ADDTEXTLIST:
                    nCMDCode = M2Share.nSC_ADDTEXTLIST;
                    goto L001;
                case M2Share.sSC_DELTEXTLIST:
                    nCMDCode = M2Share.nSC_DELTEXTLIST;
                    goto L001;
                case M2Share.sSC_DELTEXTLISTLINE:
                    nCMDCode = M2Share.nSC_DELTEXTLISTLINE;
                    goto L001;
                case M2Share.sSC_GETTEXTLINECOUNT:
                    nCMDCode = M2Share.nSC_GETTEXTLINECOUNT;
                    goto L001;
                case M2Share.sSC_INSERTLINE:
                    nCMDCode = M2Share.nSC_INSERTLINE;
                    goto L001;
                case M2Share.sSC_GETCACHERANDOMTEXT:
                    nCMDCode = M2Share.nSC_GETCACHERANDOMTEXT;
                    goto L001;
                case M2Share.sSC_WRITELINE:
                    nCMDCode = M2Share.nSC_WRITELINE;
                    goto L001;
                case M2Share.sSC_TEXTSPLIT:
                    nCMDCode = M2Share.nSC_TEXTSPLIT;
                    goto L001;
                case M2Share.sSC_EXTRACTSTRINGEX:
                    nCMDCode = M2Share.nSC_EXTRACTSTRINGEX;
                    goto L001;
                case M2Share.sSC_EXTRACTSTRING:
                    nCMDCode = M2Share.nSC_EXTRACTSTRING;
                    goto L001;
                case M2Share.sSC_RANDOMSPLIT:
                    nCMDCode = M2Share.nSC_RANDOMSPLIT;
                    goto L001;
                case M2Share.sSC_GETINTERVAL:
                    nCMDCode = M2Share.nSC_GETINTERVAL;
                    goto L001;
                case M2Share.sSC_EXCHANGELINETEXT:
                    nCMDCode = M2Share.nSC_EXCHANGELINETEXT;
                    goto L001;
                case M2Share.sSC_CACHEEXCHANGELINETEXT:
                    nCMDCode = M2Share.nSC_CACHEEXCHANGELINETEXT;
                    goto L001;
                case M2Share.sSC_DELCONFIGFILEITEM:
                    nCMDCode = M2Share.nSC_DELCONFIGFILEITEM;
                    goto L001;
                case M2Share.sSC_DELCONFIGFILESECTION:
                    nCMDCode = M2Share.nSC_DELCONFIGFILESECTION;
                    goto L001;
                case M2Share.sSC_READCONFIGFILEITEM:
                    nCMDCode = M2Share.nSC_READCONFIGFILEITEM;
                    goto L001;
                case M2Share.sSC_WRITECONFIGFILEITEM:
                    nCMDCode = M2Share.nSC_WRITECONFIGFILEITEM;
                    goto L001;
                case M2Share.sSC_READCACHECONFIGFILEITEM:
                    nCMDCode = M2Share.nSC_READCACHECONFIGFILEITEM;
                    goto L001;
                case M2Share.sSC_WRITECACHECONFIGFILEITEM:
                    nCMDCode = M2Share.nSC_WRITECACHECONFIGFILEITEM;
                    goto L001;
                case M2Share.sSC_DELCACHECONFIGFILEITEM:
                    nCMDCode = M2Share.nSC_DELCACHECONFIGFILEITEM;
                    goto L001;
                case M2Share.sSC_DELCACHECONFIGFILESECTION:
                    nCMDCode = M2Share.nSC_DELCACHECONFIGFILESECTION;
                    goto L001;
                case M2Share.sSC_REALIVE:
                    nCMDCode = M2Share.nSC_REALIVE;
                    goto L001;
                case M2Share.sSC_ADDTEXTLISTEX:
                    nCMDCode = M2Share.nSC_ADDTEXTLISTEX;
                    goto L001;
                case M2Share.sSC_CREATEFILE:
                    nCMDCode = M2Share.nSC_CREATEFILE;
                    goto L001;
                case M2Share.sSC_FORCEDIRECTORIES:
                    nCMDCode = M2Share.nSC_FORCEDIRECTORIES;
                    goto L001;
                case M2Share.sSC_COPYFILE:
                    nCMDCode = M2Share.nSC_COPYFILE;
                    goto L001;
                case M2Share.sSC_TAGMAPINFO:
                    nCMDCode = M2Share.nSC_TAGMAPINFO;
                    goto L001;
                case M2Share.sSC_TAGMAPMOVE:
                    nCMDCode = M2Share.nSC_TAGMAPMOVE;
                    goto L001;
                case M2Share.sSC_CLEARREMEMBER:
                    nCMDCode = M2Share.nSC_CLEARREMEMBER;
                    goto L001;
                case M2Share.sSC_SETONTIMER:
                case "SETSCTIMER":
                    nCMDCode = M2Share.nSC_SETONTIMER;
                    goto L001;
                case M2Share.sSC_SETOFFTIMER:
                case "KILLSCTIMER":
                    nCMDCode = M2Share.nSC_SETOFFTIMER;
                    goto L001;
                case M2Share.sSC_SETONTIMEREX:
                    nCMDCode = M2Share.nSC_SETONTIMEREX;
                    goto L001;
                case M2Share.sSC_SETOFFTIMEREX:
                    nCMDCode = M2Share.nSC_SETOFFTIMEREX;
                    goto L001;
                case M2Share.sSC_SETMASKED:
                    nCMDCode = M2Share.nSC_SETMASKED;
                    goto L001;
                case M2Share.sSC_RANDOMMOVE:
                    nCMDCode = M2Share.nSC_RANDOMMOVE;
                    goto L001;
                case M2Share.sSC_GOHOME:
                    nCMDCode = M2Share.nSC_GOHOME;
                    goto L001;
                case M2Share.sSC_OPENHOMEPAGE:
                    nCMDCode = M2Share.nSC_OPENHOMEPAGE;
                    goto L001;
                case M2Share.sSC_KICKALL:
                case M2Share.sSC_KICKALLPLAY:
                    nCMDCode = M2Share.nSC_KICKALL;
                    goto L001;
                case M2Share.sSC_KICKOFFLINE:
                    nCMDCode = M2Share.nSC_KICKOFFLINE;
                    goto L001;
                case M2Share.sSC_SHOWEFFECT:
                    nCMDCode = M2Share.nSC_SHOWEFFECT;
                    goto L001;
                case M2Share.sSC_ENABLESENDSAY:
                    nCMDCode = M2Share.nSC_ENABLESENDSAY;
                    goto L001;
                case M2Share.sSC_GETPOSENAME:
                case M2Share.sSC_GETOPPOSITEHUMNAME:
                    nCMDCode = M2Share.nSC_GETPOSENAME;
                    goto L001;
                case M2Share.sSC_ADDBLOCKIPLIST:
                    nCMDCode = M2Share.nSC_ADDBLOCKIPLIST;
                    goto L001;
                case M2Share.sSC_CHANGEIPADDRESS:
                    nCMDCode = M2Share.nSC_CHANGEIPADDRESS;
                    goto L001;
                case M2Share.sSC_HORSERIDINGBAN:
                    nCMDCode = M2Share.nSC_HORSERIDINGBAN;
                    goto L001;
                case M2Share.sSC_KILLSLAVENAME:
                    nCMDCode = M2Share.nSC_KILLSLAVENAME;
                    goto L001;
                case M2Share.sSC_CHANGESLAVEABILITY:
                    nCMDCode = M2Share.nSC_CHANGESLAVEABILITY;
                    goto L001;
                case M2Share.sSC_CHANGESLAVEABILITYEX:
                    nCMDCode = M2Share.nSC_CHANGESLAVEABILITYEX;
                    goto L001;
                case M2Share.sSC_RECALCSLAVEABILITY:
                    nCMDCode = M2Share.nSC_RECALCSLAVEABILITY;
                    goto L001;
                case M2Share.sSC_CHANGESLAVEAPPR:
                    nCMDCode = M2Share.nSC_CHANGESLAVEAPPR;
                    goto L001;
                case M2Share.sSC_CHANGESLAVELEVEL:
                    nCMDCode = M2Share.nSC_CHANGESLAVELEVEL;
                    goto L001;
                case M2Share.sSC_CHANGESPEED:
                    nCMDCode = M2Share.nSC_CHANGESPEED;
                    goto L001;
                case M2Share.sSC_CHANGESLAVENAMECOLOR:
                    nCMDCode = M2Share.nSC_CHANGESLAVENAMECOLOR;
                    goto L001;
                case M2Share.sSC_GETSLAVEPOSITION:
                    nCMDCode = M2Share.nSC_GETSLAVEPOSITION;
                    goto L001;
                case M2Share.sSC_GETUPGRADECOUNT:
                    nCMDCode = M2Share.nSC_GETUPGRADECOUNT;
                    goto L001;
                case M2Share.sSC_BUILDGUILD:
                case "ADDGUILD":
                    nCMDCode = M2Share.nSC_BUILDGUILD;
                    goto L001;
                case M2Share.sSC_GUILDWAR:
                    nCMDCode = M2Share.nSC_GUILDWAR;
                    goto L001;
                case M2Share.sSC_PROPOSECASTLEWAR:
                case "ADDTOCASTLEWARLIST":
                case "ADDATTACKSABUKALL":
                    nCMDCode = M2Share.nSC_PROPOSECASTLEWAR;
                    goto L001;
                case M2Share.sSC_FINISHCASTLEWAR:
                    nCMDCode = M2Share.nSC_FINISHCASTLEWAR;
                    goto L001;
                case M2Share.sSC_CAPTURECASTLEFLAG:
                    nCMDCode = M2Share.nSC_CAPTURECASTLEFLAG;
                    goto L001;
                case M2Share.sSC_MAKECASTLEDOOR:
                    nCMDCode = M2Share.nSC_MAKECASTLEDOOR;
                    goto L001;
                case M2Share.sSC_REPAIRCASTLEDOOR:
                    nCMDCode = M2Share.nSC_REPAIRCASTLEDOOR;
                    goto L001;
                case M2Share.sSC_GETBACKCASTLEGOLD:
                    nCMDCode = M2Share.nSC_GETBACKCASTLEGOLD;
                    goto L001;
                case M2Share.sSC_TINGWAR:
                    nCMDCode = M2Share.nSC_TINGWAR;
                    goto L001;
                case "CHANGEITEMNAME":
                    nCMDCode = M2Share.nSC_WRITEWEAPONNAME;
                    goto L001;
                case M2Share.sSC_WRITEWEAPONNAME:
                    nCMDCode = M2Share.nSC_WRITEWEAPONNAME;
                    goto L001;
                case M2Share.sSC_REFINEWEAPON:
                    nCMDCode = M2Share.nSC_REFINEWEAPON;
                    goto L001;
                case M2Share.sSC_RESETREFINEWEAPON:
                    nCMDCode = M2Share.nSC_RESETREFINEWEAPON;
                    goto L001;
                case M2Share.sSC_HAIRRNDCOL:
                    nCMDCode = M2Share.nSC_HAIRRNDCOL;
                    goto L001;
                case M2Share.sSC_SETBODYCOLOR:
                    nCMDCode = M2Share.nSC_SETBODYCOLOR;
                    goto L001;
                case M2Share.sSC_SETMONCOLOR:
                    nCMDCode = M2Share.nSC_SETMONCOLOR;
                    goto L001;
                case M2Share.sSC_SETNPCIMAGETIME:
                    nCMDCode = M2Share.nSC_SETNPCIMAGETIME;
                    goto L001;
                case M2Share.sSC_KILLHORSE:
                    nCMDCode = M2Share.nSC_KILLHORSE;
                    goto L001;
                case M2Share.sSC_RANDSETDAILYQUEST:
                    nCMDCode = M2Share.nSC_RANDSETDAILYQUEST;
                    goto L001;
                case M2Share.sSC_CHANGELEVEL:
                    nCMDCode = M2Share.nSC_CHANGELEVEL;
                    goto L001;
                case M2Share.sSC_MARRY:
                    nCMDCode = M2Share.nSC_MARRY;
                    goto L001;
                case M2Share.sSC_UNMARRY:
                    nCMDCode = M2Share.nSC_UNMARRY;
                    goto L001;
                case M2Share.sSC_GETMARRY:
                    nCMDCode = M2Share.nSC_GETMARRY;
                    goto L001;
                case M2Share.sSC_GETMARRIED:
                    nCMDCode = M2Share.nSC_GETMARRIED;
                    goto L001;
                case M2Share.sSC_GETMASTER:
                    nCMDCode = M2Share.nSC_GETMASTER;
                    goto L001;
                case M2Share.sSC_CREATENPC:
                    nCMDCode = M2Share.nSC_CREATENPC;
                    goto L001;
                case M2Share.sSC_CLEARSKILL:
                    nCMDCode = M2Share.nSC_CLEARSKILL;
                    goto L001;
                case M2Share.sSC_CLEARHEROALLSKILL:
                    nCMDCode = M2Share.nSC_CLEARHEROALLSKILL;
                    goto L001;
                case M2Share.sSC_CLEARSKILLCD:
                    nCMDCode = M2Share.nSC_CLEARSKILLCD;
                    goto L001;
                case M2Share.sSC_DELNOJOBSKILL:
                    nCMDCode = M2Share.nSC_DELNOJOBSKILL;
                    goto L001;
                case M2Share.sSC_DELSKILL:
                    nCMDCode = M2Share.nSC_DELSKILL;
                    goto L001;
                case M2Share.sSC_ADDSKILL:
                    nCMDCode = M2Share.nSC_ADDSKILL;
                    goto L001;
                case M2Share.sSC_CONVERTSKILL:
                    nCMDCode = M2Share.nSC_CONVERTSKILL;
                    goto L001;
                case M2Share.sSC_SKILLLEVEL:
                    nCMDCode = M2Share.nSC_SKILLLEVEL;
                    goto L001;
                case M2Share.sSC_GETSKILLKEY:
                    nCMDCode = M2Share.nSC_GETSKILLKEY;
                    goto L001;
                case M2Share.sSC_SETSKILLKEY:
                    nCMDCode = M2Share.nSC_SETSKILLKEY;
                    goto L001;
                case M2Share.sSC_UPDATEITEM:
                    nCMDCode = M2Share.nSC_UPDATEITEM;
                    goto L001;
                case M2Share.sSC_LOCKUPDATEITEM:
                    nCMDCode = M2Share.nSC_LOCKUPDATEITEM;
                    goto L001;
                case M2Share.sSC_HUMANDROPUSEITEM:
                    nCMDCode = M2Share.nSC_HUMANDROPUSEITEM;
                    goto L001;
                case M2Share.sSC_HIDEMODEEX:
                    nCMDCode = M2Share.nSC_HIDEMODEEX;
                    goto L001;
                case M2Share.sSC_OPENLASTSKILL:
                    nCMDCode = M2Share.nSC_OPENLASTSKILL;
                    goto L001;
                case M2Share.sSC_READSKILLNG:
                    nCMDCode = M2Share.nSC_READSKILLNG;
                    goto L001;
                case M2Share.sSC_OPENGAMESHOP:
                    nCMDCode = M2Share.nSC_OPENGAMESHOP;
                    goto L001;
                case M2Share.sSC_CHANGEPKPOINT:
                    nCMDCode = M2Share.nSC_CHANGEPKPOINT;
                    goto L001;
                case M2Share.sSC_CHANGEEXP:
                    nCMDCode = M2Share.nSC_CHANGEEXP;
                    goto L001;
                case M2Share.sSC_CHANGEJOB:
                    nCMDCode = M2Share.nSC_CHANGEJOB;
                    goto L001;
                case M2Share.sSC_CHANGEUSERNAME:
                    nCMDCode = M2Share.nSC_CHANGEUSERNAME;
                    goto L001;
                case M2Share.sSC_CHANGEWEATHER:
                    nCMDCode = M2Share.nSC_CHANGEWEATHER;
                    goto L001;
                case M2Share.sSC_MISSION:
                case M2Share.sSC_SETMISSION:
                case M2Share.sSC_ACTMISSION:
                    nCMDCode = M2Share.nSC_MISSION;
                    goto L001;
                case M2Share.sSC_MOBPLACE:
                case M2Share.sSC_APPLYMONMISSION:
                    nCMDCode = M2Share.nSC_MOBPLACE;
                    goto L001;
                case M2Share.sSC_SETMEMBERTYPE:
                    nCMDCode = M2Share.nSC_SETMEMBERTYPE;
                    goto L001;
                case M2Share.sSC_SETMEMBERLEVEL:
                    nCMDCode = M2Share.nSC_SETMEMBERLEVEL;
                    goto L001;
                case M2Share.sSC_GAMEGOLD:
                case "GAMEDIAMOND":
                    nCMDCode = M2Share.nSC_GAMEGOLD;
                    goto L001;
                case M2Share.sSC_GOLDCOUNT:
                    nCMDCode = M2Share.nSC_GOLDCOUNT;
                    goto L001;
                case M2Share.sSC_GAMEPOINT:
                case "GAMEGIRD":
                case "GAMEGOLDEX":
                    nCMDCode = M2Share.nSC_GAMEPOINT;
                    goto L001;
                case M2Share.sSC_PKZONE:
                case M2Share.sSC_PKZONEX:
                    nCMDCode = M2Share.nSC_PKZONE;
                    goto L001;
                case M2Share.sSC_RESTBONUSPOINT:
                case M2Share.sSC_TAKEBONUS:
                    nCMDCode = M2Share.nSC_RESTBONUSPOINT;
                    goto L001;
                case M2Share.sSC_CLEARITEMMAP:
                    nCMDCode = M2Share.nSC_CLEARITEMMAP;
                    goto L001;
                case M2Share.sSC_CHANGEMAPATTR:
                    nCMDCode = M2Share.nSC_CHANGEMAPATTR;
                    goto L001;
                case M2Share.sSC_RESETMAPATTR:
                    nCMDCode = M2Share.nSC_RESETMAPATTR;
                    goto L001;
                case M2Share.sSC_TAKECASTLEGOLD:
                    nCMDCode = M2Share.nSC_TAKECASTLEGOLD;
                    goto L001;
                case M2Share.sSC_HUMANHP:
                    nCMDCode = M2Share.nSC_HUMANHP;
                    goto L001;
                case M2Share.sSC_ADDHPPER:
                    nCMDCode = M2Share.nSC_ADDHPPER;
                    goto L001;
                case M2Share.sSC_ADDHPPEREX:
                    nCMDCode = M2Share.nSC_ADDHPPEREX;
                    goto L001;
                case M2Share.sSC_PROTECTHP:
                    nCMDCode = M2Share.nSC_PROTECTHP;
                    goto L001;
                case M2Share.sSC_HUMANMP:
                    nCMDCode = M2Share.nSC_HUMANMP;
                    goto L001;
                case M2Share.sSC_ADDMPPER:
                    nCMDCode = M2Share.nSC_ADDMPPER;
                    goto L001;
                case M2Share.sSC_ADDMPPEREX:
                    nCMDCode = M2Share.nSC_ADDMPPEREX;
                    goto L001;
                case M2Share.sSC_BUILDPOINT:
                    nCMDCode = M2Share.nSC_BUILDPOINT;
                    goto L001;
                case M2Share.sSC_AURAEPOINT:
                    nCMDCode = M2Share.nSC_AURAEPOINT;
                    goto L001;
                case M2Share.sSC_STABILITYPOINT:
                    nCMDCode = M2Share.nSC_STABILITYPOINT;
                    goto L001;
                case M2Share.sSC_FLOURISHPOINT:
                    nCMDCode = M2Share.nSC_FLOURISHPOINT;
                    goto L001;
                case M2Share.sSC_OPENMAGICBOX:
                    nCMDCode = M2Share.nSC_OPENMAGICBOX;
                    goto L001;
                case M2Share.sSC_MAKEHEALZONE:
                    nCMDCode = M2Share.nSC_MAKEHEALZONE;
                    goto L001;
                case M2Share.sSC_MAKEDAMAGEZONE:
                    nCMDCode = M2Share.nSC_MAKEDAMAGEZONE;
                    goto L001;
                case M2Share.sSC_CLEARZONE:
                    nCMDCode = M2Share.nSC_CLEARZONE;
                    goto L001;
                case M2Share.sSC_READVALUESQL:
                    nCMDCode = M2Share.nSC_READVALUESQL;
                    goto L001;
                case M2Share.sSC_READSTRINGSQL:
                    nCMDCode = M2Share.nSC_READSTRINGSQL;
                    goto L001;
                case M2Share.sSC_WRITEVALUESQL:
                    nCMDCode = M2Share.nSC_WRITEVALUESQL;
                    goto L001;
                case M2Share.sSC_INCVALUESQL:
                    nCMDCode = M2Share.nSC_INCVALUESQL;
                    goto L001;
                case M2Share.sSC_DECVALUESQL:
                    nCMDCode = M2Share.nSC_DECVALUESQL;
                    goto L001;
                case M2Share.sSC_UPDATEVALUESQL:
                    nCMDCode = M2Share.nSC_UPDATEVALUESQL;
                    goto L001;
                case M2Share.sSC_SETFAME:
                    nCMDCode = M2Share.nSC_SETFAME;
                    goto L001;
                case M2Share.sSC_APPLYMONEX:
                    nCMDCode = M2Share.nSC_APPLYMONEX;
                    goto L001;
                case M2Share.sSC_SETRANKLEVELNAME:
                    nCMDCode = M2Share.nSC_SETRANKLEVELNAME;
                    goto L001;
                case M2Share.sSC_CLEARMISSION:
                    nCMDCode = M2Share.nSC_CLEARMISSION;
                    goto L001;
                case M2Share.sSC_MONPWR:
                    nCMDCode = M2Share.nSC_MONPWR;
                    goto L001;
                case M2Share.sSC_CHANGEMONLEVEL:
                    nCMDCode = M2Share.nSC_CHANGEMONLEVEL;
                    goto L001;
                case M2Share.sSC_CHANGEMONABILITY:
                    nCMDCode = M2Share.nSC_CHANGEMONABILITY;
                    goto L001;
                case M2Share.sSC_RECALCMONABILITY:
                    nCMDCode = M2Share.nSC_RECALCMONABILITY;
                    goto L001;
                case M2Share.sSC_CHANGEMAPMONAPPR:
                    nCMDCode = M2Share.nSC_CHANGEMAPMONAPPR;
                    goto L001;
                case M2Share.sSC_EXITNATION:
                    nCMDCode = M2Share.nSC_EXITNATION;
                    goto L001;
                case M2Share.sSC_JOINNATION:
                    nCMDCode = M2Share.nSC_JOINNATION;
                    goto L001;
                case M2Share.sSC_SETNATIONKING:
                    nCMDCode = M2Share.nSC_SETNATIONKING;
                    goto L001;
                case M2Share.sSC_SETNATIONNAME:
                    nCMDCode = M2Share.nSC_SETNATIONNAME;
                    goto L001;
                case M2Share.sSC_SETNATIONVALUE:
                    nCMDCode = M2Share.nSC_SETNATIONVALUE;
                    goto L001;
                case M2Share.sSC_NATIONSWAR:
                    nCMDCode = M2Share.nSC_NATIONSWAR;
                    goto L001;
                case M2Share.sSC_MAKESHOOTER:
                    nCMDCode = M2Share.nSC_MAKESHOOTER;
                    goto L001;
                case M2Share.sSC_KILLSHOOTER:
                    nCMDCode = M2Share.nSC_KILLSHOOTER;
                    goto L001;
                case M2Share.sSC_LEAVESHOOTER:
                    nCMDCode = M2Share.nSC_LEAVESHOOTER;
                    goto L001;
                case M2Share.sSC_CHARGESHOOTER:
                    nCMDCode = M2Share.nSC_CHARGESHOOTER;
                    goto L001;
                case M2Share.sSC_SETAREAATTR:
                    nCMDCode = M2Share.nSC_SETAREAATTR;
                    goto L001;
                case M2Share.sSC_TESTFLAG:
                    nCMDCode = M2Share.nSC_TESTFLAG;
                    goto L001;
                case M2Share.sSC_APPLYFLAG:
                    nCMDCode = M2Share.nSC_APPLYFLAG;
                    goto L001;
                case M2Share.sSC_PASTEFLAG:
                    nCMDCode = M2Share.nSC_PASTEFLAG;
                    goto L001;
                case M2Share.sSC_GMEXECUTE:
                    nCMDCode = M2Share.nSC_GMEXECUTE;
                    goto L001;
                case M2Share.sSC_MOB:
                    nCMDCode = M2Share.nSC_MOB;
                    goto L001;
                case M2Share.sSC_GUILDCHIEFITEMCOUNT:
                    nCMDCode = M2Share.nSC_GUILDCHIEFITEMCOUNT;
                    goto L001;
                case M2Share.sSC_ADDNAMEDATELIST:
                    nCMDCode = M2Share.nSC_ADDNAMEDATELIST;
                    goto L001;
                case M2Share.sSC_ADDNAMEDATETIMELIST:
                    nCMDCode = M2Share.nSC_ADDNAMEDATETIMELIST;
                    goto L001;
                case M2Share.sSC_DELNAMEDATELIST:
                    nCMDCode = M2Share.nSC_DELNAMEDATELIST;
                    goto L001;
                case M2Share.sSC_MOBFIREBURN:
                    nCMDCode = M2Share.nSC_MOBFIREBURN;
                    goto L001;
                case M2Share.sSC_MESSAGEBOX:
                    nCMDCode = M2Share.nSC_MESSAGEBOX;
                    sParam1 = rawParameterText;
                    sParam2 = string.Empty;
                    sParam3 = string.Empty;
                    sParam4 = string.Empty;
                    sParam5 = string.Empty;
                    sParam6 = string.Empty;
                    sParam7 = string.Empty;
                    sParam8 = string.Empty;
                    sParam9 = string.Empty;
                    goto L001;
                case M2Share.sSC_SETSCRIPTFLAG:
                    nCMDCode = M2Share.nSC_SETSCRIPTFLAG;
                    goto L001;
                case M2Share.sSC_SETAUTOGETEXP:
                    nCMDCode = M2Share.nSC_SETAUTOGETEXP;
                    goto L001;
                case M2Share.sSC_VAR:
                    nCMDCode = M2Share.nSC_VAR;
                    goto L001;
                case M2Share.sSC_LOADVAR:
                    nCMDCode = M2Share.nSC_LOADVAR;
                    goto L001;
                case M2Share.sSC_READ:
                    nCMDCode = M2Share.nSC_READ;
                    goto L001;
                case M2Share.sSC_LOADVALUE:
                    nCMDCode = M2Share.nSC_LOADVALUE;
                    goto L001;
                case M2Share.sSC_SAVEVAR:
                    nCMDCode = M2Share.nSC_SAVEVAR;
                    goto L001;
                case M2Share.sSC_WRITE:
                    nCMDCode = M2Share.nSC_WRITE;
                    goto L001;
                case M2Share.sSC_SAVEVALUE:
                    nCMDCode = M2Share.nSC_SAVEVALUE;
                    goto L001;
                case M2Share.sSC_SAVELOG:
                    nCMDCode = M2Share.nSC_SAVELOG;
                    goto L001;
                case M2Share.sSC_GETLISTSTRING:
                    nCMDCode = M2Share.nSC_GETLISTSTRING;
                    goto L001;
                case M2Share.sSC_CALCVAR:
                    nCMDCode = M2Share.nSC_CALCVAR;
                    goto L001;
                case M2Share.sSC_FORMULATION:
                    nCMDCode = M2Share.nSC_FORMULATION;
                    goto L001;
                case M2Share.sSC_AUTOADDGAMEGOLD:
                    nCMDCode = M2Share.nSC_AUTOADDGAMEGOLD;
                    goto L001;
                case M2Share.sSC_AUTOSUBGAMEGOLD:
                    nCMDCode = M2Share.nSC_AUTOSUBGAMEGOLD;
                    goto L001;
                case M2Share.sSC_RECALLGROUPMEMBERS:
                    nCMDCode = M2Share.nSC_RECALLGROUPMEMBERS;
                    goto L001;
                case M2Share.sSC_CLEARNAMELIST:
                    nCMDCode = M2Share.nSC_CLEARNAMELIST;
                    goto L001;
                case M2Share.sSC_CLEARCACHENAMELIST:
                    nCMDCode = M2Share.nSC_CLEARCACHENAMELIST;
                    goto L001;
                case M2Share.sSC_CHANGENAMECOLOR:
                    nCMDCode = M2Share.nSC_CHANGENAMECOLOR;
                    goto L001;
                case M2Share.sSC_ENABLECMD:
                    nCMDCode = M2Share.nSC_ENABLECMD;
                    goto L001;
                case M2Share.sSC_ENTER_OK:
                    nCMDCode = M2Share.nSC_ENTER_OK;
                    goto L001;
                case M2Share.sSC_ENTER_FAIL:
                    nCMDCode = M2Share.nSC_ENTER_FAIL;
                    goto L001;
                case M2Share.sSC_MONADDITEM:
                    nCMDCode = M2Share.nSC_MONADDITEM;
                    goto L001;
                case M2Share.sSC_CHANGEWEAPONATOM:
                    nCMDCode = M2Share.nSC_CHANGEWEAPONATOM;
                    goto L001;
                case M2Share.sSC_CLEARPASSWORD:
                    nCMDCode = M2Share.nSC_CLEARPASSWORD;
                    goto L001;
                case M2Share.sSC_RENEWLEVEL:
                    nCMDCode = M2Share.nSC_RENEWLEVEL;
                    goto L001;
                case M2Share.sSC_KILLMONEXPRATE:
                    nCMDCode = M2Share.nSC_KILLMONEXPRATE;
                    goto L001;
                case M2Share.sSC_KILLMONBURSTRATE:
                    nCMDCode = M2Share.nSC_KILLMONBURSTRATE;
                    goto L001;
                case M2Share.sSC_LOADMONITEMS:
                    nCMDCode = M2Share.nSC_LOADMONITEMS;
                    goto L001;
                case M2Share.sSC_RESETMONITEMS:
                    nCMDCode = M2Share.nSC_RESETMONITEMS;
                    goto L001;
                case M2Share.sSC_RESETALLMONITEMS:
                    nCMDCode = M2Share.nSC_RESETALLMONITEMS;
                    goto L001;
                case M2Share.sSC_HIGHLEVELKILLMONFIXEXP:
                    nCMDCode = M2Share.nSC_HIGHLEVELKILLMONFIXEXP;
                    goto L001;
                case M2Share.sSC_MAPKILLMONEXPRATE:
                    nCMDCode = M2Share.nSC_MAPKILLMONEXPRATE;
                    goto L001;
                case M2Share.sSC_POWERRATE:
                    nCMDCode = M2Share.nSC_POWERRATE;
                    goto L001;
                case M2Share.sSC_SETBLASTHITRATE:
                    nCMDCode = M2Share.nSC_SETBLASTHITRATE;
                    goto L001;
                case M2Share.sSC_SETGUILDMASTER:
                    nCMDCode = M2Share.nSC_SETGUILDMASTER;
                    goto L001;
                case M2Share.sSC_CHANGEPERMISSION:
                    nCMDCode = M2Share.nSC_CHANGEPERMISSION;
                    goto L001;
                case M2Share.sSC_KILL:
                    nCMDCode = M2Share.nSC_KILL;
                    goto L001;
                case M2Share.sSC_KICK:
                case M2Share.sSC_EXITGAME:
                    nCMDCode = M2Share.nSC_KICK;
                    goto L001;
                case M2Share.sSC_BONUSPOINT:
                    nCMDCode = M2Share.nSC_BONUSPOINT;
                    goto L001;
                case M2Share.sSC_RESTRENEWLEVEL:
                    nCMDCode = M2Share.nSC_RESTRENEWLEVEL;
                    goto L001;
                case M2Share.sSC_GETBACKUPGITEM:
                    nCMDCode = M2Share.nSC_GETBACKUPGITEM;
                    goto L001;
                case M2Share.sSC_SAVEPASSWD:
                    nCMDCode = M2Share.nSC_SAVEPASSWD;
                    goto L001;
                case M2Share.sSC_MOVENPC:
                    nCMDCode = M2Share.nSC_MOVENPC;
                    goto L001;
                case M2Share.sSC_DELMARRY:
                    nCMDCode = M2Share.nSC_DELMARRY;
                    goto L001;
                case M2Share.sSC_CANCELMARRIAGERING:
                    nCMDCode = M2Share.nSC_CANCELMARRIAGERING;
                    goto L001;
                case M2Share.sSC_DIVORCE:
                    nCMDCode = M2Share.nSC_DIVORCE;
                    goto L001;
                case M2Share.sSC_CAPTURESAYING:
                    nCMDCode = M2Share.nSC_CAPTURESAYING;
                    goto L001;
                case M2Share.sSC_DELMASTER:
                    nCMDCode = M2Share.nSC_DELMASTER;
                    goto L001;
                case M2Share.sSC_GETMASTERCOUNT:
                    nCMDCode = M2Share.nSC_GETMASTERCOUNT;
                    goto L001;
                case M2Share.sSC_GETMASTERLIST:
                    nCMDCode = M2Share.nSC_GETMASTERLIST;
                    goto L001;
                case M2Share.sSC_MASTER:
                    nCMDCode = M2Share.nSC_MASTER;
                    goto L001;
                case M2Share.sSC_UNMASTER:
                    nCMDCode = M2Share.nSC_UNMASTER;
                    goto L001;
                case M2Share.sSC_CREDITPOINT:
                    nCMDCode = M2Share.nSC_CREDITPOINT;
                    goto L001;
                case M2Share.sSC_CLEARNEEDITEMS:
                    nCMDCode = M2Share.nSC_CLEARNEEDITEMS;
                    goto L001;
                case M2Share.sSC_CLEARMAKEITEMS:
                    nCMDCode = M2Share.nSC_CLEARMAEKITEMS;
                    goto L001;
                case M2Share.sSC_SETSENDMSGFLAG:
                    nCMDCode = M2Share.nSC_SETSENDMSGFLAG;
                    goto L001;
                case M2Share.sSC_UPGRADEITEMS:
                    nCMDCode = M2Share.nSC_UPGRADEITEMS;
                    goto L001;
                case M2Share.sSC_UPGRADEITEMSEX:
                    nCMDCode = M2Share.nSC_UPGRADEITEMSEX;
                    goto L001;
                case M2Share.sSC_SETITEMSLIGHT:
                    nCMDCode = M2Share.nSC_SETITEMSLIGHT;
                    goto L001;
                case M2Share.sSC_SETITEMSLIGHTEX:
                    nCMDCode = M2Share.nSC_SETITEMSLIGHTEX;
                    goto L001;
                case M2Share.sSC_MONGENEX:
                    nCMDCode = M2Share.nSC_MONGENEX;
                    goto L001;
                case M2Share.sSC_CLEARMAPMON:
                    nCMDCode = M2Share.nSC_CLEARMAPMON;
                    goto L001;
                case M2Share.sSC_SETMAPMODE:
                    nCMDCode = M2Share.nSC_SETMAPMODE;
                    goto L001;
                case M2Share.sSC_KILLSLAVE:
                    nCMDCode = M2Share.nSC_KILLSLAVE;
                    goto L001;
                case M2Share.sSC_KILLCALLMOB:
                    nCMDCode = M2Share.nSC_KILLCALLMOB;
                    goto L001;
                case M2Share.sSC_KILLMAPMON:
                    nCMDCode = M2Share.nSC_KILLMAPMON;
                    goto L001;
                case M2Share.sSC_RANDOMKILLMON:
                    nCMDCode = M2Share.nSC_RANDOMKILLMON;
                    goto L001;
                case M2Share.sSC_CHANGEGENDER:
                    nCMDCode = M2Share.nSC_CHANGEGENDER;
                    goto L001;
                case M2Share.sSC_MAPTING:
                    nCMDCode = M2Share.nSC_MAPTING;
                    goto L001;
                case M2Share.sSC_GUILDRECALL:
                    nCMDCode = M2Share.nSC_GUILDRECALL;
                    goto L001;
                case M2Share.sSC_GETGROUPCOUNT:
                    nCMDCode = M2Share.nSC_GETGROUPCOUNT;
                    goto L001;
                case M2Share.sSC_EXITGROUP:
                    nCMDCode = M2Share.nSC_EXITGROUP;
                    goto L001;
                case M2Share.sSC_DELETEGROUPMENBER:
                    nCMDCode = M2Share.nSC_DELETEGROUPMENBER;
                    goto L001;
                case M2Share.sSC_CREATGROUP:
                    nCMDCode = M2Share.nSC_CREATGROUP;
                    goto L001;
                case M2Share.sSC_GROUPRECALL:
                    nCMDCode = M2Share.nSC_GROUPRECALL;
                    goto L001;
                case M2Share.sSC_MAPMOVER:
                    nCMDCode = M2Share.nSC_MAPMOVER;
                    goto L001;
                case M2Share.sSC_MOVETOGMEMAP:
                case "MOVEMAPPLAY":
                    nCMDCode = M2Share.nSC_MOVETOGMEMAP;
                    goto L001;
                case M2Share.sSC_GROUPMOVE:
                    nCMDCode = M2Share.nSC_GROUPMOVE;
                    goto L001;
                case M2Share.sSC_GROUPMAPMOVE:
                    nCMDCode = M2Share.nSC_GROUPMAPMOVE;
                    goto L001;
                case M2Share.sSC_GROUPADDLIST:
                    nCMDCode = M2Share.nSC_GROUPADDLIST;
                    goto L001;
                case M2Share.sSC_CLEARLIST:
                    nCMDCode = M2Share.nSC_CLEARLIST;
                    goto L001;
                case M2Share.sSC_GROUPMOVEMAP:
                    nCMDCode = M2Share.nSC_GROUPMOVEMAP;
                    goto L001;
                case M2Share.sSC_GUILDMOVE:
                    nCMDCode = M2Share.nSC_GUILDMOVE;
                    goto L001;
                case M2Share.sSC_GUILDMAPMOVE:
                    nCMDCode = M2Share.nSC_GUILDMAPMOVE;
                    goto L001;
                case M2Share.sSC_SAVESLAVES:
                    nCMDCode = M2Share.nSC_SAVESLAVES;
                    goto L001;
                case M2Share.sSC_SETRANDOMNO:
                    nCMDCode = M2Share.nSC_SETRANDOMNO;
                    goto L001;
                case M2Share.sSC_QUERYBAGITEMS:
                case M2Share.sSC_REFRESHBAG:
                    nCMDCode = M2Share.nSC_QUERYBAGITEMS;
                    goto L001;
                case M2Share.sCHECKUSERDATE:
                    nCMDCode = M2Share.nCHECKUSERDATE;
                    goto L001;
                case M2Share.sADDUSERDATE:
                    nCMDCode = M2Share.nADDUSERDATE;
                    goto L001;
                case M2Share.sDELUSERDATE:
                    nCMDCode = M2Share.nDELUSERDATE;
                    goto L001;
                case M2Share.sCheckDiemon:
                    nCMDCode = M2Share.nCheckDiemon;
                    goto L001;
                case M2Share.scheckkillplaymon:
                    nCMDCode = M2Share.ncheckkillplaymon;
                    goto L001;
                case M2Share.sSC_CHECKRANDOMNO:
                    nCMDCode = M2Share.nSC_CHECKRANDOMNO;
                    goto L001;
                case M2Share.sSC_CHECKISONMAP:
                case M2Share.sSC_ISONMAP:
                    nCMDCode = M2Share.nSC_CHECKISONMAP;
                    goto L001;
                case M2Share.sSC_CHECKSIGNMAP:
                    nCMDCode = M2Share.nSC_CHECKSIGNMAP;
                    goto L001;
                case M2Share.sSC_CHECKMASKED:
                    nCMDCode = M2Share.nSC_CHECKMASKED;
                    goto L001;
                case M2Share.sSC_ISSPACELOCK:
                    nCMDCode = M2Share.nSC_ISLOCKSTORAGE;
                    goto L001;
                case M2Share.sSC_CHECKKILLSLAVENAME:
                    nCMDCode = M2Share.nSC_CHECKKILLSLAVENAME;
                    goto L001;
                case M2Share.sSC_CHECKSTATIONTIME:
                    nCMDCode = M2Share.nSC_CHECKSTATIONTIME;
                    goto L001;
                case M2Share.sSC_CHECKRANGEROUPCOUNT:
                    nCMDCode = M2Share.nSC_CHECKRANGEROUPCOUNT;
                    goto L001;
                case M2Share.sSC_CHECKSLAVERANGE:
                    nCMDCode = M2Share.nSC_CHECKSLAVERANGE;
                    goto L001;
                // 检测是否安全区
                case M2Share.sSC_CHECKINSAFEZONE:
                case M2Share.sSC_INSAFEZONE:
                    nCMDCode = M2Share.nSC_CHECKINSAFEZONE;
                    goto L001;
                case M2Share.sSC_KILLBYHUM:
                    nCMDCode = M2Share.nSC_KILLBYHUM;
                    goto L001;
                case M2Share.sSC_CHECKKILLBYHUM:
                    nCMDCode = M2Share.nSC_CHECKKILLBYHUM;
                    goto L001;
                case M2Share.sSC_CHECKBAGITEMS:
                    nCMDCode = M2Share.nSC_CHECKBAGITEMS;
                    goto L001;
                case M2Share.sSC_CACHECHECKBAGITEMS:
                    nCMDCode = M2Share.nSC_CACHECHECKBAGITEMS;
                    goto L001;
                case M2Share.sSC_KILLBYMON:
                    nCMDCode = M2Share.nSC_KILLBYMON;
                    goto L001;
                case M2Share.sSC_ISHIGH:
                    nCMDCode = M2Share.nSC_ISHIGH;
                    goto L001;
                case M2Share.sSC_QUERYVALUE:
                    nCMDCode = M2Share.nSC_QUERYVALUE;
                    goto L001;
                case M2Share.sSC_QUERYITEMDLG:
                    nCMDCode = M2Share.nSC_QUERYITEMDLG;
                    goto L001;
                case M2Share.sSC_QUERYUSERSTATE:
                    nCMDCode = M2Share.nSC_QUERYUSERSTATE;
                    goto L001;
                case M2Share.sSC_QUERYUSERSTATEEX:
                    nCMDCode = M2Share.nSC_QUERYUSERSTATEEX;
                    goto L001;
                case M2Share.sSC_STOPQUERYUSERSTATE:
                    nCMDCode = M2Share.nSC_STOPQUERYUSERSTATE;
                    goto L001;
                case M2Share.sSC_UPGRADEDLGITEM:
                    nCMDCode = M2Share.nSC_UPGRADEDLGITEM;
                    goto L001;
                case M2Share.sSC_GETDLGITEMVALUE:
                    nCMDCode = M2Share.nSC_GETDLGITEMVALUE;
                    goto L001;
                case M2Share.sSC_GETITEMADDVALUE:
                    nCMDCode = M2Share.nSC_GETITEMADDVALUE;
                    goto L001;
                case M2Share.sSC_GETITEMFIELDVALUE:
                    nCMDCode = M2Share.nSC_GETITEMFIELDVALUE;
                    goto L001;
                case M2Share.sSC_GETDBITEMFIELDVALUE:
                    nCMDCode = M2Share.nSC_GETDBITEMFIELDVALUE;
                    goto L001;
                case M2Share.sSC_GETDBIDXITEMFIELDVALUE:
                    nCMDCode = M2Share.nSC_GETDBIDXITEMFIELDVALUE;
                    goto L001;
                case M2Share.sSC_GETALLDBITEMFIELDVALUE:
                    nCMDCode = M2Share.nSC_GETALLDBITEMFIELDVALUE;
                    goto L001;
                case M2Share.sSC_GETITEMREMAININGTIME:
                    nCMDCode = M2Share.nSC_GETITEMREMAININGTIME;
                    goto L001;
                case M2Share.sSC_GETITEMTRAININGCOUNT:
                    nCMDCode = M2Share.nSC_GETITEMTRAININGCOUNT;
                    goto L001;
                case M2Share.sSC_GETMAGICINFO:
                    nCMDCode = M2Share.nSC_GETMAGICINFO;
                    goto L001;
                case M2Share.sSC_GETDBMAGICIDFIELDVALUE:
                    nCMDCode = M2Share.nSC_GETDBMAGICIDFIELDVALUE;
                    goto L001;
                case M2Share.sSC_GETDBMAGICFIELDVALUE:
                    nCMDCode = M2Share.nSC_GETDBMAGICFIELDVALUE;
                    goto L001;
                case M2Share.sSC_GETDBMONSTERFIELDVALUE:
                    nCMDCode = M2Share.nSC_GETDBMONSTERFIELDVALUE;
                    goto L001;
                case M2Share.sSC_GETNODROPITEMCOUNT:
                    nCMDCode = M2Share.nSC_GETNODROPITEMCOUNT;
                    goto L001;
                case M2Share.sSC_SETNODROPITEMCOUNT:
                    nCMDCode = M2Share.nSC_SETNODROPITEMCOUNT;
                    goto L001;
                case M2Share.sSC_GETPLAYINFO:
                    nCMDCode = M2Share.nSC_GETPLAYINFO;
                    goto L001;
                case M2Share.sSC_GETSKILLCD:
                    nCMDCode = M2Share.nSC_GETSKILLCD;
                    goto L001;
                case M2Share.sSC_GETSKILLPOWER:
                    nCMDCode = M2Share.nSC_GETSKILLPOWER;
                    goto L001;
                case M2Share.sSC_GETSKILLDECCD:
                    nCMDCode = M2Share.nSC_GETSKILLDECCD;
                    goto L001;
                case M2Share.sSC_SETSKILLDECCD:
                    nCMDCode = M2Share.nSC_SETSKILLDECCD;
                    goto L001;
                case M2Share.sSC_SETSKILLPOWER:
                    nCMDCode = M2Share.nSC_SETSKILLPOWER;
                    goto L001;
                case M2Share.sSC_SETSKILL58ATTACKCOUNT:
                    nCMDCode = M2Share.nSC_SETSKILL58ATTACKCOUNT;
                    goto L001;
                case M2Share.sSC_SETMAGICEFFECT:
                    nCMDCode = M2Share.nSC_SETMAGICEFFECT;
                    goto L001;
                case M2Share.sSC_GETUSERNAME:
                    nCMDCode = M2Share.nSC_GETUSERNAME;
                    goto L001;
                case M2Share.sSC_GETBAGITEMCOUNT:
                    nCMDCode = M2Share.nSC_GETBAGITEMCOUNT;
                    goto L001;
                case M2Share.sSC_DELBOXITEM:
                    nCMDCode = M2Share.nSC_DELBOXITEM;
                    goto L001;
                case M2Share.sSC_GIVEBOXITEM:
                    nCMDCode = M2Share.nSC_GIVEBOXITEM;
                    goto L001;
                case M2Share.sSC_RETURNBOXITEM:
                    nCMDCode = M2Share.nSC_RETURNBOXITEM;
                    goto L001;
                case M2Share.sSC_SETUPGRADEITEM:
                    nCMDCode = M2Share.nSC_SETUPGRADEITEM;
                    goto L001;
                case M2Share.sSC_SETUPGRADEFAIL:
                    nCMDCode = M2Share.nSC_SETUPGRADEFAIL;
                    goto L001;
                case M2Share.sSC_STOPWEAPONBROKEN:
                    nCMDCode = M2Share.nSC_STOPWEAPONBROKEN;
                    goto L001;
                case M2Share.sSC_STOPWEAPONCURSE:
                    nCMDCode = M2Share.nSC_STOPWEAPONCURSE;
                    goto L001;
                case M2Share.sSC_GIVEBOXITEMEX:
                    nCMDCode = M2Share.nSC_GIVEBOXITEMEX;
                    goto L001;
                case M2Share.sSC_UNALLOWITEMINTOBOX:
                    nCMDCode = M2Share.nSC_UNALLOWITEMINTOBOX;
                    goto L001;
                case M2Share.sSC_GIVEFULLBEAD:
                    nCMDCode = M2Share.nSC_GIVEFULLBEAD;
                    goto L001;
                case M2Share.sSC_TAKEFULLBEAD:
                    nCMDCode = M2Share.nSC_TAKEFULLBEAD;
                    goto L001;
                case M2Share.sSC_GIVEONITEM:
                    nCMDCode = M2Share.nSC_GIVEONITEM;
                    goto L001;
                case M2Share.sSC_TAKEDLGITEM:
                    nCMDCode = M2Share.nSC_TAKEDLGITEM;
                    goto L001;
                case M2Share.sSC_RECLAIMITEM:
                    nCMDCode = M2Share.nSC_RECLAIMITEM;
                    goto L001;
                case M2Share.sSC_OPENUPGRADEDLG:
                case M2Share.sSC_OPENUPGRADEDIALOG:
                    nCMDCode = M2Share.nSC_OPENUPGRADEDLG;
                    goto L001;
                case M2Share.sSC_OPENITEMBOXEX:
                    nCMDCode = M2Share.nSC_OPENITEMBOXEX;
                    goto L001;
                case M2Share.sSC_OPENBOOK:
                    nCMDCode = M2Share.nSC_OPENBOOK;
                    goto L001;
                case M2Share.sSC_OPENBOX:
                    nCMDCode = M2Share.nSC_OPENBOX;
                    goto L001;
                case M2Share.sSC_OPENHUMDLG:
                    nCMDCode = M2Share.nSC_OPENHUMDLG;
                    goto L001;
                case M2Share.sSC_OPENHERODLG:
                    nCMDCode = M2Share.nSC_OPENHERODLG;
                    goto L001;
                case M2Share.sSC_OPENBOOKS:
                    nCMDCode = M2Share.nSC_OPENBOOKS;
                    goto L001;
                case M2Share.sSC_OPENDRAGONBOX:
                    nCMDCode = M2Share.nSC_OPENDRAGONBOX;
                    goto L001;
                case M2Share.sSC_OPENMISSIONDLG:
                    nCMDCode = M2Share.nSC_OPENMISSIONDLG;
                    goto L001;
                case M2Share.sSC_REFRESHMISSPAGE:
                    nCMDCode = M2Share.nSC_REFRESHMISSPAGE;
                    goto L001;
                case M2Share.sSC_OPENDLG:
                    nCMDCode = M2Share.nSC_OPENDLG;
                    goto L001;
                case M2Share.sSC_OPENPLAYDRINK:
                    nCMDCode = M2Share.nSC_OPENPLAYDRINK;
                    goto L001;
                case M2Share.sSC_PLAYDRINKMSG:
                    nCMDCode = M2Share.nSC_PLAYDRINKMSG;
                    goto L001;
                case M2Share.sSC_CLOSEDRINK:
                    nCMDCode = M2Share.nSC_CLOSEDRINK;
                    goto L001;
                case M2Share.sSC_SHOWGODBLESS:
                    nCMDCode = M2Share.nSC_SHOWGODBLESS;
                    goto L001;
                case M2Share.sSC_OPENGODBLESS:
                    nCMDCode = M2Share.nSC_OPENGODBLESS;
                    goto L001;
                case M2Share.sSC_CLOSEGODBLESS:
                    nCMDCode = M2Share.nSC_CLOSEGODBLESS;
                    goto L001;
                case M2Share.sSC_SETSNDACASKET:
                    nCMDCode = M2Share.nSC_SETSNDACASKET;
                    goto L001;
                case M2Share.sSC_CANMOVEECTYPE:
                    nCMDCode = M2Share.nSC_CANMOVEECTYPE;
                    goto L001;
                case M2Share.sSC_CREATEECTYPE:
                    nCMDCode = M2Share.nSC_CREATEECTYPE;
                    goto L001;
                case M2Share.sSC_MOVEECTYPE:
                    nCMDCode = M2Share.nSC_MOVEECTYPE;
                    goto L001;
                case M2Share.sSC_MOVEGROUPECTYPE:
                    nCMDCode = M2Share.nSC_MOVEGROUPECTYPE;
                    goto L001;
                case M2Share.sSC_MOBECTYPEMON:
                    nCMDCode = M2Share.nSC_MOBECTYPEMON;
                    goto L001;
                case M2Share.sSC_TAKEONITEM:
                case "TAKEON":
                case "AUTOTAKEONITEM":
                    nCMDCode = M2Share.nSC_TAKEONITEM;
                    goto L001;
                case M2Share.sSC_STOPTAKEON:
                    nCMDCode = M2Share.nSC_STOPTAKEON;
                    goto L001;
                case M2Share.sSC_STOPTAKEOFF:
                    nCMDCode = M2Share.nSC_STOPTAKEOFF;
                    goto L001;
                case M2Share.sSC_STOPDEALTRY:
                    nCMDCode = M2Share.nSC_STOPDEALTRY;
                    goto L001;
                case M2Share.sSC_STOPUSEBEAD:
                case "STOPUSEEXPSPIRITBEADS":
                    nCMDCode = M2Share.nSC_STOPUSEBEAD;
                    goto L001;
                case M2Share.sSC_STOPDROPITEM:
                    nCMDCode = M2Share.nSC_STOPDROPITEM;
                    goto L001;
                case M2Share.sSC_STOPSHOPITEM:
                    nCMDCode = M2Share.nSC_STOPSHOPITEM;
                    goto L001;
                case M2Share.sSC_STOPBUYUSERITEM:
                    nCMDCode = M2Share.nSC_STOPBUYUSERITEM;
                    goto L001;
                case M2Share.sSC_STOPAUCTIONBUY:
                    nCMDCode = M2Share.nSC_STOPAUCTIONBUY;
                    goto L001;
                case M2Share.sSC_SETUSERITEMSETTLED:
                    nCMDCode = M2Share.nSC_SETUSERITEMSETTLED;
                    goto L001;
                case M2Share.sSC_STOPSTORAGEITEM:
                    nCMDCode = M2Share.nSC_STOPSTORAGEITEM;
                    goto L001;
                case M2Share.sSC_STOPTELEPORT:
                    nCMDCode = M2Share.nSC_STOPTELEPORT;
                    goto L001;
                case M2Share.sSC_FORBIDMYSHOP:
                    nCMDCode = M2Share.nSC_FORBIDMYSHOP;
                    goto L001;
                case M2Share.sSC_STOPEXITGUILD:
                    nCMDCode = M2Share.nSC_STOPEXITGUILD;
                    goto L001;
                case M2Share.sSC_STOPHUMANJOINGUILD:
                    nCMDCode = M2Share.nSC_STOPHUMANJOINGUILD;
                    goto L001;
                case M2Share.sSC_GETUSERITEMNAME:
                    nCMDCode = M2Share.nSC_GETUSERITEMNAME;
                    goto L001;
                case M2Share.sSC_TAKEOFFITEM:
                case "AUTOTAKEOFFITEM":
                case "TAKEEX":
                    nCMDCode = M2Share.nSC_TAKEOFFITEM;
                    goto L001;
                case M2Share.sSC_CHECKREPAIRALLGOLD:
                    nCMDCode = M2Share.nSC_CHECKREPAIRALLGOLD;
                    goto L001;
                case M2Share.sSC_GETREPAIRCOST:
                    nCMDCode = M2Share.nSC_GETREPAIRCOST;
                    goto L001;
                case M2Share.sSC_REPAIRITEM:
                    nCMDCode = M2Share.nSC_REPAIRITEM;
                    goto L001;
                case M2Share.sSC_RECALLHUMAN:
                    nCMDCode = M2Share.nSC_RECALLHUMAN;
                    goto L001;
                case M2Share.sSC_REGOTO:
                    nCMDCode = M2Share.nSC_REGOTO;
                    goto L001;
                case M2Share.sSC_SENDMOVEMSG:
                    nCMDCode = M2Share.nSC_SENDMOVEMSG;
                    goto L001;
                case M2Share.sSC_SUPERMOVEMSG:
                    nCMDCode = M2Share.nSC_SUPERMOVEMSG;
                    goto L001;
                case M2Share.sSC_TAKEMINE:
                    nCMDCode = M2Share.nSC_TAKEMINE;
                    goto L001;
                case M2Share.sSC_TAKEITEMLIST:
                    nCMDCode = M2Share.nSC_TAKEITEMLIST;
                    goto L001;
                case M2Share.sSC_CANUSEITEM:
                    nCMDCode = M2Share.nSC_CANUSEITEM;
                    goto L001;
                case M2Share.sSC_CHANGEITEMVALUE:
                case "CHANGEITEMADDVALUE":
                    nCMDCode = M2Share.nSC_CHANGEITEMVALUE;
                    goto L001;
                case M2Share.sSC_CHANGEITEMNEWADDVALUE:
                    nCMDCode = M2Share.nSC_CHANGEITEMNEWADDVALUE;
                    goto L001;
                case M2Share.sSC_SETNEWITEMVALUE:
                    nCMDCode = M2Share.nSC_SETNEWITEMVALUE;
                    goto L001;
                case M2Share.sSC_SETCUSTOMITEMVALUE:
                    nCMDCode = M2Share.nSC_SETCUSTOMITEMVALUE;
                    goto L001;
                case M2Share.sSC_SETCUSTOMITEMABIL:
                    nCMDCode = M2Share.nSC_SETCUSTOMITEMABIL;
                    goto L001;
                case M2Share.sSC_SETCUSTOMITEMPROGRESSBAR:
                    nCMDCode = M2Share.nSC_SETCUSTOMITEMPROGRESSBAR;
                    goto L001;
                case M2Share.sSC_SETCUSTOMITEMPROGRESSBARVALUE:
                    nCMDCode = M2Share.nSC_SETCUSTOMITEMPROGRESSBARVALUE;
                    goto L001;
                case M2Share.sSC_SETCUSTOMITEMTEXT:
                    nCMDCode = M2Share.nSC_SETCUSTOMITEMTEXT;
                    goto L001;
                case M2Share.sSC_SETCUSTOMITEMTEXTCOLOR:
                    nCMDCode = M2Share.nSC_SETCUSTOMITEMTEXTCOLOR;
                    goto L001;
                case M2Share.sSC_SETNEWITEMVALUEEX:
                    nCMDCode = M2Share.nSC_SETNEWITEMVALUEEX;
                    goto L001;
                case M2Share.sSC_CHANGEITEMS:
                case "CHANGEITEMNAMECOLOR":
                    nCMDCode = M2Share.nSC_CHANGEITEMS;
                    goto L001;
                case M2Share.sSC_CHANGEITEMDURA:
                    nCMDCode = M2Share.nSC_CHANGEITEMDURA;
                    goto L001;
                case M2Share.sSC_CHANGEITEMINDEX:
                    nCMDCode = M2Share.nSC_CHANGEITEMINDEX;
                    goto L001;
                case M2Share.sSC_BINDBAGITEM:
                case "SETITEMBIND":
                    nCMDCode = M2Share.nSC_BINDBAGITEM;
                    goto L001;
                case M2Share.sSC_RANDOMUPGRADEITEM:
                    nCMDCode = M2Share.nSC_RANDOMUPGRADEITEM;
                    goto L001;
                case M2Share.sSC_CHANGEITEMTRAININGCOUNT:
                    nCMDCode = M2Share.nSC_CHANGEITEMTRAININGCOUNT;
                    goto L001;
                case M2Share.sSC_CHANGEITEMUPGRADECOUNT:
                case M2Share.sSC_CHANGEUSEITEMSTARSLEVEL:
                    nCMDCode = M2Share.nSC_CHANGEUSEITEMSTARSLEVEL;
                    goto L001;
                case M2Share.sSC_CHANGEBAGITEMSTARSLEVEL:
                    nCMDCode = M2Share.nSC_CHANGEBAGITEMSTARSLEVEL;
                    goto L001;
                case M2Share.sSC_CLEARSTONEUPGRADE:
                    nCMDCode = M2Share.nSC_CLEARSTONEUPGRADE;
                    goto L001;
                case M2Share.sSC_ACTVARLIST:
                case "SORTVARTOLIST":
                    nCMDCode = M2Share.nSC_ACTVARLIST;
                    goto L001;
                case M2Share.sSC_SORTHUMVARTOLIST:
                    nCMDCode = M2Share.nSC_SORTHUMVARTOLIST;
                    goto L001;
                case M2Share.sSC_SORTHUMVARTOLISTEX:
                    nCMDCode = M2Share.nSC_SORTHUMVARTOLISTEX;
                    goto L001;
                case M2Share.sSC_DUMMYLOGON:
                    nCMDCode = M2Share.nSC_DUMMYLOGON;
                    goto L001;
                case M2Share.sSC_AILOGON:
                    nCMDCode = M2Share.nSC_AILOGON;
                    goto L001;
                case M2Share.sSC_AILOGONEX:
                    nCMDCode = M2Share.nSC_AILOGONEX;
                    goto L001;
                case M2Share.sSC_SETDUMMYCONFIGFILENAME:
                    nCMDCode = M2Share.nSC_SETDUMMYCONFIGFILENAME;
                    goto L001;
                case M2Share.sSC_LOADDUMMYCONFIGFILE:
                    nCMDCode = M2Share.nSC_LOADDUMMYCONFIGFILE;
                    goto L001;
                case M2Share.sSC_SETDUMMYPICKITEM:
                    nCMDCode = M2Share.nSC_SETDUMMYPICKITEM;
                    goto L001;
                case M2Share.sSC_SETDUMMYPICKITEMFILE:
                    nCMDCode = M2Share.nSC_SETDUMMYPICKITEMFILE;
                    goto L001;
                case M2Share.sSC_SETDUMMYHERONAME:
                    nCMDCode = M2Share.nSC_SETDUMMYHERONAME;
                    goto L001;
                case M2Share.sSC_DELNPC:
                    nCMDCode = M2Share.nSC_DELNPC;
                    goto L001;
                case M2Share.sSC_TIMEOPEN:
                    nCMDCode = M2Share.nSC_TIMEOPEN;
                    goto L001;
                case M2Share.sSC_TIMECLOSE:
                    nCMDCode = M2Share.nSC_TIMECLOSE;
                    goto L001;
                case M2Share.sSC_ADDFUNITEMDURA:
                    nCMDCode = M2Share.nSC_ADDFUNITEMDURA;
                    goto L001;
                case M2Share.sSC_DUMMYSTART:
                    nCMDCode = M2Share.nSC_DUMMYSTART;
                    goto L001;
                case M2Share.sSC_DUMMYSTOP:
                    nCMDCode = M2Share.nSC_DUMMYSTOP;
                    goto L001;
                case M2Share.sSC_AISTART:
                    nCMDCode = M2Share.nSC_AISTART;
                    goto L001;
                case M2Share.sSC_AISTOP:
                    nCMDCode = M2Share.nSC_AISTOP;
                    goto L001;
                case M2Share.sSC_DUMMYAUTOTARGET:
                    nCMDCode = M2Share.nSC_DUMMYAUTOTARGET;
                    goto L001;
                case M2Share.sSC_AUTOUSEMAGIC:
                    nCMDCode = M2Share.nSC_AUTOUSEMAGIC;
                    goto L001;
                case M2Share.sSC_STOPAUTOUSEMAGIC:
                    nCMDCode = M2Share.nSC_STOPAUTOUSEMAGIC;
                    goto L001;
                case M2Share.sSC_STOPM2MAKEMON:
                    nCMDCode = M2Share.nSC_STOPM2MAKEMON;
                    goto L001;
                case M2Share.sSC_AUTOGOTOXY:
                    nCMDCode = M2Share.nSC_AUTOGOTOXY;
                    goto L001;
                case M2Share.sSC_GOTONOW:
                    nCMDCode = M2Share.nSC_GOTONOW;
                    goto L001;
                case M2Share.sSC_GETCALLMOB:
                    nCMDCode = M2Share.nSC_GETCALLMOB;
                    goto L001;
                case M2Share.sSC_LINKPICKUPITEM:
                    nCMDCode = M2Share.nSC_LINKPICKUPITEM;
                    goto L001;
                case M2Share.sSC_FORCEPICKITEM:
                    nCMDCode = M2Share.nSC_FORCEPICKITEM;
                    goto L001;
                case M2Share.sSC_OPENAUTOPICKITEM:
                    nCMDCode = M2Share.nSC_OPENAUTOPICKITEM;
                    goto L001;
                case M2Share.sSC_CLOSEAUTOPICKITEM:
                    nCMDCode = M2Share.nSC_CLOSEAUTOPICKITEM;
                    goto L001;
                case M2Share.sSC_OPENAUTOUSEPICKITEM:
                    nCMDCode = M2Share.nSC_OPENAUTOUSEPICKITEM;
                    goto L001;
                case M2Share.sSC_CLOSEAUTOUSEPICKITEM:
                    nCMDCode = M2Share.nSC_CLOSEAUTOUSEPICKITEM;
                    goto L001;
                case M2Share.sSC_ENABLEUSECLIENTPICKITEMS:
                    nCMDCode = M2Share.nSC_ENABLEUSECLIENTPICKITEMS;
                    goto L001;
                case M2Share.sSC_NOAUTORANGEPICKITEM:
                    nCMDCode = M2Share.nSC_NOAUTORANGEPICKITEM;
                    goto L001;
                case M2Share.sSC_LINKGIVEITEM:
                    nCMDCode = M2Share.nSC_LINKGIVEITEM;
                    goto L001;
                case M2Share.sSC_CLEARLINKITEM:
                    nCMDCode = M2Share.nSC_CLEARLINKITEM;
                    goto L001;
                case M2Share.sSC_GIVEFOUNDRYITEM:
                    nCMDCode = M2Share.nSC_GIVEFOUNDRYITEM;
                    goto L001;
                case M2Share.sSC_SHOWFOUNDRYITEM:
                    nCMDCode = M2Share.nSC_SHOWFOUNDRYITEM;
                    goto L001;
                case M2Share.sSC_CHANGERANGEMONPOS:
                case "MOVEMONTOPOS":
                    nCMDCode = M2Share.nSC_CHANGERANGEMONPOS;
                    goto L001;
                case M2Share.sSC_ADDRANDOMMAPGATE:
                    nCMDCode = M2Share.nSC_ADDRANDOMMAPGATE;
                    goto L001;
                case M2Share.sSC_DELRANDOMMAPGATE:
                    nCMDCode = M2Share.nSC_DELRANDOMMAPGATE;
                    goto L001;
                case M2Share.sSC_GETRANDOMMAPGATE:
                    nCMDCode = M2Share.nSC_GETRANDOMMAPGATE;
                    goto L001;
                case M2Share.sSC_ADDMAPGATE:
                    nCMDCode = M2Share.nSC_ADDMAPGATE;
                    goto L001;
                case M2Share.sSC_DELMAPGATE:
                    nCMDCode = M2Share.nSC_DELMAPGATE;
                    goto L001;
                case M2Share.sSC_GETMAPGATE:
                    nCMDCode = M2Share.nSC_GETMAPGATE;
                    goto L001;
                case M2Share.sSC_GETMAPROUTEINFO:
                    nCMDCode = M2Share.nSC_GETMAPROUTEINFO;
                    goto L001;
                case M2Share.sSC_CHALLENGMAPMOVE:
                    nCMDCode = M2Share.nSC_CHALLENGMAPMOVE;
                    goto L001;
                case M2Share.sSC_DISSOLUTIONGUILD:
                    nCMDCode = M2Share.nSC_DISSOLUTIONGUILD;
                    goto L001;
                case M2Share.sSC_CHANGEGUILDMASTER:
                    nCMDCode = M2Share.nSC_CHANGEGUILDMASTER;
                    goto L001;
                case M2Share.sSC_LOCK:
                    nCMDCode = M2Share.nSC_LOCK;
                    goto L001;
                case M2Share.sSC_UNLOCK:
                    nCMDCode = M2Share.nSC_UNLOCK;
                    goto L001;
                case M2Share.sSC_GOTOLABEL:
                    nCMDCode = M2Share.nSC_GOTOLABEL;
                    goto L001;
                case M2Share.sSC_GOTOLABELEX:
                    nCMDCode = M2Share.nSC_GOTOLABELEX;
                    goto L001;
                case M2Share.sSC_HCALL:
                    nCMDCode = M2Share.nSC_HCALL;
                    goto L001;
                case M2Share.sSC_ADDGUILDNAMEDATELIST:
                    nCMDCode = M2Share.nSC_ADDGUILDNAMEDATELIST;
                    goto L001;
                case M2Share.sSC_DELGUILDNAMEDATELIST:
                    nCMDCode = M2Share.nSC_DELGUILDNAMEDATELIST;
                    goto L001;
                case M2Share.sSC_GUILDMEMBERMAXLIMIT:
                case "CHANGEGUILDMEMBERMAXLIMITCOUNT":
                case "ADDGUILDMEMBERCOUNT":
                    nCMDCode = M2Share.nSC_GUILDMEMBERMAXLIMIT;
                    goto L001;
                case M2Share.sSC_SHOWRANKLEVLNAME:
                    nCMDCode = M2Share.nSC_SHOWRANKLEVLNAME;
                    goto L001;
                case M2Share.sSC_LOADROBOTCONFIG:
                    nCMDCode = M2Share.nSC_LOADROBOTCONFIG;
                    goto L001;
                case M2Share.sSC_ADDGUILDMEMBER:
                    nCMDCode = M2Share.nSC_ADDGUILDMEMBER;
                    goto L001;
                case M2Share.sSC_DELGUILDMEMBER:
                    nCMDCode = M2Share.nSC_DELGUILDMEMBER;
                    goto L001;
                case M2Share.sSC_SENDDELAYMSG:
                    nCMDCode = M2Share.nSC_SENDDELAYMSG;
                    goto L001;
                case M2Share.sSC_CHANGEHEARMSGCOLOR:
                    nCMDCode = M2Share.nSC_CHANGEHEARMSGCOLOR;
                    goto L001;
                case M2Share.sSC_CREATEGROUPFAIL:
                    nCMDCode = M2Share.nSC_CREATEGROUPFAIL;
                    goto L001;
                case M2Share.sSC_ABILITYADD:
                    nCMDCode = M2Share.nSC_ABILITYADD;
                    goto L001;
                case M2Share.sSC_HABILITYADD:
                    nCMDCode = M2Share.nSC_HABILITYADD;
                    goto L001;
                case M2Share.sSC_OFFLINEPLAY:
                    nCMDCode = M2Share.nSC_OFFLINEPLAY;
                    goto L001;
                case M2Share.sSC_SETOFFLINEPLAY:
                    nCMDCode = M2Share.nSC_SETOFFLINEPLAY;
                    goto L001;
                case M2Share.sSC_OffLine:
                case "OFFLINEPLAYEX":
                    nCMDCode = M2Share.nSC_OffLine;
                    goto L001;
                case M2Share.sSC_REPAIRALL:
                case "ACTREPAIRALL":
                    nCMDCode = M2Share.nSC_REPAIRALL;
                    goto L001;
                case M2Share.sSC_TINGCASTLEVISITOR:
                    nCMDCode = M2Share.nSC_TINGCASTLEVISITOR;
                    goto L001;
                case M2Share.sSC_CLEARCASTLEOWNER:
                    nCMDCode = M2Share.nSC_CLEARCASTLEOWNER;
                    goto L001;
                case M2Share.sSC_USEREMERGENCYCLOSE:
                case "LOGOUT":
                    nCMDCode = M2Share.nSC_USEREMERGENCYCLOSE;
                    goto L001;
                case "OPENSHOPDLG":
                case "OPENSNDASHOPDLG":
                case "OPENUSERSHOP":
                case "OPENGAMESHOPDLG":
                case M2Share.sSC_OPENUSERMARKET:
                    nCMDCode = M2Share.nSC_OPENUSERMARKET;
                    goto L001;
                case M2Share.sSC_CREATEMYSHOP:
                    nCMDCode = M2Share.nSC_CREATEMYSHOP;
                    goto L001;
                case M2Share.sSC_SHOPSTALL:
                    nCMDCode = M2Share.nSC_SHOPSTALL;
                    goto L001;
                case M2Share.sSC_HEROM2ADDUSERITEM:
                    nCMDCode = M2Share.nSC_HEROM2ADDUSERITEM;
                    goto L001;
                case M2Share.sSC_HEROM2DELUSERITEM:
                    nCMDCode = M2Share.nSC_HEROM2DELUSERITEM;
                    goto L001;
                case M2Share.sSC_HEROM2STARTSHOPSTALL:
                    nCMDCode = M2Share.nSC_HEROM2STARTSHOPSTALL;
                    goto L001;
                case M2Share.sSC_HEROM2STOPSHOPSTALL:
                    nCMDCode = M2Share.nSC_HEROM2STOPSHOPSTALL;
                    goto L001;
                case M2Share.sSC_SETTYPEUSERMARKET:
                    nCMDCode = M2Share.nSC_SETTYPEUSERMARKET;
                    goto L001;
                case M2Share.sSC_CHECKSOLDITEMSUSERMARKET:
                    nCMDCode = M2Share.nSC_CHECKSOLDITEMSUSERMARKET;
                    goto L001;
                case M2Share.sSC_SETGMEMAP:
                    nCMDCode = M2Share.nSC_SETGMEMAP;
                    goto L001;
                case M2Share.sSC_SETGMEPOINT:
                    nCMDCode = M2Share.nSC_SETGMEPOINT;
                    goto L001;
                case M2Share.sSC_SETGMETIME:
                    nCMDCode = M2Share.nSC_SETGMETIME;
                    goto L001;
                case M2Share.sSC_STARTNEWGME:
                    nCMDCode = M2Share.nSC_STARTNEWGME;
                    goto L001;
                case M2Share.sSC_FINISHGME:
                    nCMDCode = M2Share.nSC_FINISHGME;
                    goto L001;
                case M2Share.sSC_CONTINUEGME:
                    nCMDCode = M2Share.nSC_CONTINUEGME;
                    goto L001;
                case M2Share.sSC_SETGMEPLAYTIME:
                    nCMDCode = M2Share.nSC_SETGMEPLAYTIME;
                    goto L001;
                case M2Share.sSC_SETGMEPAUSETIME:
                    nCMDCode = M2Share.nSC_SETGMEPAUSETIME;
                    goto L001;
                case M2Share.sSC_SETGMELIMITUSER:
                    nCMDCode = M2Share.nSC_SETGMELIMITUSER;
                    goto L001;
                case M2Share.sSC_SETEVENTMAP:
                    nCMDCode = M2Share.nSC_SETEVENTMAP;
                    goto L001;
                case M2Share.sSC_RESETEVENTMAP:
                    nCMDCode = M2Share.nSC_RESETEVENTMAP;
                    goto L001;
                case M2Share.sSC_TESTREFINEPOINTS:
                    nCMDCode = M2Share.nSC_TESTREFINEPOINTS;
                    goto L001;
                case M2Share.sSC_TESTREFINEACCESSORIES:
                    nCMDCode = M2Share.nSC_TESTREFINEACCESSORIES;
                    goto L001;
                case M2Share.sSC_REFINEACCESSORIES:
                    nCMDCode = M2Share.nSC_REFINEACCESSORIES;
                    goto L001;
                case M2Share.sSC_SETSHOWITEMMSG:
                    nCMDCode = M2Share.nSC_SETSHOWITEMMSG;
                    goto L001;
                case M2Share.sSC_SETSHOPITEMPRICERATE:
                    nCMDCode = M2Share.nSC_SETSHOPITEMPRICERATE;
                    goto L001;
                case M2Share.sSC_SETEVENTDAMAGE:
                    nCMDCode = M2Share.nSC_SETEVENTDAMAGE;
                    goto L001;
                case M2Share.sSC_SNOW:
                    nCMDCode = M2Share.nSC_SNOW;
                    goto L001;
                case M2Share.sSC_GETDUELITEMS:
                    nCMDCode = M2Share.nSC_GETDUELITEMS;
                    goto L001;
                case M2Share.sSC_PLAYSOUND:
                case M2Share.sSC_PLAYMP3:
                case M2Share.sSC_PLAYMUSIC:
                case M2Share.sSC_PLAYMUSICEX:
                    nCMDCode = M2Share.nSC_PLAYSOUND;
                    goto L001;
                case M2Share.sSC_PLAYEFFECT:
                    nCMDCode = M2Share.nSC_PLAYEFFECT;
                    goto L001;
                case M2Share.sSC_CLEARPLAYEFFECT:
                    nCMDCode = M2Share.nSC_CLEARPLAYEFFECT;
                    goto L001;
                case M2Share.sSC_STOPPLAYEFFECT:
                    nCMDCode = M2Share.nSC_STOPPLAYEFFECT;
                    goto L001;
                case M2Share.sSC_SCREENEFFECT:
                    nCMDCode = M2Share.nSC_SCREENEFFECT;
                    goto L001;
                case M2Share.sSC_CLEARSCREENEFFECT:
                    nCMDCode = M2Share.nSC_CLEARSCREENEFFECT;
                    goto L001;
                case M2Share.sSC_STOPSCREENEFFECT:
                    nCMDCode = M2Share.nSC_STOPSCREENEFFECT;
                    goto L001;
                case M2Share.sSC_PLAYSOUNDEXT:
                    nCMDCode = M2Share.nSC_PLAYSOUNDEXT;
                    goto L001;
                case M2Share.sSC_STOPSOUND:
                    nCMDCode = M2Share.nSC_STOPSOUND;
                    goto L001;
                case M2Share.sSC_SCENESHAKE:
                    nCMDCode = M2Share.nSC_SCENESHAKE;
                    goto L001;
                case M2Share.sSC_PRINTUSETIME:
                    nCMDCode = M2Share.nSC_PRINTUSETIME;
                    goto L001;
                case M2Share.sSC_VIBRATION:
                    nCMDCode = M2Share.nSC_VIBRATION;
                    goto L001;
                case M2Share.sSC_GETCHALLENGEBAKITEM:
                    nCMDCode = M2Share.nSC_GETCHALLENGEBAKITEM;
                    goto L001;
                case M2Share.sOPENYBDEAL:
                    nCMDCode = M2Share.nOPENYBDEAL;
                    goto L001;
                case M2Share.sQUERYYBSELL:
                    nCMDCode = M2Share.nQUERYYBSELL;
                    goto L001;
                case M2Share.sQUERYYBDEAL:
                    nCMDCode = M2Share.nQUERYYBDEAL;
                    goto L001;
                case M2Share.sDELAYGOTO:
                    nCMDCode = M2Share.nDELAYGOTO;
                    goto L001;
                case M2Share.sDELAYCALL:
                    nCMDCode = M2Share.nSC_DELAYGOTO;
                    goto L001;
                case M2Share.sCLEARDELAYGOTO:
                    nCMDCode = M2Share.nCLEARDELAYGOTO;
                    goto L001;
                case M2Share.sSC_SETITEMEVENT:
                    nCMDCode = M2Share.nSC_SETITEMEVENT;
                    goto L001;
                case M2Share.sSC_REMOVEITEMEVENT:
                    nCMDCode = M2Share.nSC_REMOVEITEMEVENT;
                    goto L001;
            }
        L001:
            if (nCMDCode > 0)
            {
                QuestActionInfo.nCmdCode = nCMDCode;
                QuestActionInfo.CommandName = sCmd;
                if (sParam1 != "" && sParam1[0] == '\"')
                {
                    HUtil32.ArrestStringEx(sParam1, '\"', '\"', ref sParam1);
                }
                if (sParam2 != "" && sParam2[0] == '\"')
                {
                    HUtil32.ArrestStringEx(sParam2, '\"', '\"', ref sParam2);
                }
                if (sParam3 != "" && sParam3[0] == '\"')
                {
                    HUtil32.ArrestStringEx(sParam3, '\"', '\"', ref sParam3);
                }
                if (sParam4 != "" && sParam4[0] == '\"')
                {
                    HUtil32.ArrestStringEx(sParam4, '\"', '\"', ref sParam4);
                }
                if (sParam5 != "" && sParam5[0] == '\"')
                {
                    HUtil32.ArrestStringEx(sParam5, '\"', '\"', ref sParam5);
                }
                if (sParam6 != "" && sParam6[0] == '\"')
                {
                    HUtil32.ArrestStringEx(sParam6, '\"', '\"', ref sParam6);
                }
                if (sParam7 != "" && sParam7[0] == '\"')
                {
                    HUtil32.ArrestStringEx(sParam7, '\"', '\"', ref sParam7);
                }
                if (sParam8 != "" && sParam8[0] == '\"')
                {
                    HUtil32.ArrestStringEx(sParam8, '\"', '\"', ref sParam8);
                }
                if (sParam9 != "" && sParam9[0] == '\"')
                {
                    HUtil32.ArrestStringEx(sParam9, '\"', '\"', ref sParam9);
                }
                QuestActionInfo.sParam1 = sParam1;
                QuestActionInfo.sParam2 = sParam2;
                QuestActionInfo.sParam3 = sParam3;
                QuestActionInfo.sParam4 = sParam4;
                QuestActionInfo.sParam5 = sParam5;
                QuestActionInfo.sParam6 = sParam6;
                QuestActionInfo.sParam7 = sParam7;
                QuestActionInfo.sParam8 = sParam8;
                QuestActionInfo.sParam9 = sParam9;
                QuestActionInfo.sRawParamText = rawParameterText;
                if (HUtil32.IsStringNumber(sParam1))
                {
                    QuestActionInfo.nParam1 = HUtil32.Str_ToInt(sParam1, 0);
                }
                if (HUtil32.IsStringNumber(sParam2))
                {
                    QuestActionInfo.nParam2 = HUtil32.Str_ToInt(sParam2, 1);
                }
                if (HUtil32.IsStringNumber(sParam3))
                {
                    QuestActionInfo.nParam3 = HUtil32.Str_ToInt(sParam3, 1);
                }
                if (HUtil32.IsStringNumber(sParam4))
                {
                    QuestActionInfo.nParam4 = HUtil32.Str_ToInt(sParam4, 0);
                }
                if (HUtil32.IsStringNumber(sParam5))
                {
                    QuestActionInfo.nParam5 = HUtil32.Str_ToInt(sParam5, 0);
                }
                if (HUtil32.IsStringNumber(sParam6))
                {
                    QuestActionInfo.nParam6 = HUtil32.Str_ToInt(sParam6, 0);
                }
                if (HUtil32.IsStringNumber(sParam7))
                {
                    QuestActionInfo.nParam7 = HUtil32.Str_ToInt(sParam7, 0);
                }
                if (HUtil32.IsStringNumber(sParam8))
                {
                    QuestActionInfo.nParam8 = HUtil32.Str_ToInt(sParam8, 0);
                }
                if (HUtil32.IsStringNumber(sParam9))
                {
                    QuestActionInfo.nParam9 = HUtil32.Str_ToInt(sParam9, 0);
                }
                ScriptVariableAccess.Prepare(QuestActionInfo);
                result = true;
            }
            if (!result)
            {
                RecordTxtParserFailure(
                    TxtEngineCommandKind.Execution,
                    rawCommand,
                    sCmd,
                    QuestActionInfo.sOpName,
                    sParam1,
                    sParam2,
                    sParam3,
                    sParam4,
                    sParam5,
                    sParam6,
                    sParam7,
                    sParam8,
                    sParam9);
            }
            return result;
        }

        /// <summary>
        /// 加载NPC脚本
        /// </summary>
        /// <param name="NPC"></param>
        /// <param name="sPatch"></param>
        /// <param name="sScritpName"></param>
        /// <param name="boFlag"></param>
        /// <returns></returns>
        public int LoadScriptFile(NormNpc NPC, string sPatch, string sScritpName, bool boFlag)
        {
            if (ScriptMainTickIsolation.ShouldIsolateCurrentTick)
            {
                if (LegacyScriptTemplateCache.TryApply(NPC, sPatch, sScritpName, boFlag))
                {
                    return 1;
                }

                ScriptMainTickIsolationMetrics.RecordLegacyTextScanRejected();
                M2Share.MainOutMessage("[Scripts] 主 Tick 拒绝读取或扫描未预载的 txt 脚本: "
                    + LegacyScriptKey.Build(sPatch, sScritpName));
                return 0;
            }

            var s30 = string.Empty;
            var sScript = string.Empty;
            var s38 = string.Empty;
            var s3C = string.Empty;
            var s40 = string.Empty;
            var s44 = string.Empty;
            var s48 = string.Empty;
            var s4C = string.Empty;
            var s50 = string.Empty;
            StringList LoadList;
            IList<TDefineInfo> DefineList;
            TQuestConditionInfo QuestConditionInfo = null;
            TQuestActionInfo QuestActionInfo = null;
            var s54 = string.Empty;
            var s58 = string.Empty;
            var s5C = string.Empty;
            var slabName = string.Empty;
            TDefineInfo DefineInfo;
            var bo8D = false;
            TScript Script = null;
            TSayingRecord SayingRecord = null;
            TSayingProcedure SayingProcedure = null;
            IList<string> ScriptNameList = null;
            List<TQuestActionInfo> GotoList = null;
            List<TQuestActionInfo> DelayGotoList = null;
            List<TQuestActionInfo> PlayDiceList = null;
            var pendingConditionOr = false;
            var n6C = 0;
            var n70 = 0;
            var sScritpFileName = LegacyScriptKey.BuildFilePath(sPatch, sScritpName);
            var legacyLogicKey = LegacyScriptKey.Build(sPatch, sScritpName);
            var loadedFromCSharpTextFile = CSharpTextFileSource.TryLoadStringList(legacyLogicKey, "ScriptSystem.LoadScriptFile", out LoadList);
            if (!loadedFromCSharpTextFile && !ScriptModePolicy.CanRunTxtScript(legacyLogicKey))
            {
                TxtUsageTracker.RecordBlockedRead(sScritpFileName, "ScriptSystem.LoadScriptFile");
                M2Share.MainOutMessage("[Scripts] 当前模式为仅 C#，跳过 ScriptSystem txt 脚本入口: " + legacyLogicKey);
                return 1;
            }

            if (loadedFromCSharpTextFile || File.Exists(sScritpFileName))
            {
                if (!loadedFromCSharpTextFile)
                {
                    TxtUsageTracker.RecordRead(sScritpFileName, "ScriptSystem.LoadScriptFile");
                    LoadList = new StringList();
                    LoadList.LoadFromFile(sScritpFileName);
                }

                sCallScriptDict.Clear();
                var success = false;
                while (!success)
                {
                    LoadCallScript(ref LoadList, ref success);
                }

                DefineList = new List<TDefineInfo>();
                ScriptNameList = new List<string>();
                GotoList = new List<TQuestActionInfo>();
                DelayGotoList = new List<TQuestActionInfo>();
                PlayDiceList = new List<TQuestActionInfo>();
                s54 = LoadScriptFile_LoadDefineInfo(LoadList, DefineList);
                DefineInfo = new TDefineInfo
                {
                    sName = "@HOME"
                };
                if (s54 == "")
                {
                    s54 = "@main";
                }
                DefineInfo.sText = s54;
                DefineList.Add(DefineInfo);
                int n24;
                // 常量处理
                for (var i = 0; i < LoadList.Count; i++)
                {
                    sScript = NormalizeTxtScriptLine(LoadList[i]);
                    if (!IsTxtScriptIgnoredLine(sScript))
                    {
                        if (sScript[0] == '[')
                        {
                            bo8D = false;
                        }
                        else
                        {
                            if (sScript[0] == '#' && (HUtil32.CompareLStr(sScript, "#IF", "#IF".Length) || HUtil32.CompareLStr(sScript, "#ACT", "#ACT".Length) || HUtil32.CompareLStr(sScript, "#ELSEACT", "#ELSEACT".Length)))
                            {
                                bo8D = true;
                            }
                            else
                            {
                                if (bo8D)
                                {
                                    // 将Define 好的常量换成指定值
                                    for (var n20 = 0; n20 < DefineList.Count; n20++)
                                    {
                                        DefineInfo = DefineList[n20];
                                        var n1C = 0;
                                        while (true)
                                        {
                                            n24 = sScript.ToUpper().IndexOf(DefineInfo.sName, StringComparison.OrdinalIgnoreCase);
                                            if (n24 <= 0)
                                            {
                                                break;
                                            }
                                            s58 = sScript.Substring(0, n24);
                                            s5C = sScript.Substring(DefineInfo.sName.Length + n24);
                                            sScript = s58 + DefineInfo.sText + s5C;
                                            LoadList[i] = sScript;
                                            n1C++;
                                            if (n1C >= 10)
                                            {
                                                break;
                                            }
                                        }
                                    }
                                }
                            }
                        }
                    }
                }
                // 释放常量定义内容
                for (var i = 0; i < DefineList.Count; i++)
                {
                    DefineList[i] = null;
                }
                DefineList.Clear();
                var nQuestIdx = 0;
                for (var i = 0; i < LoadList.Count; i++)
                {
                    sScript = NormalizeTxtScriptLine(LoadList[i]);
                    if (IsTxtScriptIgnoredLine(sScript))
                    {
                        continue;
                    }
                    if (sScript == "{" || sScript == "}")
                    {
                        continue;
                    }
                    if (n6C == 0 && boFlag)
                    {
                        if (sScript.StartsWith("%")) // 物品价格倍率
                        {
                            sScript = sScript.Substring(1, sScript.Length - 1);
                            var nPriceRate = HUtil32.Str_ToInt(sScript, -1);
                            if (nPriceRate >= 55)
                            {
                                ((Merchant)NPC).m_nPriceRate = nPriceRate;
                            }
                            continue;
                        }
                        if (sScript.StartsWith("+")) // 物品交易类型
                        {
                            sScript = sScript.Substring(1, sScript.Length - 1);
                            var nItemType = HUtil32.Str_ToInt(sScript, -1);
                            if (nItemType >= 0)
                            {
                                ((Merchant)NPC).m_ItemTypeList.Add(nItemType);
                            }
                            continue;
                        }
                        if (sScript.StartsWith("(")) // 增加处理NPC可执行命令设置
                        {
                            HUtil32.ArrestStringEx(sScript, "(", ")", ref sScript);
                            if (sScript != "")
                            {
                                while (sScript != "")
                                {
                                    sScript = HUtil32.GetValidStr3(sScript, ref s30, new[] { " ", ",", "\t" });
                                    if (s30.Equals(M2Share.sBUY, StringComparison.OrdinalIgnoreCase))
                                    {
                                        ((Merchant)NPC).m_boBuy = true;
                                        continue;
                                    }
                                    if (s30.Equals(M2Share.sSELL, StringComparison.OrdinalIgnoreCase))
                                    {
                                        ((Merchant)NPC).m_boSell = true;
                                        continue;
                                    }
                                    if (s30.Equals(M2Share.sMAKEDURG, StringComparison.OrdinalIgnoreCase))
                                    {
                                        ((Merchant)NPC).m_boMakeDrug = true;
                                        continue;
                                    }
                                    if (s30.Equals(M2Share.sPRICES, StringComparison.OrdinalIgnoreCase))
                                    {
                                        ((Merchant)NPC).m_boPrices = true;
                                        continue;
                                    }
                                    if (s30.Equals(M2Share.sSTORAGE, StringComparison.OrdinalIgnoreCase))
                                    {
                                        ((Merchant)NPC).m_boStorage = true;
                                        continue;
                                    }
                                    if (s30.Equals(M2Share.sGETBACK, StringComparison.OrdinalIgnoreCase))
                                    {
                                        ((Merchant)NPC).m_boGetback = true;
                                        continue;
                                    }
                                    if (s30.Equals(M2Share.sUPGRADENOW, StringComparison.OrdinalIgnoreCase))
                                    {
                                        ((Merchant)NPC).m_boUpgradenow = true;
                                        continue;
                                    }
                                    if (s30.Equals(M2Share.sGETBACKUPGNOW, StringComparison.OrdinalIgnoreCase))
                                    {
                                        ((Merchant)NPC).m_boGetBackupgnow = true;
                                        continue;
                                    }
                                    if (s30.Equals(M2Share.sREPAIR, StringComparison.OrdinalIgnoreCase))
                                    {
                                        ((Merchant)NPC).m_boRepair = true;
                                        continue;
                                    }
                                    if (s30.Equals(M2Share.sSUPERREPAIR, StringComparison.OrdinalIgnoreCase))
                                    {
                                        ((Merchant)NPC).m_boS_repair = true;
                                        continue;
                                    }
                                    if (s30.Equals(M2Share.sSL_SENDMSG, StringComparison.OrdinalIgnoreCase))
                                    {
                                        ((Merchant)NPC).m_boSendmsg = true;
                                        continue;
                                    }
                                    if (s30.Equals(M2Share.sUSEITEMNAME, StringComparison.OrdinalIgnoreCase))
                                    {
                                        ((Merchant)NPC).m_boUseItemName = true;
                                        continue;
                                    }
                                    if (s30.Equals(M2Share.sOFFLINEMSG, StringComparison.OrdinalIgnoreCase))
                                    {
                                        ((Merchant)NPC).m_boOffLineMsg = true;
                                        continue;
                                    }
                                    if (String.Compare(s30, (M2Share.sybdeal), StringComparison.OrdinalIgnoreCase) == 0)
                                    {
                                        ((Merchant)(NPC)).m_boYBDeal = true;
                                        continue;
                                    }
                                }
                            }
                            continue;
                        }
                        // 增加处理NPC可执行命令设置
                    }
                    if (sScript.StartsWith("{"))
                    {
                        if (HUtil32.CompareLStr(sScript, "{Quest", "{Quest".Length))
                        {
                            s38 = HUtil32.GetValidStr3(sScript, ref s3C, new[] { " ", "}", "\t" });
                            HUtil32.GetValidStr3(s38, ref s3C, new[] { " ", "}", "\t" });
                            n70 = HUtil32.Str_ToInt(s3C, 0);
                            Script = LoadScriptFile_MakeNewScript(NPC);
                            Script.nQuest = n70;
                            n70++;
                        }
                        if (HUtil32.CompareLStr(sScript, "{~Quest", "{~Quest".Length))
                        {
                            continue;
                        }
                    }
                    if (n6C == 1 && Script != null && sScript.StartsWith("#"))
                    {
                        s38 = HUtil32.GetValidStr3(sScript, ref s3C, new[] { "=", " ", "\t" });
                        Script.boQuest = true;
                        if (HUtil32.CompareLStr(sScript, "#IF", "#IF".Length))
                        {
                            HUtil32.ArrestStringEx(sScript, "[", "]", ref s40);
                            Script.QuestInfo[nQuestIdx].wFlag = (short)HUtil32.Str_ToInt(s40, 0);
                            HUtil32.GetValidStr3(s38, ref s44, new[] { "=", " ", "\t" });
                            n24 = HUtil32.Str_ToInt(s44, 0);
                            if (n24 != 0)
                            {
                                n24 = 1;
                            }
                            Script.QuestInfo[nQuestIdx].btValue = (byte)n24;
                        }
                        if (HUtil32.CompareLStr(sScript, "#RAND", "#RAND".Length))
                        {
                            Script.QuestInfo[nQuestIdx].nRandRage = HUtil32.Str_ToInt(s44, 0);
                        }
                        continue;
                    }
                    if (sScript.StartsWith("["))
                    {
                        n6C = 10;
                        if (Script == null)
                        {
                            Script = LoadScriptFile_MakeNewScript(NPC);
                            Script.nQuest = n70;
                        }
                        if (sScript.Equals("[goods]", StringComparison.OrdinalIgnoreCase))
                        {
                            n6C = 20;
                            continue;
                        }
                        sScript = HUtil32.ArrestStringEx(sScript, "[", "]", ref slabName);
                        SayingRecord = new TSayingRecord
                        {
                            ProcedureList = new List<TSayingProcedure>(),
                            sLabel = slabName
                        };
                        sScript = HUtil32.GetValidStrCap(sScript, ref slabName, new[] { " ", "\t" });
                        if (slabName.Equals("TRUE", StringComparison.OrdinalIgnoreCase))
                        {
                            SayingRecord.boExtJmp = true;
                        }
                        else
                        {
                            SayingRecord.boExtJmp = false;
                        }
                        SayingProcedure = new TSayingProcedure();
                        pendingConditionOr = false;
                        SayingRecord.ProcedureList.Add(SayingProcedure);
                        if (Script.RecordList.ContainsKey(SayingRecord.sLabel))
                        {
                            SayingRecord.sLabel += M2Share.RandomNumber.GetRandomNumber(1, 200);
                        }
                        Script.RecordList.Add(SayingRecord.sLabel, SayingRecord);
                        ScriptNameList.Add(SayingRecord.sLabel);
                        continue;
                    }
                    if (Script != null && SayingRecord != null)
                    {
                        if (n6C >= 10 && n6C < 20 && sScript[0] == '#')
                        {
                            if (sScript.Equals("#IF", StringComparison.OrdinalIgnoreCase))
                            {
                                if (SayingProcedure.ConditionList.Count > 0 || SayingProcedure.sSayMsg != "")
                                {
                                    SayingProcedure = new TSayingProcedure();
                                    SayingRecord.ProcedureList.Add(SayingProcedure);
                                }
                                n6C = 11;
                                pendingConditionOr = false;
                            }
                            if (sScript.Equals("#ACT", StringComparison.OrdinalIgnoreCase))
                            {
                                n6C = 12;
                                pendingConditionOr = false;
                            }
                            if (sScript.Equals("#SAY", StringComparison.OrdinalIgnoreCase))
                            {
                                n6C = 10;
                                pendingConditionOr = false;
                            }
                            if (sScript.Equals("#ELSEACT", StringComparison.OrdinalIgnoreCase))
                            {
                                n6C = 13;
                                pendingConditionOr = false;
                            }
                            if (sScript.Equals("#ELSESAY", StringComparison.OrdinalIgnoreCase))
                            {
                                n6C = 14;
                                pendingConditionOr = false;
                            }
                            continue;
                        }
                        if (n6C == 10 && SayingProcedure != null)
                        {
                            SayingProcedure.sSayMsg += sScript;
                        }
                        if (n6C == 11)
                        {
                            if (TryConsumeQuestConditionOrOperator(sScript, out var conditionText))
                            {
                                if (SayingProcedure.ConditionList.Count == 0)
                                {
                                    pendingConditionOr = false;
                                    M2Share.ErrorMessage("脚本错误: OR 条件前缺少左侧条件 第:" + i + " 行: " + sScritpFileName);
                                    if (conditionText.Length == 0)
                                    {
                                        continue;
                                    }
                                }
                                else
                                {
                                    pendingConditionOr = true;
                                    if (conditionText.Length == 0)
                                    {
                                        continue;
                                    }
                                }

                                sScript = conditionText;
                            }
                            QuestConditionInfo = new TQuestConditionInfo();
                            QuestConditionInfo.boOr = pendingConditionOr;
                            if (LoadScriptFile_QuestCondition(sScript.Trim(), QuestConditionInfo))
                            {
                                SayingProcedure.ConditionList.Add(QuestConditionInfo);
                                pendingConditionOr = false;
                            }
                            else
                            {
                                QuestConditionInfo = null;
                                pendingConditionOr = false;
                                M2Share.ErrorMessage("脚本错误: " + sScript + " 第:" + i + " 行: " + sScritpFileName);
                            }
                        }
                        if (n6C == 12)
                        {
                            QuestActionInfo = new TQuestActionInfo();
                            if (LoadScriptFile_QuestAction(sScript.Trim(), QuestActionInfo))
                            {
                                SayingProcedure.ActionList.Add(QuestActionInfo);
                            }
                            else
                            {
                                QuestActionInfo = null;
                                M2Share.ErrorMessage("脚本错误: " + sScript + " 第:" + i + " 行: " + sScritpFileName);
                            }
                        }
                        if (n6C == 13)
                        {
                            QuestActionInfo = new TQuestActionInfo();
                            if (LoadScriptFile_QuestAction(sScript.Trim(), QuestActionInfo))
                            {
                                SayingProcedure.ElseActionList.Add(QuestActionInfo);
                            }
                            else
                            {
                                QuestActionInfo = null;
                                M2Share.ErrorMessage("脚本错误: " + sScript + " 第:" + i + " 行: " + sScritpFileName);
                            }
                        }
                        if (n6C == 14)
                        {
                            SayingProcedure.sElseSayMsg = SayingProcedure.sElseSayMsg + sScript;
                        }
                    }
                    if (n6C == 20 && boFlag)
                    {
                        sScript = HUtil32.GetValidStrCap(sScript, ref s48, new[] { " ", "\t" });
                        sScript = HUtil32.GetValidStrCap(sScript, ref s4C, new[] { " ", "\t" });
                        sScript = HUtil32.GetValidStrCap(sScript, ref s50, new[] { " ", "\t" });
                        if (s48 != "" && s50 != "")
                        {
                            if (s48[0] == '\"')
                            {
                                HUtil32.ArrestStringEx(s48, "\"", "\"", ref s48);
                            }
                            if (M2Share.CanSellItem(s48))
                            {
                                var Goods = new TGoods
                                {
                                    sItemName = s48,
                                    nCount = HUtil32.Str_ToInt(s4C, 0),
                                    dwRefillTime = HUtil32.Str_ToInt(s50, 0),
                                    dwRefillTick = 0
                                };
                                ((Merchant)NPC).m_RefillGoodsList.Add(Goods);
                            }
                        }
                    }
                }
                LoadList = null;
                InitializeLabel(NPC, QuestActionInfo, ScriptNameList, PlayDiceList, GotoList,
                                DelayGotoList);
                NPC.RebuildLegacyScriptLookup();
                LegacyScriptTemplateCache.Publish(NPC, sPatch, sScritpName, boFlag);
                return 1;
            }

            M2Share.MainOutMessage("Script file not found: " + sScritpFileName);
            return 1;
        }

        /// <summary>
        /// 初始化脚本标签数组
        /// </summary>
        private void InitializeLabel(NormNpc NPC, TQuestActionInfo QuestActionInfo, IList<string> ScriptNameList, List<TQuestActionInfo> PlayDiceList, List<TQuestActionInfo> GotoList, List<TQuestActionInfo> DelayGotoList)
        {
            for (var i = NPC.FGotoLable.GetLowerBound(0); i <= NPC.FGotoLable.GetUpperBound(0); i++)
            {
                NPC.FGotoLable[i] = -1;
            }
            //if (NPC.m_btNPCRaceServer == DataConst.NPC_RC_FUNMERCHANT)
            //{
            //    TFunMerchant FunMerchant = (TFunMerchant)NPC;
            //    for (int i = FunMerchant.FStdModeFunc.GetLowerBound(0); i <= FunMerchant.FStdModeFunc.GetUpperBound(0); i++)
            //    {
            //        FunMerchant.FStdModeFunc[i] = -1;
            //    }
            //    for (int i = FunMerchant.FPlayLevelUp.GetLowerBound(0); i <= FunMerchant.FPlayLevelUp.GetUpperBound(0); i++)
            //    {
            //        FunMerchant.FPlayLevelUp[i] = -1;
            //    }
            //    for (int i = FunMerchant.FUserCmd.GetLowerBound(0); i <= FunMerchant.FUserCmd.GetUpperBound(0); i++)
            //    {
            //        FunMerchant.FUserCmd[i] = -1;
            //    }
            //    for (int i = FunMerchant.FClearMission.GetLowerBound(0); i <= FunMerchant.FClearMission.GetUpperBound(0); i++)
            //    {
            //        FunMerchant.FClearMission[i] = -1;
            //    }
            //    for (int i = FunMerchant.FMagSelfFunc.GetLowerBound(0); i <= FunMerchant.FMagSelfFunc.GetUpperBound(0); i++)
            //    {
            //        FunMerchant.FMagSelfFunc[i] = -1;
            //    }
            //    for (int i = FunMerchant.FMagTagFunc.GetLowerBound(0); i <= FunMerchant.FMagTagFunc.GetUpperBound(0); i++)
            //    {
            //        FunMerchant.FMagTagFunc[i] = -1;
            //    }
            //    for (int i = FunMerchant.FMagTagFuncEx.GetLowerBound(0); i <= FunMerchant.FMagTagFuncEx.GetUpperBound(0); i++)
            //    {
            //        FunMerchant.FMagTagFuncEx[i] = -1;
            //    }
            //    for (int i = FunMerchant.FMagMonFunc.GetLowerBound(0); i <= FunMerchant.FMagMonFunc.GetUpperBound(0); i++)
            //    {
            //        FunMerchant.FMagMonFunc[i] = -1;
            //    }
            //}
            int nIdx;
            // for (var i = 0; i < PlayDiceList.Count; i++)
            // {
            //     QuestActionInfo = PlayDiceList[i];
            //     nIdx = ScriptNameList.IndexOf(FormatLabelStr(QuestActionInfo.sParam2, ref boChange));
            //     QuestActionInfo.sParam2 = "@" + nIdx;
            // }
            // for (var i = 0; i < GotoList.Count; i++)
            // {
            //     QuestActionInfo = GotoList[i];
            //     nIdx = ScriptNameList.IndexOf(FormatLabelStr(QuestActionInfo.sParam1, ref boChange));
            //     QuestActionInfo.nParam1 = nIdx;
            // }
            // for (var i = 0; i < DelayGotoList.Count; i++)
            // {
            //     QuestActionInfo = DelayGotoList[i];
            //     nIdx = ScriptNameList.IndexOf(FormatLabelStr(QuestActionInfo.sParam2, ref boChange));
            //     QuestActionInfo.nParam2 = nIdx;
            // }
            for (var i = 0; i < NPC.m_ScriptList.Count; i++)
            {
                var RecordList = NPC.m_ScriptList[i];
                nIdx = 0;
                foreach (var SayingRecord in RecordList.RecordList.Values)
                {
                    // for (var k = 0; k < SayingRecord.ProcedureList.Count; k++)
                    // {
                    //     var SayingProcedure = SayingRecord.ProcedureList[k];
                    //     if (!string.IsNullOrEmpty(SayingProcedure.sSayMsg))
                    //     {
                    //         SayingProcedure.sSayMsg = InitializeSayMsg(SayingProcedure.sSayMsg, SayingProcedure.SayNewLabelList, SayingProcedure.SayOldLabelList, ScriptNameList);
                    //     }
                    //     if (!string.IsNullOrEmpty(SayingProcedure.sElseSayMsg))
                    //     {
                    //         SayingProcedure.sElseSayMsg = InitializeSayMsg(SayingProcedure.sElseSayMsg, SayingProcedure.ElseSayNewLabelList, SayingProcedure.ElseSayOldLabelList, ScriptNameList);
                    //     }
                    // }
                    InitializeAppendLabel(NPC, SayingRecord.sLabel, nIdx);
                    nIdx++;
                }
            }
        }

        /// <summary>
        /// 初始化脚本标签
        /// </summary>
        private void InitializeAppendLabel(NormNpc NPC, string sLabel, int nIdx)
        {
            switch (NormalizeTxtScriptLabelKey(sLabel))
            {
                case SctiptDef.SPLAYOFFLINE:
                    NPC.FGotoLable[SctiptDef.NPLAYOFFLINE] = nIdx;
                    break;
                case SctiptDef.SMARRYERROR:
                    NPC.FGotoLable[SctiptDef.NMARRYERROR] = nIdx;
                    break;
                case SctiptDef.SMASTERERROR:
                    NPC.FGotoLable[SctiptDef.NMASTERERROR] = nIdx;
                    break;
                case SctiptDef.SMARRYCHECKDIR:
                    NPC.FGotoLable[SctiptDef.NMARRYCHECKDIR] = nIdx;
                    break;
                case SctiptDef.SHUMANTYPEERR:
                    NPC.FGotoLable[SctiptDef.NHUMANTYPEERR] = nIdx;
                    break;
                case SctiptDef.SSTARTMARRY:
                    NPC.FGotoLable[SctiptDef.NSTARTMARRY] = nIdx;
                    break;
                case SctiptDef.SMARRYSEXERR:
                    NPC.FGotoLable[SctiptDef.NMARRYSEXERR] = nIdx;
                    break;
                case SctiptDef.SMARRYDIRERR:
                    NPC.FGotoLable[SctiptDef.NMARRYDIRERR] = nIdx;
                    break;
                case SctiptDef.SWATEMARRY:
                    NPC.FGotoLable[SctiptDef.NWATEMARRY] = nIdx;
                    break;
                case SctiptDef.SREVMARRY:
                    NPC.FGotoLable[SctiptDef.NREVMARRY] = nIdx;
                    break;
                case SctiptDef.SENDMARRY:
                    NPC.FGotoLable[SctiptDef.NENDMARRY] = nIdx;
                    break;
                case SctiptDef.SENDMARRYFAIL:
                    NPC.FGotoLable[SctiptDef.NENDMARRYFAIL] = nIdx;
                    break;
                case SctiptDef.SMASTERCHECKDIR:
                    NPC.FGotoLable[SctiptDef.NMASTERCHECKDIR] = nIdx;
                    break;
                case SctiptDef.SSTARTGETMASTER:
                    NPC.FGotoLable[SctiptDef.NSTARTGETMASTER] = nIdx;
                    break;
                case SctiptDef.SMASTERDIRERR:
                    NPC.FGotoLable[SctiptDef.NMASTERDIRERR] = nIdx;
                    break;
                case SctiptDef.SWATEMASTER:
                    NPC.FGotoLable[SctiptDef.NWATEMASTER] = nIdx;
                    break;
                case SctiptDef.SREVMASTER:
                    NPC.FGotoLable[SctiptDef.NREVMASTER] = nIdx;
                    break;
                case SctiptDef.SENDMASTER:
                    NPC.FGotoLable[SctiptDef.NENDMASTER] = nIdx;
                    break;
                case SctiptDef.SSTARTMASTER:
                    NPC.FGotoLable[SctiptDef.NSTARTMASTER] = nIdx;
                    break;
                case SctiptDef.SENDMASTERFAIL:
                    NPC.FGotoLable[SctiptDef.NENDMASTERFAIL] = nIdx;
                    break;
                case SctiptDef.SEXEMARRYFAIL:
                    NPC.FGotoLable[SctiptDef.NEXEMARRYFAIL] = nIdx;
                    break;
                case SctiptDef.SUNMARRYCHECKDIR:
                    NPC.FGotoLable[SctiptDef.NUNMARRYCHECKDIR] = nIdx;
                    break;
                case SctiptDef.SUNMARRYTYPEERR:
                    NPC.FGotoLable[SctiptDef.NUNMARRYTYPEERR] = nIdx;
                    break;
                case SctiptDef.SSTARTUNMARRY:
                    NPC.FGotoLable[SctiptDef.NSTARTUNMARRY] = nIdx;
                    break;
                case SctiptDef.SUNMARRYEND:
                    NPC.FGotoLable[SctiptDef.NUNMARRYEND] = nIdx;
                    break;
                case SctiptDef.SWATEUNMARRY:
                    NPC.FGotoLable[SctiptDef.NWATEUNMARRY] = nIdx;
                    break;
                case SctiptDef.SEXEMASTERFAIL:
                    NPC.FGotoLable[SctiptDef.NEXEMASTERFAIL] = nIdx;
                    break;
                case SctiptDef.SUNMASTERCHECKDIR:
                    NPC.FGotoLable[SctiptDef.NUNMASTERCHECKDIR] = nIdx;
                    break;
                case SctiptDef.SUNMASTERTYPEERR:
                    NPC.FGotoLable[SctiptDef.NUNMASTERTYPEERR] = nIdx;
                    break;
                case SctiptDef.SUNISMASTER:
                    NPC.FGotoLable[SctiptDef.NUNISMASTER] = nIdx;
                    break;
                case SctiptDef.SUNMASTERERROR:
                    NPC.FGotoLable[SctiptDef.NUNMASTERERROR] = nIdx;
                    break;
                case SctiptDef.SSTARTUNMASTER:
                    NPC.FGotoLable[SctiptDef.NSTARTUNMASTER] = nIdx;
                    break;
                case SctiptDef.SWATEUNMASTER:
                    NPC.FGotoLable[SctiptDef.NWATEUNMASTER] = nIdx;
                    break;
                case SctiptDef.SUNMASTEREND:
                    NPC.FGotoLable[SctiptDef.NUNMASTEREND] = nIdx;
                    break;
                case SctiptDef.SREVUNMASTER:
                    NPC.FGotoLable[SctiptDef.NREVUNMASTER] = nIdx;
                    break;
                case SctiptDef.SSUPREQUEST_OK:
                    NPC.FGotoLable[SctiptDef.NSUPREQUEST_OK] = nIdx;
                    break;
                case SctiptDef.SMEMBER:
                    NPC.FGotoLable[SctiptDef.NMEMBER] = nIdx;
                    break;
                case SctiptDef.SPLAYRECONNECTION:
                    NPC.FGotoLable[SctiptDef.NPLAYRECONNECTION] = nIdx;
                    break;
                case SctiptDef.SLOGIN:
                    NPC.FGotoLable[SctiptDef.NLOGIN] = nIdx;
                    break;
                case SctiptDef.SPLAYDIE:
                    NPC.FGotoLable[SctiptDef.NPLAYDIE] = nIdx;
                    break;
                case SctiptDef.SKILLPLAY:
                    NPC.FGotoLable[SctiptDef.NKILLPLAY] = nIdx;
                    break;
                case SctiptDef.SPLAYLEVELUP:
                    NPC.FGotoLable[SctiptDef.NPLAYLEVELUP] = nIdx;
                    break;
                case SctiptDef.SPLAYRENEWLEVEL:
                    NPC.FGotoLable[SctiptDef.NPLAYRENEWLEVEL] = nIdx;
                    break;
                case SctiptDef.SHERORENEWLEVEL:
                    NPC.FGotoLable[SctiptDef.NHERORENEWLEVEL] = nIdx;
                    break;
                case SctiptDef.SHEROLEVELUP:
                    NPC.FGotoLable[SctiptDef.NHEROLEVELUP] = nIdx;
                    break;
                case SctiptDef.SHEROLOGIN:
                    NPC.FGotoLable[SctiptDef.NHEROLOGIN] = nIdx;
                    break;
                case SctiptDef.SKILLMONSTER:
                    NPC.FGotoLable[SctiptDef.NKILLMONSTER] = nIdx;
                    break;
                case SctiptDef.SCREATEECTYPE_IN:
                    NPC.FGotoLable[SctiptDef.NCREATEECTYPE_IN] = nIdx;
                    break;
                case SctiptDef.SCREATEECTYPE_OK:
                    NPC.FGotoLable[SctiptDef.NCREATEECTYPE_OK] = nIdx;
                    break;
                case SctiptDef.SCREATEECTYPE_FAIL:
                    NPC.FGotoLable[SctiptDef.NCREATEECTYPE_FAIL] = nIdx;
                    break;
                case SctiptDef.SRESUME:
                    NPC.FGotoLable[SctiptDef.NRESUME] = nIdx;
                    break;
                case SctiptDef.SGETLARGESSGOLD_OK:
                    NPC.FGotoLable[SctiptDef.NGETLARGESSGOLD_OK] = nIdx;
                    break;
                case SctiptDef.SGETLARGESSGOLD_FAIL:
                    NPC.FGotoLable[SctiptDef.NGETLARGESSGOLD_FAIL] = nIdx;
                    break;
                case SctiptDef.SGETLARGESSGOLD_ERROR:
                    NPC.FGotoLable[SctiptDef.NGETLARGESSGOLD_ERROR] = nIdx;
                    break;
                case SctiptDef.SMASTERISPRENTICE:
                    NPC.FGotoLable[SctiptDef.NMASTERISPRENTICE] = nIdx;
                    break;
                case SctiptDef.SMASTERISFULL:
                    NPC.FGotoLable[SctiptDef.NMASTERISFULL] = nIdx;
                    break;
                case SctiptDef.SGROUPCREATE:
                    NPC.FGotoLable[SctiptDef.NGROUPCREATE] = nIdx;
                    break;
                case SctiptDef.SSTARTGROUP:
                    NPC.FGotoLable[SctiptDef.NSTARTGROUP] = nIdx;
                    break;
                case SctiptDef.SJOINGROUP:
                    NPC.FGotoLable[SctiptDef.NJOINGROUP] = nIdx;
                    break;
                case SctiptDef.SSPEEDCLOSE:
                    NPC.FGotoLable[SctiptDef.NSPEEDCLOSE] = nIdx;
                    break;
                case SctiptDef.SUPGRADENOW_OK:
                    NPC.FGotoLable[SctiptDef.NUPGRADENOW_OK] = nIdx;
                    break;
                case SctiptDef.SUPGRADENOW_ING:
                    NPC.FGotoLable[SctiptDef.NUPGRADENOW_ING] = nIdx;
                    break;
                case SctiptDef.SUPGRADENOW_FAIL:
                    NPC.FGotoLable[SctiptDef.NUPGRADENOW_FAIL] = nIdx;
                    break;
                case SctiptDef.SGETBACKUPGNOW_OK:
                    NPC.FGotoLable[SctiptDef.NGETBACKUPGNOW_OK] = nIdx;
                    break;
                case SctiptDef.SGETBACKUPGNOW_ING:
                    NPC.FGotoLable[SctiptDef.NGETBACKUPGNOW_ING] = nIdx;
                    break;
                case SctiptDef.SGETBACKUPGNOW_FAIL:
                    NPC.FGotoLable[SctiptDef.NGETBACKUPGNOW_FAIL] = nIdx;
                    break;
                case SctiptDef.SGETBACKUPGNOW_BAGFULL:
                    NPC.FGotoLable[SctiptDef.NGETBACKUPGNOW_BAGFULL] = nIdx;
                    break;
                case SctiptDef.STAKEONITEMS:
                    NPC.FGotoLable[SctiptDef.NTAKEONITEMS] = nIdx;
                    break;
                case SctiptDef.STAKEOFFITEMS:
                    NPC.FGotoLable[SctiptDef.NTAKEOFFITEMS] = nIdx;
                    break;
                case SctiptDef.SPLAYREVIVE:
                    NPC.FGotoLable[SctiptDef.NPLAYREVIVE] = nIdx;
                    break;
                case SctiptDef.SMOVEABILITY_OK:
                    NPC.FGotoLable[SctiptDef.NMOVEABILITY_OK] = nIdx;
                    break;
                case SctiptDef.SMOVEABILITY_FAIL:
                    NPC.FGotoLable[SctiptDef.NMOVEABILITY_FAIL] = nIdx;
                    break;
                case SctiptDef.SASSEMBLEALL:
                    NPC.FGotoLable[SctiptDef.NASSEMBLEALL] = nIdx;
                    break;
                case SctiptDef.SASSEMBLEWEAPON:
                    NPC.FGotoLable[SctiptDef.NASSEMBLEWEAPON] = nIdx;
                    break;
                case SctiptDef.SASSEMBLEDRESS:
                    NPC.FGotoLable[SctiptDef.NASSEMBLEDRESS] = nIdx;
                    break;
                case SctiptDef.SASSEMBLEHELMET:
                    NPC.FGotoLable[SctiptDef.NASSEMBLEHELMET] = nIdx;
                    break;
                case SctiptDef.SASSEMBLENECKLACE:
                    NPC.FGotoLable[SctiptDef.NASSEMBLENECKLACE] = nIdx;
                    break;
                case SctiptDef.SASSEMBLERING:
                    NPC.FGotoLable[SctiptDef.NASSEMBLERING] = nIdx;
                    break;
                case SctiptDef.SASSEMBLEARMRING:
                    NPC.FGotoLable[SctiptDef.NASSEMBLEARMRING] = nIdx;
                    break;
                case SctiptDef.SASSEMBLEBELT:
                    NPC.FGotoLable[SctiptDef.NASSEMBLEBELT] = nIdx;
                    break;
                case SctiptDef.SASSEMBLEBOOT:
                    NPC.FGotoLable[SctiptDef.NASSEMBLEBOOT] = nIdx;
                    break;
                case SctiptDef.SASSEMBLEFAIL:
                    NPC.FGotoLable[SctiptDef.NASSEMBLEFAIL] = nIdx;
                    break;
                case SctiptDef.SCREATEHEROFAILEX:
                    NPC.FGotoLable[SctiptDef.NCREATEHEROFAILEX] = nIdx;// 创建英雄失败  By John 2012.08.04
                    break;
                case SctiptDef.SLOGOUTHEROFIRST:
                    NPC.FGotoLable[SctiptDef.NLOGOUTHEROFIRST] = nIdx;// 请将英雄设置下线  By John 2012.08.04
                    break;
                case SctiptDef.SNOTHAVEHERO:
                    NPC.FGotoLable[SctiptDef.NNOTHAVEHERO] = nIdx;// 没有英雄   By John 2012.08.04
                    break;
                case SctiptDef.SHERONAMEFILTER:
                    NPC.FGotoLable[SctiptDef.NHERONAMEFILTER] = nIdx;// 英雄名字中包含禁用字符   By John 2012.08.04
                    break;
                case SctiptDef.SHAVEHERO:
                    NPC.FGotoLable[SctiptDef.NHAVEHERO] = nIdx;// 有英雄    By John 2012.08.04
                    break;
                case SctiptDef.SCREATEHEROOK:
                    NPC.FGotoLable[SctiptDef.NCREATEHEROOK] = nIdx;// 创建英雄OK   By John 2012.08.04
                    break;
                case SctiptDef.SHERONAMEEXISTS:
                    NPC.FGotoLable[SctiptDef.NHERONAMEEXISTS] = nIdx;// 英雄名字已经存在  By John 2012.08.04
                    break;
                case SctiptDef.SDELETEHEROOK:
                    NPC.FGotoLable[SctiptDef.NDELETEHEROOK] = nIdx;// 删除英雄成功    By John 2012.08.04
                    break;
                case SctiptDef.SDELETEHEROFAIL:
                    NPC.FGotoLable[SctiptDef.NDELETEHEROFAIL] = nIdx;// 删除英雄失败    By John 2012.08.04
                    break;
                case SctiptDef.SHEROOVERCHRCOUNT:
                    NPC.FGotoLable[SctiptDef.NHEROOVERCHRCOUNT] = nIdx;// 你的帐号角色过多   By John 2012.08.04
                    break;
                default:
                    //if (NPC.m_btNPCRaceServer == DataConst.NPC_RC_FUNMERCHANT)
                    //{
                    //    TFunMerchant FunMerchant = (TFunMerchant)NPC;
                    //    if (HUtil32.CompareLStr(sLabel, SctiptDef.SSTDMODEFUNC, SctiptDef.SSTDMODEFUNC.Length))
                    //    {
                    //        sIdx = sLabel.Substring(SctiptDef.SSTDMODEFUNC.Length + 1 - 1, SctiptDef.SSTDMODEFUNC.Length);
                    //        nIndex = Convert.ToInt32(sIdx);
                    //        if (nIndex >= FunMerchant.FStdModeFunc.GetLowerBound(0) && nIndex <= FunMerchant.FStdModeFunc.GetUpperBound(0))
                    //        {
                    //            FunMerchant.FStdModeFunc[nIndex] = nIdx;
                    //        }
                    //    }
                    //    else if (HUtil32.CompareLStr(sLabel, SctiptDef.SPLAYLEVELUPEX, SctiptDef.SPLAYLEVELUPEX.Length))
                    //    {
                    //        sIdx = sLabel.Substring(SctiptDef.SPLAYLEVELUPEX.Length + 1 - 1, SctiptDef.SPLAYLEVELUPEX.Length);
                    //        nIndex = Convert.ToInt32(sIdx);
                    //        if (nIndex >= FunMerchant.FPlayLevelUp.GetLowerBound(0) && nIndex <= FunMerchant.FPlayLevelUp.GetUpperBound(0))
                    //        {
                    //            FunMerchant.FPlayLevelUp[nIndex] = nIdx;
                    //        }
                    //    }
                    //    else if (HUtil32.CompareLStr(sLabel, SctiptDef.SUSERCMD, SctiptDef.SUSERCMD.Length))
                    //    {
                    //        sIdx = sLabel.Substring(SctiptDef.SUSERCMD.Length + 1 - 1, SctiptDef.SUSERCMD.Length);
                    //        nIndex = Convert.ToInt32(sIdx);
                    //        if (nIndex >= FunMerchant.FUserCmd.GetLowerBound(0) && nIndex <= FunMerchant.FUserCmd.GetUpperBound(0))
                    //        {
                    //            FunMerchant.FUserCmd[nIndex] = nIdx;
                    //        }
                    //    }
                    //    else if (HUtil32.CompareLStr(sLabel, SctiptDef.SCLEARMISSION, SctiptDef.SCLEARMISSION.Length))
                    //    {
                    //        sIdx = sLabel.Substring(SctiptDef.SCLEARMISSION.Length + 1 - 1, SctiptDef.SCLEARMISSION.Length);
                    //        nIndex = Convert.ToInt32(sIdx);
                    //        if (nIndex >= FunMerchant.FClearMission.GetLowerBound(0) && nIndex <= FunMerchant.FClearMission.GetUpperBound(0))
                    //        {
                    //            FunMerchant.FClearMission[nIndex] = nIdx;
                    //        }
                    //    }
                    //    else if (HUtil32.CompareLStr(sLabel, SctiptDef.SMAGSELFFUNC, SctiptDef.SMAGSELFFUNC.Length))
                    //    {
                    //        sIdx = sLabel.Substring(SctiptDef.SMAGSELFFUNC.Length + 1 - 1, SctiptDef.SMAGSELFFUNC.Length);
                    //        nIndex = Convert.ToInt32(sIdx);
                    //        if (nIndex >= FunMerchant.FMagSelfFunc.GetLowerBound(0) && nIndex <= FunMerchant.FMagSelfFunc.GetUpperBound(0))
                    //        {
                    //            FunMerchant.FMagSelfFunc[nIndex] = nIdx;
                    //        }
                    //    }
                    //    else if (HUtil32.CompareLStr(sLabel, SctiptDef.SMAGTAGFUNC, SctiptDef.SMAGTAGFUNC.Length))
                    //    {
                    //        sIdx = sLabel.Substring(SctiptDef.SMAGTAGFUNC.Length + 1 - 1, SctiptDef.SMAGTAGFUNC.Length);
                    //        nIndex = Convert.ToInt32(sIdx);
                    //        if (nIndex >= FunMerchant.FMagTagFunc.GetLowerBound(0) && nIndex <= FunMerchant.FMagTagFunc.GetUpperBound(0))
                    //        {
                    //            FunMerchant.FMagTagFunc[nIndex] = nIdx;
                    //        }
                    //    }
                    //    else if (HUtil32.CompareLStr(sLabel, SctiptDef.SMAGTAGFUNCEX, SctiptDef.SMAGTAGFUNCEX.Length))
                    //    {
                    //        sIdx = sLabel.Substring(SctiptDef.SMAGTAGFUNCEX.Length + 1 - 1, SctiptDef.SMAGTAGFUNCEX.Length);
                    //        nIndex = Convert.ToInt32(sIdx);
                    //        if (nIndex >= FunMerchant.FMagTagFuncEx.GetLowerBound(0) && nIndex <= FunMerchant.FMagTagFuncEx.GetUpperBound(0))
                    //        {
                    //            FunMerchant.FMagTagFuncEx[nIndex] = nIdx;
                    //        }
                    //    }
                    //    else if (HUtil32.CompareLStr(sLabel, SctiptDef.SMAGMONFUNC, SctiptDef.SMAGMONFUNC.Length))
                    //    {
                    //        sIdx = sLabel.Substring(SctiptDef.SMAGMONFUNC.Length + 1 - 1, SctiptDef.SMAGMONFUNC.Length);
                    //        nIndex = Convert.ToInt32(sIdx);
                    //        if (nIndex >= FunMerchant.FMagMonFunc.GetLowerBound(0) && nIndex <= FunMerchant.FMagMonFunc.GetUpperBound(0))
                    //        {
                    //            FunMerchant.FMagMonFunc[nIndex] = nIdx;
                    //        }
                    //    }
                    //}
                    break;
            }
        }

        /// <summary>
        /// 格式化标签
        /// </summary>
        /// <param name="sLabel"></param>
        /// <param name="boChange"></param>
        /// <returns></returns>
        private string FormatLabelStr(string sLabel, ref bool boChange)
        {
            var result = sLabel;
            if (sLabel.IndexOf(")", StringComparison.OrdinalIgnoreCase) > -1)
            {
                HUtil32.GetValidStr3(sLabel, ref result, new[] { "(" });
                boChange = true;
            }
            return result;
        }

        /// <summary>
        /// 初始化脚本处理方法
        /// </summary>
        /// <returns></returns>
        internal string InitializeProcedure(string sMsg)
        {
            var nC = 0;
            var sCmd = string.Empty;
            var tempstr = sMsg;
            while (true)
            {
                if (tempstr.IndexOf(">", StringComparison.OrdinalIgnoreCase) < -1)
                {
                    break;
                }
                tempstr = HUtil32.ArrestStringEx(tempstr, "<", ">", ref sCmd);
                if (!string.IsNullOrEmpty(sCmd))
                {
                    if (sCmd[0] == '$')
                    {
                        InitializeVariable(sCmd, ref sMsg);
                    }
                }
                else
                {
                    break;
                }
                nC++;
                if (nC > 100)
                {
                    break;
                }
            }
            return sMsg;
        }

        /// <summary>
        /// 初始化NPC显示内容
        /// </summary>
        /// <param name="sMsg">标签内容</param>
        /// <param name="StringList">新标签列表</param>
        /// <param name="OldStringList">老标签列表</param>
        /// <param name="ScriptNameList">标签列表</param>
        /// <returns></returns>
        private string InitializeSayMsg(string sMsg, List<string> StringList, IList<string> OldStringList, IList<string> ScriptNameList)
        {
            var nC = 0;
            var s10 = string.Empty;
            var tempstr = sMsg;
            string sLabel;
            var sname = string.Empty;
            int nIdx;
            var nChangeIndex = 1;
            var nNotIdx = -1;
            var boChange = false;
            var boAddResetLabel = false;
            while (true)
            {
                if (string.IsNullOrEmpty(tempstr))
                {
                    break;
                }
                if (tempstr.IndexOf('>') <= 0)
                {
                    break;
                }
                tempstr = HUtil32.ArrestStringEx(tempstr, "<", ">", ref s10);
                if (s10 != "")
                {
                    if (s10.IndexOf("/") > 0)
                    {
                        sLabel = HUtil32.GetValidStr3(s10, ref sname, '/');
                        if (string.Compare(sLabel, "@close", true) == 0)
                        {
                            continue;
                        }
                        if (string.Compare(sLabel, "@Exit", true) == 0)
                        {
                            continue;
                        }
                        if (string.Compare(sLabel, "@main", true) == 0)
                        {
                            continue;
                        }
                        if (HUtil32.CompareLStr(sLabel, "FCOLOR", 6))
                        {
                            continue;
                        }
                        if (HUtil32.CompareLStr(sLabel, "@Move(", 6))
                        {
                            continue;
                        }
                        if (HUtil32.CompareLStr(sLabel, "~@", 2))
                        {
                            continue;
                        }
                        if (HUtil32.CompareLStr(sLabel, "@@", 2))
                        {
                            if (!boAddResetLabel)
                            {
                                boAddResetLabel = true;
                                sMsg = SctiptDef.RESETLABEL + sMsg;
                            }
                            continue;
                        }
                        nIdx = ScriptNameList.IndexOf(FormatLabelStr(sLabel, ref boChange));
                        if (nIdx == -1)
                        {
                            nIdx = nNotIdx;
                            nNotIdx -= 1;
                        }
                        else if (boChange)
                        {
                            nIdx = nChangeIndex * 100000 + nIdx;
                            nChangeIndex++;
                        }
                        OldStringList.Add(sLabel);
                        try
                        {
                            if (sLabel.Length >= 2 && sLabel[1] == '@' && sLabel[0] == '@')
                            {
                                sLabel = "@@" + nIdx;
                            }
                            else
                            {
                                sLabel = "@" + nIdx;
                            }
                        }
                        finally
                        {
                            StringList.Add(sLabel);
                        }
                        sMsg = sMsg.Replace("<" + s10 + ">", "<" + sname + "/" + sLabel + ">");
                    }
                    else if (s10[0] == '$')
                    {
                        //游戏变量处理
                        InitializeVariable(s10, ref sMsg);
                    }
                }
                else
                {
                    break;
                }
                nC++;
                if (nC >= 100)
                {
                    break;
                }
            }
            return sMsg;
        }

        /// <summary>
        /// 初始化全局变量脚本
        /// </summary>
        private void InitializeVariable(string sLabel, ref string sMsg)
        {
            var s14 = string.Empty;
            var sLabel2 = sLabel.ToUpper();
            if (sLabel2 == SctiptDef.sVAR_SERVERNAME)
            {
                sMsg = sMsg.Replace("<" + sLabel + ">", SctiptDef.tVAR_SERVERNAME);
            }
            else if (sLabel2 == SctiptDef.sVAR_SERVERIP)
            {
                sMsg = sMsg.Replace("<" + sLabel + ">", SctiptDef.tVAR_SERVERIP);
            }
            else if (sLabel2 == SctiptDef.sVAR_WEBSITE)
            {
                sMsg = sMsg.Replace("<" + sLabel + ">", SctiptDef.tVAR_WEBSITE);
            }
            else if (sLabel2 == SctiptDef.sVAR_BBSSITE)
            {
                sMsg = sMsg.Replace("<" + sLabel + ">", SctiptDef.tVAR_BBSSITE);
            }
            else if (sLabel2 == SctiptDef.sVAR_CLIENTDOWNLOAD)
            {
                sMsg = sMsg.Replace("<" + sLabel + ">", SctiptDef.tVAR_CLIENTDOWNLOAD);
            }
            else if (sLabel2 == SctiptDef.sVAR_QQ)
            {
                sMsg = sMsg.Replace("<" + sLabel + ">", SctiptDef.tVAR_QQ);
            }
            else if (sLabel2 == SctiptDef.sVAR_PHONE)
            {
                sMsg = sMsg.Replace("<" + sLabel + ">", SctiptDef.tVAR_PHONE);
            }
            else if (sLabel2 == SctiptDef.sVAR_BANKACCOUNT0)
            {
                sMsg = sMsg.Replace("<" + sLabel + ">", SctiptDef.tVAR_BANKACCOUNT0);
            }
            else if (sLabel2 == SctiptDef.sVAR_BANKACCOUNT1)
            {
                sMsg = sMsg.Replace("<" + sLabel + ">", SctiptDef.tVAR_BANKACCOUNT1);
            }
            else if (sLabel2 == SctiptDef.sVAR_BANKACCOUNT2)
            {
                sMsg = sMsg.Replace("<" + sLabel + ">", SctiptDef.tVAR_BANKACCOUNT2);
            }
            else if (sLabel2 == SctiptDef.sVAR_BANKACCOUNT3)
            {
                sMsg = sMsg.Replace("<" + sLabel + ">", SctiptDef.tVAR_BANKACCOUNT3);
            }
            else if (sLabel2 == SctiptDef.sVAR_BANKACCOUNT4)
            {
                sMsg = sMsg.Replace("<" + sLabel + ">", SctiptDef.tVAR_BANKACCOUNT4);
            }
            else if (sLabel2 == SctiptDef.sVAR_BANKACCOUNT5)
            {
                sMsg = sMsg.Replace("<" + sLabel + ">", SctiptDef.tVAR_BANKACCOUNT5);
            }
            else if (sLabel2 == SctiptDef.sVAR_BANKACCOUNT6)
            {
                sMsg = sMsg.Replace("<" + sLabel + ">", SctiptDef.tVAR_BANKACCOUNT6);
            }
            else if (sLabel2 == SctiptDef.sVAR_BANKACCOUNT7)
            {
                sMsg = sMsg.Replace("<" + sLabel + ">", SctiptDef.tVAR_BANKACCOUNT7);
            }
            else if (sLabel2 == SctiptDef.sVAR_BANKACCOUNT8)
            {
                sMsg = sMsg.Replace("<" + sLabel + ">", SctiptDef.tVAR_BANKACCOUNT8);
            }
            else if (sLabel2 == SctiptDef.sVAR_BANKACCOUNT9)
            {
                sMsg = sMsg.Replace("<" + sLabel + ">", SctiptDef.tVAR_BANKACCOUNT9);
            }
            else if (sLabel2 == SctiptDef.sVAR_GAMEGOLDNAME)
            {
                //sMsg = sMsg.Replace("<" + sLabel + ">", Grobal2.sSTRING_GAMEGOLD);
            }
            else if (sLabel2 == SctiptDef.sVAR_GAMEPOINTNAME)
            {
                // sMsg = sMsg.Replace("<" + sLabel + ">", Grobal2.sSTRING_GAMEPOINT);
            }
            else if (sLabel2 == SctiptDef.sVAR_USERCOUNT)
            {
                sMsg = sMsg.Replace("<" + sLabel + ">", SctiptDef.tVAR_USERCOUNT);
            }
            else if (sLabel2 == SctiptDef.sVAR_DATETIME)
            {
                sMsg = sMsg.Replace("<" + sLabel + ">", SctiptDef.tVAR_DATETIME);
            }
            else if (sLabel2 == SctiptDef.sVAR_USERNAME)
            {
                sMsg = sMsg.Replace("<" + sLabel + ">", SctiptDef.tVAR_USERNAME);
            }
            else if (sLabel2 == SctiptDef.sVAR_FBMAPNAME)
            { //副本
                sMsg = sMsg.Replace("<" + sLabel + ">", SctiptDef.tVAR_FBMAPNAME);
            }
            else if (sLabel2 == SctiptDef.sVAR_FBMAP)
            {
                sMsg = sMsg.Replace("<" + sLabel + ">", SctiptDef.tVAR_FBMAP);
            }
            else if (sLabel2 == SctiptDef.sVAR_ACCOUNT)
            {
                sMsg = sMsg.Replace("<" + sLabel + ">", SctiptDef.tVAR_ACCOUNT);
            }
            else if (sLabel2 == SctiptDef.sVAR_ASSEMBLEITEMNAME)
            {
                sMsg = sMsg.Replace("<" + sLabel + ">", SctiptDef.tVAR_ASSEMBLEITEMNAME);
            }
            else if (sLabel2 == SctiptDef.sVAR_GUILDMEMBERMAXLIMIT)
            {
                sMsg = sMsg.Replace("<" + sLabel + ">", SctiptDef.tVAR_GUILDMEMBERMAXLIMIT);
            }
            else if (sLabel2 == SctiptDef.sVAR_DEALGOLDPLAY)
            {
                sMsg = sMsg.Replace("<" + sLabel + ">", SctiptDef.tVAR_DEALGOLDPLAY);
            }
            else if (sLabel2 == SctiptDef.sVAR_SHOWITEM)
            {
                sMsg = sMsg.Replace("<" + sLabel + ">", SctiptDef.tVAR_SHOWITEM);
            }
            else if (sLabel2 == SctiptDef.sVAR_GAMEGLORY)
            {
                sMsg = sMsg.Replace("<" + sLabel + ">", SctiptDef.tVAR_GAMEGLORY);
            }
            else if (sLabel2 == SctiptDef.sVAR_CURRRTARGETNAME)
            {
                sMsg = sMsg.Replace("<" + sLabel + ">", SctiptDef.tVAR_CURRRTARGETNAME);
            }
            else if (sLabel2 == SctiptDef.sVAR_GETEXP)
            {
                sMsg = sMsg.Replace("<" + sLabel + ">", SctiptDef.tVAR_GETEXP);
            }
            else if (sLabel2 == SctiptDef.sVAR_REVIVALTIME)
            {
                sMsg = sMsg.Replace("<" + sLabel + ">", SctiptDef.tVAR_REVIVALTIME);
            }
            else if (sLabel2 == SctiptDef.sVAR_CURRRUSEMAGICID)
            {
                sMsg = sMsg.Replace("<" + sLabel + ">", SctiptDef.tVAR_CURRRUSEMAGICID);
            }
            else if (sLabel2 == SctiptDef.sVAR_MAGICID)
            {
                sMsg = sMsg.Replace("<" + sLabel + ">", SctiptDef.tVAR_MAGICID);
            }
            else if (sLabel2 == SctiptDef.sVAR_SUCKDAMAGE)
            {
                sMsg = sMsg.Replace("<" + sLabel + ">", SctiptDef.tVAR_SUCKDAMAGE);
            }
            else if (sLabel2 == SctiptDef.sVAR_ACCOUNTUSERNAME)
            {
                sMsg = sMsg.Replace("<" + sLabel + ">", SctiptDef.tVAR_ACCOUNTUSERNAME);
            }
            else if (sLabel2 == SctiptDef.sVAR_ANSWER1)
            {
                sMsg = sMsg.Replace("<" + sLabel + ">", SctiptDef.tVAR_ANSWER1);
            }
            else if (sLabel2 == SctiptDef.sVAR_ANSWER2)
            {
                sMsg = sMsg.Replace("<" + sLabel + ">", SctiptDef.tVAR_ANSWER2);
            }
            else if (sLabel2 == SctiptDef.sVAR_BIRTHDAY)
            {
                sMsg = sMsg.Replace("<" + sLabel + ">", SctiptDef.tVAR_BIRTHDAY);
            }
            else if (sLabel2 == SctiptDef.sVAR_EMAIL)
            {
                sMsg = sMsg.Replace("<" + sLabel + ">", SctiptDef.tVAR_EMAIL);
            }
            else if (sLabel2 == SctiptDef.sVAR_IDCARD)
            {
                sMsg = sMsg.Replace("<" + sLabel + ">", SctiptDef.tVAR_IDCARD);
            }
            else if (sLabel2 == SctiptDef.sVAR_MOBILEPHONE)
            {
                sMsg = sMsg.Replace("<" + sLabel + ">", SctiptDef.tVAR_MOBILEPHONE);
            }
            else if (sLabel2 == SctiptDef.sVAR_PASSWORD)
            {
                sMsg = sMsg.Replace("<" + sLabel + ">", SctiptDef.tVAR_PASSWORD);
            }
            else if (sLabel2 == SctiptDef.sVAR_QUIZ1)
            {
                sMsg = sMsg.Replace("<" + sLabel + ">", SctiptDef.tVAR_QUIZ1);
            }
            else if (sLabel2 == SctiptDef.sVAR_QUIZ2)
            {
                sMsg = sMsg.Replace("<" + sLabel + ">", SctiptDef.tVAR_QUIZ2);
            }
            else if (sLabel2 == SctiptDef.sVAR_SCATTERITEMNAME)
            {
                sMsg = sMsg.Replace("<" + sLabel + ">", SctiptDef.tVAR_SCATTERITEMNAME);
            }
            else if (sLabel2 == SctiptDef.sVAR_SCATTERITEMOWNERNAME)
            {
                sMsg = sMsg.Replace("<" + sLabel + ">", SctiptDef.tVAR_SCATTERITEMOWNERNAME);
            }
            else if (sLabel2 == SctiptDef.sVAR_SCATTERITEMMAPNAME)
            {
                sMsg = sMsg.Replace("<" + sLabel + ">", SctiptDef.tVAR_SCATTERITEMMAPNAME);
            }
            else if (sLabel2 == SctiptDef.sVAR_SCATTERITEMMAPDESC)
            {
                sMsg = sMsg.Replace("<" + sLabel + ">", SctiptDef.tVAR_SCATTERITEMMAPDESC);
            }
            else if (sLabel2 == SctiptDef.sVAR_SCATTERITEMX)
            {
                sMsg = sMsg.Replace("<" + sLabel + ">", SctiptDef.tVAR_SCATTERITEMX);
            }
            else if (sLabel2 == SctiptDef.sVAR_SCATTERITEMY)
            {
                sMsg = sMsg.Replace("<" + sLabel + ">", SctiptDef.tVAR_SCATTERITEMY);
            }
            else if (sLabel2 == SctiptDef.sVAR_MAPTITLE)
            {
                sMsg = sMsg.Replace("<" + sLabel + ">", SctiptDef.tVAR_MAPTITLE);
            }
            else if (sLabel2 == SctiptDef.sVAR_MAPNAME)
            {
                sMsg = sMsg.Replace("<" + sLabel + ">", SctiptDef.tVAR_MAPNAME);
            }
            else if (sLabel2 == SctiptDef.sVAR_GUILDNAME)
            {
                sMsg = sMsg.Replace("<" + sLabel + ">", SctiptDef.tVAR_GUILDNAME);
            }
            else if (sLabel2 == SctiptDef.sVAR_RANKNAME)
            {
                sMsg = sMsg.Replace("<" + sLabel + ">", SctiptDef.tVAR_RANKNAME);
            }
            else if (sLabel2 == SctiptDef.sVAR_LEVEL)
            {
                sMsg = sMsg.Replace("<" + sLabel + ">", SctiptDef.tVAR_LEVEL);
            }
            else if (sLabel2 == SctiptDef.sVAR_HP)
            {
                sMsg = sMsg.Replace("<" + sLabel + ">", SctiptDef.tVAR_HP);
            }
            else if (sLabel2 == SctiptDef.sVAR_MAXHP)
            {
                sMsg = sMsg.Replace("<" + sLabel + ">", SctiptDef.tVAR_MAXHP);
            }
            else if (sLabel2 == SctiptDef.sVAR_MP)
            {
                sMsg = sMsg.Replace("<" + sLabel + ">", SctiptDef.tVAR_MP);
            }
            else if (sLabel2 == SctiptDef.sVAR_MAXMP)
            {
                sMsg = sMsg.Replace("<" + sLabel + ">", SctiptDef.tVAR_MAXMP);
            }
            else if (sLabel2 == SctiptDef.sVAR_AC)
            {
                sMsg = sMsg.Replace("<" + sLabel + ">", SctiptDef.tVAR_AC);
            }
            else if (sLabel2 == SctiptDef.sVAR_MAXAC)
            {
                sMsg = sMsg.Replace("<" + sLabel + ">", SctiptDef.tVAR_MAXAC);
            }
            else if (sLabel2 == SctiptDef.sVAR_MAC)
            {
                sMsg = sMsg.Replace("<" + sLabel + ">", SctiptDef.tVAR_MAC);
            }
            else if (sLabel2 == SctiptDef.sVAR_MAXMAC)
            {
                sMsg = sMsg.Replace("<" + sLabel + ">", SctiptDef.tVAR_MAXMAC);
            }
            else if (sLabel2 == SctiptDef.sVAR_DC)
            {
                sMsg = sMsg.Replace("<" + sLabel + ">", SctiptDef.tVAR_DC);
            }
            else if (sLabel2 == SctiptDef.sVAR_MAXDC)
            {
                sMsg = sMsg.Replace("<" + sLabel + ">", SctiptDef.tVAR_MAXDC);
            }
            else if (sLabel2 == SctiptDef.sVAR_MC)
            {
                sMsg = sMsg.Replace("<" + sLabel + ">", SctiptDef.tVAR_MC);
            }
            else if (sLabel2 == SctiptDef.sVAR_MAXMC)
            {
                sMsg = sMsg.Replace("<" + sLabel + ">", SctiptDef.tVAR_MAXMC);
            }
            else if (sLabel2 == SctiptDef.sVAR_SC)
            {
                sMsg = sMsg.Replace("<" + sLabel + ">", SctiptDef.tVAR_SC);
            }
            else if (sLabel2 == SctiptDef.sVAR_MAXSC)
            {
                sMsg = sMsg.Replace("<" + sLabel + ">", SctiptDef.tVAR_MAXSC);
            }
            else if (sLabel2 == SctiptDef.sVAR_EXP)
            {
                sMsg = sMsg.Replace("<" + sLabel + ">", SctiptDef.tVAR_EXP);
            }
            else if (sLabel2 == SctiptDef.sVAR_MAXEXP)
            {
                sMsg = sMsg.Replace("<" + sLabel + ">", SctiptDef.tVAR_MAXEXP);
            }
            else if (sLabel2 == SctiptDef.sVAR_PKPOINT)
            {
                sMsg = sMsg.Replace("<" + sLabel + ">", SctiptDef.tVAR_PKPOINT);
            }
            else if (sLabel2 == SctiptDef.sVAR_CREDITPOINT)
            {
                sMsg = sMsg.Replace("<" + sLabel + ">", SctiptDef.tVAR_CREDITPOINT);
            }
            else if (sLabel2 == SctiptDef.sVAR_GOLDCOUNT)
            {
                sMsg = sMsg.Replace("<" + sLabel + ">", SctiptDef.tVAR_GOLDCOUNT);
            }
            else if (sLabel2 == SctiptDef.sVAR_GAMEGOLD)
            {
                sMsg = sMsg.Replace("<" + sLabel + ">", SctiptDef.tVAR_GAMEGOLD);
            }
            else if (sLabel2 == SctiptDef.sVAR_GAMEPOINT)
            {
                sMsg = sMsg.Replace("<" + sLabel + ">", SctiptDef.tVAR_GAMEPOINT);
            }
            else if (sLabel2 == SctiptDef.sVAR_LOGINTIME)
            {
                sMsg = sMsg.Replace("<" + sLabel + ">", SctiptDef.tVAR_LOGINTIME);
            }
            else if (sLabel2 == SctiptDef.sVAR_LOGINLONG)
            {
                sMsg = sMsg.Replace("<" + sLabel + ">", SctiptDef.tVAR_LOGINLONG);
            }
            else if (sLabel2 == SctiptDef.sVAR_DRESS)
            {
                sMsg = sMsg.Replace("<" + sLabel + ">", SctiptDef.tVAR_DRESS);
            }
            else if (sLabel2 == SctiptDef.sVAR_WEAPON)
            {
                sMsg = sMsg.Replace("<" + sLabel + ">", SctiptDef.tVAR_WEAPON);
            }
            else if (sLabel2 == SctiptDef.sVAR_RIGHTHAND)
            {
                sMsg = sMsg.Replace("<" + sLabel + ">", SctiptDef.tVAR_RIGHTHAND);
            }
            else if (sLabel2 == SctiptDef.sVAR_HELMET || sLabel2 == SctiptDef.sVAR_HAT)
            {
                sMsg = sMsg.Replace("<" + sLabel + ">", SctiptDef.tVAR_HELMET);
            }
            else if (sLabel2 == SctiptDef.sVAR_NECKLACE)
            {
                sMsg = sMsg.Replace("<" + sLabel + ">", SctiptDef.tVAR_NECKLACE);
            }
            else if (sLabel2 == SctiptDef.sVAR_RING_R)
            {
                sMsg = sMsg.Replace("<" + sLabel + ">", SctiptDef.tVAR_RING_R);
            }
            else if (sLabel2 == SctiptDef.sVAR_RING_L)
            {
                sMsg = sMsg.Replace("<" + sLabel + ">", SctiptDef.tVAR_RING_L);
            }
            else if (sLabel2 == SctiptDef.sVAR_ARMRING_R)
            {
                sMsg = sMsg.Replace("<" + sLabel + ">", SctiptDef.tVAR_ARMRING_R);
            }
            else if (sLabel2 == SctiptDef.sVAR_ARMRING_L)
            {
                sMsg = sMsg.Replace("<" + sLabel + ">", SctiptDef.tVAR_ARMRING_L);
            }
            else if (sLabel2 == SctiptDef.sVAR_BUJUK)
            {
                sMsg = sMsg.Replace("<" + sLabel + ">", SctiptDef.tVAR_BUJUK);
            }
            else if (sLabel2 == SctiptDef.sVAR_BELT)
            {
                sMsg = sMsg.Replace("<" + sLabel + ">", SctiptDef.tVAR_BELT);
            }
            else if (sLabel2 == SctiptDef.sVAR_BOOTS)
            {
                sMsg = sMsg.Replace("<" + sLabel + ">", SctiptDef.tVAR_BOOTS);
            }
            else if (sLabel2 == SctiptDef.sVAR_CHARM)
            {
                sMsg = sMsg.Replace("<" + sLabel + ">", SctiptDef.tVAR_CHARM);
            }
            //=======================================没有用到的==============================
            else if (sLabel2 == SctiptDef.sVAR_HOUSE)
            {
                sMsg = sMsg.Replace("<" + sLabel + ">", SctiptDef.tVAR_HOUSE);
            }
            else if (sLabel2 == SctiptDef.sVAR_CIMELIA)
            {
                sMsg = sMsg.Replace("<" + sLabel + ">", SctiptDef.tVAR_CIMELIA);
            }
            //=======================================没有用到的==============================
            else if (sLabel2 == SctiptDef.sVAR_IPADDR)
            {
                sMsg = sMsg.Replace("<" + sLabel + ">", SctiptDef.tVAR_IPADDR);
            }
            else if (sLabel2 == SctiptDef.sVAR_IPLOCAL)
            {
                sMsg = sMsg.Replace("<" + sLabel + ">", SctiptDef.tVAR_IPLOCAL);
            }
            else if (sLabel2 == SctiptDef.sVAR_GUILDBUILDPOINT)
            {
                sMsg = sMsg.Replace("<" + sLabel + ">", SctiptDef.tVAR_GUILDBUILDPOINT);
            }
            else if (sLabel2 == SctiptDef.sVAR_GUILDAURAEPOINT)
            {
                sMsg = sMsg.Replace("<" + sLabel + ">", SctiptDef.tVAR_GUILDAURAEPOINT);
            }
            else if (sLabel2 == SctiptDef.sVAR_GUILDSTABILITYPOINT)
            {
                sMsg = sMsg.Replace("<" + sLabel + ">", SctiptDef.tVAR_GUILDSTABILITYPOINT);
            }
            else if (sLabel2 == SctiptDef.sVAR_GUILDFLOURISHPOINT)
            {
                sMsg = sMsg.Replace("<" + sLabel + ">", SctiptDef.tVAR_GUILDFLOURISHPOINT);
            }
            //=================================没用用到的====================================
            else if (sLabel2 == SctiptDef.sVAR_GUILDMONEYCOUNT)
            {
                sMsg = sMsg.Replace("<" + sLabel + ">", SctiptDef.tVAR_GUILDMONEYCOUNT);
            }
            //=================================没用用到的结束====================================
            else if (sLabel2 == SctiptDef.sVAR_REQUESTCASTLEWARITEM)
            {
                sMsg = sMsg.Replace("<" + sLabel + ">", SctiptDef.tVAR_REQUESTCASTLEWARITEM);
            }
            else if (sLabel2 == SctiptDef.sVAR_REQUESTCASTLEWARDAY)
            {
                sMsg = sMsg.Replace("<" + sLabel + ">", SctiptDef.tVAR_REQUESTCASTLEWARDAY);
            }
            else if (sLabel2 == SctiptDef.sVAR_REQUESTBUILDGUILDITEM)
            {
                sMsg = sMsg.Replace("<" + sLabel + ">", SctiptDef.tVAR_REQUESTBUILDGUILDITEM);
            }
            else if (sLabel2 == SctiptDef.sVAR_OWNERGUILD)
            {
                sMsg = sMsg.Replace("<" + sLabel + ">", SctiptDef.tVAR_OWNERGUILD);
            }
            else if (sLabel2 == SctiptDef.sVAR_CASTLENAME)
            {
                sMsg = sMsg.Replace("<" + sLabel + ">", SctiptDef.tVAR_CASTLENAME);
            }
            else if (sLabel2 == SctiptDef.sVAR_LORD)
            {
                sMsg = sMsg.Replace("<" + sLabel + ">", SctiptDef.tVAR_LORD);
            }
            else if (sLabel2 == SctiptDef.sVAR_GUILDWARFEE)
            {
                sMsg = sMsg.Replace("<" + sLabel + ">", SctiptDef.tVAR_GUILDWARFEE);
            }
            else if (sLabel2 == SctiptDef.sVAR_BUILDGUILDFEE)
            {
                sMsg = sMsg.Replace("<" + sLabel + ">", SctiptDef.tVAR_BUILDGUILDFEE);
            }
            else if (sLabel2 == SctiptDef.sVAR_CASTLEWARDATE)
            {
                sMsg = sMsg.Replace("<" + sLabel + ">", SctiptDef.tVAR_CASTLEWARDATE);
            }
            else if (sLabel2 == SctiptDef.sVAR_LISTOFWAR)
            {
                sMsg = sMsg.Replace("<" + sLabel + ">", SctiptDef.tVAR_LISTOFWAR);
            }
            else if (sLabel2 == SctiptDef.sVAR_CASTLECHANGEDATE)
            {
                sMsg = sMsg.Replace("<" + sLabel + ">", SctiptDef.tVAR_CASTLECHANGEDATE);
            }
            else if (sLabel2 == SctiptDef.sVAR_CASTLEWARLASTDATE)
            {
                sMsg = sMsg.Replace("<" + sLabel + ">", SctiptDef.tVAR_CASTLEWARLASTDATE);
            }
            else if (sLabel2 == SctiptDef.sVAR_CASTLEGETDAYS)
            {
                sMsg = sMsg.Replace("<" + sLabel + ">", SctiptDef.tVAR_CASTLEGETDAYS);
            }
            else if (sLabel2 == SctiptDef.sVAR_CMD_DATE)
            {
                sMsg = sMsg.Replace("<" + sLabel + ">", SctiptDef.tVAR_CMD_DATE);
            }
            //===================================没用用到的======================================
            else if (sLabel2 == SctiptDef.sVAR_CMD_PRVMSG)
            {
                sMsg = sMsg.Replace("<" + sLabel + ">", SctiptDef.tVAR_CMD_PRVMSG);
            }
            //===================================没用用到的结束======================================
            else if (sLabel2 == SctiptDef.sVAR_CMD_ALLOWMSG)
            {
                sMsg = sMsg.Replace("<" + sLabel + ">", SctiptDef.tVAR_CMD_ALLOWMSG);
            }
            else if (sLabel2 == SctiptDef.sVAR_CMD_LETSHOUT)
            {
                sMsg = sMsg.Replace("<" + sLabel + ">", SctiptDef.tVAR_CMD_LETSHOUT);
            }
            else if (sLabel2 == SctiptDef.sVAR_CMD_LETTRADE)
            {
                sMsg = sMsg.Replace("<" + sLabel + ">", SctiptDef.tVAR_CMD_LETTRADE);
            }
            else if (sLabel2 == SctiptDef.sVAR_CMD_LETGuild)
            {
                sMsg = sMsg.Replace("<" + sLabel + ">", SctiptDef.tVAR_CMD_LETGuild);
            }
            else if (sLabel2 == SctiptDef.sVAR_CMD_ENDGUILD)
            {
                sMsg = sMsg.Replace("<" + sLabel + ">", SctiptDef.tVAR_CMD_ENDGUILD);
            }
            else if (sLabel2 == SctiptDef.sVAR_CMD_BANGUILDCHAT)
            {
                sMsg = sMsg.Replace("<" + sLabel + ">", SctiptDef.tVAR_CMD_BANGUILDCHAT);
            }
            else if (sLabel2 == SctiptDef.sVAR_CMD_AUTHALLY)
            {
                sMsg = sMsg.Replace("<" + sLabel + ">", SctiptDef.tVAR_CMD_AUTHALLY);
            }
            else if (sLabel2 == SctiptDef.sVAR_CMD_AUTH)
            {
                sMsg = sMsg.Replace("<" + sLabel + ">", SctiptDef.tVAR_CMD_AUTH);
            }
            else if (sLabel2 == SctiptDef.sVAR_CMD_AUTHCANCEL)
            {
                sMsg = sMsg.Replace("<" + sLabel + ">", SctiptDef.tVAR_CMD_AUTHCANCEL);
            }
            else if (sLabel2 == SctiptDef.sVAR_CMD_USERMOVE)
            {
                sMsg = sMsg.Replace("<" + sLabel + ">", SctiptDef.tVAR_CMD_USERMOVE);
            }
            else if (sLabel2 == SctiptDef.sVAR_CMD_SEARCHING)
            {
                sMsg = sMsg.Replace("<" + sLabel + ">", SctiptDef.tVAR_CMD_SEARCHING);
            }
            else if (sLabel2 == SctiptDef.sVAR_CMD_ALLOWGROUPCALL)
            {
                sMsg = sMsg.Replace("<" + sLabel + ">", SctiptDef.tVAR_CMD_ALLOWGROUPCALL);
            }
            else if (sLabel2 == SctiptDef.sVAR_CMD_GROUPRECALLL)
            {
                sMsg = sMsg.Replace("<" + sLabel + ">", SctiptDef.tVAR_CMD_GROUPRECALLL);
            }
            #region 没有使用的
            //===========================================没有使用的========================================
            else if (sLabel2 == SctiptDef.sVAR_CMD_ALLOWGUILDRECALL)
            {
                sMsg = sMsg.Replace("<" + sLabel + ">", SctiptDef.tVAR_CMD_ALLOWGUILDRECALL);
                //M2Share.g_GrobalManage.Add(SctiptDef.nVAR_CMD_ALLOWGUILDRECALL, SctiptDef.sVAR_CMD_ALLOWGUILDRECALL);
            }
            else if (sLabel2 == SctiptDef.sVAR_CMD_GUILDRECALLL)
            {
                sMsg = sMsg.Replace("<" + sLabel + ">", SctiptDef.tVAR_CMD_GUILDRECALLL);
                //M2Share.g_GrobalManage.Add(SctiptDef.nVAR_CMD_GUILDRECALLL, SctiptDef.sVAR_CMD_GUILDRECALLL);
            }
            else if (sLabel2 == SctiptDef.sVAR_CMD_DEAR)
            {
                sMsg = sMsg.Replace("<" + sLabel + ">", SctiptDef.tVAR_CMD_DEAR);
                //M2Share.g_GrobalManage.Add(SctiptDef.nVAR_CMD_DEAR, SctiptDef.sVAR_CMD_DEAR);
            }
            else if (sLabel2 == SctiptDef.sVAR_CMD_ALLOWDEARRCALL)
            {
                sMsg = sMsg.Replace("<" + sLabel + ">", SctiptDef.tVAR_CMD_ALLOWDEARRCALL);
                //M2Share.g_GrobalManage.Add(SctiptDef.nVAR_CMD_ALLOWDEARRCALL, SctiptDef.sVAR_CMD_ALLOWDEARRCALL);
            }
            else if (sLabel2 == SctiptDef.sVAR_CMD_DEARRECALL)
            {
                sMsg = sMsg.Replace("<" + sLabel + ">", SctiptDef.tVAR_CMD_DEARRECALL);
                //M2Share.g_GrobalManage.Add(SctiptDef.nVAR_CMD_DEARRECALL, SctiptDef.sVAR_CMD_DEARRECALL);
            }
            else if (sLabel2 == SctiptDef.sVAR_CMD_MASTER)
            {
                sMsg = sMsg.Replace("<" + sLabel + ">", SctiptDef.tVAR_CMD_MASTER);
                //M2Share.g_GrobalManage.Add(SctiptDef.nVAR_CMD_MASTER, SctiptDef.sVAR_CMD_MASTER);
            }
            else if (sLabel2 == SctiptDef.sVAR_CMD_ALLOWMASTERRECALL)
            {
                sMsg = sMsg.Replace("<" + sLabel + ">", SctiptDef.tVAR_CMD_ALLOWMASTERRECALL);
                //M2Share.g_GrobalManage.Add(SctiptDef.nVAR_CMD_ALLOWMASTERRECALL, SctiptDef.sVAR_CMD_ALLOWMASTERRECALL);
            }
            else if (sLabel2 == SctiptDef.sVAR_CMD_MASTERECALL)
            {
                sMsg = sMsg.Replace("<" + sLabel + ">", SctiptDef.tVAR_CMD_MASTERECALL);
                //M2Share.g_GrobalManage.Add(SctiptDef.nVAR_CMD_MASTERECALL, SctiptDef.sVAR_CMD_MASTERECALL);
            }
            else if (sLabel2 == SctiptDef.sVAR_CMD_TAKEONHORSE)
            {
                sMsg = sMsg.Replace("<" + sLabel + ">", SctiptDef.tVAR_CMD_TAKEONHORSE);
                //M2Share.g_GrobalManage.Add(SctiptDef.nVAR_CMD_TAKEONHORSE, SctiptDef.sVAR_CMD_TAKEONHORSE);
            }
            else if (sLabel2 == SctiptDef.sVAR_CMD_TAKEOFHORSE)
            {
                sMsg = sMsg.Replace("<" + sLabel + ">", SctiptDef.tVAR_CMD_TAKEOFHORSE);
                //M2Share.g_GrobalManage.Add(SctiptDef.nVAR_CMD_TAKEOFHORSE, SctiptDef.sVAR_CMD_TAKEOFHORSE);
            }
            else if (sLabel2 == SctiptDef.sVAR_CMD_ALLSYSMSG)
            {
                sMsg = sMsg.Replace("<" + sLabel + ">", SctiptDef.tVAR_CMD_ALLSYSMSG);
                //M2Share.g_GrobalManage.Add(SctiptDef.nVAR_CMD_ALLSYSMSG, SctiptDef.sVAR_CMD_ALLSYSMSG);
            }
            else if (sLabel2 == SctiptDef.sVAR_CMD_MEMBERFUNCTION)
            {
                sMsg = sMsg.Replace("<" + sLabel + ">", SctiptDef.tVAR_CMD_MEMBERFUNCTION);
                //M2Share.g_GrobalManage.Add(SctiptDef.nVAR_CMD_MEMBERFUNCTION, SctiptDef.sVAR_CMD_MEMBERFUNCTION);
            }
            else if (sLabel2 == SctiptDef.sVAR_CMD_MEMBERFUNCTIONEX)
            {
                sMsg = sMsg.Replace("<" + sLabel + ">", SctiptDef.tVAR_CMD_MEMBERFUNCTIONEX);
                //M2Share.g_GrobalManage.Add(SctiptDef.nVAR_CMD_MEMBERFUNCTIONEX, SctiptDef.sVAR_CMD_MEMBERFUNCTIONEX);
            }
            else if (sLabel2 == SctiptDef.sVAR_CASTLEGOLD)
            {
                sMsg = sMsg.Replace("<" + sLabel + ">", SctiptDef.tVAR_CASTLEGOLD);
                //M2Share.g_GrobalManage.Add(SctiptDef.nVAR_CASTLEGOLD, SctiptDef.sVAR_CASTLEGOLD);
            }
            else if (sLabel2 == SctiptDef.sVAR_TODAYINCOME)
            {
                sMsg = sMsg.Replace("<" + sLabel + ">", SctiptDef.tVAR_TODAYINCOME);
                //M2Share.g_GrobalManage.Add(SctiptDef.nVAR_TODAYINCOME, SctiptDef.sVAR_TODAYINCOME);
            }
            else if (sLabel2 == SctiptDef.sVAR_CASTLEDOORSTATE)
            {
                sMsg = sMsg.Replace("<" + sLabel + ">", SctiptDef.tVAR_CASTLEDOORSTATE);
                //M2Share.g_GrobalManage.Add(SctiptDef.nVAR_CASTLEDOORSTATE, SctiptDef.sVAR_CASTLEDOORSTATE);
            }
            else if (sLabel2 == SctiptDef.sVAR_REPAIRDOORGOLD)
            {
                sMsg = sMsg.Replace("<" + sLabel + ">", SctiptDef.tVAR_REPAIRDOORGOLD);
                //M2Share.g_GrobalManage.Add(SctiptDef.nVAR_REPAIRDOORGOLD, SctiptDef.sVAR_REPAIRDOORGOLD);
            }
            else if (sLabel2 == SctiptDef.sVAR_REPAIRWALLGOLD)
            {
                sMsg = sMsg.Replace("<" + sLabel + ">", SctiptDef.tVAR_REPAIRWALLGOLD);
                //M2Share.g_GrobalManage.Add(SctiptDef.nVAR_REPAIRWALLGOLD, SctiptDef.sVAR_REPAIRWALLGOLD);
            }
            else if (sLabel2 == SctiptDef.sVAR_GUARDFEE)
            {
                sMsg = sMsg.Replace("<" + sLabel + ">", SctiptDef.tVAR_GUARDFEE);
                //M2Share.g_GrobalManage.Add(SctiptDef.nVAR_GUARDFEE, SctiptDef.sVAR_GUARDFEE);
            }
            else if (sLabel2 == SctiptDef.sVAR_ARCHERFEE)
            {
                sMsg = sMsg.Replace("<" + sLabel + ">", SctiptDef.tVAR_ARCHERFEE);
                //M2Share.g_GrobalManage.Add(SctiptDef.nVAR_ARCHERFEE, SctiptDef.sVAR_ARCHERFEE);
            }
            else if (sLabel2 == SctiptDef.sVAR_GUARDRULE)
            {
                sMsg = sMsg.Replace("<" + sLabel + ">", SctiptDef.tVAR_GUARDRULE);
                //M2Share.g_GrobalManage.Add(SctiptDef.nVAR_GUARDRULE, SctiptDef.sVAR_GUARDRULE);
            }
            else if (sLabel2 == SctiptDef.sVAR_STORAGE2STATE)
            {
                sMsg = sMsg.Replace("<" + sLabel + ">", SctiptDef.tVAR_STORAGE2STATE);
                //M2Share.g_GrobalManage.Add(SctiptDef.nVAR_STORAGE2STATE, SctiptDef.sVAR_STORAGE2STATE);
            }
            else if (sLabel2 == SctiptDef.sVAR_STORAGE3STATE)
            {
                sMsg = sMsg.Replace("<" + sLabel + ">", SctiptDef.tVAR_STORAGE3STATE);
                //M2Share.g_GrobalManage.Add(SctiptDef.nVAR_STORAGE3STATE, SctiptDef.sVAR_STORAGE3STATE);
            }
            else if (sLabel2 == SctiptDef.sVAR_STORAGE4STATE)
            {
                sMsg = sMsg.Replace("<" + sLabel + ">", SctiptDef.tVAR_STORAGE4STATE);
                //M2Share.g_GrobalManage.Add(SctiptDef.nVAR_STORAGE4STATE, SctiptDef.sVAR_STORAGE4STATE);
            }
            else if (sLabel2 == SctiptDef.sVAR_STORAGE5STATE)
            {
                sMsg = sMsg.Replace("<" + sLabel + ">", SctiptDef.tVAR_STORAGE5STATE);
                //M2Share.g_GrobalManage.Add(SctiptDef.nVAR_STORAGE5STATE, SctiptDef.sVAR_STORAGE5STATE);
            }
            else if (sLabel2 == SctiptDef.sVAR_SELFNAME)
            {
                sMsg = sMsg.Replace("<" + sLabel + ">", SctiptDef.tVAR_SELFNAME);
                //M2Share.g_GrobalManage.Add(SctiptDef.nVAR_SELFNAME, SctiptDef.sVAR_SELFNAME);
            }
            else if (sLabel2 == SctiptDef.sVAR_POSENAME)
            {
                sMsg = sMsg.Replace("<" + sLabel + ">", SctiptDef.tVAR_POSENAME);
                //M2Share.g_GrobalManage.Add(SctiptDef.nVAR_POSENAME, SctiptDef.sVAR_POSENAME);
            }
            else if (sLabel2 == SctiptDef.sVAR_GAMEDIAMOND)
            {
                sMsg = sMsg.Replace("<" + sLabel + ">", SctiptDef.tVAR_GAMEDIAMOND);
                //M2Share.g_GrobalManage.Add(SctiptDef.nVAR_GAMEDIAMOND, SctiptDef.sVAR_GAMEDIAMOND);
            }
            else if (sLabel2 == SctiptDef.sVAR_GAMEGIRD)
            {
                sMsg = sMsg.Replace("<" + sLabel + ">", SctiptDef.tVAR_GAMEGIRD);
                //M2Share.g_GrobalManage.Add(SctiptDef.nVAR_GAMEGIRD, SctiptDef.sVAR_GAMEGIRD);
            }
            else if (sLabel2 == SctiptDef.sVAR_CMD_ALLOWFIREND)
            {
                sMsg = sMsg.Replace("<" + sLabel + ">", SctiptDef.tVAR_CMD_ALLOWFIREND);
                //M2Share.g_GrobalManage.Add(SctiptDef.nVAR_CMD_ALLOWFIREND, SctiptDef.sVAR_CMD_ALLOWFIREND);
            }
            else if (sLabel2 == SctiptDef.sVAR_EFFIGYSTATE)
            {
                sMsg = sMsg.Replace("<" + sLabel + ">", SctiptDef.tVAR_EFFIGYSTATE);
                //M2Share.g_GrobalManage.Add(SctiptDef.nVAR_EFFIGYSTATE, SctiptDef.sVAR_EFFIGYSTATE);
            }
            else if (sLabel2 == SctiptDef.sVAR_EFFIGYOFFSET)
            {
                sMsg = sMsg.Replace("<" + sLabel + ">", SctiptDef.tVAR_EFFIGYOFFSET);
                //M2Share.g_GrobalManage.Add(SctiptDef.nVAR_EFFIGYOFFSET, SctiptDef.sVAR_EFFIGYOFFSET);
            }
            else if (sLabel2 == SctiptDef.sVAR_YEAR)
            {
                sMsg = sMsg.Replace("<" + sLabel + ">", SctiptDef.tVAR_YEAR);
                //M2Share.g_GrobalManage.Add(SctiptDef.nVAR_YEAR, SctiptDef.sVAR_YEAR);
            }
            else if (sLabel2 == SctiptDef.sVAR_MONTH)
            {
                sMsg = sMsg.Replace("<" + sLabel + ">", SctiptDef.tVAR_MONTH);
                //M2Share.g_GrobalManage.Add(SctiptDef.nVAR_MONTH, SctiptDef.sVAR_MONTH);
            }
            else if (sLabel2 == SctiptDef.sVAR_DAY)
            {
                sMsg = sMsg.Replace("<" + sLabel + ">", SctiptDef.tVAR_DAY);
                //M2Share.g_GrobalManage.Add(SctiptDef.nVAR_DAY, SctiptDef.sVAR_DAY);
            }
            else if (sLabel2 == SctiptDef.sVAR_HOUR)
            {
                sMsg = sMsg.Replace("<" + sLabel + ">", SctiptDef.tVAR_HOUR);
                //M2Share.g_GrobalManage.Add(SctiptDef.nVAR_HOUR, SctiptDef.sVAR_HOUR);
            }
            else if (sLabel2 == SctiptDef.sVAR_MINUTE)
            {
                sMsg = sMsg.Replace("<" + sLabel + ">", SctiptDef.tVAR_MINUTE);
                //M2Share.g_GrobalManage.Add(SctiptDef.nVAR_MINUTE, SctiptDef.sVAR_MINUTE);
            }
            else if (sLabel2 == SctiptDef.sVAR_SEC)
            {
                sMsg = sMsg.Replace("<" + sLabel + ">", SctiptDef.tVAR_SEC);
                //M2Share.g_GrobalManage.Add(SctiptDef.nVAR_SEC, SctiptDef.sVAR_SEC);
            }
            else if (sLabel2 == SctiptDef.sVAR_MAP)
            {
                sMsg = sMsg.Replace("<" + sLabel + ">", SctiptDef.tVAR_MAP);
                //M2Share.g_GrobalManage.Add(SctiptDef.nVAR_MAP, SctiptDef.sVAR_MAP);
            }
            else if (sLabel2 == SctiptDef.sVAR_X)
            {
                sMsg = sMsg.Replace("<" + sLabel + ">", SctiptDef.tVAR_X);
                //M2Share.g_GrobalManage.Add(SctiptDef.nVAR_X, SctiptDef.sVAR_X);
            }
            else if (sLabel2 == SctiptDef.sVAR_Y)
            {
                sMsg = sMsg.Replace("<" + sLabel + ">", SctiptDef.tVAR_Y);
                //M2Share.g_GrobalManage.Add(SctiptDef.nVAR_Y, SctiptDef.sVAR_Y);
            }
            else if (sLabel2 == SctiptDef.sVAR_UNMASTER_FORCE)
            {
                sMsg = sMsg.Replace("<" + sLabel + ">", SctiptDef.tVAR_UNMASTER_FORCE);
                //M2Share.g_GrobalManage.Add(SctiptDef.nVAR_UNMASTER_FORCE, SctiptDef.sVAR_UNMASTER_FORCE);
            }
            else if (sLabel2 == SctiptDef.sVAR_USERGOLDCOUNT)
            {
                sMsg = sMsg.Replace("<" + sLabel + ">", SctiptDef.tVAR_USERGOLDCOUNT);
                //M2Share.g_GrobalManage.Add(SctiptDef.nVAR_USERGOLDCOUNT, SctiptDef.sVAR_USERGOLDCOUNT);
            }
            else if (sLabel2 == SctiptDef.sVAR_MAXGOLDCOUNT)
            {
                sMsg = sMsg.Replace("<" + sLabel + ">", SctiptDef.tVAR_MAXGOLDCOUNT);
                //M2Share.g_GrobalManage.Add(SctiptDef.nVAR_MAXGOLDCOUNT, SctiptDef.sVAR_MAXGOLDCOUNT);
            }
            else if (sLabel2 == SctiptDef.sVAR_STORAGEGOLDCOUNT)
            {
                sMsg = sMsg.Replace("<" + sLabel + ">", SctiptDef.tVAR_STORAGEGOLDCOUNT);
                //M2Share.g_GrobalManage.Add(SctiptDef.nVAR_STORAGEGOLDCOUNT, SctiptDef.sVAR_STORAGEGOLDCOUNT);
            }
            else if (sLabel2 == SctiptDef.sVAR_BINDGOLDCOUNT)
            {
                sMsg = sMsg.Replace("<" + sLabel + ">", SctiptDef.tVAR_BINDGOLDCOUNT);
                //M2Share.g_GrobalManage.Add(SctiptDef.nVAR_BINDGOLDCOUNT, SctiptDef.sVAR_BINDGOLDCOUNT);
            }
            else if (sLabel2 == SctiptDef.sVAR_UPGRADEWEAPONFEE)
            {
                sMsg = sMsg.Replace("<" + sLabel + ">", SctiptDef.tVAR_UPGRADEWEAPONFEE);
                //M2Share.g_GrobalManage.Add(SctiptDef.nVAR_UPGRADEWEAPONFEE, SctiptDef.sVAR_UPGRADEWEAPONFEE);
            }
            else if (sLabel2 == SctiptDef.sVAR_USERWEAPON)
            {
                sMsg = sMsg.Replace("<" + sLabel + ">", SctiptDef.tVAR_USERWEAPON);
                //M2Share.g_GrobalManage.Add(SctiptDef.nVAR_USERWEAPON, SctiptDef.sVAR_USERWEAPON);
            }
            else if (sLabel2 == SctiptDef.sVAR_CMD_STARTQUEST)
            {
                sMsg = sMsg.Replace("<" + sLabel + ">", SctiptDef.tVAR_CMD_STARTQUEST);
                //M2Share.g_GrobalManage.Add(SctiptDef.nVAR_CMD_STARTQUEST, SctiptDef.sVAR_CMD_STARTQUEST);
            }
            //===========================================没有使用的========================================
            #endregion
            else if (HUtil32.CompareLStr(sLabel2, SctiptDef.sVAR_TEAM, SctiptDef.sVAR_TEAM.Length))
            {
                s14 = sLabel2.Substring(SctiptDef.sVAR_TEAM.Length + 1 - 1, 1);
                if (s14 != "")
                {
                    sMsg = sMsg.Replace("<" + sLabel + ">", string.Format(SctiptDef.tVAR_TEAM, s14));
                }
                else
                {
                    sMsg = sMsg.Replace("<" + sLabel + ">", "????");
                }
            }
            else if (HUtil32.CompareLStr(sLabel2, SctiptDef.sVAR_HUMAN, SctiptDef.sVAR_HUMAN.Length))
            {
                HUtil32.ArrestStringEx(sLabel, "(", ")", ref s14);
                if (s14 != "")
                {
                    sMsg = sMsg.Replace("<" + sLabel + ">", string.Format(SctiptDef.tVAR_HUMAN, s14));
                }
                else
                {
                    sMsg = sMsg.Replace("<" + sLabel + ">", "????");
                }
            }
            else if (HUtil32.CompareLStr(sLabel2, SctiptDef.sVAR_GUILD, SctiptDef.sVAR_GUILD.Length))
            {
                HUtil32.ArrestStringEx(sLabel, "(", ")", ref s14);
                if (s14 != "")
                {
                    sMsg = sMsg.Replace("<" + sLabel + ">", string.Format(SctiptDef.tVAR_GUILD, s14));
                }
                else
                {
                    sMsg = sMsg.Replace("<" + sLabel + ">", "????");
                }
            }
            else if (HUtil32.CompareLStr(sLabel2, SctiptDef.sVAR_GLOBAL, SctiptDef.sVAR_GLOBAL.Length))
            {
                HUtil32.ArrestStringEx(sLabel, "(", ")", ref s14);
                if (s14 != "")
                {
                    sMsg = sMsg.Replace("<" + sLabel + ">", string.Format(SctiptDef.tVAR_GLOBAL, s14));
                }
                else
                {
                    sMsg = sMsg.Replace("<" + sLabel + ">", "????");
                }
            }
            else if (HUtil32.CompareLStr(sLabel2, SctiptDef.sVAR_STR, SctiptDef.sVAR_STR.Length))
            {
                //'欢迎使用个人银行储蓄，目前完全免费，请多利用。\ \<您的个人银行存款有/@-1>：<$46><｜/@-2><$125/G18>\ \<您的包裹里以携带有/AUTOCOLOR=249>：<$GOLDCOUNT><｜/@-2><$GOLDCOUNTX>\ \ \<存入金币/@@InPutInteger1>      <取出金币/@@InPutInteger2>      <返 回/@Main>'
                HUtil32.ArrestStringEx(sLabel, "(", ")", ref s14);
                if (s14 != "")
                {
                    sMsg = sMsg.Replace("<" + sLabel + ">", string.Format(SctiptDef.tVAR_STR, s14));
                }
                else
                {
                    sMsg = sMsg.Replace("<" + sLabel + ">", "????");
                }
            }
            else if (HUtil32.CompareLStr(sLabel2, SctiptDef.sVAR_MISSIONARITHMOMETER, SctiptDef.sVAR_MISSIONARITHMOMETER.Length))
            {
                HUtil32.ArrestStringEx(sLabel, "(", ")", ref s14);
                if (s14 != "")
                {
                    sMsg = sMsg.Replace("<" + sLabel + ">", string.Format(SctiptDef.tVAR_MISSIONARITHMOMETER, s14));
                }
                else
                {
                    sMsg = sMsg.Replace("<" + sLabel + ">", "????");
                }
            }
            else
            {
                sMsg = sMsg.Replace("<" + sLabel + ">", "????");
            }
        }
    }
}
