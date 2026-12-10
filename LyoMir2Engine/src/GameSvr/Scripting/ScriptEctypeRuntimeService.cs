using System;
using System.Collections.Generic;
using System.Reflection;
using System.Threading;
using SystemModule;
using SystemModule.Common;

namespace GameSvr.Scripting
{
    public sealed class ScriptEctypeRuntimeService
    {
        private readonly object syncRoot = new();
        private readonly Dictionary<string, ScriptEctypeInstance> instancesByOwnerAndName = new(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, ScriptEctypeInstance> instancesByMapName = new(StringComparer.OrdinalIgnoreCase);
        private int nextInstanceId;
        private int nextRunTick;

        public bool Create(TPlayObject owner, string ectypeName, int validSeconds, out ScriptEctypeInstance instance, out string error)
        {
            instance = null;
            error = string.Empty;
            if (owner == null)
            {
                error = "玩家对象为空";
                return false;
            }

            ectypeName = NormalizeEctypeName(ectypeName);
            if (string.IsNullOrWhiteSpace(ectypeName))
            {
                error = "副本名称为空";
                return false;
            }

            if (validSeconds <= 0)
            {
                error = "副本有效时间必须大于0秒";
                return false;
            }

            var baseMap = M2Share.MapManager?.FindMap(ectypeName);
            if (baseMap == null)
            {
                error = "副本基础地图不存在: " + ectypeName;
                return false;
            }

            using (var __lyoLockScope = SystemModule.Common.LockDiagnostics.Track(syncRoot, 44, "GameSvr/Scripting/ScriptEctypeRuntimeService.cs :: syncRoot"))
            {
                lock (__lyoLockScope.Target)
                {
                    __lyoLockScope.MarkAcquired();
                    RemoveExpiredLocked(HUtil32.GetTickCount(), movePlayers: true);
                    var key = GetOwnerKey(owner, ectypeName);
                    if (instancesByOwnerAndName.TryGetValue(key, out var existing)
                        && existing != null
                        && !existing.IsExpired(HUtil32.GetTickCount())
                        && M2Share.MapManager?.FindMap(existing.InstanceMapName) != null)
                    {
                        instance = existing;
                        error = "副本已经创建";
                        return false;
                    }

                    var instanceMapName = CreateUniqueMapName();
                    var baseMapFileName = string.IsNullOrWhiteSpace(baseMap.m_sMapFileName) ? ectypeName : baseMap.m_sMapFileName;
                    var mapSpec = "<" + baseMapFileName + ">" + instanceMapName;
                    var instanceMap = M2Share.MapManager.AddMapInfo(
                        mapSpec,
                        string.IsNullOrWhiteSpace(baseMap.sMapDesc) ? ectypeName : baseMap.sMapDesc,
                        baseMap.nServerIndex,
                        CloneMapFlag(baseMap.Flag),
                        baseMap.QuestNPC);
                    if (instanceMap == null || M2Share.MapManager.FindMap(instanceMapName) == null)
                    {
                        error = "副本地图创建失败: " + ectypeName;
                        return false;
                    }

                    var now = HUtil32.GetTickCount();
                    var validMillis = validSeconds >= int.MaxValue / 1000 ? int.MaxValue : validSeconds * 1000;
                    instance = new ScriptEctypeInstance(
                        owner.ObjectId,
                        owner.m_sCharName ?? string.Empty,
                        ectypeName,
                        instanceMapName,
                        baseMapFileName,
                        now,
                        unchecked(now + validMillis));
                    instancesByOwnerAndName[key] = instance;
                    instancesByMapName[instanceMapName] = instance;
                    return true;
                }
            }
        }

        public bool HasMovable(TPlayObject owner, string ectypeName)
        {
            return TryGetForOwner(owner, ectypeName, out _);
        }

        public bool TryGetForOwner(TPlayObject owner, string ectypeName, out ScriptEctypeInstance instance)
        {
            instance = null;
            if (owner == null)
            {
                return false;
            }

            ectypeName = NormalizeEctypeName(ectypeName);
            if (string.IsNullOrWhiteSpace(ectypeName))
            {
                return false;
            }

            using (var __lyoLockScope = SystemModule.Common.LockDiagnostics.Track(syncRoot, 44, "GameSvr/Scripting/ScriptEctypeRuntimeService.cs :: syncRoot"))
            {
                lock (__lyoLockScope.Target)
                {
                    __lyoLockScope.MarkAcquired();
                    RemoveExpiredLocked(HUtil32.GetTickCount(), movePlayers: true);
                    return TryGetActiveLocked(GetOwnerKey(owner, ectypeName), out instance);
                }
            }
        }

        public bool TryGetByMapName(string mapName, out ScriptEctypeInstance instance)
        {
            instance = null;
            if (string.IsNullOrWhiteSpace(mapName))
            {
                return false;
            }

            using (var __lyoLockScope = SystemModule.Common.LockDiagnostics.Track(syncRoot, 44, "GameSvr/Scripting/ScriptEctypeRuntimeService.cs :: syncRoot"))
            {
                lock (__lyoLockScope.Target)
                {
                    __lyoLockScope.MarkAcquired();
                    RemoveExpiredLocked(HUtil32.GetTickCount(), movePlayers: true);
                    if (!instancesByMapName.TryGetValue(mapName.Trim(), out var found)
                        || found == null
                        || found.IsExpired(HUtil32.GetTickCount())
                        || M2Share.MapManager?.FindMap(found.InstanceMapName) == null)
                    {
                        return false;
                    }

                    instance = found;
                    return true;
                }
            }
        }

        public bool MoveOwner(TPlayObject owner, string ectypeName, short x, short y)
        {
            if (!TryGetForOwner(owner, ectypeName, out var instance))
            {
                return false;
            }

            owner.SpaceMove(instance.InstanceMapName, x, y, 0);
            return true;
        }

        public int MoveGroup(TPlayObject owner, string ectypeName, short x, short y)
        {
            if (owner == null || !TryGetForOwner(owner, ectypeName, out var instance))
            {
                return 0;
            }

            var moved = 0;
            var groupOwner = owner.m_GroupOwner as TPlayObject;
            var members = groupOwner?.m_GroupMembers;
            if (members == null || members.Count == 0)
            {
                owner.SpaceMove(instance.InstanceMapName, x, y, 0);
                return 1;
            }

            for (var i = 0; i < members.Count; i++)
            {
                var member = members[i];
                if (member == null || member.m_boGhost)
                {
                    continue;
                }

                member.SpaceMove(instance.InstanceMapName, x, y, 0);
                moved++;
            }

            return moved;
        }

        public bool SpawnMonster(TPlayObject actor, string ectypeNameOrSelf, short x, short y, string monsterName, int count, int range, out int spawned)
        {
            spawned = 0;
            if (actor == null || string.IsNullOrWhiteSpace(monsterName) || M2Share.UserEngine == null)
            {
                return false;
            }

            ScriptEctypeInstance instance;
            if (string.Equals(ectypeNameOrSelf?.Trim(), "SELF", StringComparison.OrdinalIgnoreCase))
            {
                if (!TryGetByMapName(actor.m_PEnvir?.sMapName ?? actor.m_sMapName, out instance))
                {
                    return false;
                }
            }
            else if (!TryGetForOwner(actor, ectypeNameOrSelf, out instance))
            {
                return false;
            }

            count = Math.Max(1, count);
            range = Math.Max(0, range);
            for (var i = 0; i < count; i++)
            {
                var spawnX = x;
                var spawnY = y;
                if (range > 0)
                {
                    spawnX = (short)(x - range + M2Share.RandomNumber.Random(range * 2 + 1));
                    spawnY = (short)(y - range + M2Share.RandomNumber.Random(range * 2 + 1));
                }

                var monster = M2Share.UserEngine.RegenMonsterByName(instance.InstanceMapName, spawnX, spawnY, monsterName.Trim());
                if (monster != null)
                {
                    monster.m_boCanReAlive = false;
                    spawned++;
                }
            }

            return spawned > 0;
        }

        public void Run()
        {
            var now = HUtil32.GetTickCount();
            if (unchecked(now - nextRunTick) < 0)
            {
                return;
            }

            nextRunTick = unchecked(now + 1000);
            using (var __lyoLockScope = SystemModule.Common.LockDiagnostics.Track(syncRoot, 44, "GameSvr/Scripting/ScriptEctypeRuntimeService.cs :: syncRoot"))
            {
                lock (__lyoLockScope.Target)
                {
                    __lyoLockScope.MarkAcquired();
                    RemoveExpiredLocked(now, movePlayers: true);
                }
            }
        }

        private bool TryGetActiveLocked(string key, out ScriptEctypeInstance instance)
        {
            instance = null;
            if (!instancesByOwnerAndName.TryGetValue(key, out var found)
                || found == null
                || found.IsExpired(HUtil32.GetTickCount())
                || M2Share.MapManager?.FindMap(found.InstanceMapName) == null)
            {
                return false;
            }

            instance = found;
            return true;
        }

        private void RemoveExpiredLocked(int now, bool movePlayers)
        {
            var expired = new List<ScriptEctypeInstance>();
            foreach (var pair in instancesByOwnerAndName)
            {
                var instance = pair.Value;
                if (instance == null || instance.IsExpired(now) || M2Share.MapManager?.FindMap(instance.InstanceMapName) == null)
                {
                    expired.Add(instance);
                }
            }

            for (var i = 0; i < expired.Count; i++)
            {
                RemoveInstanceLocked(expired[i], movePlayers);
            }
        }

        private void RemoveInstanceLocked(ScriptEctypeInstance instance, bool movePlayers)
        {
            if (instance == null)
            {
                return;
            }

            if (movePlayers)
            {
                MovePlayersOut(instance.InstanceMapName);
            }

            ClearMonsters(instance.InstanceMapName);
            instancesByOwnerAndName.Remove(GetOwnerKey(instance.OwnerObjectId, instance.EctypeName));
            instancesByMapName.Remove(instance.InstanceMapName);
            M2Share.MapManager?.RemoveMapInfo(instance.InstanceMapName);
        }

        private static void MovePlayersOut(string instanceMapName)
        {
            if (M2Share.UserEngine?.PlayObjects == null || string.IsNullOrWhiteSpace(instanceMapName))
            {
                return;
            }

            var players = new List<TPlayObject>();
            foreach (var player in M2Share.UserEngine.PlayObjects)
            {
                if (player != null
                    && !player.m_boGhost
                    && string.Equals(player.m_PEnvir?.sMapName ?? player.m_sMapName, instanceMapName, StringComparison.OrdinalIgnoreCase))
                {
                    players.Add(player);
                }
            }

            for (var i = 0; i < players.Count; i++)
            {
                MovePlayerHome(players[i]);
            }
        }

        private static void MovePlayerHome(TPlayObject player)
        {
            if (player == null)
            {
                return;
            }

            var mapName = M2Share.g_Config?.sHomeMap ?? string.Empty;
            var x = (short)(M2Share.g_Config?.nHomeX ?? 0);
            var y = (short)(M2Share.g_Config?.nHomeY ?? 0);
            if (string.IsNullOrWhiteSpace(mapName) || M2Share.MapManager?.FindMap(mapName) == null)
            {
                if (M2Share.StartPointList != null && M2Share.StartPointList.Count > 0)
                {
                    var start = M2Share.StartPointList[0];
                    mapName = start.m_sMapName;
                    x = (short)start.m_nCurrX;
                    y = (short)start.m_nCurrY;
                }
            }

            if (!string.IsNullOrWhiteSpace(mapName) && M2Share.MapManager?.FindMap(mapName) != null)
            {
                player.SpaceMove(mapName, x, y, 0);
            }
        }

        private static void ClearMonsters(string instanceMapName)
        {
            if (M2Share.UserEngine == null || string.IsNullOrWhiteSpace(instanceMapName))
            {
                return;
            }

            var envir = M2Share.MapManager?.FindMap(instanceMapName);
            if (envir == null)
            {
                return;
            }

            IList<TBaseObject> monsters = new List<TBaseObject>();
            M2Share.UserEngine.GetMapMonster(envir, monsters);
            for (var i = 0; i < monsters.Count; i++)
            {
                var monster = monsters[i];
                if (monster == null || monster.m_Master != null)
                {
                    continue;
                }

                monster.m_boNoItem = true;
                monster.MakeGhost();
            }
        }

        private string CreateUniqueMapName()
        {
            for (var i = 0; i < 1000; i++)
            {
                var id = Interlocked.Increment(ref nextInstanceId);
                var mapName = "E" + id.ToString("X7");
                if (M2Share.MapManager?.FindMap(mapName) == null && !instancesByMapName.ContainsKey(mapName))
                {
                    return mapName;
                }
            }

            return "E" + HUtil32.Sequence().ToString("X7")[..7];
        }

        private static string NormalizeEctypeName(string value)
        {
            return (value ?? string.Empty).Trim();
        }

        private static string GetOwnerKey(TPlayObject owner, string ectypeName)
        {
            return GetOwnerKey(owner.ObjectId, ectypeName);
        }

        private static string GetOwnerKey(int ownerObjectId, string ectypeName)
        {
            return ownerObjectId.ToString() + "|" + NormalizeEctypeName(ectypeName);
        }

        private static TMapFlag CloneMapFlag(TMapFlag source)
        {
            var clone = new TMapFlag();
            if (source == null)
            {
                return clone;
            }

            var fields = typeof(TMapFlag).GetFields(BindingFlags.Instance | BindingFlags.Public);
            for (var i = 0; i < fields.Length; i++)
            {
                fields[i].SetValue(clone, fields[i].GetValue(source));
            }

            return clone;
        }
    }

    public sealed class ScriptEctypeInstance
    {
        public ScriptEctypeInstance(
            int ownerObjectId,
            string ownerName,
            string ectypeName,
            string instanceMapName,
            string baseMapFileName,
            int createTick,
            int expireTick)
        {
            OwnerObjectId = ownerObjectId;
            OwnerName = ownerName ?? string.Empty;
            EctypeName = ectypeName ?? string.Empty;
            InstanceMapName = instanceMapName ?? string.Empty;
            BaseMapFileName = baseMapFileName ?? string.Empty;
            CreateTick = createTick;
            ExpireTick = expireTick;
        }

        public int OwnerObjectId { get; }
        public string OwnerName { get; }
        public string EctypeName { get; }
        public string InstanceMapName { get; }
        public string BaseMapFileName { get; }
        public int CreateTick { get; }
        public int ExpireTick { get; }

        public bool IsExpired(int now)
        {
            return unchecked(now - ExpireTick) >= 0;
        }
    }
}
