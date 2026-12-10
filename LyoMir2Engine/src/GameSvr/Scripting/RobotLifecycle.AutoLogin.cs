using SystemModule;

namespace GameSvr.Scripting
{
    internal sealed partial class RobotLifecycleService
    {
        private int QueueDummyRobotsCore(string mapName, short x, short y, int count, bool startAiThread)
        {
            if (count <= 0 || _engine == null)
            {
                return 0;
            }

            var normalizedMapName = (mapName ?? string.Empty).Trim();
            var queuedCount = 0;
            for (var i = 0; i < count; i++)
            {
                var characterName = EnvirRuntimeDataService.GetDummyName(0, 0, true);
                if (string.IsNullOrWhiteSpace(characterName))
                {
                    break;
                }

                _engine.AddAILogon(new TAILogon
                {
                    sCharName = characterName,
                    sConfigFileName = M2Share.g_DummyConfigFileName ?? string.Empty,
                    sHeroConfigFileName = string.Empty,
                    sFilePath = M2Share.g_Config?.sEnvirDir ?? string.Empty,
                    sConfigListFileName = M2Share.g_Config?.sAIConfigListFileName ?? string.Empty,
                    sHeroConfigListFileName = M2Share.g_Config?.sHeroAIConfigListFileName ?? string.Empty,
                    sMapName = normalizedMapName,
                    nX = x,
                    nY = y
                });
                queuedCount++;
            }

            if (queuedCount > 0)
            {
                _engine.FlushAIRuntimeStateSnapshot(force: true);
                if (startAiThread)
                {
                    _engine.StartAI();
                }
            }

            return queuedCount;
        }

        private AutoLoginRobotQueueResult QueueConfiguredRobotsCore(AutoLoginRobotQueueOptions options)
        {
            options ??= new AutoLoginRobotQueueOptions();
            var result = new AutoLoginRobotQueueResult();
            var entries = M2Share.g_AutoLoginList ?? Array.Empty<AutoLoginEntry>();
            result.ConfiguredCount = entries.Count;

            if (entries.Count == 0)
            {
                return result;
            }

            if (_engine == null)
            {
                result.AddError("UserEngine 未初始化，无法排队 AutoLogin 假人。");
                return result;
            }

            var queuedNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var queuedName in _engine.SnapshotQueuedAICharacterNames())
            {
                if (!string.IsNullOrWhiteSpace(queuedName))
                {
                    queuedNames.Add(queuedName.Trim());
                }
            }

            var currentRobotCount = _engine.AILogonQueueCount + _engine.AIPlayObjectCount;

            foreach (var entry in entries)
            {
                if (options.MaxQueueAdds > 0 && result.QueuedCount >= options.MaxQueueAdds)
                {
                    break;
                }

                var characterName = (entry?.CharacterName ?? string.Empty).Trim();
                if (characterName.Length == 0)
                {
                    result.SkippedCount++;
                    var message = "AutoLogin.txt 存在空角色名，已跳过。";
                    result.AddWarning(message);
                    result.AddItem("-", "Skipped", message);
                    continue;
                }

                if (!queuedNames.Add(characterName))
                {
                    result.SkippedCount++;
                    result.DuplicateCount++;
                    var message = "AutoLogin.txt 角色重复或已在假人登录队列中，已跳过: " + characterName;
                    if (!options.SuppressExistingRobotWarnings)
                    {
                        result.AddWarning(message);
                    }
                    result.AddItem(characterName, "SkippedDuplicate", message);
                    continue;
                }

                if (options.SkipExistingOnlineCharacters && _engine.HasOnlineOrActiveAIPlayObject(characterName))
                {
                    result.SkippedCount++;
                    result.ExistingOnlineCount++;
                    var message = "AutoLogin.txt 角色已在线或已有活动假人对象，已跳过: " + characterName;
                    if (!options.SuppressExistingRobotWarnings)
                    {
                        result.AddWarning(message);
                    }
                    result.AddItem(characterName, "SkippedOnline", message);
                    continue;
                }

                if (options.MaxTotalRobots > 0 && currentRobotCount >= options.MaxTotalRobots)
                {
                    result.SkippedCount++;
                    result.LimitSkippedCount++;
                    var message = "AutoLogin.txt 已达到假人总量限制，已跳过: " + characterName + " limit=" + options.MaxTotalRobots;
                    result.AddWarning(message);
                    result.AddItem(characterName, "SkippedLimit", message);
                    continue;
                }

                short x = 0;
                short y = 0;
                var mapName = _engine.GetHomeInfo(ref x, ref y);
                if (string.IsNullOrWhiteSpace(mapName))
                {
                    result.SkippedCount++;
                    var message = "AutoLogin.txt 角色缺少可用出生地图，已跳过: " + characterName;
                    result.AddWarning(message);
                    result.AddItem(characterName, "SkippedMapInvalid", message);
                    continue;
                }

                var map = M2Share.MapManager?.FindMap(mapName);
                if (options.RequireMapExists && map == null)
                {
                    result.SkippedCount++;
                    result.MapInvalidCount++;
                    var message = "AutoLogin.txt 角色出生地图不存在，已跳过: " + characterName + " map=" + mapName;
                    result.AddWarning(message);
                    result.AddItem(characterName, "SkippedMapInvalid", message, mapName);
                    continue;
                }

                if (options.RequireMapExists
                    && options.ValidateMapCoordinates
                    && map != null
                    && (x < 0 || y < 0 || x >= map.wWidth || y >= map.wHeight))
                {
                    result.SkippedCount++;
                    result.MapInvalidCount++;
                    var message = "AutoLogin.txt 角色出生坐标超出地图范围，已跳过: "
                        + characterName
                        + " map="
                        + mapName
                        + " x="
                        + x
                        + " y="
                        + y
                        + " size="
                        + map.wWidth
                        + "x"
                        + map.wHeight;
                    result.AddWarning(message);
                    result.AddItem(characterName, "SkippedMapInvalid", message, mapName);
                    continue;
                }

                _engine.AddAILogon(new TAILogon
                {
                    sCharName = characterName,
                    sConfigFileName = M2Share.g_DummyConfigFileName ?? string.Empty,
                    sHeroConfigFileName = string.Empty,
                    sFilePath = M2Share.g_Config?.sEnvirDir ?? string.Empty,
                    sConfigListFileName = M2Share.g_Config?.sAIConfigListFileName ?? string.Empty,
                    sHeroConfigListFileName = M2Share.g_Config?.sHeroAIConfigListFileName ?? string.Empty,
                    sMapName = mapName.Trim(),
                    nX = x,
                    nY = y
                });
                result.QueuedCount++;
                currentRobotCount++;
                result.AddItem(characterName, "Queued", "已加入假人待上线队列。", mapName.Trim());
            }

            if (result.QueuedCount > 0 && options.StartAiThread)
            {
                _engine.FlushAIRuntimeStateSnapshot(force: true);
                _engine.StartAI();
            }
            else if (result.QueuedCount > 0)
            {
                _engine.FlushAIRuntimeStateSnapshot(force: true);
            }

            return result;
        }
    }
}
