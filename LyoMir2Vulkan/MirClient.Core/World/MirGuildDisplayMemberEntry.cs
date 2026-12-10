namespace MirClient.Core.World;

public readonly record struct MirGuildDisplayMemberEntry(
    string Name,
    int Rank,
    string RankName,
    int TextStart,
    int TextLength);
