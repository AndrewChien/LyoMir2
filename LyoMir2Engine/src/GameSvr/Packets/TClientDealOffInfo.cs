using SystemModule;

namespace GameSvr
{
    /// <summary>
    /// 客户端元宝寄售数据结构
    /// </summary>
    public class TClientDealOffInfo : Packets
    {
        /// <summary>
        /// 寄售人
        /// </summary>        
        public string sDealCharName;
        /// <summary>
        /// 购买人
        /// </summary>        
        public string sBuyCharName;
        /// <summary>
        /// 寄售时间
        /// </summary>        
        public double dSellDateTime;
        /// <summary>
        /// 交易的元宝数
        /// </summary>        
        public int nSellGold;
        /// <summary>
        /// 物品
        /// </summary>        
        public TClientItem[] UseItems;
        /// <summary>
        /// 操作状态标识
        /// </summary>
        public byte N;

        protected override void ReadPacket(BinaryReader reader)
        {
            sDealCharName = PacketBinaryCodec.ReadFixedPascalString(reader, 15);
            sBuyCharName = PacketBinaryCodec.ReadFixedPascalString(reader, 15);
            dSellDateTime = reader.ReadDouble();
            nSellGold = reader.ReadInt32();
            UseItems = new TClientItem[9];
            for (var i = 0; i < UseItems.Length; i++)
            {
                UseItems[i] = PacketBinaryCodec.ReadPacket<TClientItem>(reader);
            }
            N = reader.ReadByte();
        }

        protected override void WritePacket(BinaryWriter writer)
        {
            writer.Write(sDealCharName.ToByte(15));
            writer.Write(sBuyCharName.ToByte(15));
            writer.Write(dSellDateTime);
            writer.Write(nSellGold);
            var nullItem = new TClientItem();
            var nullBuff = nullItem.GetBuffer();
            var useItems = UseItems ?? new TClientItem[9];
            for (int i = 0; i < useItems.Length; i++)
            {
                if (useItems[i] == null)
                {
                    writer.Write(nullBuff);
                }
                else
                {
                    writer.Write(useItems[i].GetBuffer());
                }
            }
            writer.Write(N);
        }
    }
}
