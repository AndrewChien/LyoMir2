using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using SystemModule;

namespace GameSvr.Scripting
{
    internal static class RobotRuntimeStateStore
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
            return Path.GetFullPath(Path.Combine(configRoot, envirDir, "CSharpRuntimeState", "robot-player-runtime-state.json"));
        }

        internal static RobotPlayerRuntimeStateResult Save(string filePath = null, UserEngine engine = null)
        {
            var result = new RobotPlayerRuntimeStateResult
            {
                StateFilePath = Path.GetFullPath(string.IsNullOrWhiteSpace(filePath) ? ResolveDefaultFilePath() : filePath)
            };
            engine ??= M2Share.UserEngine;
            if (engine == null)
            {
                result.AddError("UserEngine 未初始化，无法保存假人运行态快照。");
                return result;
            }

            try
            {
                var document = CaptureDocument(engine);
                result.CapturedQueuedCount = document.Robots.Count(item => string.Equals(item.Source, "queued", StringComparison.OrdinalIgnoreCase));
                result.CapturedActiveCount = document.Robots.Count(item => string.Equals(item.Source, "active", StringComparison.OrdinalIgnoreCase));
                foreach (var item in document.Robots)
                {
                    result.AddItem(
                        item.CharacterName,
                        item.Source,
                        "Captured",
                        "已写入假人运行态快照。",
                        item.MapName,
                        item.ConfigFileName);
                }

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
                result.AddError("保存假人运行态快照失败: " + ex.Message);
            }

            return result;
        }

        internal static RobotPlayerRuntimeStateResult RestoreToQueue(
            string filePath = null,
            RobotPlayerRuntimeStateOptions options = null,
            UserEngine engine = null)
        {
            options ??= new RobotPlayerRuntimeStateOptions();
            engine ??= M2Share.UserEngine;
            var result = new RobotPlayerRuntimeStateResult
            {
                StateFilePath = Path.GetFullPath(string.IsNullOrWhiteSpace(filePath) ? ResolveDefaultFilePath() : filePath)
            };
            result.StateFileExists = File.Exists(result.StateFilePath);

            if (!result.StateFileExists)
            {
                return result;
            }

            if (engine == null)
            {
                result.AddError("UserEngine 未初始化，无法恢复假人运行态快照。");
                return result;
            }

            RobotPlayerRuntimeStateDocument document;
            try
            {
                document = IoExecutor.Execute(() =>
                    JsonSerializer.Deserialize<RobotPlayerRuntimeStateDocument>(
                        File.ReadAllText(result.StateFilePath, Encoding.UTF8),
                        JsonOptions));
            }
            catch (Exception ex)
            {
                result.AddError("读取假人运行态快照失败: " + ex.Message);
                return result;
            }

            if (document == null)
            {
                result.AddWarning("假人运行态快照为空，已跳过恢复。");
                return result;
            }

            var queuedNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var queuedName in engine.SnapshotQueuedAICharacterNames())
            {
                if (!string.IsNullOrWhiteSpace(queuedName))
                {
                    queuedNames.Add(queuedName.Trim());
                }
            }

            var entries = document.Robots ?? new List<RobotPlayerRuntimeStateEntry>();
            result.FileEntryCount = entries.Count;
            foreach (var entry in entries)
            {
                QueueEntry(entry, options, engine, queuedNames, result);
            }

            if (result.QueuedCount > 0 && options.StartAiThread)
            {
                engine.StartAI();
            }

            return result;
        }

        private static RobotPlayerRuntimeStateDocument CaptureDocument(UserEngine engine)
        {
            var document = new RobotPlayerRuntimeStateDocument
            {
                Version = 1,
                CreatedUtc = DateTime.UtcNow
            };

            foreach (var queued in engine.SnapshotQueuedAILogons())
            {
                var entry = BuildEntry(queued, "queued");
                if (entry != null)
                {
                    document.Robots.Add(entry);
                }
            }

            foreach (var robot in engine.SnapshotActiveAIPlayObjects())
            {
                var entry = BuildEntry(robot);
                if (entry != null)
                {
                    document.Robots.Add(entry);
                }
            }

            return document;
        }

        private static RobotPlayerRuntimeStateEntry BuildEntry(TAILogon queued, string source)
        {
            if (queued == null || string.IsNullOrWhiteSpace(queued.sCharName))
            {
                return null;
            }

            return new RobotPlayerRuntimeStateEntry
            {
                Source = source ?? "queued",
                CharacterName = queued.sCharName.Trim(),
                Account = RobotPlayerIdentityService.ResolveAccountName(queued.sCharName),
                SessionId = RobotPlayerIdentityService.ResolveSessionId(queued.sCharName),
                MapName = (queued.sMapName ?? string.Empty).Trim(),
                X = queued.nX,
                Y = queued.nY,
                ConfigFileName = queued.sConfigFileName ?? string.Empty,
                HeroConfigFileName = queued.sHeroConfigFileName ?? string.Empty,
                FilePath = queued.sFilePath ?? string.Empty,
                ConfigListFileName = queued.sConfigListFileName ?? string.Empty,
                HeroConfigListFileName = queued.sHeroConfigListFileName ?? string.Empty,
                HasRuntimeState = queued.boHasRuntimeState,
                HomeMap = queued.sHomeMap ?? string.Empty,
                HomeX = queued.nHomeX,
                HomeY = queued.nHomeY,
                ProtectStatus = queued.boProtectStatus,
                ManagedMapName = queued.sManagedMapName ?? string.Empty,
                ProtectTargetX = queued.nProtectTargetX,
                ProtectTargetY = queued.nProtectTargetY,
                ProtectOK = queued.boProtectOK,
                GotoProtectXYCount = queued.nGotoProtectXYCount,
                AutoReviveCount = queued.nAutoReviveCount
            };
        }

        private static RobotPlayerRuntimeStateEntry BuildEntry(RobotPlayObject robot)
        {
            if (robot == null || string.IsNullOrWhiteSpace(robot.m_sCharName))
            {
                return null;
            }

            robot.CheckpointSharedRobotCoreRuntime();
            return new RobotPlayerRuntimeStateEntry
            {
                Source = "active",
                CharacterName = robot.m_sCharName.Trim(),
                Account = robot.m_sUserID ?? string.Empty,
                SessionId = robot.m_nSessionID,
                MapName = (robot.m_PEnvir?.sMapName ?? robot.m_sMapName ?? string.Empty).Trim(),
                X = robot.m_nCurrX,
                Y = robot.m_nCurrY,
                Direction = robot.m_btDirection,
                ConfigFileName = robot.m_sConfigFileName ?? string.Empty,
                HeroConfigFileName = robot.m_sHeroConfigFileName ?? string.Empty,
                FilePath = robot.m_sFilePath ?? string.Empty,
                ConfigListFileName = robot.m_sConfigListFileName ?? string.Empty,
                HeroConfigListFileName = robot.m_sHeroConfigListFileName ?? string.Empty,
                HasRuntimeState = true,
                HomeMap = robot.m_sHomeMap ?? string.Empty,
                HomeX = robot.m_nHomeX,
                HomeY = robot.m_nHomeY,
                ProtectStatus = robot.m_boProtectStatus,
                ManagedMapName = robot.m_ManagedEnvir?.sMapName ?? string.Empty,
                ProtectTargetX = robot.m_nProtectTargetX,
                ProtectTargetY = robot.m_nProtectTargetY,
                ProtectOK = robot.m_boProtectOK,
                GotoProtectXYCount = robot.m_nGotoProtectXYCount,
                AIStarted = robot.m_boAIStart,
                Death = robot.m_boDeath,
                AutoRevivePending = robot.m_boAIAutoRevivePending,
                AutoReviveCount = robot.m_nAIAutoReviveCount
            };
        }

        private static void QueueEntry(
            RobotPlayerRuntimeStateEntry entry,
            RobotPlayerRuntimeStateOptions options,
            UserEngine engine,
            HashSet<string> queuedNames,
            RobotPlayerRuntimeStateResult result)
        {
            var characterName = (entry?.CharacterName ?? string.Empty).Trim();
            var source = (entry?.Source ?? "runtime-state").Trim();
            var mapName = (entry?.MapName ?? string.Empty).Trim();
            var configFileName = entry?.ConfigFileName ?? string.Empty;
            if (characterName.Length == 0)
            {
                result.SkippedCount++;
                var message = "假人运行态快照存在空角色名，已跳过。";
                result.AddWarning(message);
                result.AddItem("-", source, "Skipped", message, mapName, configFileName);
                return;
            }

            if (!queuedNames.Add(characterName))
            {
                result.SkippedCount++;
                result.DuplicateCount++;
                var message = "假人运行态快照角色重复或已在队列中，已跳过: " + characterName;
                result.AddWarning(message);
                result.AddItem(characterName, source, "SkippedDuplicate", message, mapName, configFileName);
                return;
            }

            if (options.SkipExistingOnlineCharacters && engine.HasOnlineOrActiveAIPlayObject(characterName))
            {
                result.SkippedCount++;
                result.ExistingOnlineCount++;
                var message = "假人运行态快照角色已在线或已有活动假人对象，已跳过: " + characterName;
                result.AddWarning(message);
                result.AddItem(characterName, source, "SkippedOnline", message, mapName, configFileName);
                return;
            }

            if (mapName.Length == 0)
            {
                result.SkippedCount++;
                result.MapInvalidCount++;
                var message = "假人运行态快照角色缺少地图，已跳过: " + characterName;
                result.AddWarning(message);
                result.AddItem(characterName, source, "SkippedMapInvalid", message, mapName, configFileName);
                return;
            }

            var map = M2Share.MapManager?.FindMap(mapName);
            if (options.RequireMapExists && map == null)
            {
                result.SkippedCount++;
                result.MapInvalidCount++;
                var message = "假人运行态快照角色地图不存在，已跳过: " + characterName + " map=" + mapName;
                result.AddWarning(message);
                result.AddItem(characterName, source, "SkippedMapInvalid", message, mapName, configFileName);
                return;
            }

            if (options.RequireMapExists
                && options.ValidateMapCoordinates
                && map != null
                && (entry.X < 0 || entry.Y < 0 || entry.X >= map.wWidth || entry.Y >= map.wHeight))
            {
                result.SkippedCount++;
                result.MapInvalidCount++;
                var message = "假人运行态快照角色坐标超出地图范围，已跳过: "
                    + characterName
                    + " map="
                    + mapName
                    + " x="
                    + entry.X
                    + " y="
                    + entry.Y
                    + " size="
                    + map.wWidth
                    + "x"
                    + map.wHeight;
                result.AddWarning(message);
                result.AddItem(characterName, source, "SkippedMapInvalid", message, mapName, configFileName);
                return;
            }

            engine.AddAILogon(ToAILogon(entry, characterName, mapName));
            result.QueuedCount++;
            result.AddItem(characterName, source, "Queued", "已加入假人待上线队列。", mapName, configFileName);
        }

        private static TAILogon ToAILogon(RobotPlayerRuntimeStateEntry entry, string characterName, string mapName)
        {
            return new TAILogon
            {
                sCharName = characterName,
                sMapName = mapName,
                sConfigFileName = entry.ConfigFileName ?? string.Empty,
                sHeroConfigFileName = entry.HeroConfigFileName ?? string.Empty,
                sFilePath = string.IsNullOrWhiteSpace(entry.FilePath)
                    ? M2Share.g_Config?.sEnvirDir ?? string.Empty
                    : entry.FilePath,
                sConfigListFileName = string.IsNullOrWhiteSpace(entry.ConfigListFileName)
                    ? M2Share.g_Config?.sAIConfigListFileName ?? string.Empty
                    : entry.ConfigListFileName,
                sHeroConfigListFileName = string.IsNullOrWhiteSpace(entry.HeroConfigListFileName)
                    ? M2Share.g_Config?.sHeroAIConfigListFileName ?? string.Empty
                    : entry.HeroConfigListFileName,
                nX = ClampToShort(entry.X),
                nY = ClampToShort(entry.Y),
                boHasRuntimeState = entry.HasRuntimeState,
                sHomeMap = entry.HomeMap ?? string.Empty,
                nHomeX = ClampToShort(entry.HomeX),
                nHomeY = ClampToShort(entry.HomeY),
                boProtectStatus = entry.ProtectStatus,
                sManagedMapName = entry.ManagedMapName ?? string.Empty,
                nProtectTargetX = ClampToShort(entry.ProtectTargetX),
                nProtectTargetY = ClampToShort(entry.ProtectTargetY),
                boProtectOK = entry.ProtectOK,
                nGotoProtectXYCount = Math.Max(0, entry.GotoProtectXYCount),
                nAutoReviveCount = Math.Max(0, entry.AutoReviveCount)
            };
        }

        private static short ClampToShort(int value)
        {
            if (value > short.MaxValue)
            {
                return short.MaxValue;
            }

            if (value < short.MinValue)
            {
                return short.MinValue;
            }

            return (short)value;
        }

        private sealed class RobotPlayerRuntimeStateDocument
        {
            public int Version { get; set; }
            public DateTime CreatedUtc { get; set; }
            public List<RobotPlayerRuntimeStateEntry> Robots { get; set; } = new List<RobotPlayerRuntimeStateEntry>();
        }

        private sealed class RobotPlayerRuntimeStateEntry
        {
            public string Source { get; set; } = string.Empty;
            public string CharacterName { get; set; } = string.Empty;
            public string Account { get; set; } = string.Empty;
            public int SessionId { get; set; }
            public string MapName { get; set; } = string.Empty;
            public int X { get; set; }
            public int Y { get; set; }
            public int Direction { get; set; }
            public string ConfigFileName { get; set; } = string.Empty;
            public string HeroConfigFileName { get; set; } = string.Empty;
            public string FilePath { get; set; } = string.Empty;
            public string ConfigListFileName { get; set; } = string.Empty;
            public string HeroConfigListFileName { get; set; } = string.Empty;
            public bool HasRuntimeState { get; set; }
            public string HomeMap { get; set; } = string.Empty;
            public int HomeX { get; set; }
            public int HomeY { get; set; }
            public bool ProtectStatus { get; set; }
            public string ManagedMapName { get; set; } = string.Empty;
            public int ProtectTargetX { get; set; }
            public int ProtectTargetY { get; set; }
            public bool ProtectOK { get; set; }
            public int GotoProtectXYCount { get; set; }
            public bool AIStarted { get; set; }
            public bool Death { get; set; }
            public bool AutoRevivePending { get; set; }
            public int AutoReviveCount { get; set; }
        }
    }
}
