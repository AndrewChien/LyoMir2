using MirClient.Protocol.Packets;

namespace MirClient.Core.Systems;

public enum LegacyMagicResourceKind
{
    Mp = 0,
    InnerPower = 1
}

public readonly record struct LegacyMagicResourceCost(
    int Needed,
    int Available,
    LegacyMagicResourceKind Kind)
{
    public bool Insufficient => Needed > Available;
}

public static class LegacyMagicCastRules
{
    public static int GetLegacySpellSpend(ClientMagic magic)
    {
        int divisor = magic.Def.TrainLv + 1;
        double scaled = magic.Def.Spell / (double)divisor * (magic.Level + 1);
        double rounded = Math.Round(scaled, MidpointRounding.AwayFromZero);
        double total = rounded + magic.Def.DefSpell;

        if (total <= 0)
            return 0;

        return total > int.MaxValue ? int.MaxValue : (int)total;
    }

    public static bool UsesLegacyInnerPower(ClientMagic magic, bool skill114Mp, bool skill68Mp)
    {
        ushort magicId = magic.Def.MagicId;
        if (magicId == 114)
            return !skill114Mp;

        if (magicId is 68 or 78)
            return !skill68Mp;

        return magicId is >= 100 and <= 111;
    }

    public static LegacyMagicResourceCost GetLegacyResourceCost(
        ClientMagic magic,
        int currentMp,
        int currentInnerPower,
        bool skill114Mp,
        bool skill68Mp)
    {
        int needed = GetLegacySpellSpend(magic);
        bool usesInnerPower = UsesLegacyInnerPower(magic, skill114Mp, skill68Mp);
        int available = usesInnerPower ? currentInnerPower : currentMp;
        LegacyMagicResourceKind kind = usesInnerPower
            ? LegacyMagicResourceKind.InnerPower
            : LegacyMagicResourceKind.Mp;

        return new LegacyMagicResourceCost(needed, Math.Max(0, available), kind);
    }

    public static bool CanSpendLegacyResource(
        ClientMagic magic,
        int currentMp,
        int currentInnerPower,
        bool skill114Mp,
        bool skill68Mp,
        out LegacyMagicResourceCost cost)
    {
        cost = GetLegacyResourceCost(magic, currentMp, currentInnerPower, skill114Mp, skill68Mp);
        return !cost.Insufficient;
    }
}
