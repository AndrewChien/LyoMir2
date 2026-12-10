using ProtoBuf;
using System.IO;

namespace SystemModule
{
    [ProtoContract]
    public class TNakedAbility : Packets
    {
        [ProtoMember(1)]
        public ushort DC;
        [ProtoMember(2)]
        public ushort MC;
        [ProtoMember(3)]
        public ushort SC;
        [ProtoMember(4)]
        public ushort AC;
        [ProtoMember(5)]
        public ushort MAC;
        [ProtoMember(6)]
        public ushort HP;
        [ProtoMember(7)]
        public ushort MP;
        [ProtoMember(8)]
        public byte Hit;
        [ProtoMember(9)]
        public int Speed;
        [ProtoMember(10)]
        public byte X2;
        [ProtoMember(11)]
        public ushort ACLow;
        [ProtoMember(12)]
        public ushort ACHigh;
        [ProtoMember(13)]
        public ushort MACLow;
        [ProtoMember(14)]
        public ushort MACHigh;

        public int GetTotalUsePoint()
        {
            return DC + MC + SC + AC + MAC + HP + MP + Hit + Speed + X2 + ACLow + ACHigh + MACLow + MACHigh;
        }

        public void ClearUsePoint()
        {
            DC = 0;
            MC = 0;
            SC = 0;
            AC = 0;
            MAC = 0;
            HP = 0;
            MP = 0;
            Hit = 0;
            Speed = 0;
            X2 = 0;
            ACLow = 0;
            ACHigh = 0;
            MACLow = 0;
            MACHigh = 0;
        }

        protected override void ReadPacket(BinaryReader reader)
        {
            DC = reader.ReadUInt16();
            MC = reader.ReadUInt16();
            SC = reader.ReadUInt16();
            AC = reader.ReadUInt16();
            MAC = reader.ReadUInt16();
            HP = reader.ReadUInt16();
            MP = reader.ReadUInt16();
            Hit = reader.ReadByte();
            Speed = reader.ReadInt32();
            X2 = reader.ReadByte();
        }

        protected override void WritePacket(BinaryWriter writer)
        {
            writer.Write(DC);
            writer.Write(MC);
            writer.Write(SC);
            writer.Write(AC);
            writer.Write(MAC);
            writer.Write(HP);
            writer.Write(MP);
            writer.Write(Hit);
            writer.Write(Speed);
            writer.Write(X2);
            writer.Write(0);
        }
    }
}
