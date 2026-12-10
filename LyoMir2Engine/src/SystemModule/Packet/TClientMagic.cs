
using System.IO;

namespace SystemModule
{
    public class TClientMagic : Packets
    {
        // Delphi `Char` in this protocol is a single byte (AnsiChar). Do NOT use .NET `char` (2 bytes).
        public byte Key;
        public byte Level;
        public int CurTrain;
        public TMagic Def;

        public TClientMagic()
        {
            Def = new TMagic();
        }

        protected override void ReadPacket(BinaryReader reader)
        {
            Key = reader.ReadByte();
            Level = reader.ReadByte();
            reader.ReadByte();
            reader.ReadByte();
            CurTrain = reader.ReadInt32();
            Def = PacketBinaryCodec.ReadPacket<TMagic>(reader);
        }

        protected override void WritePacket(BinaryWriter writer)
        {
            writer.Write(Key);
            writer.Write(Level);
            writer.Write((byte)0);
            writer.Write((byte)0);
            writer.Write(CurTrain);
            writer.Write(Def.GetBuffer());
        }
    }
}
