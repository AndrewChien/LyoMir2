using AdminContracts;
using SystemModule;

namespace GameSvr;

public sealed class GameAdminMonsterService
{
    public GameServerAdminMonsterListDto GetMonsters(string nameFilter = null, string mapFilter = null)
    {
        var engine = M2Share.UserEngine;
        if (engine == null)
        {
            return new GameServerAdminMonsterListDto
            {
                GeneratedAtUtc = DateTimeOffset.UtcNow
            };
        }

        var normalizedName = string.IsNullOrWhiteSpace(nameFilter) ? null : nameFilter.Trim();
        var normalizedMap = string.IsNullOrWhiteSpace(mapFilter) ? null : mapFilter.Trim();

        var definitions = (engine.MonsterList ?? Array.Empty<TMonInfo>())
            .Where(item => string.IsNullOrWhiteSpace(normalizedName)
                || (!string.IsNullOrWhiteSpace(item.sName)
                    && item.sName.Contains(normalizedName, StringComparison.OrdinalIgnoreCase)))
            .Select(item => new GameServerAdminMonsterDefinitionDto
            {
                Index = item.nIndex,
                Name = item.sName ?? string.Empty,
                Race = item.btRace,
                RaceImage = item.btRaceImg,
                Appearance = item.wAppr,
                Level = item.wLevel,
                LifeAttribute = item.btLifeAttrib,
                ViewRange = item.wCoolEye,
                Experience = item.dwExp,
                Hp = item.wHP,
                Mp = item.wMP,
                Ac = item.wAC,
                Mac = item.wMAC,
                Dc = item.wDC,
                MaxDc = item.wMaxDC,
                Mc = item.wMC,
                Sc = item.wSC,
                Speed = item.wSpeed,
                HitPoint = item.wHitPoint,
                WalkSpeed = item.wWalkSpeed,
                WalkStep = item.wWalkStep,
                WalkWait = item.wWalkWait,
                AttackSpeed = item.wAttackSpeed,
                AntiPush = item.wAntiPush,
                Aggro = item.boAggro,
                Tame = item.boTame
            })
            .OrderBy(item => item.Name, StringComparer.OrdinalIgnoreCase)
            .ToArray();

        var spawns = (engine.m_MonGenList ?? Array.Empty<MonGenInfo>())
            .Where(item => item != null)
            .Where(item => string.IsNullOrWhiteSpace(normalizedName)
                || (!string.IsNullOrWhiteSpace(item.sMonName)
                    && item.sMonName.Contains(normalizedName, StringComparison.OrdinalIgnoreCase)))
            .Where(item => string.IsNullOrWhiteSpace(normalizedMap)
                || (!string.IsNullOrWhiteSpace(item.sMapName)
                    && item.sMapName.Contains(normalizedMap, StringComparison.OrdinalIgnoreCase)))
            .Select(item => new GameServerAdminMonsterSpawnDto
            {
                MonsterName = item.sMonName ?? string.Empty,
                MapName = item.sMapName ?? string.Empty,
                X = item.nX,
                Y = item.nY,
                Range = item.nRange,
                TargetCount = item.nCount,
                ActiveCount = item.nActiveCount,
                InstanceCount = item.CertList?.Count ?? item.CertCount,
                RespawnMilliseconds = item.dwZenTime,
                MissionGenRate = item.nMissionGenRate,
                Race = item.nRace,
                MapLoaded = item.Envir != null
            })
            .OrderBy(item => item.MapName, StringComparer.OrdinalIgnoreCase)
            .ThenBy(item => item.MonsterName, StringComparer.OrdinalIgnoreCase)
            .ThenBy(item => item.X)
            .ThenBy(item => item.Y)
            .ToArray();

        return new GameServerAdminMonsterListDto
        {
            GeneratedAtUtc = DateTimeOffset.UtcNow,
            DefinitionCount = definitions.Length,
            SpawnCount = spawns.Length,
            Definitions = definitions,
            Spawns = spawns
        };
    }
}
