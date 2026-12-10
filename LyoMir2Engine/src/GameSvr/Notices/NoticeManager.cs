using GameSvr.Scripting;
using SystemModule.Common;

namespace GameSvr
{
    public class NoticeManager
    {
        private readonly NoticeMsg[] NoticeList = new NoticeMsg[100];

        public NoticeManager()
        {
            for (var i = NoticeList.GetLowerBound(0); i <= NoticeList.GetUpperBound(0); i++)
            {
                NoticeList[i].sMsg = string.Empty;
                NoticeList[i].sList = null;
                NoticeList[i].bo0C = true;
            }
        }

        public void LoadingNotice()
        {
            for (var i = NoticeList.GetLowerBound(0); i <= NoticeList.GetUpperBound(0); i++)
            {
                if (NoticeList[i].sMsg == "")
                {
                    continue;
                }
                var fileName = Path.Combine(M2Share.sConfigPath, M2Share.g_Config.sNoticeDir, $"{NoticeList[i].sMsg}.txt");
                if (!File.Exists(fileName)) continue;
                if (NoticeList[i].sList == null)
                {
                    NoticeList[i].sList = new StringList();
                }

                if (TryLoadCSharpNotice(NoticeList[i].sMsg, NoticeList[i].sList))
                {
                    continue;
                }

                if (IsRootNoticeName(NoticeList[i].sMsg) && !ScriptModePolicy.CanRunTxtScript("RootConfigs/Notice"))
                {
                    TxtUsageTracker.RecordBlockedReadKey("RootConfigs/Notice", "NoticeManager.LoadingNotice");
                    M2Share.MainOutMessage("[Scripts] 当前模式为仅 C#，跳过缓存公告 txt: RootConfigs/Notice");
                    if (NoticeList[i].sList != null)
                    {
                        NoticeList[i].sList.Clear();
                    }

                    continue;
                }

                try
                {
                    NoticeList[i].sList.LoadFromFile(fileName);
                }
                catch
                {
                    M2Share.ErrorMessage("Error in loading notice text. file name is " + fileName);
                }
            }
        }

        public void GetNoticeMsg(string sStr, IList<string> LoadList)
        {
            if (TryLoadCSharpNotice(sStr, LoadList))
            {
                return;
            }

            var bo15 = true;
            for (var i = NoticeList.GetLowerBound(0); i <= NoticeList.GetUpperBound(0); i++)
            {
                if (string.Compare(NoticeList[i].sMsg, sStr, StringComparison.OrdinalIgnoreCase) != 0) continue;
                if (NoticeList[i].sList != null)
                {
                    for (var j = 0; j < NoticeList[i].sList.Count; j++)
                    {
                        LoadList.Add(NoticeList[i].sList[j]);
                    }
                }
                bo15 = false;
            }
            if (!bo15)
            {
                return;
            }
            for (var i = NoticeList.GetLowerBound(0); i <= NoticeList.GetUpperBound(0); i++)
            {
                if (string.IsNullOrEmpty(NoticeList[i].sMsg))
                {
                    var fileName = Path.Combine(M2Share.sConfigPath, M2Share.g_Config.sNoticeDir, sStr + ".txt");
                    if (File.Exists(fileName))
                    {
                        if (IsRootNoticeName(sStr) && !ScriptModePolicy.CanRunTxtScript("RootConfigs/Notice"))
                        {
                            TxtUsageTracker.RecordBlockedReadKey("RootConfigs/Notice", "NoticeManager.GetNoticeMsg");
                            M2Share.MainOutMessage("[Scripts] 当前模式为仅 C#，跳过公告 txt: RootConfigs/Notice");
                            return;
                        }

                        try
                        {
                            if (NoticeList[i].sList == null)
                            {
                                NoticeList[i].sList = new StringList();
                            }
                            NoticeList[i].sList.LoadFromFile(fileName, true);
                            for (var j = 0; j < NoticeList[i].sList.Count; j++)
                            {
                                LoadList.Add(NoticeList[i].sList[j]);
                            }
                        }
                        catch (Exception)
                        {
                            M2Share.ErrorMessage("Error in loading notice text. file name is " + fileName);
                        }
                        NoticeList[i].sMsg = sStr;
                        break;
                    }
                }
            }
        }

        private static bool TryLoadCSharpNotice(string name, IList<string> target)
        {
            if (!ScriptModePolicy.ShouldRunCSharp())
            {
                return false;
            }

            var definition = M2Share.CSharpScriptManager?.CurrentRegistry?.RootConfigs?.Notice;
            if (definition == null || !IsMatchingNoticeDefinition(name, definition))
            {
                return false;
            }

            if (target != null)
            {
                target.Clear();
                foreach (var line in definition.Lines)
                {
                    target.Add(line ?? string.Empty);
                }
            }

            M2Share.MainOutMessage("[CSharpScripts] Loaded root notice from C# RootConfig.Notice: " + (target?.Count ?? 0));
            return true;
        }

        private static bool TryLoadCSharpNotice(string name, StringList target)
        {
            if (!ScriptModePolicy.ShouldRunCSharp())
            {
                return false;
            }

            var definition = M2Share.CSharpScriptManager?.CurrentRegistry?.RootConfigs?.Notice;
            if (definition == null || !IsMatchingNoticeDefinition(name, definition))
            {
                return false;
            }

            if (target != null)
            {
                target.Clear();
                foreach (var line in definition.Lines)
                {
                    target.Add(line ?? string.Empty);
                }
            }

            M2Share.MainOutMessage("[CSharpScripts] Loaded cached root notice from C# RootConfig.Notice: " + (target?.Count ?? 0));
            return true;
        }

        private static bool IsMatchingNoticeDefinition(string name, NoticeDefinition definition)
        {
            if (definition == null)
            {
                return false;
            }

            if (IsRootNoticeName(name))
            {
                return true;
            }

            return !string.IsNullOrWhiteSpace(definition.Title)
                && string.Equals(name, definition.Title, StringComparison.OrdinalIgnoreCase);
        }

        private static bool IsRootNoticeName(string name)
        {
            return string.Equals(name, "Notice", StringComparison.OrdinalIgnoreCase);
        }
    }
}
