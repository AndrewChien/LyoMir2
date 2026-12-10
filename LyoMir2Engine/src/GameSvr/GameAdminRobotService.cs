using AdminContracts;
using GameSvr.Scripting;
using SystemModule;

namespace GameSvr;

public sealed class GameAdminRobotService
{
    public GameServerAdminRobotHostOverviewDto GetHostOverview()
    {
        var engine = M2Share.UserEngine;
        if (engine == null)
        {
            return GameAdminRobotHostOverviewService.Build(
                null,
                new GameAdminRobotHostActiveSummary(0, 0, 0, string.Empty),
                0);
        }

        IReadOnlyList<RobotPlayObject> activeRobots = engine.SnapshotActiveAIPlayObjects();
        int activeCount = 0;
        int configLoadFailed = 0;
        int configWarnings = 0;
        string configFailureSample = string.Empty;
        foreach (RobotPlayObject robot in activeRobots)
        {
            if (robot == null)
            {
                continue;
            }

            activeCount++;
            configWarnings += Math.Max(0, robot.m_nAIConfigWarningCount);
            if (!robot.m_boAIConfigLoaded)
            {
                configLoadFailed++;
                if (string.IsNullOrWhiteSpace(configFailureSample))
                {
                    configFailureSample = robot.m_sAIConfigLoadMessage ?? string.Empty;
                }
            }
        }

        int queueCount = engine.SnapshotQueuedAILogons().Count(static item => item != null);
        return GameAdminRobotHostOverviewService.Build(
            engine,
            new GameAdminRobotHostActiveSummary(
                activeCount,
                configLoadFailed,
                configWarnings,
                configFailureSample),
            queueCount);
    }

    public GameServerAdminRobotListDto GetRobots(string nameFilter = null)
    {
        var engine = M2Share.UserEngine;
        if (engine == null)
        {
            return new GameServerAdminRobotListDto
            {
                GeneratedAtUtc = DateTimeOffset.UtcNow,
                HostOverview = GameAdminRobotHostOverviewService.Build(null, Array.Empty<GameServerAdminActiveRobotDto>(), 0)
            };
        }

        var normalizedFilter = string.IsNullOrWhiteSpace(nameFilter) ? null : nameFilter.Trim();
        var queued = engine.SnapshotQueuedAILogons()
            .Where(item => item != null)
            .Where(item => string.IsNullOrWhiteSpace(normalizedFilter)
                || (!string.IsNullOrWhiteSpace(item.sCharName)
                    && item.sCharName.Contains(normalizedFilter, StringComparison.OrdinalIgnoreCase)))
            .Select(item => new GameServerAdminQueuedRobotDto
            {
                CharacterName = item.sCharName ?? string.Empty,
                Account = RobotPlayerIdentityService.ResolveAccountName(item.sCharName),
                SessionId = RobotPlayerIdentityService.ResolveSessionId(item.sCharName),
                MapName = item.sMapName ?? string.Empty,
                X = item.nX,
                Y = item.nY,
                ConfigFileName = item.sConfigFileName ?? string.Empty,
                HeroConfigFileName = item.sHeroConfigFileName ?? string.Empty,
                FilePath = item.sFilePath ?? string.Empty,
                ConfigListFileName = item.sConfigListFileName ?? string.Empty,
                HeroConfigListFileName = item.sHeroConfigListFileName ?? string.Empty,
                HasRuntimeState = item.boHasRuntimeState,
                HomeMap = item.sHomeMap ?? string.Empty,
                HomeX = item.nHomeX,
                HomeY = item.nHomeY,
                ProtectStatus = item.boProtectStatus,
                ManagedMapName = item.sManagedMapName ?? string.Empty,
                ProtectTargetX = item.nProtectTargetX,
                ProtectTargetY = item.nProtectTargetY,
                ProtectOk = item.boProtectOK,
                GotoProtectXYCount = item.nGotoProtectXYCount,
                AutoReviveCount = item.nAutoReviveCount
            })
            .OrderBy(item => item.CharacterName, StringComparer.OrdinalIgnoreCase)
            .ToArray();

        var active = engine.SnapshotActiveAIPlayObjects()
            .Where(item => item != null)
            .Where(item => string.IsNullOrWhiteSpace(normalizedFilter)
                || (!string.IsNullOrWhiteSpace(item.m_sCharName)
                    && item.m_sCharName.Contains(normalizedFilter, StringComparison.OrdinalIgnoreCase)))
            .Select(item => new GameServerAdminActiveRobotDto
            {
                CharacterName = item.m_sCharName ?? string.Empty,
                Account = item.m_sUserID ?? string.Empty,
                SessionId = item.m_nSessionID,
                MapName = item.m_sMapName ?? string.Empty,
                X = item.m_nCurrX,
                Y = item.m_nCurrY,
                Level = item.m_Abil.Level,
                Job = item.m_btJob,
                Gender = (int)item.m_btGender,
                AiStarted = item.m_boAIStart,
                ManagedMapName = item.m_ManagedEnvir?.sMapName ?? string.Empty,
                ProtectStatus = item.m_boProtectStatus,
                ProtectTargetX = item.m_nProtectTargetX,
                ProtectTargetY = item.m_nProtectTargetY,
                ProtectOk = item.m_boProtectOK,
                GotoProtectXYCount = item.m_nGotoProtectXYCount,
                AutoRevivePending = item.m_boAIAutoRevivePending,
                AutoReviveCount = item.m_nAIAutoReviveCount,
                CharacterStateRestored = item.m_boAICharacterStateRestored,
                AiConfigLoaded = item.m_boAIConfigLoaded,
                AiConfigResolvedFileName = item.m_sAIConfigResolvedFileName ?? string.Empty,
                AiConfigLoadMessage = item.m_sAIConfigLoadMessage ?? string.Empty,
                AiConfigWarningCount = item.m_nAIConfigWarningCount,
                ConfigFileName = item.m_sConfigFileName ?? string.Empty,
                HeroConfigFileName = item.m_sHeroConfigFileName ?? string.Empty,
                FilePath = item.m_sFilePath ?? string.Empty,
                ConfigListFileName = item.m_sConfigListFileName ?? string.Empty,
                HeroConfigListFileName = item.m_sHeroConfigListFileName ?? string.Empty
            })
            .OrderBy(item => item.CharacterName, StringComparer.OrdinalIgnoreCase)
            .ToArray();

        return new GameServerAdminRobotListDto
        {
            GeneratedAtUtc = DateTimeOffset.UtcNow,
            QueueCount = queued.Length,
            ActiveCount = active.Length,
            HostOverview = GameAdminRobotHostOverviewService.Build(engine, active, queued.Length),
            Queued = queued,
            Active = active
        };
    }

    public GameServerAdminRobotDetailDto GetRobotDetail(string characterName)
    {
        var engine = M2Share.UserEngine;
        if (engine == null || string.IsNullOrWhiteSpace(characterName))
        {
            return new GameServerAdminRobotDetailDto
            {
                GeneratedAtUtc = DateTimeOffset.UtcNow,
                Summary = "未找到假人详情。"
            };
        }

        var normalized = characterName.Trim();
        var active = engine.SnapshotActiveAIPlayObjects()
            .FirstOrDefault(item => item != null && string.Equals(item.m_sCharName, normalized, StringComparison.OrdinalIgnoreCase));
        if (active != null)
        {
            return BuildActiveDetail(active);
        }

        var queued = engine.SnapshotQueuedAILogons()
            .FirstOrDefault(item => item != null && string.Equals(item.sCharName, normalized, StringComparison.OrdinalIgnoreCase));
        if (queued != null)
        {
            return new GameServerAdminRobotDetailDto
            {
                GeneratedAtUtc = DateTimeOffset.UtcNow,
                Found = true,
                IsQueued = true,
                CharacterName = queued.sCharName ?? string.Empty,
                Account = RobotPlayerIdentityService.ResolveAccountName(queued.sCharName),
                SessionId = RobotPlayerIdentityService.ResolveSessionId(queued.sCharName),
                MapName = queued.sMapName ?? string.Empty,
                X = queued.nX,
                Y = queued.nY,
                HomeMap = queued.sHomeMap ?? string.Empty,
                HomeX = queued.nHomeX,
                HomeY = queued.nHomeY,
                ManagedMapName = queued.sManagedMapName ?? string.Empty,
                ProtectStatus = queued.boProtectStatus,
                ProtectOk = queued.boProtectOK,
                ProtectTargetX = queued.nProtectTargetX,
                ProtectTargetY = queued.nProtectTargetY,
                AutoReviveCount = queued.nAutoReviveCount,
                BehaviorSummary = "待上线队列",
                Summary = "该假人当前位于待上线队列，暂无实时背包、装备和目标信息。"
            };
        }

        return new GameServerAdminRobotDetailDto
        {
            GeneratedAtUtc = DateTimeOffset.UtcNow,
            Summary = "未找到指定假人。"
        };
    }

    private static GameServerAdminRobotDetailDto BuildActiveDetail(RobotPlayObject robot)
    {
        var target = robot.m_TargetCret;
        var bagItems = (robot.m_ItemList ?? Array.Empty<TUserItem>())
            .Select((item, index) => new { item, index })
            .Where(x => x.item != null && x.item.wIndex > 0)
            .Select(x => ToItemDetail("Bag", x.index, string.Empty, x.item))
            .ToArray();
        var equipped = (robot.m_UseItems ?? Array.Empty<TUserItem>())
            .Select((item, index) => new { item, index })
            .Where(x => x.item != null && x.item.wIndex > 0)
            .Select(x => ToItemDetail("Equipped", x.index, M2Share.GetUseItemName(x.index), x.item))
            .ToArray();

        return new GameServerAdminRobotDetailDto
        {
            GeneratedAtUtc = DateTimeOffset.UtcNow,
            Found = true,
            IsQueued = false,
            CharacterName = robot.m_sCharName ?? string.Empty,
            Account = robot.m_sUserID ?? string.Empty,
            SessionId = robot.m_nSessionID,
            MapName = robot.m_sMapName ?? string.Empty,
            X = robot.m_nCurrX,
            Y = robot.m_nCurrY,
            HomeMap = robot.m_sHomeMap ?? string.Empty,
            HomeX = robot.m_nHomeX,
            HomeY = robot.m_nHomeY,
            ManagedMapName = robot.m_ManagedEnvir?.sMapName ?? string.Empty,
            Level = robot.m_Abil.Level,
            Job = robot.m_btJob,
            Gender = (int)robot.m_btGender,
            Gold = robot.m_nGold,
            Hp = robot.m_WAbil.HP,
            MaxHp = robot.m_WAbil.MaxHP,
            Mp = robot.m_WAbil.MP,
            MaxMp = robot.m_WAbil.MaxMP,
            AiStarted = robot.m_boAIStart,
            ProtectStatus = robot.m_boProtectStatus,
            ProtectOk = robot.m_boProtectOK,
            ProtectTargetX = robot.m_nProtectTargetX,
            ProtectTargetY = robot.m_nProtectTargetY,
            AutoRevivePending = robot.m_boAIAutoRevivePending,
            AutoReviveCount = robot.m_nAIAutoReviveCount,
            CharacterStateRestored = robot.m_boAICharacterStateRestored,
            AiConfigLoaded = robot.m_boAIConfigLoaded,
            AiConfigResolvedFileName = robot.m_sAIConfigResolvedFileName ?? string.Empty,
            AiConfigLoadMessage = robot.m_sAIConfigLoadMessage ?? string.Empty,
            CurrentTargetName = target?.m_sCharName ?? string.Empty,
            CurrentTargetMapName = target?.m_sMapName ?? string.Empty,
            CurrentTargetX = target?.m_nCurrX ?? 0,
            CurrentTargetY = target?.m_nCurrY ?? 0,
            CurrentTargetKind = DescribeTargetKind(target),
            BehaviorSummary = BuildBehaviorSummary(robot),
            BagItemCount = bagItems.Length,
            EquippedItemCount = equipped.Length,
            Summary = BuildSummary(robot, target, bagItems.Length, equipped.Length),
            BagItems = bagItems,
            EquippedItems = equipped
        };
    }

    internal static GameServerAdminRobotItemDetailDto ToItemDetail(string area, int slotIndex, string slotName, TUserItem item)
    {
        return new GameServerAdminRobotItemDetailDto
        {
            Area = area ?? string.Empty,
            SlotIndex = slotIndex,
            SlotName = slotName ?? string.Empty,
            Name = M2Share.UserEngine?.GetStdItemName(item.wIndex) ?? string.Empty,
            ItemIndex = item.wIndex,
            MakeIndex = item.MakeIndex,
            Dura = item.Dura,
            DuraMax = item.DuraMax,
            Values = (item.btValue ?? Array.Empty<byte>()).Select(value => (int)value).ToArray()
        };
    }
    private static string DescribeTargetKind(TBaseObject target)
    {
        if (target == null)
        {
            return string.Empty;
        }

        if (target is RobotPlayObject)
        {
            return "假人";
        }

        return target.m_btRaceServer switch
        {
            Grobal2.RC_PLAYOBJECT => "玩家",
            Grobal2.RC_NPC => "NPC",
            _ when target.m_Master != null => "召唤物",
            _ => "怪物"
        };
    }

    private static string BuildBehaviorSummary(RobotPlayObject robot)
    {
        if (robot.m_boGhost)
        {
            return "已回收";
        }

        if (robot.m_boDeath && robot.m_boAIAutoRevivePending)
        {
            return "等待自动复活";
        }

        if (!robot.m_boAIStart)
        {
            return "未启动";
        }

        if (robot.m_TargetCret != null && !robot.m_TargetCret.m_boGhost)
        {
            return "追击目标";
        }

        if (robot.m_boProtectStatus && !robot.m_boProtectOK)
        {
            return "返回守护点";
        }

        if (robot.m_Master != null)
        {
            return "跟随主人";
        }

        if (robot.m_ManagedEnvir != null && robot.m_PEnvir != robot.m_ManagedEnvir)
        {
            return "前往挂机地图";
        }

        if (robot.m_boProtectStatus)
        {
            return "守护巡逻";
        }

        return "巡逻待机";
    }

    private static string BuildSummary(RobotPlayObject robot, TBaseObject target, int bagCount, int equipCount)
    {
        if (target != null && !target.m_boGhost)
        {
            return "当前目标: " + (target.m_sCharName ?? string.Empty) + "，背包 " + bagCount + " 件，装备 " + equipCount + " 件。";
        }

        return "当前无目标，背包 " + bagCount + " 件，装备 " + equipCount + " 件。";
    }
}
