using System.Collections.Concurrent;
using System.Globalization;
using SystemModule;

namespace GameSvr.Scripting
{
    public sealed class ShooterCreateRequest
    {
        public string Key { get; set; } = string.Empty;
        public string MonsterName { get; set; } = string.Empty;
        public string MapName { get; set; } = string.Empty;
        public short X { get; set; }
        public short Y { get; set; }
        public byte Direction { get; set; }
        public int MaxCharge { get; set; } = 1;
        public int InitialCharge { get; set; }
        public bool Saved { get; set; }
    }

    public sealed class ShooterChargeRequest
    {
        public string Key { get; set; } = string.Empty;
        public int Amount { get; set; } = 1;
        public int GoldCost { get; set; }
        public int MaxCharge { get; set; }
    }

    public sealed class ShooterRuntimeSnapshot
    {
        internal ShooterRuntimeSnapshot(ShooterRuntimeState state)
        {
            Key = state.Key;
            OwnerName = state.OwnerName;
            MonsterName = state.MonsterName;
            MapName = state.MapName;
            X = state.X;
            Y = state.Y;
            Direction = state.Direction;
            Charge = state.Charge;
            MaxCharge = state.MaxCharge;
            Saved = state.Saved;
            IsAlive = state.IsAlive;
            ObjectId = state.Monster?.ObjectId ?? 0;
        }

        public string Key { get; }
        public string OwnerName { get; }
        public string MonsterName { get; }
        public string MapName { get; }
        public short X { get; }
        public short Y { get; }
        public byte Direction { get; }
        public int Charge { get; }
        public int MaxCharge { get; }
        public bool Saved { get; }
        public bool IsAlive { get; }
        public int ObjectId { get; }
    }

    public sealed class ShooterRuntimeService
    {
        private const string DefaultShooterKey = "default";
        private const string DefaultShooterMonsterName = "弓箭守卫";
        private readonly ConcurrentDictionary<string, ShooterRuntimeState> _shooters = new(StringComparer.OrdinalIgnoreCase);
        private readonly ConcurrentDictionary<string, ShooterRuntimeState> _savedShooters = new(StringComparer.OrdinalIgnoreCase);
        private readonly ConcurrentDictionary<string, ConcurrentDictionary<string, byte>> _mapIndex = new(StringComparer.OrdinalIgnoreCase);

        public bool CanHaveShooter(TPlayObject owner, string key = "")
        {
            CleanupOwner(owner);
            return owner != null && !owner.m_boDeath && !owner.m_boGhost && GetActive(owner, NormalizeKey(key)) == null;
        }

        public bool TryMakeShooter(TPlayObject owner, ShooterCreateRequest request, out string message)
        {
            message = string.Empty;
            if (owner == null || owner.m_boDeath || owner.m_boGhost || owner.m_PEnvir == null)
            {
                message = "invalid owner";
                return false;
            }

            request ??= new ShooterCreateRequest();
            var key = NormalizeKey(request.Key);
            CleanupOwner(owner);
            if (GetActive(owner, key) != null)
            {
                message = "shooter already exists";
                return false;
            }

            var monsterName = string.IsNullOrWhiteSpace(request.MonsterName)
                ? DefaultShooterMonsterName
                : request.MonsterName.Trim();
            var mapName = string.IsNullOrWhiteSpace(request.MapName)
                ? owner.m_PEnvir.sMapName
                : request.MapName.Trim();
            var envir = M2Share.MapManager?.FindMap(mapName);
            if (envir == null)
            {
                message = "map not found";
                return false;
            }

            var x = request.X > 0 ? request.X : owner.m_nCurrX;
            var y = request.Y > 0 ? request.Y : owner.m_nCurrY;
            if (!envir.CanWalk(x, y, false))
            {
                message = "position blocked";
                return false;
            }

            var monster = M2Share.UserEngine?.RegenMonsterByName(envir.sMapName, x, y, monsterName);
            if (monster == null)
            {
                message = "monster create failed";
                return false;
            }

            var maxCharge = Math.Max(1, request.MaxCharge);
            var charge = Math.Clamp(request.InitialCharge, 0, maxCharge);
            monster.m_btDirection = request.Direction < 8 ? request.Direction : owner.m_btDirection;
            monster.m_boNoItem = true;
            monster.m_Master = owner;
            monster.RefNameColor();
            monster.SendRefMsg(Grobal2.RM_TURN, monster.m_btDirection, monster.m_nCurrX, monster.m_nCurrY, 0, string.Empty);

            var state = new ShooterRuntimeState
            {
                Owner = owner,
                OwnerName = owner.m_sCharName ?? string.Empty,
                Key = key,
                Monster = monster,
                MonsterName = monsterName,
                MapName = envir.sMapName,
                X = monster.m_nCurrX,
                Y = monster.m_nCurrY,
                Direction = monster.m_btDirection,
                Charge = charge,
                MaxCharge = maxCharge,
                Saved = request.Saved,
                CreatedTick = HUtil32.GetTickCount(),
                LastActiveTick = HUtil32.GetTickCount()
            };

            var runtimeKey = BuildRuntimeKey(owner, key);
            _shooters[runtimeKey] = state;
            TrackMap(runtimeKey, state.MapName);
            if (request.Saved)
            {
                _savedShooters[BuildSavedKey(owner, key)] = state.CloneWithoutMonster();
            }

            return true;
        }

        public bool TryKillShooter(TPlayObject owner, string key, out string message)
        {
            message = string.Empty;
            var normalizedKey = NormalizeKey(key);
            CleanupOwner(owner);
            if (owner == null || !_shooters.TryRemove(BuildRuntimeKey(owner, normalizedKey), out var state))
            {
                message = "shooter not found";
                return false;
            }

            UntrackMap(BuildRuntimeKey(owner, normalizedKey), state.MapName);
            RemoveMonster(state);
            return true;
        }

        public bool TryLeaveShooter(TPlayObject owner, string key, bool save, out string message)
        {
            message = string.Empty;
            var normalizedKey = NormalizeKey(key);
            CleanupOwner(owner);
            if (owner == null || !_shooters.TryRemove(BuildRuntimeKey(owner, normalizedKey), out var state))
            {
                message = "shooter not found";
                return false;
            }

            UntrackMap(BuildRuntimeKey(owner, normalizedKey), state.MapName);
            if (save)
            {
                state.Saved = true;
                _savedShooters[BuildSavedKey(owner, normalizedKey)] = state.CloneWithoutMonster();
            }
            else
            {
                _savedShooters.TryRemove(BuildSavedKey(owner, normalizedKey), out _);
            }

            RemoveMonster(state);
            return true;
        }

        public bool TryChargeShooter(TPlayObject owner, ShooterChargeRequest request, out string message)
        {
            message = string.Empty;
            request ??= new ShooterChargeRequest();
            var key = NormalizeKey(request.Key);
            CleanupOwner(owner);
            var state = owner == null ? null : GetActive(owner, key);
            if (state == null)
            {
                message = "shooter not found";
                return false;
            }

            var amount = Math.Max(1, request.Amount);
            var maxCharge = request.MaxCharge > 0 ? request.MaxCharge : state.MaxCharge;
            if (state.Charge >= maxCharge)
            {
                message = "shooter charge full";
                return false;
            }

            if (request.GoldCost > 0)
            {
                var cost = request.GoldCost * amount;
                if (owner.m_nGold < cost || !owner.DecGold(cost))
                {
                    message = "gold not enough";
                    return false;
                }

                owner.GoldChanged();
            }

            state.MaxCharge = Math.Max(1, maxCharge);
            state.Charge = Math.Min(state.MaxCharge, state.Charge + amount);
            state.LastActiveTick = HUtil32.GetTickCount();
            if (state.Saved)
            {
                _savedShooters[BuildSavedKey(owner, key)] = state.CloneWithoutMonster();
            }

            return true;
        }

        public bool HasShooter(TPlayObject owner, string key = "")
        {
            CleanupOwner(owner);
            return owner != null && GetActive(owner, NormalizeKey(key)) != null;
        }

        public bool HasSavedShooter(TPlayObject owner, string key = "")
        {
            if (owner == null)
            {
                return false;
            }

            return _savedShooters.TryGetValue(BuildSavedKey(owner, NormalizeKey(key)), out var saved)
                && saved != null
                && !string.IsNullOrWhiteSpace(saved.OwnerName);
        }

        public bool CanChargeShooter(TPlayObject owner, string key = "", int amount = 1, int goldCost = 0)
        {
            CleanupOwner(owner);
            var state = owner == null ? null : GetActive(owner, NormalizeKey(key));
            if (state == null)
            {
                return false;
            }

            var add = Math.Max(1, amount);
            if (state.Charge >= state.MaxCharge)
            {
                return false;
            }

            return goldCost <= 0 || owner.m_nGold >= goldCost * add;
        }

        public ShooterRuntimeSnapshot GetSnapshot(TPlayObject owner, string key = "")
        {
            CleanupOwner(owner);
            var state = owner == null ? null : GetActive(owner, NormalizeKey(key));
            return state == null ? null : new ShooterRuntimeSnapshot(state);
        }

        public int RemoveAllForOwner(TPlayObject owner, bool save)
        {
            if (owner == null)
            {
                return 0;
            }

            var prefix = BuildOwnerPrefix(owner);
            var removed = 0;
            foreach (var pair in _shooters.ToArray())
            {
                if (!pair.Key.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                if (!_shooters.TryRemove(pair.Key, out var state))
                {
                    continue;
                }

                UntrackMap(pair.Key, state.MapName);
                if (save)
                {
                    state.Saved = true;
                    _savedShooters[BuildSavedKey(owner, state.Key)] = state.CloneWithoutMonster();
                }

                RemoveMonster(state);
                removed++;
            }

            return removed;
        }

        public void CleanupOwner(TPlayObject owner)
        {
            if (owner == null)
            {
                return;
            }

            var prefix = BuildOwnerPrefix(owner);
            foreach (var pair in _shooters.ToArray())
            {
                if (!pair.Key.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                if (pair.Value == null || !pair.Value.IsAlive || owner.m_boDeath || owner.m_boGhost)
                {
                    if (_shooters.TryRemove(pair.Key, out var state))
                    {
                        UntrackMap(pair.Key, state.MapName);
                        RemoveMonster(state);
                    }
                }
            }
        }

        private ShooterRuntimeState GetActive(TPlayObject owner, string key)
        {
            if (owner == null)
            {
                return null;
            }

            if (!_shooters.TryGetValue(BuildRuntimeKey(owner, key), out var state) || state == null)
            {
                return null;
            }

            if (!state.IsAlive)
            {
                _shooters.TryRemove(BuildRuntimeKey(owner, key), out _);
                UntrackMap(BuildRuntimeKey(owner, key), state.MapName);
                return null;
            }

            return state;
        }

        private void TrackMap(string runtimeKey, string mapName)
        {
            if (string.IsNullOrWhiteSpace(runtimeKey) || string.IsNullOrWhiteSpace(mapName))
            {
                return;
            }

            var mapSet = _mapIndex.GetOrAdd(mapName.Trim(), _ => new ConcurrentDictionary<string, byte>(StringComparer.OrdinalIgnoreCase));
            mapSet[runtimeKey] = 0;
        }

        private void UntrackMap(string runtimeKey, string mapName)
        {
            if (string.IsNullOrWhiteSpace(runtimeKey) || string.IsNullOrWhiteSpace(mapName))
            {
                return;
            }

            if (_mapIndex.TryGetValue(mapName.Trim(), out var mapSet))
            {
                mapSet.TryRemove(runtimeKey, out _);
            }
        }

        private static void RemoveMonster(ShooterRuntimeState state)
        {
            var monster = state?.Monster;
            if (monster == null)
            {
                return;
            }

            try
            {
                if (!monster.m_boDeath)
                {
                    monster.m_boNoItem = true;
                    monster.Die();
                }

                if (!monster.m_boGhost)
                {
                    monster.MakeGhost();
                }
            }
            catch (Exception ex)
            {
                M2Share.MainOutMessage("[ShooterRuntime] remove failed: " + ex.Message);
            }
            finally
            {
                monster.m_Master = null;
            }
        }

        private static string BuildRuntimeKey(TPlayObject owner, string key)
        {
            return BuildOwnerPrefix(owner) + NormalizeKey(key);
        }

        private static string BuildSavedKey(TPlayObject owner, string key)
        {
            return (owner?.m_sCharName ?? string.Empty).Trim().ToUpperInvariant() + "|" + NormalizeKey(key);
        }

        private static string BuildOwnerPrefix(TPlayObject owner)
        {
            var ownerId = owner?.ObjectId ?? 0;
            var ownerName = (owner?.m_sCharName ?? string.Empty).Trim().ToUpperInvariant();
            return ownerId.ToString(CultureInfo.InvariantCulture) + "|" + ownerName + "|";
        }

        public static string NormalizeKey(string key)
        {
            return string.IsNullOrWhiteSpace(key) ? DefaultShooterKey : key.Trim();
        }
    }

    internal sealed class ShooterRuntimeState
    {
        public TPlayObject Owner { get; set; }
        public string OwnerName { get; set; } = string.Empty;
        public string Key { get; set; } = string.Empty;
        public TBaseObject Monster { get; set; }
        public string MonsterName { get; set; } = string.Empty;
        public string MapName { get; set; } = string.Empty;
        public short X { get; set; }
        public short Y { get; set; }
        public byte Direction { get; set; }
        public int Charge { get; set; }
        public int MaxCharge { get; set; } = 1;
        public bool Saved { get; set; }
        public int CreatedTick { get; set; }
        public int LastActiveTick { get; set; }

        public bool IsAlive => Monster != null && !Monster.m_boDeath && !Monster.m_boGhost;

        public ShooterRuntimeState CloneWithoutMonster()
        {
            return new ShooterRuntimeState
            {
                OwnerName = OwnerName,
                Key = Key,
                MonsterName = MonsterName,
                MapName = MapName,
                X = X,
                Y = Y,
                Direction = Direction,
                Charge = Charge,
                MaxCharge = MaxCharge,
                Saved = Saved,
                CreatedTick = CreatedTick,
                LastActiveTick = LastActiveTick
            };
        }
    }
}
