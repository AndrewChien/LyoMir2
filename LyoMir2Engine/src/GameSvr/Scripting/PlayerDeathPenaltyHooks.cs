using SystemModule;

namespace GameSvr.Scripting
{
    public enum DeathPenaltyDropMode
    {
        None = 0,
        Normal = 1,
        Red = 2
    }

    public sealed class PlayerDeathPenaltyRequest
    {
        public PlayerDeathPenaltyRequest(
            TBaseObject killer,
            DeathPenaltyDropMode dropMode,
            int pkPoints,
            bool inSafeZone)
        {
            Killer = killer;
            DropMode = NormalizeDropMode(dropMode);
            PKPoints = Math.Max(0, pkPoints);
            InSafeZone = inSafeZone;
        }

        public TBaseObject Killer { get; set; }
        public DeathPenaltyDropMode DropMode { get; set; }
        public int PKPoints { get; }
        public bool InSafeZone { get; }
        public ScriptHookResult Decision { get; set; } = ScriptHookResult.Continue;

        internal static DeathPenaltyDropMode NormalizeDropMode(DeathPenaltyDropMode dropMode)
        {
            return dropMode switch
            {
                DeathPenaltyDropMode.Normal => DeathPenaltyDropMode.Normal,
                DeathPenaltyDropMode.Red => DeathPenaltyDropMode.Red,
                _ => DeathPenaltyDropMode.None
            };
        }
    }

    public sealed class PlayerDeathPenaltyResult
    {
        public PlayerDeathPenaltyResult(
            TBaseObject killer,
            DeathPenaltyDropMode requestedDropMode,
            DeathPenaltyDropMode executedDropMode,
            bool executedLegacy,
            ScriptHookResult decision)
        {
            Killer = killer;
            RequestedDropMode = PlayerDeathPenaltyRequest.NormalizeDropMode(requestedDropMode);
            ExecutedDropMode = PlayerDeathPenaltyRequest.NormalizeDropMode(executedDropMode);
            ExecutedLegacy = executedLegacy;
            Decision = decision;
        }

        public TBaseObject Killer { get; }
        public DeathPenaltyDropMode RequestedDropMode { get; }
        public DeathPenaltyDropMode ExecutedDropMode { get; }
        public bool ExecutedLegacy { get; }
        public ScriptHookResult Decision { get; }
    }
}
