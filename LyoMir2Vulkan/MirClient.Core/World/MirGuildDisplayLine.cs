namespace MirClient.Core.World;

public readonly record struct MirGuildDisplayLine
{
    public const int LegacyWhite = 0x00FFFFFF;

    public MirGuildDisplayLine(string text, bool white)
        : this(text, white ? LegacyWhite : null, [])
    {
    }

    public MirGuildDisplayLine(string text, int? legacyColor)
        : this(text, legacyColor, [])
    {
    }

    public MirGuildDisplayLine(string text, int? legacyColor, IReadOnlyList<MirGuildDisplayMemberEntry> members)
    {
        Text = text ?? string.Empty;
        LegacyColor = legacyColor;
        Members = members ?? [];
    }

    public string Text { get; }

    public int? LegacyColor { get; }

    public IReadOnlyList<MirGuildDisplayMemberEntry> Members { get; }

    public bool White => LegacyColor == LegacyWhite;
}
