using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using SystemModule;

namespace GameSvr.Scripting
{
    internal static class RobotCharacterStateStore
    {
        private static readonly SystemModule.Common.BoundedSerialExecutor IoExecutor = new SystemModule.Common.BoundedSerialExecutor(128);
        private static readonly Encoding Utf8NoBom = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false);
        private static readonly JsonSerializerOptions JsonOptions = new JsonSerializerOptions
        {
            Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
            WriteIndented = true
        };

        internal static string ResolveDefaultFilePath()
        {
            var configRoot = string.IsNullOrWhiteSpace(M2Share.sConfigPath)
                ? AppContext.BaseDirectory
                : M2Share.sConfigPath;
            var envirDir = string.IsNullOrWhiteSpace(M2Share.g_Config?.sEnvirDir)
                ? "Envir"
                : M2Share.g_Config.sEnvirDir;
            return Path.GetFullPath(Path.Combine(configRoot, envirDir, "CSharpRuntimeState", "robot-player-character-state.json"));
        }

        internal static RobotPlayerCharacterStateResult Save(string filePath = null, UserEngine engine = null)
        {
            var result = new RobotPlayerCharacterStateResult
            {
                StateFilePath = Path.GetFullPath(string.IsNullOrWhiteSpace(filePath) ? ResolveDefaultFilePath() : filePath)
            };
            engine ??= M2Share.UserEngine;
            if (engine == null)
            {
                result.AddError("UserEngine 未初始化，无法保存假人完整角色快照。");
                return result;
            }

            try
            {
                var document = CaptureDocument(engine, result);
                MergeQueuedExistingEntries(result.StateFilePath, engine, document, result);
                result.FileEntryCount = document.Robots.Count;

                IoExecutor.Execute(() =>
                {
                    Directory.CreateDirectory(Path.GetDirectoryName(result.StateFilePath) ?? ".");
                    var tempPath = result.StateFilePath + ".tmp";
                    File.WriteAllText(tempPath, JsonSerializer.Serialize(document, JsonOptions), Utf8NoBom);
                    File.Move(tempPath, result.StateFilePath, overwrite: true);
                });

                result.StateFileExists = true;
            }
            catch (Exception ex)
            {
                result.AddError("保存假人完整角色快照失败: " + ex.Message);
            }

            return result;
        }

        internal static RobotPlayerCharacterStateResult TryLoad(
            string characterName,
            out THumDataInfo humanData,
            string filePath = null)
        {
            humanData = null;
            var result = new RobotPlayerCharacterStateResult
            {
                CharacterName = (characterName ?? string.Empty).Trim(),
                StateFilePath = Path.GetFullPath(string.IsNullOrWhiteSpace(filePath) ? ResolveDefaultFilePath() : filePath)
            };
            result.StateFileExists = File.Exists(result.StateFilePath);
            if (string.IsNullOrWhiteSpace(result.CharacterName) || !result.StateFileExists)
            {
                return result;
            }

            RobotPlayerCharacterStateDocument document;
            try
            {
                document = IoExecutor.Execute(() =>
                    JsonSerializer.Deserialize<RobotPlayerCharacterStateDocument>(
                        File.ReadAllText(result.StateFilePath, Encoding.UTF8),
                        JsonOptions));
            }
            catch (Exception ex)
            {
                result.AddError("读取假人完整角色快照失败: " + ex.Message);
                return result;
            }

            var entries = document?.Robots ?? new List<RobotPlayerCharacterStateEntry>();
            result.FileEntryCount = entries.Count;
            var entry = entries.LastOrDefault(item =>
                item != null
                && string.Equals(item.CharacterName, result.CharacterName, StringComparison.OrdinalIgnoreCase));
            if (entry == null)
            {
                return result;
            }

            try
            {
                if (string.IsNullOrWhiteSpace(entry.HumanDataBase64))
                {
                    result.AddError("假人完整角色快照缺少角色数据: " + result.CharacterName);
                    return result;
                }

                humanData = ProtoBufDecoder.DeSerialize<THumDataInfo>(Convert.FromBase64String(entry.HumanDataBase64));
                if (humanData == null || humanData.Data == null)
                {
                    result.AddError("假人完整角色快照反序列化为空: " + result.CharacterName);
                    return result;
                }

                if (!string.Equals(humanData.Data.sCharName, result.CharacterName, StringComparison.OrdinalIgnoreCase))
                {
                    result.AddError("假人完整角色快照角色名不匹配: expected="
                        + result.CharacterName
                        + ", actual="
                        + (humanData.Data.sCharName ?? string.Empty));
                    humanData = null;
                    return result;
                }

                result.Found = true;
            }
            catch (Exception ex)
            {
                result.AddError("解析假人完整角色快照失败: " + ex.Message);
                humanData = null;
            }

            return result;
        }

        private static RobotPlayerCharacterStateDocument CaptureDocument(UserEngine engine, RobotPlayerCharacterStateResult result)
        {
            var document = new RobotPlayerCharacterStateDocument
            {
                Version = 1,
                CreatedUtc = DateTime.UtcNow
            };

            foreach (var robot in engine.SnapshotActiveAIPlayObjects())
            {
                var entry = BuildEntry(robot, result);
                if (entry != null)
                {
                    document.Robots.Add(entry);
                }
            }
            result.CapturedCount = document.Robots.Count;

            return document;
        }

        private static void MergeQueuedExistingEntries(
            string filePath,
            UserEngine engine,
            RobotPlayerCharacterStateDocument document,
            RobotPlayerCharacterStateResult result)
        {
            var queuedNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var queuedName in engine.SnapshotQueuedAICharacterNames())
            {
                if (!string.IsNullOrWhiteSpace(queuedName))
                {
                    queuedNames.Add(queuedName.Trim());
                }
            }

            if (queuedNames.Count == 0 || !File.Exists(filePath))
            {
                return;
            }

            RobotPlayerCharacterStateDocument existing;
            try
            {
                existing = IoExecutor.Execute(() =>
                    JsonSerializer.Deserialize<RobotPlayerCharacterStateDocument>(
                        File.ReadAllText(filePath, Encoding.UTF8),
                        JsonOptions));
            }
            catch (Exception ex)
            {
                result.AddWarning("读取旧假人完整角色快照用于队列保留失败，已仅保存当前活动假人: " + ex.Message);
                return;
            }

            var activeNames = new HashSet<string>(
                document.Robots
                    .Where(item => item != null && !string.IsNullOrWhiteSpace(item.CharacterName))
                    .Select(item => item.CharacterName.Trim()),
                StringComparer.OrdinalIgnoreCase);
            foreach (var entry in existing?.Robots ?? new List<RobotPlayerCharacterStateEntry>())
            {
                if (entry == null
                    || string.IsNullOrWhiteSpace(entry.CharacterName)
                    || !queuedNames.Contains(entry.CharacterName.Trim())
                    || activeNames.Contains(entry.CharacterName.Trim()))
                {
                    continue;
                }

                document.Robots.Add(entry);
                activeNames.Add(entry.CharacterName.Trim());
            }
        }

        private static RobotPlayerCharacterStateEntry BuildEntry(RobotPlayObject robot, RobotPlayerCharacterStateResult result)
        {
            if (robot == null
                || robot.m_boGhost
                || string.IsNullOrWhiteSpace(robot.m_sCharName))
            {
                return null;
            }

            RobotPlayerIdentityService.ApplyTo(robot);
            var humanData = new THumDataInfo();
            humanData.Data.Initialization();
            robot.MakeSaveRcd(ref humanData);
            humanData.Header.sAccount = robot.m_sUserID ?? string.Empty;
            humanData.Header.sName = robot.m_sCharName ?? string.Empty;
            humanData.Data.sAccount = robot.m_sUserID ?? string.Empty;
            humanData.Data.sCharName = robot.m_sCharName ?? string.Empty;

            var payload = ProtoBufDecoder.Serialize(humanData);
            if (payload == null || payload.Length == 0)
            {
                result.AddWarning("假人完整角色快照序列化失败，已跳过: " + robot.m_sCharName);
                return null;
            }

            return new RobotPlayerCharacterStateEntry
            {
                CharacterName = robot.m_sCharName.Trim(),
                AccountName = robot.m_sUserID ?? string.Empty,
                MapName = robot.m_sMapName ?? string.Empty,
                X = robot.m_nCurrX,
                Y = robot.m_nCurrY,
                Level = robot.m_Abil.Level,
                Gold = robot.m_nGold,
                BagItemCount = robot.m_ItemList?.Count(item => item != null && item.wIndex > 0) ?? 0,
                MagicCount = robot.m_MagicList?.Count(item => item != null && item.wMagIdx > 0) ?? 0,
                CapturedUtc = DateTime.UtcNow,
                HumanDataBase64 = Convert.ToBase64String(payload)
            };
        }

        private sealed class RobotPlayerCharacterStateDocument
        {
            public int Version { get; set; }
            public DateTime CreatedUtc { get; set; }
            public List<RobotPlayerCharacterStateEntry> Robots { get; set; } = new List<RobotPlayerCharacterStateEntry>();
        }

        private sealed class RobotPlayerCharacterStateEntry
        {
            public string CharacterName { get; set; } = string.Empty;
            public string AccountName { get; set; } = string.Empty;
            public string MapName { get; set; } = string.Empty;
            public short X { get; set; }
            public short Y { get; set; }
            public ushort Level { get; set; }
            public int Gold { get; set; }
            public int BagItemCount { get; set; }
            public int MagicCount { get; set; }
            public DateTime CapturedUtc { get; set; }
            public string HumanDataBase64 { get; set; } = string.Empty;
        }
    }
}
