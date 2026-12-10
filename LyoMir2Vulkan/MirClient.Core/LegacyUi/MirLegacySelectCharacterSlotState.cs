using MirClient.Protocol;

namespace MirClient.Core.LegacyUi;

public struct MirLegacySelectCharacterSlotState
{
    public MirCharacterInfo? Info;
    public bool Selected;
    public bool FreezeState;
    public bool Unfreezing;
    public bool Freezing;
    public int AniIndex;
    public int DarkLevel;
    public int EffIndex;
    public long StartMs;
    public long MoreMs;
    public long StartEffMs;

    public readonly bool Valid => Info != null;
    public readonly byte Job => Info?.Job ?? 0;
    public readonly byte Sex => Info?.Sex ?? 0;
    public readonly int Level => Info?.Level ?? 0;
    public readonly string Name => Info?.Name ?? string.Empty;
}
