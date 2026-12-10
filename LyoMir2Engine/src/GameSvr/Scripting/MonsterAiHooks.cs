namespace GameSvr.Scripting
{
    public sealed class MonsterAiTargetSelectRequest
    {
        public MonsterAiTargetSelectRequest(TBaseObject monster, TBaseObject currentTarget, TBaseObject candidateTarget)
        {
            Monster = monster ?? throw new ArgumentNullException(nameof(monster));
            CurrentTarget = currentTarget;
            Target = candidateTarget;
        }

        public TBaseObject Monster { get; }
        public TBaseObject CurrentTarget { get; }
        public TBaseObject Target { get; set; }
        public ScriptHookResult Decision { get; set; } = ScriptHookResult.Continue;
    }

    public sealed class MonsterAiSkillSelectRequest
    {
        public MonsterAiSkillSelectRequest(TBaseObject monster, TBaseObject target, string actionName)
        {
            Monster = monster ?? throw new ArgumentNullException(nameof(monster));
            Target = target;
            ActionName = actionName ?? string.Empty;
        }

        public TBaseObject Monster { get; }
        public TBaseObject Target { get; set; }
        public string ActionName { get; }
        public ScriptHookResult Decision { get; set; } = ScriptHookResult.Continue;
    }

    public sealed class MonsterAiMoveRequest
    {
        public MonsterAiMoveRequest(TBaseObject monster, TBaseObject target, int requestedX, int requestedY)
        {
            Monster = monster ?? throw new ArgumentNullException(nameof(monster));
            Target = target;
            RequestedX = requestedX;
            RequestedY = requestedY;
            LocationX = requestedX;
            LocationY = requestedY;
        }

        public TBaseObject Monster { get; }
        public TBaseObject Target { get; }
        public int RequestedX { get; }
        public int RequestedY { get; }
        public int LocationX { get; set; }
        public int LocationY { get; set; }
        public ScriptHookResult Decision { get; set; } = ScriptHookResult.Continue;
    }
}
