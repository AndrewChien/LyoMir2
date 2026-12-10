using SystemModule;

namespace GameSvr.Scripting
{
    /// <summary>
    /// 脚本可跨调用保存的玩家热状态值快照。快照不包含 ECS Entity、Chunk、组件引用或领域集合。
    /// </summary>
    public readonly record struct PlayerScriptHotState(
        int ExternalObjectId,
        string MapName,
        string MapFileName,
        int X,
        int Y,
        byte Direction,
        int ViewRange,
        int VisibleActors,
        int VisibleItems,
        int VisibleEvents,
        bool IsVisibilityActive,
        int DestinationX,
        int DestinationY,
        int WalkSpeed,
        int WalkStep,
        int WalkCount,
        int LastWalkTick,
        int Level,
        bool HasWorkingAbility,
        int Health,
        int MaxHealth,
        int Mana,
        int MaxMana,
        int Attack,
        int Magic,
        int Taoism,
        int Defense,
        int MagicDefense,
        int TargetExternalObjectId,
        int LastAttackTick,
        int NextAttackDelay,
        int AttackSpeed,
        byte Accuracy,
        byte Agility,
        bool IsDead,
        bool IsGhost);

    /// <summary>
    /// 玩家权威领域状态的脚本访问门面。所有读取都来自当前 TPlayObject，所有写入都复用现有领域 API；
    /// 此类型从不读取或写入玩家 ECS 投影，也不向脚本暴露 ECS 存储句柄。
    /// </summary>
    public sealed class PlayerScriptStateFacade
    {
        private readonly TPlayObject _authority;
        private readonly ScriptApi _api;

        internal PlayerScriptStateFacade(TPlayObject authority, ScriptApi api)
        {
            _authority = authority;
            _api = api ?? throw new ArgumentNullException(nameof(api));
        }

        public bool IsAvailable => _authority != null;

        internal bool Matches(TPlayObject player) => ReferenceEquals(_authority, player);

        public bool TryRead(out PlayerScriptHotState state)
        {
            if (_authority == null)
            {
                state = default;
                return false;
            }

            TAbility ability = _authority.m_WAbil;
            state = new PlayerScriptHotState(
                _authority.ObjectId,
                _authority.m_sMapName ?? string.Empty,
                _authority.m_sMapFileName ?? string.Empty,
                _authority.m_nCurrX,
                _authority.m_nCurrY,
                _authority.m_btDirection,
                _authority.m_nViewRange,
                _authority.m_VisibleActors?.Count ?? 0,
                _authority.m_VisibleItems?.Count ?? 0,
                _authority.m_VisibleEvents?.Count ?? 0,
                _authority.m_boIsVisibleActive,
                _authority.m_nTargetX,
                _authority.m_nTargetY,
                _authority.m_nWalkSpeed,
                _authority.m_nWalkStep,
                _authority.m_nWalkCount,
                _authority.m_dwWalkTick,
                _authority.m_Abil?.Level ?? 0,
                ability != null,
                ability?.HP ?? 0,
                ability?.MaxHP ?? 0,
                ability?.MP ?? 0,
                ability?.MaxMP ?? 0,
                ability?.DC ?? 0,
                ability?.MC ?? 0,
                ability?.SC ?? 0,
                ability?.AC ?? 0,
                ability?.MAC ?? 0,
                _authority.m_TargetCret?.ObjectId ?? 0,
                _authority.m_dwHitTick,
                _authority.m_nNextHitTime,
                _authority.GetCurrentAttackSpeedValue(),
                _authority.m_btHitPoint,
                _authority.m_btSpeedPoint,
                _authority.m_boDeath,
                _authority.m_boGhost);
            return true;
        }

        public PlayerScriptHotState Read()
        {
            return TryRead(out PlayerScriptHotState state) ? state : default;
        }

        public bool ChangeHealth(char operation, int amount)
        {
            return _authority != null && _api.ChangeHp(_authority, operation, amount);
        }

        public bool ChangeMana(char operation, int amount)
        {
            return _authority != null && _api.ChangeMp(_authority, operation, amount);
        }

        public bool RestoreHealthToMaximum()
        {
            return TryRead(out PlayerScriptHotState state) && ChangeHealth('=', state.MaxHealth);
        }

        public bool RestoreManaToMaximum()
        {
            return TryRead(out PlayerScriptHotState state) && ChangeMana('=', state.MaxMana);
        }

        public bool Teleport(string mapName, int x, int y, int instanceId = 0)
        {
            return _authority != null && _api.Teleport(_authority, mapName, x, y, instanceId);
        }

        public bool RandomTeleport(string mapName)
        {
            return _authority != null && _api.RandomTeleport(_authority, mapName);
        }

        public bool IsInRange(int x, int y, int range)
        {
            return _authority != null && _api.IsInRange(_authority, x, y, range);
        }

        public int GetCurrentCellObjectCount()
        {
            if (_authority?.m_PEnvir == null)
            {
                return 0;
            }

            return _authority.m_PEnvir.GetXYObjCount(_authority.m_nCurrX, _authority.m_nCurrY);
        }
    }
}
