namespace MirClient.Assets.Maps;

public static class LegacyMapFormatRules
{
    public const byte V2FormatByte = 2;
    public const byte V6FormatByte = 6;

    public const int OldCellSizeBytes = 12;
    public const int V2CellSizeBytes = 14;
    public const int V6CellSizeBytes = 36;

    public static MirMapFormat ResolveFormat(byte reserved0) =>
        reserved0 switch
        {
            V6FormatByte => MirMapFormat.V6,
            V2FormatByte => MirMapFormat.V2,
            _ => MirMapFormat.Old
        };

    public static int GetCellSizeBytes(MirMapFormat format) =>
        format switch
        {
            MirMapFormat.V6 => V6CellSizeBytes,
            MirMapFormat.V2 => V2CellSizeBytes,
            _ => OldCellSizeBytes
        };
}
