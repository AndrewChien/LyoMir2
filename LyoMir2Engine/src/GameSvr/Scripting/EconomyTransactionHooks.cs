using SystemModule;

namespace GameSvr.Scripting
{
    public enum ShopPriceOperation : byte
    {
        Buy = 1,
        Sell = 2
    }

    public enum ShopPriceCurrency : byte
    {
        Gold = 1,
        Pearl = 2,
        GameGold = Pearl,
        GameDiamond = 3
    }

    public enum MarketFeeOperation : byte
    {
        Listing = 1,
        Commission = 2,
        Purchase = 3,
        Gift = 4
    }

    public enum MarketItemType : byte
    {
        Consign = 0,
        Auction = 1,
        GameShop = 2
    }

    public enum MailCostOperation : byte
    {
        Preview = 1,
        Send = 2
    }

    public sealed class ShopPriceRequest
    {
        private double _rate;
        private int _conquestTaxRatePercent;

        public ShopPriceRequest(
            TPlayObject player,
            Merchant npc,
            ShopPriceOperation operation,
            ShopPriceCurrency currency,
            TUserItem item,
            GoodItem standardItem,
            ushort count,
            bool previewOnly,
            bool isUsedGoods,
            bool isBuyBack,
            double baseItemPrice,
            double baseRate,
            double rate,
            int conquestTaxRatePercent,
            bool depositTaxToConquest)
        {
            Player = player;
            NPC = npc;
            Operation = operation;
            Currency = currency;
            Item = item;
            UserItem = item;
            StandardItem = standardItem;
            Count = count;
            PreviewOnly = previewOnly;
            IsUsedGoods = isUsedGoods;
            IsBuyBack = isBuyBack;
            BaseItemPrice = SanitizeAmount(baseItemPrice);
            BaseRate = SanitizeRate(baseRate);
            Rate = rate;
            ConquestTaxRatePercent = conquestTaxRatePercent;
            DepositTaxToConquest = depositTaxToConquest;
        }

        public TPlayObject Player { get; }
        public Merchant NPC { get; }
        public Merchant Npc => NPC;
        public ShopPriceOperation Operation { get; }
        public ShopPriceCurrency Currency { get; }
        public TUserItem Item { get; }
        public TUserItem UserItem { get; }
        public GoodItem StandardItem { get; }
        public ushort Count { get; }
        public bool PreviewOnly { get; }
        public bool IsUsedGoods { get; }
        public bool IsBuyBack { get; }
        public double BaseItemPrice { get; }
        public double BaseRate { get; }

        public double Rate
        {
            get => _rate;
            set => _rate = SanitizeRate(value);
        }

        public int ConquestTaxRatePercent
        {
            get => _conquestTaxRatePercent;
            set => _conquestTaxRatePercent = Math.Clamp(value, 0, 1000000);
        }

        public bool DepositTaxToConquest { get; set; }
        public string FailMessage { get; set; } = string.Empty;
        public ScriptHookResult Decision { get; set; } = ScriptHookResult.Continue;
        public int BaseTotalPrice => RoundPrice(BaseItemPrice * BaseRate);
        public int TotalPrice => RoundPrice(BaseItemPrice * Rate);

        public int TaxAmount
        {
            get
            {
                return Operation switch
                {
                    ShopPriceOperation.Buy => Math.Max(0, TotalPrice - BaseTotalPrice),
                    ShopPriceOperation.Sell => Math.Max(0, BaseTotalPrice - TotalPrice),
                    _ => 0
                };
            }
        }

        internal static double SanitizeRate(double rate)
        {
            if (double.IsNaN(rate) || double.IsInfinity(rate) || rate < 0)
            {
                return 0;
            }

            return Math.Min(rate, 1000000d);
        }

        internal static double SanitizeAmount(double amount)
        {
            if (double.IsNaN(amount) || double.IsInfinity(amount) || amount < 0)
            {
                return 0;
            }

            return Math.Min(amount, int.MaxValue);
        }

        internal static int RoundPrice(double amount)
        {
            amount = SanitizeAmount(amount);
            if (amount >= int.MaxValue)
            {
                return int.MaxValue;
            }

            return Math.Max(0, HUtil32.Round(amount));
        }
    }

    public sealed class ShopPriceResult
    {
        public ShopPriceResult(
            TPlayObject player,
            Merchant npc,
            ShopPriceOperation operation,
            ShopPriceCurrency currency,
            TUserItem item,
            GoodItem standardItem,
            ushort count,
            bool previewOnly,
            bool isUsedGoods,
            bool isBuyBack,
            double baseItemPrice,
            double baseRate,
            double rate,
            int conquestTaxRatePercent,
            bool depositTaxToConquest,
            bool executedLegacy,
            ScriptHookResult decision)
        {
            Player = player;
            NPC = npc;
            Operation = operation;
            Currency = currency;
            Item = item;
            UserItem = item;
            StandardItem = standardItem;
            Count = count;
            PreviewOnly = previewOnly;
            IsUsedGoods = isUsedGoods;
            IsBuyBack = isBuyBack;
            BaseItemPrice = ShopPriceRequest.SanitizeAmount(baseItemPrice);
            BaseRate = ShopPriceRequest.SanitizeRate(baseRate);
            Rate = ShopPriceRequest.SanitizeRate(rate);
            ConquestTaxRatePercent = Math.Clamp(conquestTaxRatePercent, 0, 1000000);
            DepositTaxToConquest = depositTaxToConquest;
            ExecutedLegacy = executedLegacy;
            Decision = decision;
        }

        public TPlayObject Player { get; }
        public Merchant NPC { get; }
        public Merchant Npc => NPC;
        public ShopPriceOperation Operation { get; }
        public ShopPriceCurrency Currency { get; }
        public TUserItem Item { get; }
        public TUserItem UserItem { get; }
        public GoodItem StandardItem { get; }
        public ushort Count { get; }
        public bool PreviewOnly { get; }
        public bool IsUsedGoods { get; }
        public bool IsBuyBack { get; }
        public double BaseItemPrice { get; }
        public double BaseRate { get; }
        public double Rate { get; }
        public int ConquestTaxRatePercent { get; }
        public bool DepositTaxToConquest { get; }
        public bool ExecutedLegacy { get; }
        public ScriptHookResult Decision { get; }
        public int BaseTotalPrice => ShopPriceRequest.RoundPrice(BaseItemPrice * BaseRate);
        public int TotalPrice => ShopPriceRequest.RoundPrice(BaseItemPrice * Rate);

        public int TaxAmount
        {
            get
            {
                return Operation switch
                {
                    ShopPriceOperation.Buy => Math.Max(0, TotalPrice - BaseTotalPrice),
                    ShopPriceOperation.Sell => Math.Max(0, BaseTotalPrice - TotalPrice),
                    _ => 0
                };
            }
        }
    }

    public sealed class MarketFeeRequest
    {
        private uint _listingFee;
        private double _commissionRate;

        public MarketFeeRequest(
            TPlayObject player,
            Merchant npc,
            MarketFeeOperation operation,
            MarketPanelType panelType,
            MarketItemType itemType,
            TDealOffInfo auction,
            TUserItem item,
            GoodItem standardItem,
            uint price,
            uint baseListingFee,
            uint listingFee,
            double baseCommissionRate,
            double commissionRate)
        {
            Player = player;
            NPC = npc;
            Operation = operation;
            PanelType = panelType;
            ItemType = itemType;
            Auction = auction;
            Deal = auction;
            Item = item;
            UserItem = item;
            StandardItem = standardItem;
            Price = price;
            BaseListingFee = baseListingFee;
            ListingFee = listingFee;
            BaseCommissionRate = SanitizeRate(baseCommissionRate);
            CommissionRate = commissionRate;
        }

        public TPlayObject Player { get; }
        public Merchant NPC { get; }
        public Merchant Npc => NPC;
        public MarketFeeOperation Operation { get; }
        public MarketPanelType PanelType { get; }
        public MarketItemType ItemType { get; }
        public TDealOffInfo Auction { get; }
        public TDealOffInfo Deal { get; }
        public TUserItem Item { get; }
        public TUserItem UserItem { get; }
        public GoodItem StandardItem { get; }
        public uint Price { get; }
        public uint BaseListingFee { get; }

        public uint ListingFee
        {
            get => _listingFee;
            set => _listingFee = value;
        }

        public double BaseCommissionRate { get; }

        public double CommissionRate
        {
            get => _commissionRate;
            set => _commissionRate = SanitizeRate(value);
        }

        public string FailMessage { get; set; } = string.Empty;
        public ScriptHookResult Decision { get; set; } = ScriptHookResult.Continue;
        public uint BaseSellerReceives => CalculateSellerReceives(Price, BaseCommissionRate);
        public uint SellerReceives => CalculateSellerReceives(Price, CommissionRate);
        public uint BaseCommissionAmount => Price > BaseSellerReceives ? Price - BaseSellerReceives : 0U;
        public uint CommissionAmount => Price > SellerReceives ? Price - SellerReceives : 0U;

        public static uint CalculateSellerReceives(uint price, double commissionRate)
        {
            commissionRate = SanitizeRate(commissionRate);
            var amount = price - price * commissionRate;
            if (amount <= 0)
            {
                return 0U;
            }

            return amount >= uint.MaxValue ? uint.MaxValue : (uint)Math.Round(amount);
        }

        private static double SanitizeRate(double rate)
        {
            if (double.IsNaN(rate) || double.IsInfinity(rate) || rate < 0)
            {
                return 0;
            }

            return Math.Min(rate, 1d);
        }
    }

    public sealed class MarketFeeResult
    {
        public MarketFeeResult(
            TPlayObject player,
            Merchant npc,
            MarketFeeOperation operation,
            MarketPanelType panelType,
            MarketItemType itemType,
            TDealOffInfo auction,
            TUserItem item,
            GoodItem standardItem,
            uint price,
            uint baseListingFee,
            uint listingFee,
            double baseCommissionRate,
            double commissionRate,
            bool executedLegacy,
            ScriptHookResult decision)
        {
            Player = player;
            NPC = npc;
            Operation = operation;
            PanelType = panelType;
            ItemType = itemType;
            Auction = auction;
            Deal = auction;
            Item = item;
            UserItem = item;
            StandardItem = standardItem;
            Price = price;
            BaseListingFee = baseListingFee;
            ListingFee = listingFee;
            BaseCommissionRate = Math.Clamp(baseCommissionRate, 0d, 1d);
            CommissionRate = Math.Clamp(commissionRate, 0d, 1d);
            ExecutedLegacy = executedLegacy;
            Decision = decision;
        }

        public TPlayObject Player { get; }
        public Merchant NPC { get; }
        public Merchant Npc => NPC;
        public MarketFeeOperation Operation { get; }
        public MarketPanelType PanelType { get; }
        public MarketItemType ItemType { get; }
        public TDealOffInfo Auction { get; }
        public TDealOffInfo Deal { get; }
        public TUserItem Item { get; }
        public TUserItem UserItem { get; }
        public GoodItem StandardItem { get; }
        public uint Price { get; }
        public uint BaseListingFee { get; }
        public uint ListingFee { get; }
        public double BaseCommissionRate { get; }
        public double CommissionRate { get; }
        public bool ExecutedLegacy { get; }
        public ScriptHookResult Decision { get; }
        public uint BaseSellerReceives => MarketFeeRequest.CalculateSellerReceives(Price, BaseCommissionRate);
        public uint SellerReceives => MarketFeeRequest.CalculateSellerReceives(Price, CommissionRate);
        public uint BaseCommissionAmount => Price > BaseSellerReceives ? Price - BaseSellerReceives : 0U;
        public uint CommissionAmount => Price > SellerReceives ? Price - SellerReceives : 0U;
    }

    public sealed class MailCostRequest
    {
        public MailCostRequest(
            TPlayObject player,
            MailCostOperation operation,
            ulong[] itemUniqueIds,
            IReadOnlyList<TUserItem> items,
            uint gold,
            bool requestedStamped,
            bool effectiveStamped,
            uint baseCost,
            uint cost)
        {
            Player = player;
            Operation = operation;
            ItemUniqueIds = itemUniqueIds ?? Array.Empty<ulong>();
            Items = items ?? Array.Empty<TUserItem>();
            Gold = gold;
            RequestedStamped = requestedStamped;
            EffectiveStamped = effectiveStamped;
            BaseCost = baseCost;
            Cost = cost;
        }

        public TPlayObject Player { get; }
        public MailCostOperation Operation { get; }
        public ulong[] ItemUniqueIds { get; }
        public IReadOnlyList<TUserItem> Items { get; }
        public uint Gold { get; }
        public bool RequestedStamped { get; }
        public bool EffectiveStamped { get; }
        public uint BaseCost { get; }
        public uint Cost { get; set; }
        public string FailMessage { get; set; } = string.Empty;
        public ScriptHookResult Decision { get; set; } = ScriptHookResult.Continue;
    }

    public sealed class MailCostResult
    {
        public MailCostResult(
            TPlayObject player,
            MailCostOperation operation,
            ulong[] itemUniqueIds,
            IReadOnlyList<TUserItem> items,
            uint gold,
            bool requestedStamped,
            bool effectiveStamped,
            uint baseCost,
            uint cost,
            bool executedLegacy,
            ScriptHookResult decision)
        {
            Player = player;
            Operation = operation;
            ItemUniqueIds = itemUniqueIds ?? Array.Empty<ulong>();
            Items = items ?? Array.Empty<TUserItem>();
            Gold = gold;
            RequestedStamped = requestedStamped;
            EffectiveStamped = effectiveStamped;
            BaseCost = baseCost;
            Cost = cost;
            ExecutedLegacy = executedLegacy;
            Decision = decision;
        }

        public TPlayObject Player { get; }
        public MailCostOperation Operation { get; }
        public ulong[] ItemUniqueIds { get; }
        public IReadOnlyList<TUserItem> Items { get; }
        public uint Gold { get; }
        public bool RequestedStamped { get; }
        public bool EffectiveStamped { get; }
        public uint BaseCost { get; }
        public uint Cost { get; }
        public bool ExecutedLegacy { get; }
        public ScriptHookResult Decision { get; }
    }
}
