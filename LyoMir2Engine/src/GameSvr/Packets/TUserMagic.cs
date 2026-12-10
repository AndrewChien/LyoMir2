using SystemModule;

namespace GameSvr
{
    public class TUserMagic : Packets
    {
        public TMagic MagicInfo;
        public byte btLevel;
        public byte btStrengthenLevel;
        public ushort wMagIdx;
        public int nTranPoint;
        public byte btKey;

        public TUserMagic()
        {
            MagicInfo = new TMagic();
        }

        protected override void ReadPacket(BinaryReader reader)
        {
            MagicInfo = PacketBinaryCodec.ReadPacket<TMagic>(reader);
            btLevel = reader.ReadByte();
            wMagIdx = reader.ReadUInt16();
            nTranPoint = reader.ReadInt32();
            btKey = reader.ReadByte();
        }

        protected override void WritePacket(BinaryWriter writer)
        {
            writer.Write(MagicInfo.GetBuffer());
            writer.Write(btLevel);
            writer.Write(wMagIdx);
            writer.Write(nTranPoint);
            writer.Write(btKey);
        }
    }
}
