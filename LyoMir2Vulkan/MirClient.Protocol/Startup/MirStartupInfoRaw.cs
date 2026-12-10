using System.Runtime.InteropServices;

namespace MirClient.Protocol.Startup;

[StructLayout(LayoutKind.Sequential, Pack = 4)]
public unsafe struct MirStartupInfoRaw
{
    public fixed byte sServerName[31]; // String[30]
    public fixed byte sServeraddr[31]; // String[30]
    public fixed byte sServerKey[101]; // String[100]
    public fixed byte sUIPakKey[33]; // String[32]
    public fixed byte sResourceDir[51]; // String[50]

    public int nServerPort;
    public byte boFullScreen;
    public byte boWaitVBlank;
    public byte bo3D;
    public byte boMini;

    public int nScreenWidth;
    public int nScreenHegiht;
    public int nLocalMiniPort;
    public byte btClientVer;

    public fixed byte sLogo[256]; // String[255]
    public fixed byte PassWordFileName[128]; // String[127]
}
