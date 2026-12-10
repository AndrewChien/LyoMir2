using System.Runtime.InteropServices;
using MirClient.Protocol.Packets;

namespace MirClient.Protocol.Codec;

public static class ClientItemCodec
{
    public static bool TryDecode(string encoded, out ClientItem item)
    {
        if (EdCode.TryDecodeBuffer(encoded, out item))
            return true;

        if (EdCode.TryDecodeBuffer(encoded, out WireClientItemV1 v1))
        {
            item = ConvertFromV1(v1);
            return true;
        }

        if (EdCode.TryDecodeBuffer(encoded, out WireClientItemV0 v0))
        {
            item = ConvertFromV0(v0);
            return true;
        }

        item = default;
        return false;
    }

    private static unsafe ClientItem ConvertFromV1(WireClientItemV1 src)
    {
        ClientItem dst = default;

        for (int i = 0; i < 21; i++)
            dst.S.Name[i] = src.Item.Name[i];

        dst.S.StdMode = src.Item.StdMode;
        dst.S.Shape = src.Item.Shape;
        dst.S.Weight = src.Item.Weight;
        dst.S.AniCount = src.Item.AniCount;
        dst.S.Source = src.Item.Source;
        dst.S.Reserved = src.Item.Reserved;
        dst.S.NeedIdentify = src.Item.NeedIdentify;
        dst.S.Looks = src.Item.Looks;
        dst.S.DuraMax = (ushort)Math.Clamp(src.Item.DuraMax, 0, ushort.MaxValue);
        dst.S.AC = src.Item.AC;
        dst.S.MAC = src.Item.MAC;
        dst.S.DC = src.Item.DC;
        dst.S.MC = src.Item.MC;
        dst.S.SC = src.Item.SC;
        dst.S.Need = src.Item.Need;
        dst.S.NeedLevel = src.Item.NeedLevel;
        dst.S.Price = src.Item.Price > int.MaxValue ? int.MaxValue : (int)src.Item.Price;
        dst.S.UniqueItem = src.Item.UniqueItem;
        dst.S.Overlap = src.Item.Overlap;

        dst.MakeIndex = src.MakeIndex;
        dst.Dura = src.Dura;
        dst.DuraMax = src.DuraMax;
        return dst;
    }

    private static unsafe ClientItem ConvertFromV0(WireClientItemV0 src)
    {
        ClientItem dst = default;

        for (int i = 0; i < 15; i++)
            dst.S.Name[i] = src.Item.Name[i];

        dst.S.StdMode = src.Item.StdMode;
        dst.S.Shape = src.Item.Shape;
        dst.S.Weight = src.Item.Weight;
        dst.S.AniCount = src.Item.AniCount;
        dst.S.Source = unchecked((sbyte)src.Item.Source);
        dst.S.Reserved = src.Item.Reserved;
        dst.S.NeedIdentify = src.Item.NeedIdentify;
        dst.S.Looks = src.Item.Looks;
        dst.S.DuraMax = src.Item.DuraMax;
        dst.S.AC = src.Item.AC;
        dst.S.MAC = src.Item.MAC;
        dst.S.DC = src.Item.DC;
        dst.S.MC = src.Item.MC;
        dst.S.SC = src.Item.SC;
        dst.S.Need = src.Item.Need;
        dst.S.NeedLevel = src.Item.NeedLevel;
        dst.S.Price = src.Item.Price;

        dst.MakeIndex = src.MakeIndex;
        dst.Dura = src.Dura;
        dst.DuraMax = src.DuraMax;
        return dst;
    }

    [StructLayout(LayoutKind.Sequential, Pack = 1)]
    private unsafe struct WireStdItemV1
    {
        public fixed byte Name[21];
        public byte StdMode;
        public byte Shape;
        public byte Weight;
        public byte AniCount;
        public sbyte Source;
        public byte Reserved;
        public byte NeedIdentify;
        public ushort Looks;
        public int DuraMax;
        public int AC;
        public int MAC;
        public int DC;
        public int MC;
        public int SC;
        public int Need;
        public int NeedLevel;
        public uint Price;
        public byte UniqueItem;
        public byte Overlap;
    }

    [StructLayout(LayoutKind.Sequential, Pack = 1)]
    private unsafe struct WireClientItemV1
    {
        public WireStdItemV1 Item;
        public int MakeIndex;
        public ushort Dura;
        public ushort DuraMax;
    }

    [StructLayout(LayoutKind.Sequential, Pack = 1)]
    private unsafe struct WireStdItemV0
    {
        public fixed byte Name[15];
        public byte StdMode;
        public byte Shape;
        public byte Weight;
        public byte AniCount;
        public byte Source;
        public byte Reserved;
        public byte NeedIdentify;
        public ushort Looks;
        public ushort DuraMax;
        public ushort AC;
        public ushort MAC;
        public ushort DC;
        public ushort MC;
        public ushort SC;
        public byte Need;
        public byte NeedLevel;
        public int Price;
    }

    [StructLayout(LayoutKind.Sequential, Pack = 1)]
    private unsafe struct WireClientItemV0
    {
        public WireStdItemV0 Item;
        public int MakeIndex;
        public ushort Dura;
        public ushort DuraMax;
    }
}
