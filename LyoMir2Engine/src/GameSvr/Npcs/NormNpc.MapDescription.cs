using System;
using System.IO;
using System.Text;
using SystemModule;

namespace GameSvr
{
    public partial class NormNpc
    {
        private bool ActionOfChangeMapDesc(TPlayObject PlayObject, TQuestActionInfo QuestActionInfo)
        {
            var mapDesc = ResolveActionTextOrLiteral(PlayObject, GetActionArg(QuestActionInfo, 0)).Trim();
            var saveFlag = ResolveActionInt(PlayObject, GetActionArg(QuestActionInfo, 1), QuestActionInfo.nParam2, 0);
            if (string.IsNullOrWhiteSpace(mapDesc))
            {
                ScriptActionError(PlayObject, "", QuestActionInfo, M2Share.sSC_PASTEMAP);
                return false;
            }

            var envir = PlayObject?.m_PEnvir;
            if (envir == null && PlayObject != null && !string.IsNullOrWhiteSpace(PlayObject.m_sMapName))
            {
                envir = M2Share.MapManager?.FindMap(PlayObject.m_sMapName);
            }

            if (envir == null)
            {
                ScriptActionError(PlayObject, "当前地图不存在", QuestActionInfo, M2Share.sSC_PASTEMAP);
                return false;
            }

            if (saveFlag != 0 && !TrySaveMapDescription(envir.sMapName, mapDesc))
            {
                ScriptActionError(PlayObject, "保存地图显示名失败", QuestActionInfo, M2Share.sSC_PASTEMAP);
                return false;
            }

            envir.sMapDesc = mapDesc;
            NotifyMapDescriptionChanged(envir);
            return true;
        }

        private static void NotifyMapDescriptionChanged(Envirnoment envir)
        {
            if (envir == null || M2Share.UserEngine == null || M2Share.GateManager == null)
            {
                return;
            }

            var musicId = envir.Flag?.boMUSIC == true ? envir.Flag.nMUSICID : -1;
            foreach (var player in M2Share.UserEngine.PlayObjects)
            {
                if (player == null
                    || player.m_boDeath
                    || (!ReferenceEquals(player.m_PEnvir, envir) && !string.Equals(player.m_sMapName, envir.sMapName, StringComparison.OrdinalIgnoreCase)))
                {
                    continue;
                }

                player.SendDefMessage(Grobal2.SM_MAPDESCRIPTION, musicId, 0, 0, 0, envir.sMapDesc);
            }
        }

        private static bool TrySaveMapDescription(string mapName, string mapDesc)
        {
            if (string.IsNullOrWhiteSpace(mapName) || M2Share.g_Config == null)
            {
                return false;
            }

            return TrySaveMapDescription(
                ResolveEnvirPath("MapInfo.txt"),
                mapName,
                mapDesc,
                new HashSet<string>(StringComparer.OrdinalIgnoreCase));
        }

        private static bool TrySaveMapDescription(string filePath, string mapName, string mapDesc, HashSet<string> visitedFiles)
        {
            if (string.IsNullOrWhiteSpace(filePath) || !File.Exists(filePath))
            {
                return false;
            }

            var fullPath = Path.GetFullPath(filePath);
            if (!visitedFiles.Add(fullPath))
            {
                return false;
            }

            var encoding = DetectMapInfoEncoding(fullPath);
            var lines = File.ReadAllLines(fullPath, encoding);
            var changed = false;
            var childChanged = false;
            for (var i = 0; i < lines.Length; i++)
            {
                if (TryRewriteMapInfoLine(lines[i], mapName, mapDesc, out var newLine))
                {
                    lines[i] = newLine;
                    changed = true;
                    continue;
                }

                var subMapInfoPath = ResolveSubMapInfoPath(lines[i]);
                if (!string.IsNullOrEmpty(subMapInfoPath) && TrySaveMapDescription(subMapInfoPath, mapName, mapDesc, visitedFiles))
                {
                    childChanged = true;
                }
            }

            if (changed)
            {
                File.WriteAllLines(fullPath, lines, encoding);
            }

            return changed || childChanged;
        }

        private static string ResolveSubMapInfoPath(string line)
        {
            if (string.IsNullOrWhiteSpace(line))
            {
                return string.Empty;
            }

            var text = line.Trim();
            if (!TryReadMapInfoToken(text, 0, out var command, out _, out _, out var nextIndex)
                || !string.Equals(command, "ConnectMapInfo", StringComparison.OrdinalIgnoreCase)
                || !TryReadMapInfoToken(text, nextIndex, out var fileName, out _, out _, out _)
                || string.IsNullOrWhiteSpace(fileName))
            {
                return string.Empty;
            }

            if (Path.IsPathRooted(fileName))
            {
                return fileName;
            }

            return ResolveEnvirPath(Path.Combine("MapInfo", fileName));
        }

        private static string ResolveEnvirPath(string relativePath)
        {
            var configRoot = string.IsNullOrWhiteSpace(M2Share.sConfigPath)
                ? AppContext.BaseDirectory
                : M2Share.sConfigPath;
            var envirDir = string.IsNullOrWhiteSpace(M2Share.g_Config?.sEnvirDir)
                ? ".\\Envir\\"
                : M2Share.g_Config.sEnvirDir;
            return Path.Combine(configRoot, envirDir, relativePath);
        }

        private static Encoding DetectMapInfoEncoding(string filePath)
        {
            var bytes = File.ReadAllBytes(filePath);
            if (bytes.Length >= 3 && bytes[0] == 0xEF && bytes[1] == 0xBB && bytes[2] == 0xBF)
            {
                return new UTF8Encoding(encoderShouldEmitUTF8Identifier: true);
            }

            try
            {
                _ = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false, throwOnInvalidBytes: true).GetString(bytes);
                return new UTF8Encoding(encoderShouldEmitUTF8Identifier: false);
            }
            catch (DecoderFallbackException)
            {
                return LegacyProtocolEncoding.Gb2312;
            }
        }

        private static bool TryRewriteMapInfoLine(string line, string mapName, string mapDesc, out string newLine)
        {
            newLine = line;
            if (string.IsNullOrWhiteSpace(line))
            {
                return false;
            }

            var openIndex = line.IndexOf('[');
            if (openIndex < 0 || line[..openIndex].Trim().Length > 0)
            {
                return false;
            }

            var closeIndex = line.IndexOf(']', openIndex + 1);
            if (closeIndex < 0)
            {
                return false;
            }

            var content = line.Substring(openIndex + 1, closeIndex - openIndex - 1);
            if (!TryReadMapInfoToken(content, 0, out var mapSpec, out _, out _, out var descSearchStart)
                || !string.Equals(GetRuntimeMapName(mapSpec), mapName, StringComparison.OrdinalIgnoreCase)
                || !TryReadMapInfoToken(content, descSearchStart, out _, out var descStart, out var descEnd, out _)
                || !TryFormatMapDescription(mapDesc, out var formattedDesc))
            {
                return false;
            }

            var newContent = content[..descStart] + formattedDesc + content[descEnd..];
            newLine = line[..(openIndex + 1)] + newContent + line[closeIndex..];
            return true;
        }

        private static bool TryReadMapInfoToken(string text, int startIndex, out string token, out int tokenStart, out int tokenEnd, out int nextIndex)
        {
            token = string.Empty;
            tokenStart = -1;
            tokenEnd = -1;
            nextIndex = startIndex;
            if (string.IsNullOrEmpty(text))
            {
                return false;
            }

            var index = Math.Max(0, startIndex);
            while (index < text.Length && IsMapInfoSeparator(text[index]))
            {
                index++;
            }

            if (index >= text.Length)
            {
                nextIndex = index;
                return false;
            }

            tokenStart = index;
            if (text[index] == '"')
            {
                index++;
                var value = new StringBuilder();
                while (index < text.Length)
                {
                    var current = text[index];
                    if (current == '"' && (index == 0 || text[index - 1] != '\\'))
                    {
                        index++;
                        tokenEnd = index;
                        token = value.ToString();
                        nextIndex = index;
                        return true;
                    }

                    if (current == '\\' && index + 1 < text.Length && text[index + 1] == '"')
                    {
                        value.Append('"');
                        index += 2;
                        continue;
                    }

                    value.Append(current);
                    index++;
                }

                tokenEnd = text.Length;
                token = value.ToString();
                nextIndex = text.Length;
                return true;
            }

            while (index < text.Length && !IsMapInfoSeparator(text[index]))
            {
                index++;
            }

            tokenEnd = index;
            token = text[tokenStart..tokenEnd];
            nextIndex = index;
            return !string.IsNullOrEmpty(token);
        }

        private static bool IsMapInfoSeparator(char value)
        {
            return value == ' ' || value == ',' || value == '\t';
        }

        private static string GetRuntimeMapName(string mapSpec)
        {
            if (string.IsNullOrEmpty(mapSpec))
            {
                return string.Empty;
            }

            var splitIndex = mapSpec.IndexOf('|');
            if (splitIndex >= 0)
            {
                return mapSpec[..splitIndex];
            }

            var fileStart = mapSpec.IndexOf('<');
            return fileStart >= 0 ? mapSpec[..fileStart] : mapSpec;
        }

        private static bool TryFormatMapDescription(string mapDesc, out string formattedDesc)
        {
            formattedDesc = string.Empty;
            if (mapDesc == null || mapDesc.Contains('"'))
            {
                return false;
            }

            if (mapDesc.IndexOfAny(new[] { ' ', ',', '\t' }) < 0)
            {
                formattedDesc = mapDesc;
                return true;
            }

            formattedDesc = "\"" + mapDesc + "\"";
            return true;
        }
    }
}
