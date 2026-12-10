using GameSvr.Simulation;

namespace GameSvr.Scripting
{
    public readonly record struct ScriptEcsCommandMetrics(
        int Pending,
        int Capacity,
        long Submitted,
        long Rejected,
        long Applied,
        long Invalid,
        long Stale,
        long Discarded);

    /// <summary>
    /// C# script boundary for ECS-backed monster state. Every method only appends an immutable scalar command;
    /// commands are applied later by the world owner and this facade never exposes an entity or component reference.
    /// </summary>
    public sealed class ScriptEcsCommandFacade
    {
        internal static ScriptEcsCommandFacade Shared { get; } = new();

        internal ScriptEcsCommandFacade()
        {
        }

        public bool IsAvailable => MonsterScriptCommandBridge.IsAvailable;

        public bool SetMonsterPosition(int externalObjectId, int x, int y, byte direction) =>
            Submit(externalObjectId, MonsterScriptCommandData.Position(x, y, direction));

        public bool SetMonsterMovement(
            int externalObjectId,
            int destinationX,
            int destinationY,
            int speed,
            int nextMoveTick) =>
            Submit(externalObjectId, MonsterScriptCommandData.Movement(destinationX, destinationY, speed, nextMoveTick));

        public bool SetMonsterHealth(int externalObjectId, int current, int maximum) =>
            Submit(externalObjectId, MonsterScriptCommandData.Health(current, maximum));

        public bool ChangeMonsterHealth(int externalObjectId, int delta) =>
            Submit(externalObjectId, MonsterScriptCommandData.HealthDelta(delta));

        public bool SetMonsterCombat(
            int externalObjectId,
            int attack,
            int defense,
            int magicDefense,
            int accuracy,
            int agility) =>
            Submit(externalObjectId, MonsterScriptCommandData.Combat(attack, defense, magicDefense, accuracy, agility));

        public bool SetMonsterTarget(int externalObjectId, int targetExternalObjectId) =>
            Submit(externalObjectId, MonsterScriptCommandData.Target(targetExternalObjectId));

        public bool SetMonsterAiState(
            int externalObjectId,
            int nextThinkTick,
            int thinkInterval,
            int flags,
            uint randomState) =>
            Submit(externalObjectId, MonsterScriptCommandData.AiState(nextThinkTick, thinkInterval, flags, randomState));

        public bool SetMonsterCooldown(
            int externalObjectId,
            int attackRemainingMilliseconds,
            int skillRemainingMilliseconds,
            byte readyFlags) =>
            Submit(
                externalObjectId,
                MonsterScriptCommandData.Cooldown(attackRemainingMilliseconds, skillRemainingMilliseconds, readyFlags));

        public bool SetMonsterStatus(int externalObjectId, uint flags) =>
            Submit(externalObjectId, MonsterScriptCommandData.Status(flags));

        private static bool Submit(int externalObjectId, in MonsterScriptCommandData command)
        {
            return externalObjectId > 0 && MonsterScriptCommandBridge.TrySubmit(externalObjectId, command);
        }
    }
}

namespace GameSvr
{
    internal sealed record ScriptEcsCommandOptions(bool Enabled, int Capacity, int MaxPerWorldTick)
    {
        public static ScriptEcsCommandOptions FromConfig(GameSvrConfig config)
        {
            return config == null
                ? new ScriptEcsCommandOptions(false, 1, 1)
                : new ScriptEcsCommandOptions(
                    config.ScriptsEcsCommandsEnabled,
                    Math.Max(1, config.ScriptsEcsCommandCapacity),
                    Math.Max(1, config.ScriptsEcsCommandsMaxPerWorldTick));
        }
    }

    internal static class MonsterScriptCommandBridge
    {
        private static MonsterEcsShadowHost _host;

        public static bool IsAvailable => Volatile.Read(ref _host)?.CanAcceptScriptCommands == true;

        public static void Install(MonsterEcsShadowHost host)
        {
            ArgumentNullException.ThrowIfNull(host);
            MonsterEcsShadowHost current = Interlocked.CompareExchange(ref _host, host, null);
            if (current != null && !ReferenceEquals(current, host))
            {
                throw new InvalidOperationException("Only one authority host may publish script ECS commands.");
            }
        }

        public static void Uninstall(MonsterEcsShadowHost host)
        {
            if (host == null) return;
            Interlocked.CompareExchange(ref _host, null, host);
        }

        public static bool TrySubmit(int externalObjectId, in MonsterScriptCommandData command)
        {
            MonsterEcsShadowHost host = Volatile.Read(ref _host);
            return host != null && host.TrySubmitScriptCommand(externalObjectId, command);
        }
    }
}
