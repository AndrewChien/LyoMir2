using ProtoBuf;
using System;
using System.Buffers.Binary;
using System.IO;

namespace SystemModule
{
    [ProtoContract]
    public class TAbility : Packets
    {
        [ProtoMember(1)]
        public ushort Level;
        [ProtoMember(2)]
        public int AC;
        [ProtoMember(3)]
        public int MAC;
        [ProtoMember(4)]
        public int DC;
        [ProtoMember(5)]
        public int MC;
        [ProtoMember(6)]
        public int SC;
        /// <summary>
        /// 生命值
        /// </summary>
        [ProtoMember(7)]
        public ushort HP;
        /// <summary>
        /// 魔法值
        /// </summary>
        [ProtoMember(8)]
        public ushort MP;
        [ProtoMember(9)]
        public ushort MaxHP;
        [ProtoMember(10)]
        public ushort MaxMP;
        /// <summary>
        /// 当前经验
        /// </summary>
        [ProtoMember(11)]
        public int Exp;
        /// <summary>
        /// 最大经验
        /// </summary>
        [ProtoMember(12)]
        public int MaxExp;
        /// <summary>
        /// 背包重
        /// </summary>
        [ProtoMember(13)]
        public ushort Weight;
        /// <summary>
        /// 背包最大重量
        /// </summary>
        [ProtoMember(14)]
        public ushort MaxWeight;
        /// <summary>
        /// 当前负重
        /// </summary>
        [ProtoMember(15)]
        public ushort WearWeight;
        /// <summary>
        /// 最大负重
        /// </summary>
        [ProtoMember(16)]
        public ushort MaxWearWeight;
        /// <summary>
        /// 腕力
        /// </summary>
        [ProtoMember(17)]
        public ushort HandWeight;
        /// <summary>
        /// 最大腕力
        /// </summary>
        [ProtoMember(18)]
        public ushort MaxHandWeight;

        public TAbility() { }

        public TAbility(byte[] buff)
        {
            if (buff == null) throw new ArgumentNullException(nameof(buff));
            ReadOnlySpan<byte> source = buff;
            if (source.Length < 50) throw new ArgumentException("能力协议缓冲区长度不足。", nameof(buff));

            Level = BinaryPrimitives.ReadUInt16LittleEndian(source);
            AC = BinaryPrimitives.ReadUInt16LittleEndian(source.Slice(2, 2));
            MAC = BinaryPrimitives.ReadUInt16LittleEndian(source.Slice(6, 2));
            DC = BinaryPrimitives.ReadUInt16LittleEndian(source.Slice(10, 2));
            MC = BinaryPrimitives.ReadUInt16LittleEndian(source.Slice(14, 2));
            SC = BinaryPrimitives.ReadUInt16LittleEndian(source.Slice(18, 2));
            HP = BinaryPrimitives.ReadUInt16LittleEndian(source.Slice(22, 2));
            MP = BinaryPrimitives.ReadUInt16LittleEndian(source.Slice(24, 2));
            MaxHP = BinaryPrimitives.ReadUInt16LittleEndian(source.Slice(26, 2));
            MaxMP = BinaryPrimitives.ReadUInt16LittleEndian(source.Slice(28, 2));
            Exp = BinaryPrimitives.ReadInt32LittleEndian(source.Slice(30, 4));
            MaxExp = BinaryPrimitives.ReadInt32LittleEndian(source.Slice(34, 4));
            Weight = BinaryPrimitives.ReadUInt16LittleEndian(source.Slice(38, 2));
            MaxWeight = BinaryPrimitives.ReadUInt16LittleEndian(source.Slice(40, 2));
            WearWeight = BinaryPrimitives.ReadUInt16LittleEndian(source.Slice(42, 2));
            MaxWearWeight = BinaryPrimitives.ReadUInt16LittleEndian(source.Slice(44, 2));
            HandWeight = BinaryPrimitives.ReadUInt16LittleEndian(source.Slice(46, 2));
            MaxHandWeight = BinaryPrimitives.ReadUInt16LittleEndian(source.Slice(48, 2));
        }

        protected override void ReadPacket(BinaryReader reader)
        {
            Level = reader.ReadUInt16();
            AC = reader.ReadInt32();
            MAC = reader.ReadInt32();
            DC = reader.ReadInt32();
            MC = reader.ReadInt32();
            SC = reader.ReadInt32();
            HP = reader.ReadUInt16();
            MP = reader.ReadUInt16();
            MaxHP = reader.ReadUInt16();
            MaxMP = reader.ReadUInt16();
            Exp = reader.ReadInt32();
            MaxExp = reader.ReadInt32();
            Weight = reader.ReadUInt16();
            MaxWeight = reader.ReadUInt16();
            WearWeight = reader.ReadUInt16();
            MaxWearWeight = reader.ReadUInt16();
            HandWeight = reader.ReadUInt16();
            MaxHandWeight = reader.ReadUInt16();
        }

        protected override void WritePacket(BinaryWriter writer)
        {
            writer.Write(Level);
            writer.Write(AC);
            writer.Write(MAC);
            writer.Write(DC);
            writer.Write(MC);
            writer.Write(SC);
            writer.Write(HP);
            writer.Write(MP);
            writer.Write(MaxHP);
            writer.Write(MaxMP);
            writer.Write(Exp);
            writer.Write(MaxExp);
            writer.Write(Weight);
            writer.Write(MaxWeight);
            writer.Write(WearWeight);
            writer.Write(MaxWearWeight);
            writer.Write(HandWeight);
            writer.Write(MaxHandWeight);
        }
    }
}
