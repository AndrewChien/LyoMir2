namespace GameSvr.Scripting
{
    public sealed class PlayerMagicCastRequest
    {
        public PlayerMagicCastRequest(TUserMagic magic, int targetX, int targetY, TBaseObject targetObject, bool lateDelivery)
        {
            Magic = magic ?? throw new ArgumentNullException(nameof(magic));
            TargetX = targetX;
            TargetY = targetY;
            TargetObject = targetObject;
            LateDelivery = lateDelivery;
        }

        public TUserMagic Magic { get; }
        public int TargetX { get; set; }
        public int TargetY { get; set; }
        public TBaseObject TargetObject { get; set; }
        public bool LateDelivery { get; }
        public ScriptHookResult Decision { get; set; } = ScriptHookResult.Continue;
    }

    public sealed class PlayerMagicCastResult
    {
        public PlayerMagicCastResult(TUserMagic magic, int targetX, int targetY, TBaseObject targetObject, bool cast)
        {
            Magic = magic ?? throw new ArgumentNullException(nameof(magic));
            TargetX = targetX;
            TargetY = targetY;
            TargetObject = targetObject;
            Cast = cast;
        }

        public TUserMagic Magic { get; }
        public int TargetX { get; }
        public int TargetY { get; }
        public TBaseObject TargetObject { get; }
        public bool Cast { get; }
    }
}
