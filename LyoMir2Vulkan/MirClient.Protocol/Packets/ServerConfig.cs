using System.Runtime.InteropServices;

namespace MirClient.Protocol.Packets;

/// <summary>
/// Packed server config used by <c>SM_SERVERCONFIG2</c>.
/// </summary>
[StructLayout(LayoutKind.Sequential, Pack = 1)]
public unsafe struct ServerConfig
{
    public byte AutoSay;
    public fixed byte Reserved[30];
}
