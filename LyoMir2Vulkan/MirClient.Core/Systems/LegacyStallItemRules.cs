using System.Runtime.InteropServices;
using MirClient.Protocol.Packets;

namespace MirClient.Core.Systems;

public static class LegacyStallItemRules
{
    public static bool HasLegacyItemName(ClientItem item) => item.NameString.Length > 0;

    public static bool HasLegacyPayloadItem(ClientItem item) =>
        item.MakeIndex != 0 && HasLegacyItemName(item);

    public static bool ShouldDrawLegacyItemIcon(ClientItem item) =>
        HasLegacyItemName(item) &&
        (item.S.Overlap < 1 || item.Dura > 0);

    public static void ClearLegacyItemName(ref ClientItem item)
    {
        Span<ClientStdItem> stdItem = MemoryMarshal.CreateSpan(ref item.S, 1);
        Span<byte> bytes = MemoryMarshal.AsBytes(stdItem);
        if (!bytes.IsEmpty)
            bytes[0] = 0;
    }
}
