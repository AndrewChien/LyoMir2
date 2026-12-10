using SystemModule;

namespace GameSvr
{
    /// <summary>
    /// 元宝寄售数据结构
    /// </summary>
    public class TDealOffInfo
    {
        /// <summary>
        /// 市场内永久唯一的挂单编号；0 表示旧数据尚未分配。
        /// </summary>
        public long ListingId;
        /// <summary>
        /// 每次状态迁移递增，用于拒绝陈旧购买或撤单请求。
        /// </summary>
        public long Revision;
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
        public DateTime dSellDateTime;
        /// <summary>
        /// 交易的元宝数
        /// </summary>        
        public int nSellGold;
        /// <summary>
        /// 交易货币类型。0=元宝，1=游戏点，2=金币，3=金刚石，4=灵符。
        /// </summary>
        public byte nMoneyType;
        /// <summary>
        /// 物品
        /// </summary>        
        public TUserItem[] UseItems;
        public byte N;
        public string sReservationId;
        public string sReservedBuyerName;
        public byte nReservedPreviousState;
        public int nReservedSellGold;
        public string sReservedBuyCharName;
    }
}
