using SystemModule;

namespace GameSvr
{
    public class TOUserStateInfo : Packets
    {
        public int Feature;
        public string UserName;
        public string GuildName;
        public string GuildRankName;
        public short NameColor;
        public TOClientItem[] UseItems;

        public TOUserStateInfo()
        {
            UseItems = new TOClientItem[13];
        }

        protected override void ReadPacket(BinaryReader reader)
        {
            Feature = reader.ReadInt32();
            UserName = PacketBinaryCodec.ReadFixedPascalString(reader, 20);
            NameColor = reader.ReadInt16();
            GuildName = PacketBinaryCodec.ReadFixedPascalString(reader, 15);
            GuildRankName = PacketBinaryCodec.ReadFixedPascalString(reader, 15);
            UseItems = new TOClientItem[13];
            for (var i = 0; i < UseItems.Length; i++)
            {
                UseItems[i] = PacketBinaryCodec.ReadPacket<TOClientItem>(reader);
            }
        }

        protected override void WritePacket(BinaryWriter writer)
        {
            writer.Write(Feature);
            writer.Write((UserName ?? string.Empty).ToByte(20));
            writer.Write(NameColor);
            writer.Write((GuildName ?? string.Empty).ToByte(15));
            writer.Write((GuildRankName ?? string.Empty).ToByte(15));

            var nullItem = new TOClientItem();
            var nullBuffer = nullItem.GetBuffer();
            for (var i = 0; i < UseItems.Length; i++)
            {
                writer.Write(UseItems[i]?.GetBuffer() ?? nullBuffer);
            }
        }
    }
}
