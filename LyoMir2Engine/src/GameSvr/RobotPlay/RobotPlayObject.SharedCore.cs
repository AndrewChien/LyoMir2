using Robot.Core;
using Robot.GameSvrAdapter;
using GameSvr.Scripting;
using SystemModule;

namespace GameSvr;

public partial class RobotPlayObject
{
    private static readonly RobotCoreAuthorityMetrics SharedRobotCoreMetrics = new();
    private readonly object _sharedRobotCoreRuntimeGate = new();
    private GameSvrRobotDecisionAdapter _sharedRobotCoreAdapter;
    private GameSvrRobotCommandSink _sharedRobotCoreCommandSink;
    private RobotRuntime _sharedRobotCoreRuntime;
    private RobotBehaviorConfig _sharedRobotCoreBehavior = CreateDefaultSharedRobotCoreBehavior();
    private long _sharedRobotCoreIdentityValue;
    private RobotVisibleActor[] _sharedRobotCoreActors = Array.Empty<RobotVisibleActor>();
    private RobotVisibleItem[] _sharedRobotCoreItems = Array.Empty<RobotVisibleItem>();
    private RobotSkillSummary[] _sharedRobotCoreSkills = Array.Empty<RobotSkillSummary>();
    private RobotInventoryItemSummary[] _sharedRobotCoreInventory = Array.Empty<RobotInventoryItemSummary>();
    private long _lastAppliedSharedRobotCoreCommandSequence;

    public static RobotCoreAuthorityMetricSnapshot GetSharedRobotCoreMetrics() =>
        SharedRobotCoreMetrics.Snapshot();

    private void RunSharedRobotCoreDecision()
    {
        if (!m_boAIStart && !m_boScriptAutoGotoActive)
        {
            return;
        }

        EnsureSharedRobotCoreRuntime();
        long tick = M2Share.UserEngine?.CurrentWorldTick ?? Environment.TickCount64;
        int actorCount = m_boAIStart ? CaptureSharedRobotCoreActors() : 0;
        int itemCount = m_boAIStart ? CaptureSharedRobotCoreItems(HUtil32.GetTickCount()) : 0;
        int skillCount = CaptureSharedRobotCoreSkills();
        int inventoryCount = CaptureSharedRobotCoreInventory(
            out int healthItemCount,
            out int firstHealthItemSlot);
        var perception = new GameSvrRobotPerceptionSnapshot(
            tick,
            new RobotSelfState(
                m_nCurrX,
                m_nCurrY,
                m_WAbil.HP,
                m_WAbil.MaxHP,
                healthItemCount,
                firstHealthItemSlot,
                CanMove: !m_boDeath && !m_boGhost,
                CanAttack: !m_boDeath && !m_boGhost),
            CaptureSharedRobotCoreMap(),
            _sharedRobotCoreActors.AsMemory(0, actorCount),
            _sharedRobotCoreItems.AsMemory(0, itemCount),
            _sharedRobotCoreSkills.AsMemory(0, skillCount),
            _sharedRobotCoreInventory.AsMemory(0, inventoryCount),
            ReadOnlyMemory<RobotTaskSummary>.Empty,
            CaptureSharedRobotCoreDirective(actorCount, itemCount));
        GameSvrRobotDecisionResult result = _sharedRobotCoreAdapter.Decide(perception);
        SharedRobotCoreMetrics.RecordDecision();

        if (!result.HasCommand)
        {
            return;
        }

        SharedRobotCoreMetrics.RecordCommand(_sharedRobotCoreCommandSink.TrySubmit(result.Command));
    }

    internal bool ApplySharedRobotCoreCommand(in RobotCommand command)
    {
        if (command.Sequence <= Volatile.Read(ref _lastAppliedSharedRobotCoreCommandSequence) ||
            m_boDeath || m_boGhost)
        {
            return false;
        }

        bool applied = command.Kind switch
        {
            RobotCommandKind.Move => ApplySharedRobotMove(command),
            RobotCommandKind.Attack => ApplySharedRobotAttack(command),
            RobotCommandKind.CastSkill => ApplySharedRobotSkill(command),
            RobotCommandKind.PickUp => SearchPickUpItem_PickUpItem(command.X, command.Y),
            RobotCommandKind.UseItem => ApplySharedRobotItem(command.ItemSlot),
            RobotCommandKind.Interact => ApplySharedRobotInteraction(command),
            RobotCommandKind.ReturnToTown => command.ItemSlot >= 0
                ? ApplySharedRobotItem(command.ItemSlot)
                : ApplySharedRobotTownReturn(),
            _ => false
        };

        if (applied)
        {
            Volatile.Write(ref _lastAppliedSharedRobotCoreCommandSequence, command.Sequence);
        }

        return applied;
    }

    private void EnsureSharedRobotCoreRuntime()
    {
        if (Volatile.Read(ref _sharedRobotCoreAdapter) != null)
        {
            return;
        }

        using (var __lyoLockScope = SystemModule.Common.LockDiagnostics.Track(_sharedRobotCoreRuntimeGate, 30, "GameSvr/RobotPlay/RobotPlayObject.SharedCore.cs :: _sharedRobotCoreRuntimeGate"))
        {
            lock (__lyoLockScope.Target)
            {
                __lyoLockScope.MarkAcquired();
                if (_sharedRobotCoreAdapter != null)
                {
                    return;
                }

                RobotIdentity identity = ResolveSharedRobotCoreIdentity();
                var configuration = new RobotConfiguration(
                    identity,
                    CreateSharedRobotCoreRandomSeed(identity),
                    Volatile.Read(ref _sharedRobotCoreBehavior));
                var store = new JsonFileRobotRuntimeStore(ResolveSharedRobotCoreStateDirectory());
                var runtime = new RobotRuntime(configuration, store);
                runtime.Start();
                _sharedRobotCoreRuntime = runtime;
                _sharedRobotCoreCommandSink = new GameSvrRobotCommandSink(
                    configuration.Identity,
                    new SharedRobotInputQueue(this));
                Volatile.Write(ref _sharedRobotCoreAdapter, new GameSvrRobotDecisionAdapter(runtime));
            }
        }
    }

    internal RobotBehaviorConfig GetSharedRobotCoreBehaviorConfig()
    {
        return Volatile.Read(ref _sharedRobotCoreBehavior) with { };
    }

    internal void ApplySharedRobotCoreBehaviorConfig(RobotBehaviorConfig behavior)
    {
        ArgumentNullException.ThrowIfNull(behavior);
        RobotBehaviorConfig candidate = behavior with { };
        candidate.Validate();
        RobotRuntime runtime = Volatile.Read(ref _sharedRobotCoreRuntime);
        runtime?.ReloadBehavior(candidate);
        Volatile.Write(ref _sharedRobotCoreBehavior, candidate);
    }

    internal void CheckpointSharedRobotCoreRuntime()
    {
        RobotRuntime runtime = Volatile.Read(ref _sharedRobotCoreRuntime);
        if (runtime?.State.Phase == RobotLifecyclePhase.Running)
        {
            runtime.Checkpoint();
        }
    }

    internal RobotIdentity ResolveSharedRobotCoreIdentity()
    {
        long cached = Volatile.Read(ref _sharedRobotCoreIdentityValue);
        if (cached > 0)
        {
            return new RobotIdentity(cached);
        }

        string normalizedName = (m_sCharName ?? string.Empty).Trim().ToUpperInvariant();
        ulong hash = 14695981039346656037UL;
        foreach (char character in normalizedName)
        {
            hash ^= character;
            hash *= 1099511628211UL;
        }

        long resolved = (long)(hash & long.MaxValue);
        if (normalizedName.Length == 0 || resolved == 0)
        {
            resolved = ObjectId > 0 ? ObjectId : 1;
        }

        long previous = Interlocked.CompareExchange(ref _sharedRobotCoreIdentityValue, resolved, 0);
        return new RobotIdentity(previous == 0 ? resolved : previous);
    }

    private static RobotBehaviorConfig CreateDefaultSharedRobotCoreBehavior()
    {
        return new RobotBehaviorConfig
        {
            SearchRange = 12
        };
    }

    private static uint CreateSharedRobotCoreRandomSeed(RobotIdentity identity)
    {
        ulong value = unchecked((ulong)identity.Value);
        return unchecked((uint)value ^ (uint)(value >> 32));
    }

    private static string ResolveSharedRobotCoreStateDirectory()
    {
        string runtimeStatePath = RobotRuntimeStateStore.ResolveDefaultFilePath();
        string parent = Path.GetDirectoryName(runtimeStatePath) ?? AppContext.BaseDirectory;
        return Path.Combine(parent, "robot-core");
    }

    private int CaptureSharedRobotCoreActors()
    {
        EnsureCapacity(ref _sharedRobotCoreActors, m_VisibleActors.Count);
        int count = 0;
        for (int index = 0; index < m_VisibleActors.Count; index++)
        {
            TBaseObject actor = m_VisibleActors[index]?.BaseObject;
            if (actor == null || actor == this || actor.m_boDeath || actor.m_boGhost ||
                actor.m_PEnvir != m_PEnvir || !IsProperTarget(actor))
            {
                continue;
            }

            _sharedRobotCoreActors[count++] = new RobotVisibleActor(
                actor.ObjectId,
                actor.m_nCurrX,
                actor.m_nCurrY,
                IsAlive: true,
                IsAttackable: true);
        }

        SortActorsById(_sharedRobotCoreActors, count);
        return count;
    }

    private int CaptureSharedRobotCoreItems(int tick)
    {
        bool allowItemPickup = M2Share.g_Config.boAutoPickUpItem && IsEnoughBag();
        EnsureCapacity(ref _sharedRobotCoreItems, m_VisibleItems.Count);
        int count = 0;
        for (int index = 0; index < m_VisibleItems.Count; index++)
        {
            VisibleMapItem visible = m_VisibleItems[index];
            MapItem item = visible?.MapItem;
            if (item == null)
            {
                continue;
            }

            bool canPickUp = allowItemPickup &&
                IsAllowAIPickUpItem(item.Name) &&
                item.CanBePickedUpBy(this, tick, M2Share.g_Config.dwFloorItemCanPickUpTime);
            _sharedRobotCoreItems[count++] = new RobotVisibleItem(
                item.Id,
                visible.nX,
                visible.nY,
                canPickUp);
        }

        SortItemsById(_sharedRobotCoreItems, count);
        return count;
    }

    private int CaptureSharedRobotCoreSkills()
    {
        EnsureCapacity(ref _sharedRobotCoreSkills, m_MagicList.Count);
        int count = 0;
        for (int index = 0; index < m_MagicList.Count; index++)
        {
            TUserMagic magic = m_MagicList[index];
            TMagic info = magic?.MagicInfo;
            if (info == null)
            {
                continue;
            }

            int skillId = info.wMagicID;
            long lastUseTick = skillId >= 0 && skillId < m_SkillUseTick.Length
                ? m_SkillUseTick[skillId]
                : 0;
            _sharedRobotCoreSkills[count++] = new RobotSkillSummary(
                skillId,
                magic.btLevel,
                Range: 1,
                info.wSpell,
                lastUseTick + Math.Max(0, info.dwDelayTime),
                RobotSkillCapabilities.None);
        }

        SortSkillsById(_sharedRobotCoreSkills, count);
        return count;
    }

    private int CaptureSharedRobotCoreInventory(
        out int healthItemCount,
        out int firstHealthItemSlot)
    {
        healthItemCount = 0;
        firstHealthItemSlot = -1;
        EnsureCapacity(ref _sharedRobotCoreInventory, m_ItemList.Count);
        int count = 0;
        for (int index = 0; index < m_ItemList.Count; index++)
        {
            TUserItem item = m_ItemList[index];
            if (item == null)
            {
                continue;
            }

            GoodItem standardItem = M2Share.UserEngine?.GetStdItem(item.wIndex);
            RobotItemCapabilities capabilities = RobotItemCapabilities.None;
            if (standardItem?.StdMode is 0 or 1 or 2 or 3)
            {
                capabilities = RobotItemCapabilities.Usable | RobotItemCapabilities.Consumable;
            }

            if (standardItem?.StdMode == 0 && standardItem.Ac > 0)
            {
                healthItemCount++;
                if (firstHealthItemSlot < 0)
                {
                    firstHealthItemSlot = index;
                }
            }

            _sharedRobotCoreInventory[count++] = new RobotInventoryItemSummary(
                item.MakeIndex,
                item.wIndex,
                index,
                Count: 1,
                capabilities);
        }

        return count;
    }

    private RobotDirective CaptureSharedRobotCoreDirective(int actorCount, int itemCount)
    {
        if (M2Share.g_Config.boHPAutoMoveMap &&
            m_WAbil.MaxHP > 0 &&
            (long)m_WAbil.HP * 100 <= (long)m_WAbil.MaxHP * 30 &&
            HUtil32.GetTickCount() - m_dwHPToMapHomeTick > 15_000)
        {
            return new RobotDirective(RobotDirectiveKind.ReturnToTown);
        }

        if (m_boScriptAutoGotoActive)
        {
            if (m_ScriptAutoGotoEnvir == null ||
                m_PEnvir == null ||
                !string.Equals(m_ScriptAutoGotoEnvir.sMapName, m_sMapName, StringComparison.OrdinalIgnoreCase))
            {
                ClearScriptAutoGoto();
            }
            else if (m_nCurrX == m_nScriptAutoGotoX && m_nCurrY == m_nScriptAutoGotoY)
            {
                ClearScriptAutoGoto();
            }
            else
            {
                return new RobotDirective(
                    RobotDirectiveKind.MoveToPosition,
                    X: m_nScriptAutoGotoX,
                    Y: m_nScriptAutoGotoY);
            }
        }

        if (m_boProtectStatus && m_ManagedEnvir == m_PEnvir)
        {
            if (m_nProtectTargetX == 0 || m_nProtectTargetY == 0)
            {
                m_nProtectTargetX = m_nCurrX;
                m_nProtectTargetY = m_nCurrY;
            }

            if (Math.Abs(m_nCurrX - m_nProtectTargetX) > 3 ||
                Math.Abs(m_nCurrY - m_nProtectTargetY) > 3)
            {
                m_boProtectOK = false;
                return new RobotDirective(
                    RobotDirectiveKind.MoveToPosition,
                    X: m_nProtectTargetX,
                    Y: m_nProtectTargetY,
                    StopRange: 3);
            }

            m_boProtectOK = true;
            m_nGotoProtectXYCount = 0;
        }

        if (m_Master != null && !m_Master.m_boDeath && !m_Master.m_boGhost && m_Master.m_PEnvir == m_PEnvir)
        {
            return new RobotDirective(
                RobotDirectiveKind.FollowActor,
                m_Master.ObjectId,
                m_Master.m_nCurrX,
                m_Master.m_nCurrY,
                StopRange: 3);
        }

        if (m_boAIStart && actorCount == 0 && !HasPickableSharedRobotCoreItem(itemCount))
        {
            short x = m_nCurrX;
            short y = m_nCurrY;
            if (m_PointManager.GetPoint(ref x, ref y))
            {
                return new RobotDirective(RobotDirectiveKind.MoveToPosition, X: x, Y: y);
            }
        }

        return default;
    }

    private bool HasPickableSharedRobotCoreItem(int itemCount)
    {
        for (int index = 0; index < itemCount; index++)
        {
            if (_sharedRobotCoreItems[index].CanPickUp)
            {
                return true;
            }
        }

        return false;
    }

    private RobotMapSummary CaptureSharedRobotCoreMap()
    {
        Envirnoment environment = m_PEnvir;
        if (environment == null)
        {
            return default;
        }

        TMapFlag flag = environment.Flag;
        RobotMapCapabilities capabilities = RobotMapCapabilities.None;
        if (flag == null || !flag.boSAFE)
        {
            capabilities |= RobotMapCapabilities.AllowsCombat;
        }
        if (flag == null || !flag.boNODRUG)
        {
            capabilities |= RobotMapCapabilities.AllowsItemUse;
        }
        if (flag == null || !flag.boNORECALL)
        {
            capabilities |= RobotMapCapabilities.AllowsTownReturn;
        }
        if (flag?.boSAFE == true)
        {
            capabilities |= RobotMapCapabilities.IsSafeZone;
        }

        return new RobotMapSummary(
            StableMapId(environment.sMapName),
            environment.nServerIndex,
            environment.wWidth,
            environment.wHeight,
            capabilities);
    }

    private bool ApplySharedRobotMove(in RobotCommand command)
    {
        int targetX = command.X;
        int targetY = command.Y;
        if (command.TargetId != 0 && TryResolveSharedRobotCoreTarget(command.TargetId, out TBaseObject target))
        {
            SetTargetCreat(target);
            if (targetX == 0 && targetY == 0)
            {
                targetX = target.m_nCurrX;
                targetY = target.m_nCurrY;
            }
        }

        bool moved = GotoTargetXY((short)targetX, (short)targetY, 0);
        if (m_boScriptAutoGotoActive &&
            targetX == m_nScriptAutoGotoX && targetY == m_nScriptAutoGotoY)
        {
            m_dwScriptAutoGotoTick = HUtil32.GetTickCount();
            if (m_nCurrX == m_nScriptAutoGotoX && m_nCurrY == m_nScriptAutoGotoY)
            {
                ClearScriptAutoGoto();
            }
            else if (moved)
            {
                m_nScriptAutoGotoFailCount = 0;
            }
            else if (++m_nScriptAutoGotoFailCount >= 15)
            {
                ClearScriptAutoGoto();
            }
        }

        if (m_boProtectStatus && m_ManagedEnvir == m_PEnvir &&
            targetX == m_nProtectTargetX && targetY == m_nProtectTargetY)
        {
            if (Math.Abs(m_nCurrX - m_nProtectTargetX) <= 3 &&
                Math.Abs(m_nCurrY - m_nProtectTargetY) <= 3)
            {
                m_boProtectOK = true;
                m_nGotoProtectXYCount = 0;
            }
            else
            {
                m_boProtectOK = false;
                m_nGotoProtectXYCount++;
                if (!moved && m_nGotoProtectXYCount > 20 &&
                    (Math.Abs(m_nCurrX - m_nProtectTargetX) > 13 ||
                     Math.Abs(m_nCurrY - m_nProtectTargetY) > 13))
                {
                    SpaceMove(m_ManagedEnvir.sMapName, m_nProtectTargetX, m_nProtectTargetY, 1);
                    m_boProtectOK = true;
                    m_nGotoProtectXYCount = 0;
                    moved = true;
                }
            }
        }

        return moved;
    }

    private bool ApplySharedRobotAttack(in RobotCommand command)
    {
        if (!TryResolveSharedRobotCoreTarget(command.TargetId, out TBaseObject target))
        {
            return false;
        }

        SetTargetCreat(target);
        return AttackTarget();
    }

    private bool ApplySharedRobotSkill(in RobotCommand command)
    {
        TUserMagic magic = FindMagic((short)command.SkillId);
        if (magic == null)
        {
            return false;
        }

        TBaseObject target = null;
        if (command.TargetId != 0)
        {
            if (!TryResolveSharedRobotCoreTarget(command.TargetId, out target))
            {
                return false;
            }
            SetTargetCreat(target);
        }

        short x = (short)(command.X != 0 || command.Y != 0 ? command.X : target?.m_nCurrX ?? m_nCurrX);
        short y = (short)(command.X != 0 || command.Y != 0 ? command.Y : target?.m_nCurrY ?? m_nCurrY);
        return UseSpell(magic, x, y, target);
    }

    private bool ApplySharedRobotItem(int itemSlot)
    {
        if (itemSlot < 0 || itemSlot >= m_ItemList.Count)
        {
            return false;
        }

        TUserItem item = m_ItemList[itemSlot];
        GoodItem standardItem = item == null ? null : M2Share.UserEngine?.GetStdItem(item.wIndex);
        if (item == null || standardItem == null)
        {
            return false;
        }

        M2Share.UserEngine.ProcessUserMessage(
            this,
            new ClientPacket
            {
                Recog = item.MakeIndex,
                Ident = Grobal2.CM_EAT
            },
            standardItem.Name ?? string.Empty);
        return true;
    }

    private bool ApplySharedRobotInteraction(in RobotCommand command)
    {
        if (command.TargetId == 0)
        {
            return false;
        }

        int x = command.X;
        int y = command.Y;
        if (TryResolveSharedRobotCoreTarget(command.TargetId, out TBaseObject target) && x == 0 && y == 0)
        {
            x = target.m_nCurrX;
            y = target.m_nCurrY;
        }

        M2Share.UserEngine.ProcessUserMessage(
            this,
            new ClientPacket
            {
                Recog = command.TargetId,
                Ident = Grobal2.CM_CLICKNPC,
                Param = unchecked((ushort)x),
                Tag = unchecked((ushort)y)
            },
            string.Empty);
        return true;
    }

    private bool ApplySharedRobotTownReturn()
    {
        m_dwHPToMapHomeTick = HUtil32.GetTickCount();
        DelTargetCreat();
        if (m_boProtectStatus && m_ManagedEnvir != null &&
            m_nProtectTargetX > 0 && m_nProtectTargetY > 0)
        {
            SpaceMove(m_ManagedEnvir.sMapName, m_nProtectTargetX, m_nProtectTargetY, 1);
            m_boProtectOK = true;
            m_nGotoProtectXYCount = 0;
            return true;
        }

        MoveToHome();
        return true;
    }

    private bool TryResolveSharedRobotCoreTarget(int objectId, out TBaseObject target)
    {
        for (int index = 0; index < m_VisibleActors.Count; index++)
        {
            TBaseObject actor = m_VisibleActors[index]?.BaseObject;
            if (actor?.ObjectId == objectId && actor.m_PEnvir == m_PEnvir &&
                !actor.m_boDeath && !actor.m_boGhost)
            {
                target = actor;
                return true;
            }
        }

        target = null;
        return false;
    }

    private static int StableMapId(string value)
    {
        unchecked
        {
            uint hash = 2166136261;
            if (value != null)
            {
                for (int index = 0; index < value.Length; index++)
                {
                    hash ^= value[index];
                    hash *= 16777619;
                }
            }
            return (int)hash;
        }
    }

    private static void EnsureCapacity<T>(ref T[] buffer, int required)
    {
        if (buffer.Length >= required)
        {
            return;
        }

        int capacity = Math.Max(8, buffer.Length);
        while (capacity < required)
        {
            capacity = checked(capacity * 2);
        }
        Array.Resize(ref buffer, capacity);
    }

    private static void SortActorsById(RobotVisibleActor[] actors, int count)
    {
        for (int index = 1; index < count; index++)
        {
            RobotVisibleActor value = actors[index];
            int insert = index - 1;
            while (insert >= 0 && actors[insert].Id > value.Id)
            {
                actors[insert + 1] = actors[insert--];
            }
            actors[insert + 1] = value;
        }
    }

    private static void SortItemsById(RobotVisibleItem[] items, int count)
    {
        for (int index = 1; index < count; index++)
        {
            RobotVisibleItem value = items[index];
            int insert = index - 1;
            while (insert >= 0 && items[insert].Id > value.Id)
            {
                items[insert + 1] = items[insert--];
            }
            items[insert + 1] = value;
        }
    }

    private static void SortSkillsById(RobotSkillSummary[] skills, int count)
    {
        for (int index = 1; index < count; index++)
        {
            RobotSkillSummary value = skills[index];
            int insert = index - 1;
            while (insert >= 0 && skills[insert].SkillId > value.SkillId)
            {
                skills[insert + 1] = skills[insert--];
            }
            skills[insert + 1] = value;
        }
    }

    private sealed class SharedRobotInputQueue : IGameSvrRobotInputQueue
    {
        private readonly RobotPlayObject _owner;

        public SharedRobotInputQueue(RobotPlayObject owner)
        {
            _owner = owner;
        }

        public bool TryEnqueue(RobotIdentity identity, in RobotCommand command)
        {
            return identity == _owner.ResolveSharedRobotCoreIdentity() &&
                M2Share.UserEngine != null &&
                M2Share.UserEngine.EnqueueRobotCommand(_owner, command);
        }
    }
}
