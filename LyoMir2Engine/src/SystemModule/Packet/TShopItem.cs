using System;
using System.IO;

namespace SystemModule
{
    public class TShopItem : Packets
    {
        public const int PacketSize = 297;

        public string sItemName = string.Empty;
        public byte btClass;
        public ushort wLooks;
        public uint wPrice;
        public uint wPrice1;
        public uint wPrice2;
        public ushort wShape1;
        public ushort wShape2;
        public bool boNoRedDiamond;
        public string sExplain = string.Empty;
        public string sItemExtData = string.Empty;

        protected override void ReadPacket(BinaryReader reader)
        {
            sItemName = PacketBinaryCodec.ReadFixedPascalString(reader, 21);
            btClass = reader.ReadByte();
            wLooks = reader.ReadUInt16();
            wPrice = reader.ReadUInt32();
            wPrice1 = reader.ReadUInt32();
            wPrice2 = reader.ReadUInt32();
            wShape1 = reader.ReadUInt16();
            wShape2 = reader.ReadUInt16();
            boNoRedDiamond = reader.ReadBoolean();
            sExplain = PacketBinaryCodec.ReadFixedPascalString(reader, 128);
            sItemExtData = PacketBinaryCodec.ReadFixedPascalString(reader, 128);
        }

        protected override void WritePacket(BinaryWriter writer)
        {
            WriteFixedPascalString(writer, sItemName, 21);
            writer.Write(btClass);
            writer.Write(wLooks);
            writer.Write(wPrice);
            writer.Write(wPrice1);
            writer.Write(wPrice2);
            writer.Write(wShape1);
            writer.Write(wShape2);
            writer.Write(boNoRedDiamond);
            WriteFixedPascalString(writer, sExplain, 128);
            WriteFixedPascalString(writer, sItemExtData, 128);
        }

        internal static void WriteFixedPascalString(BinaryWriter writer, string value, int totalSize)
        {
            if (writer == null)
            {
                throw new ArgumentNullException(nameof(writer));
            }

            if (totalSize <= 0)
            {
                return;
            }

            var buffer = new byte[totalSize];
            var capacity = totalSize - 1;
            var byteCount = 0;
            if (!string.IsNullOrEmpty(value) && capacity > 0)
            {
                foreach (var ch in value)
                {
                    var bytes = HUtil32.GetBytes(ch.ToString());
                    if (byteCount + bytes.Length > capacity)
                    {
                        break;
                    }

                    Buffer.BlockCopy(bytes, 0, buffer, 1 + byteCount, bytes.Length);
                    byteCount += bytes.Length;
                }
            }

            buffer[0] = (byte)byteCount;
            writer.Write(buffer);
        }
    }

    public class TClientShopItem : Packets
    {
        public const int PacketSize = 169;

        public string sItemName = string.Empty;
        public byte btClass;
        public ushort wLooks;
        public uint wPrice;
        public uint wPrice1;
        public uint wPrice2;
        public ushort wShape1;
        public ushort wShape2;
        public bool boNoRedDiamond;
        public string sExplain = string.Empty;

        protected override void ReadPacket(BinaryReader reader)
        {
            sItemName = PacketBinaryCodec.ReadFixedPascalString(reader, 21);
            btClass = reader.ReadByte();
            wLooks = reader.ReadUInt16();
            wPrice = reader.ReadUInt32();
            wPrice1 = reader.ReadUInt32();
            wPrice2 = reader.ReadUInt32();
            wShape1 = reader.ReadUInt16();
            wShape2 = reader.ReadUInt16();
            boNoRedDiamond = reader.ReadBoolean();
            sExplain = PacketBinaryCodec.ReadFixedPascalString(reader, 128);
        }

        protected override void WritePacket(BinaryWriter writer)
        {
            TShopItem.WriteFixedPascalString(writer, sItemName, 21);
            writer.Write(btClass);
            writer.Write(wLooks);
            writer.Write(wPrice);
            writer.Write(wPrice1);
            writer.Write(wPrice2);
            writer.Write(wShape1);
            writer.Write(wShape2);
            writer.Write(boNoRedDiamond);
            TShopItem.WriteFixedPascalString(writer, sExplain, 128);
        }
    }
}
