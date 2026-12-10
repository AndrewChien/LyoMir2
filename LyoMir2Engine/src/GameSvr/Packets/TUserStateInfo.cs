using SystemModule;

namespace GameSvr
{
    public class TUserStateInfo : Packets
    {
        public int Feature;
        public string UserName;
        public string GuildName;
        public string GuildRankName;
        public ushort NameColor;
        public TClientItem[] UseItems;

        public TUserStateInfo()
        {
            UseItems = new TClientItem[13];
        }

        protected override void ReadPacket(BinaryReader reader)
        {
            Feature = reader.ReadInt32();
            UserName = PacketBinaryCodec.ReadFixedPascalString(reader, 20);
            NameColor = reader.ReadUInt16();
            GuildName = PacketBinaryCodec.ReadFixedPascalString(reader, 15);
            GuildRankName = PacketBinaryCodec.ReadFixedPascalString(reader, 15);
            UseItems = new TClientItem[13];
            for (var i = 0; i < UseItems.Length; i++)
            {
                UseItems[i] = PacketBinaryCodec.ReadPacket<TClientItem>(reader);
            }
        }

        protected override void WritePacket(BinaryWriter writer)
        {
            writer.Write(Feature);

            var StrLen = 0;
            var NameBuff = HUtil32.StringToByteAry(UserName, out StrLen);
            NameBuff[0] = (byte)StrLen;
            Array.Resize(ref NameBuff, 20);
            writer.Write(NameBuff, 0, NameBuff.Length);

            writer.Write(NameColor);

            NameBuff = HUtil32.StringToByteAry(GuildName, out StrLen);
            NameBuff[0] = (byte)StrLen;
            Array.Resize(ref NameBuff, 15);
            writer.Write(NameBuff, 0, NameBuff.Length);

            NameBuff = HUtil32.StringToByteAry(GuildRankName, out StrLen);
            NameBuff[0] = (byte)StrLen;
            Array.Resize(ref NameBuff, 15);
            writer.Write(NameBuff, 0, NameBuff.Length);

            var nullItem = new TClientItem();
            var nullBuffer = nullItem.GetBuffer();
            for (var i = 0; i < UseItems.Length; i++)
            {
                writer.Write(UseItems[i]?.GetBuffer() ?? nullBuffer);
            }
        }
    }
}
