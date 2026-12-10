namespace GameSvr.Scripting
{
    public sealed class PlayerDamageRequest
    {
        public PlayerDamageRequest(bool incoming, string damageKind, TBaseObject attacker, TBaseObject target, int damage, int armour)
        {
            Incoming = incoming;
            DamageKind = damageKind ?? string.Empty;
            Attacker = attacker;
            Target = target;
            Damage = damage;
            Armour = armour;
        }

        public bool Incoming { get; }
        public string DamageKind { get; }
        public TBaseObject Attacker { get; }
        public TBaseObject Target { get; }
        public int Damage { get; set; }
        public int Armour { get; set; }
        public ScriptHookResult Decision { get; set; } = ScriptHookResult.Continue;
    }

    public sealed class PlayerDamageResult
    {
        public PlayerDamageResult(bool incoming, string damageKind, TBaseObject attacker, TBaseObject target, int damage, int armour, int appliedDamage)
        {
            Incoming = incoming;
            DamageKind = damageKind ?? string.Empty;
            Attacker = attacker;
            Target = target;
            Damage = damage;
            Armour = armour;
            AppliedDamage = appliedDamage;
        }

        public bool Incoming { get; }
        public string DamageKind { get; }
        public TBaseObject Attacker { get; }
        public TBaseObject Target { get; }
        public int Damage { get; }
        public int Armour { get; }
        public int AppliedDamage { get; }
    }
}
