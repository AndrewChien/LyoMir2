using SystemModule;

using GameSvr.Runtime;
using GameSvr.Scripting;

namespace GameSvr
{
    /// <summary>
    /// 元宝寄售相关
    /// </summary>
    public partial class TPlayObject
    {
        internal const string PublicUserShopBuyerName = "*";
        private const byte UserShopMoneyTypeGameGold = 0;
        private const byte UserShopMoneyTypeGamePoint = 1;
        private const byte UserShopMoneyTypeGold = 2;
        private const byte UserShopMoneyTypeGameDiamond = 3;
        private const byte UserShopMoneyTypeGameGird = 4;

        private IList<TUserItem> EnsureSellOffStagingList()
        {
            if (m_SellOffItemList == null)
            {
                m_SellOffItemList = new List<TUserItem>();
            }

            return m_SellOffItemList;
        }

        private Dictionary<int, (int Price, byte MoneyType)> EnsureHeroM2ShopItemPrices()
        {
            m_HeroM2ShopItemPrices ??= new Dictionary<int, (int Price, byte MoneyType)>();
            return m_HeroM2ShopItemPrices;
        }

        private TUserItem GetFirstSellOffStagingItem()
        {
            var items = EnsureSellOffStagingList();
            for (var i = 0; i < items.Count; i++)
            {
                if (items[i] != null)
                {
                    return items[i];
                }
            }

            return null;
        }

        private static TUserItem GetFirstDealOffItem(TDealOffInfo dealOffInfo)
        {
            if (dealOffInfo?.UseItems == null)
            {
                return null;
            }

            for (var i = 0; i < dealOffInfo.UseItems.Length; i++)
            {
                if (dealOffInfo.UseItems[i] != null)
                {
                    return dealOffInfo.UseItems[i];
                }
            }

            return null;
        }

        private static IEnumerable<TUserItem> EnumerateDealOffItems(TDealOffInfo dealOffInfo)
        {
            if (dealOffInfo?.UseItems == null)
            {
                yield break;
            }

            for (var i = 0; i < dealOffInfo.UseItems.Length; i++)
            {
                if (dealOffInfo.UseItems[i] != null)
                {
                    yield return dealOffInfo.UseItems[i];
                }
            }
        }

        private static bool IsDealOffGameDiamond(TUserItem userItem)
        {
            return userItem != null
                && userItem.MakeIndex > 0
                && userItem.wIndex == ushort.MaxValue
                && userItem.Dura == ushort.MaxValue
                && userItem.DuraMax == ushort.MaxValue;
        }

        private static byte NormalizeUserShopMoneyType(int moneyType)
        {
            return moneyType >= UserShopMoneyTypeGameGold && moneyType <= UserShopMoneyTypeGameGird
                ? (byte)moneyType
                : UserShopMoneyTypeGameGold;
        }

        private static string ResolveUserShopMoneyTypeName(int moneyType)
        {
            switch (NormalizeUserShopMoneyType(moneyType))
            {
                case UserShopMoneyTypeGamePoint:
                    return string.IsNullOrWhiteSpace(M2Share.g_Config?.sGamePointName) ? "游戏点" : M2Share.g_Config.sGamePointName;
                case UserShopMoneyTypeGold:
                    return Grobal2.sSTRING_GOLDNAME;
                case UserShopMoneyTypeGameDiamond:
                    return "金刚石";
                case UserShopMoneyTypeGameGird:
                    return "灵符";
                default:
                    var name = M2Share.g_Config?.sGameGoldName;
                    return string.IsNullOrWhiteSpace(name) ? "元宝" : name;
            }
        }

        internal static string ResolveUserShopMoneyTypeNameForScript(int moneyType)
        {
            return ResolveUserShopMoneyTypeName(moneyType);
        }

        private static bool IsPublicUserShopBuyer(string buyCharName)
        {
            return string.IsNullOrWhiteSpace(buyCharName)
                || string.Equals(buyCharName, PublicUserShopBuyerName, StringComparison.OrdinalIgnoreCase);
        }

        private static bool UserShopBuyerMatches(TDealOffInfo dealOffInfo, string buyerName)
        {
            return dealOffInfo != null
                && (IsPublicUserShopBuyer(dealOffInfo.sBuyCharName)
                    || string.Equals(dealOffInfo.sBuyCharName, buyerName, StringComparison.OrdinalIgnoreCase));
        }

        internal static bool UserShopBuyerMatchesForScript(TDealOffInfo dealOffInfo, string buyerName)
        {
            return UserShopBuyerMatches(dealOffInfo, buyerName);
        }

        private static int GetUserShopCurrency(TPlayObject player, int moneyType)
        {
            if (player == null)
            {
                return 0;
            }

            return NormalizeUserShopMoneyType(moneyType) switch
            {
                UserShopMoneyTypeGamePoint => Math.Max(0, player.m_nGamePoint),
                UserShopMoneyTypeGold => Math.Max(0, player.m_nGold),
                UserShopMoneyTypeGameDiamond => Math.Max(0, player.m_nGold),
                UserShopMoneyTypeGameGird => Math.Max(0, player.m_nPayMentPoint),
                _ => Math.Max(0, player.m_nGameGold)
            };
        }

        private static bool TryTakeUserShopCurrency(TPlayObject player, int moneyType, int amount)
        {
            if (player == null || amount < 0 || GetUserShopCurrency(player, moneyType) < amount)
            {
                return false;
            }

            switch (NormalizeUserShopMoneyType(moneyType))
            {
                case UserShopMoneyTypeGamePoint:
                    player.m_nGamePoint -= amount;
                    player.GameGoldChanged();
                    return true;
                case UserShopMoneyTypeGold:
                case UserShopMoneyTypeGameDiamond:
                    player.m_nGold -= amount;
                    player.GoldChanged();
                    return true;
                case UserShopMoneyTypeGameGird:
                    player.m_nPayMentPoint -= amount;
                    player.GameGoldChanged();
                    return true;
                default:
                    player.m_nGameGold -= amount;
                    player.GameGoldChanged();
                    return true;
            }
        }

        private static bool TryGiveUserShopCurrency(TPlayObject player, int moneyType, int amount)
        {
            if (player == null || amount <= 0)
            {
                return false;
            }

            switch (NormalizeUserShopMoneyType(moneyType))
            {
                case UserShopMoneyTypeGamePoint:
                    player.m_nGamePoint = (int)Math.Min(int.MaxValue, (long)Math.Max(0, player.m_nGamePoint) + amount);
                    player.GameGoldChanged();
                    return true;
                case UserShopMoneyTypeGold:
                case UserShopMoneyTypeGameDiamond:
                    var maxGold = M2Share.g_Config?.nHumanMaxGold ?? int.MaxValue;
                    player.m_nGold = (int)Math.Min(Math.Max(0, maxGold), (long)Math.Max(0, player.m_nGold) + amount);
                    player.GoldChanged();
                    return true;
                case UserShopMoneyTypeGameGird:
                    player.m_nPayMentPoint = (int)Math.Min(int.MaxValue, (long)Math.Max(0, player.m_nPayMentPoint) + amount);
                    player.GameGoldChanged();
                    return true;
                default:
                    player.m_nGameGold = (int)Math.Min(int.MaxValue, (long)Math.Max(0, player.m_nGameGold) + amount);
                    player.GameGoldChanged();
                    return true;
            }
        }

        private static bool TryCalculateUserShopCharge(int price, int fee, out int charge)
        {
            long total = (long)price + fee;
            if (price < 0 || fee < 0 || total > int.MaxValue)
            {
                charge = 0;
                return false;
            }

            charge = (int)total;
            return true;
        }

        private static string GetDealOffShopName(TDealOffInfo dealOffInfo)
        {
            return dealOffInfo?.sDealCharName ?? string.Empty;
        }

        private static int ResolveUserShopOverlapCount(TUserItem item)
        {
            return item == null ? 0 : 1;
        }

        private bool RunUserShopItemFunctionNpc(
            string label,
            TUserItem item,
            int price,
            string curUserName,
            string shopName,
            bool allowStopShopItem,
            bool allowStopBuyUserItem,
            bool allowSetUserItemSettled = false,
            int moneyType = UserShopMoneyTypeGameGold)
        {
            if (M2Share.g_FunctionNPC == null || string.IsNullOrWhiteSpace(label) || item == null)
            {
                return false;
            }

            var oldUserShopItemScriptContext = m_boUserShopItemScriptContext;
            var oldUserShopItemCanStopShop = m_boUserShopItemCanStopShop;
            var oldUserShopItemCanStopBuy = m_boUserShopItemCanStopBuy;
            var oldUserShopItemCanSetSettled = m_boUserShopItemCanSetSettled;
            var oldScriptStopShopItem = m_boScriptStopShopItem;
            var oldScriptStopBuyUserItem = m_boScriptStopBuyUserItem;
            var oldScriptUserItemSettled = m_boScriptUserItemSettled;
            var oldScriptUserShopItem = m_ScriptUserShopItem;
            var oldScriptUserShopName = m_sScriptUserShopName;
            var oldScriptUserShopCurUserName = m_sScriptUserShopCurUserName;
            var oldScriptUserShopMoneyType = m_sScriptUserShopMoneyType;
            var oldScriptUserShopMoneyTypeValue = m_nScriptUserShopMoneyTypeValue;
            var oldScriptUserShopPrices = m_nScriptUserShopPrices;
            var oldScriptUserShopOverlapCount = m_nScriptUserShopOverlapCount;
            var stopShopItem = false;
            var stopBuyUserItem = false;
            var userItemSettled = false;
            m_boUserShopItemScriptContext = true;
            m_boUserShopItemCanStopShop = allowStopShopItem;
            m_boUserShopItemCanStopBuy = allowStopBuyUserItem;
            m_boUserShopItemCanSetSettled = allowSetUserItemSettled;
            m_boScriptStopShopItem = false;
            m_boScriptStopBuyUserItem = false;
            m_boScriptUserItemSettled = false;
            m_ScriptUserShopItem = item;
            m_sScriptUserShopName = shopName ?? string.Empty;
            m_sScriptUserShopCurUserName = curUserName ?? string.Empty;
            moneyType = NormalizeUserShopMoneyType(moneyType);
            m_sScriptUserShopMoneyType = ResolveUserShopMoneyTypeName(moneyType);
            m_nScriptUserShopMoneyTypeValue = moneyType;
            m_nScriptUserShopPrices = Math.Max(0, price);
            m_nScriptUserShopOverlapCount = ResolveUserShopOverlapCount(item);
            try
            {
                M2Share.g_FunctionNPC.GotoLable(this, label, false);
            }
            finally
            {
                stopShopItem = m_boScriptStopShopItem;
                stopBuyUserItem = m_boScriptStopBuyUserItem;
                userItemSettled = m_boScriptUserItemSettled;
                m_boUserShopItemScriptContext = oldUserShopItemScriptContext;
                m_boUserShopItemCanStopShop = oldUserShopItemCanStopShop;
                m_boUserShopItemCanStopBuy = oldUserShopItemCanStopBuy;
                m_boUserShopItemCanSetSettled = oldUserShopItemCanSetSettled;
                m_boScriptStopShopItem = oldScriptStopShopItem;
                m_boScriptStopBuyUserItem = oldScriptStopBuyUserItem;
                m_boScriptUserItemSettled = oldScriptUserItemSettled;
                m_ScriptUserShopItem = oldScriptUserShopItem;
                m_sScriptUserShopName = oldScriptUserShopName;
                m_sScriptUserShopCurUserName = oldScriptUserShopCurUserName;
                m_sScriptUserShopMoneyType = oldScriptUserShopMoneyType;
                m_nScriptUserShopMoneyTypeValue = oldScriptUserShopMoneyTypeValue;
                m_nScriptUserShopPrices = oldScriptUserShopPrices;
                m_nScriptUserShopOverlapCount = oldScriptUserShopOverlapCount;
            }

            return (allowStopShopItem && stopShopItem)
                || (allowStopBuyUserItem && stopBuyUserItem)
                || (allowSetUserItemSettled && userItemSettled);
        }

        private string ResolveMyShopNameForScript()
        {
            return string.IsNullOrWhiteSpace(m_sMyShopName) ? m_sCharName : m_sMyShopName;
        }

        private bool RunMyShopNpcLabel(NormNpc npc, string label, string shopName, bool allowForbidMyShop)
        {
            if (npc == null
                || string.IsNullOrWhiteSpace(label)
                || m_nScriptMyShopTriggerDepth > 0
                || !npc.HasGotoLabel(label))
            {
                return false;
            }

            var oldMyShopScriptContext = m_boMyShopScriptContext;
            var oldMyShopCanForbid = m_boMyShopCanForbid;
            var oldScriptForbidMyShop = m_boScriptForbidMyShop;
            var oldScriptMyShopName = m_sScriptMyShopName;
            var forbidden = false;
            m_boMyShopScriptContext = true;
            m_boMyShopCanForbid = allowForbidMyShop;
            m_boScriptForbidMyShop = false;
            m_sScriptMyShopName = shopName ?? string.Empty;
            m_nScriptMyShopTriggerDepth++;
            try
            {
                npc.GotoLable(this, label, false);
            }
            finally
            {
                forbidden = m_boScriptForbidMyShop;
                m_nScriptMyShopTriggerDepth--;
                m_boMyShopScriptContext = oldMyShopScriptContext;
                m_boMyShopCanForbid = oldMyShopCanForbid;
                m_boScriptForbidMyShop = oldScriptForbidMyShop;
                m_sScriptMyShopName = oldScriptMyShopName;
            }

            return allowForbidMyShop ? forbidden : true;
        }

        private bool RunMyShopFunctionNpc(string label, string shopName, bool allowForbidMyShop)
        {
            return RunMyShopNpcLabel(M2Share.g_FunctionNPC, label, shopName, allowForbidMyShop);
        }

        private bool RunMyShopFunctionNpcAny(string shopName, bool allowForbidMyShop, params string[] labels)
        {
            var forbidden = false;
            foreach (var label in labels)
            {
                forbidden = RunMyShopFunctionNpc(label, shopName, allowForbidMyShop) || forbidden;
                if (allowForbidMyShop && forbidden)
                {
                    break;
                }
            }

            return forbidden;
        }

        internal bool TryCancelStartMyShopByFunctionNpc()
        {
            return RunMyShopFunctionNpc("@StartMyShop", ResolveMyShopNameForScript(), true);
        }

        internal bool TryCancelShopStallByFunctionNpc()
        {
            return RunMyShopFunctionNpcAny(
                ResolveMyShopNameForScript(),
                true,
                "@ShopStall",
                "@确定开始或停止摆摊");
        }

        internal bool TriggerQueryMyShopFailFunctionNpc()
        {
            return RunMyShopFunctionNpc("@QueryMyShopFail", ResolveMyShopNameForScript(), false);
        }

        internal bool TriggerCreateMyShopFromScript(string shopName, NormNpc currentNpc = null)
        {
            var normalizedShopName = M2Share.NormalizeShopName(shopName);
            RunMyShopFunctionNpc("@创建个人商店", normalizedShopName, false);
            if (!M2Share.IsValidShopName(normalizedShopName)
                || EnvirRuntimeDataService.ContainsShopNameFilter(normalizedShopName, out _))
            {
                if (RunMyShopNpcLabel(currentNpc, M2Share.sSHOPNAMEFILTER, normalizedShopName, false))
                {
                    return true;
                }

                RunMyShopFunctionNpc("@CreateMyShopFail", normalizedShopName, false);
                return false;
            }

            if (bo_YBDEAL || M2Share.IsShopNameInUse(normalizedShopName))
            {
                RunMyShopFunctionNpc("@CreateMyShopFail", normalizedShopName, false);
                return false;
            }

            bo_YBDEAL = true;
            m_sMyShopName = normalizedShopName;
            RunMyShopFunctionNpc("@CreateMyShopOK", normalizedShopName, false);
            return true;
        }

        private bool TryCancelSellOffListingByFunctionNpc(TDealOffInfo dealOffInfo)
        {
            foreach (var item in EnumerateDealOffItems(dealOffInfo))
            {
                if (RunUserShopItemFunctionNpc("@BeginShopItemUp", item, dealOffInfo.nSellGold, m_sCharName, GetDealOffShopName(dealOffInfo), true, false, moneyType: dealOffInfo.nMoneyType))
                {
                    return true;
                }
            }

            return false;
        }

        private bool TryCancelHeroM2SellOffListingByFunctionNpc(TDealOffInfo dealOffInfo)
        {
            foreach (var item in EnumerateDealOffItems(dealOffInfo))
            {
                if (RunUserShopItemFunctionNpc("@BeginHeroM2ItemUp", item, dealOffInfo.nSellGold, m_sCharName, GetDealOffShopName(dealOffInfo), true, false, moneyType: dealOffInfo.nMoneyType))
                {
                    return true;
                }
            }

            return false;
        }

        private bool TryCancelSellOffWithdrawByFunctionNpc(TDealOffInfo dealOffInfo)
        {
            foreach (var item in EnumerateDealOffItems(dealOffInfo))
            {
                if (RunUserShopItemFunctionNpc("@BeginShopItemDown", item, dealOffInfo.nSellGold, m_sCharName, GetDealOffShopName(dealOffInfo), true, false, moneyType: dealOffInfo.nMoneyType))
                {
                    return true;
                }
            }

            return false;
        }

        private bool TryCancelBuyUserItemByFunctionNpc(TDealOffInfo dealOffInfo, int price)
        {
            foreach (var item in EnumerateDealOffItems(dealOffInfo))
            {
                if (RunUserShopItemFunctionNpc("@BeginBuyUserItem", item, price, dealOffInfo.sDealCharName, GetDealOffShopName(dealOffInfo), false, true, moneyType: dealOffInfo.nMoneyType)
                    || RunUserShopItemFunctionNpc("@BeginAuctionBuy", item, price, dealOffInfo.sDealCharName, GetDealOffShopName(dealOffInfo), false, true, moneyType: dealOffInfo.nMoneyType))
                {
                    return true;
                }
            }

            return false;
        }

        private void TriggerBuyUserItemFunctionNpc(TDealOffInfo dealOffInfo, int price)
        {
            foreach (var item in EnumerateDealOffItems(dealOffInfo))
            {
                RunUserShopItemFunctionNpc("@BuyUserItem", item, price, dealOffInfo.sDealCharName, GetDealOffShopName(dealOffInfo), false, false, moneyType: dealOffInfo.nMoneyType);
                RunUserShopItemFunctionNpc("@AuctionItemTakeBack", item, price, dealOffInfo.sDealCharName, GetDealOffShopName(dealOffInfo), false, false, moneyType: dealOffInfo.nMoneyType);
            }
        }

        private void TriggerSellUserItemWithdrawalsFunctionNpc(TDealOffInfo dealOffInfo)
        {
            foreach (var item in EnumerateDealOffItems(dealOffInfo))
            {
                RunUserShopItemFunctionNpc("@SellUserItemWithdrawals", item, dealOffInfo.nSellGold, dealOffInfo.sBuyCharName, GetDealOffShopName(dealOffInfo), false, false, moneyType: dealOffInfo.nMoneyType);
            }
        }

        private bool TriggerSelledUserItemFunctionNpc(TDealOffInfo dealOffInfo)
        {
            var settledByScript = false;
            foreach (var item in EnumerateDealOffItems(dealOffInfo))
            {
                if (RunUserShopItemFunctionNpc("@SelledUserItem", item, dealOffInfo.nSellGold, dealOffInfo.sBuyCharName, GetDealOffShopName(dealOffInfo), false, false, true, dealOffInfo.nMoneyType))
                {
                    settledByScript = true;
                }
            }

            return settledByScript;
        }

        private MarketFeeResult ResolveSellOffMarketFee(
            MarketFeeOperation operation,
            TDealOffInfo dealOffInfo,
            TUserItem item,
            uint price,
            uint baseFixedFee,
            double baseCommissionRate)
        {
            var standardItem = item == null ? null : M2Share.UserEngine?.GetStdItem(item.wIndex);
            var request = new MarketFeeRequest(
                this,
                null,
                operation,
                MarketPanelType.Consign,
                MarketItemType.Consign,
                dealOffInfo,
                item,
                standardItem,
                price,
                baseFixedFee,
                baseFixedFee,
                baseCommissionRate,
                baseCommissionRate);

            var decision = M2Share.CSharpScriptManager?.TryHandleMarketFeeBefore(request) ?? ScriptHookResult.Continue;
            if (decision != ScriptHookResult.Continue)
            {
                request.Decision = decision;
            }

            if (request.Decision == ScriptHookResult.Cancel)
            {
                request.ListingFee = 0;
                request.CommissionRate = 0;
            }

            var result = new MarketFeeResult(
                request.Player,
                request.NPC,
                request.Operation,
                request.PanelType,
                request.ItemType,
                request.Auction,
                request.Item,
                request.StandardItem,
                request.Price,
                request.BaseListingFee,
                request.ListingFee,
                request.BaseCommissionRate,
                request.CommissionRate,
                executedLegacy: request.Decision == ScriptHookResult.Continue,
                request.Decision);
            M2Share.CSharpScriptManager?.TryHandleMarketFeeAfter(result);
            return result;
        }

        private static uint ToMarketAmount(int value)
        {
            return value <= 0 ? 0U : (uint)value;
        }

        private static int ToIntAmount(uint value)
        {
            return value >= int.MaxValue ? int.MaxValue : (int)value;
        }

        /// <summary>
        /// 人物上线,检查是否有交易结束还没得到元宝
        /// 交易成功后修改数据标识
        /// </summary>
        /// <param name="code"></param>        
        private void UpdateSellOffInfo(int code)
        {
            if (bo_YBDEAL)// 已开通元宝服务
            {
                var listings = M2Share.SellOffMarket.Snapshot();
                for (var i = listings.Length - 1; i >= 0; i--)
                {
                    var DealOffInfo = listings[i];
                    if (DealOffInfo != null)
                    {
                        if (DealOffInfo.N == 2)
                        {
                            switch (code)
                            {
                                case 0: // 出售者
                                    if (string.Equals(DealOffInfo.sDealCharName, this.m_sCharName, StringComparison.OrdinalIgnoreCase)
                                        && M2Share.SellOffMarket.TryRemoveCompletedListing(
                                            DealOffInfo.ListingId,
                                            DealOffInfo.Revision,
                                            this.m_sCharName,
                                            SellOffCompletedParticipant.Seller))
                                    {
                                        Dispose(DealOffInfo);
                                        break;
                                    }
                                    break;
                                case 1: // 购买者
                                    if (string.Equals(DealOffInfo.sBuyCharName, this.m_sCharName, StringComparison.OrdinalIgnoreCase)
                                        && M2Share.SellOffMarket.TryRemoveCompletedListing(
                                            DealOffInfo.ListingId,
                                            DealOffInfo.Revision,
                                            this.m_sCharName,
                                            SellOffCompletedParticipant.Buyer))
                                    {
                                        Dispose(DealOffInfo);
                                        break;
                                    }
                                    break;
                            }
                        }
                    }
                }
            }
        }

        /// <summary>
        /// 客户端增加寄售物品到出售框中
        /// </summary>
        /// <param name="nItemIdx"></param>
        /// <param name="sItemName"></param>        
        private void ClientAddSellOffItem(int nItemIdx, string sItemName)
        {
            bool bo11;
            TUserItem UserItem;
            string sUserItemName;
            EnsureSellOffStagingList();
            if (sItemName.IndexOf(' ') >= 0)
            {
                // 折分物品名称(信件物品的名称后面加了使用次数)
                HUtil32.GetValidStr3(sItemName, ref sItemName, new char[] { ' ' });
            }
            bo11 = false;
            if (!m_boSellOffOK)
            {
                for (var i = this.m_ItemList.Count - 1; i >= 0; i--)
                {
                    if (this.m_ItemList.Count <= 0)
                    {
                        break;
                    }
                    UserItem = this.m_ItemList[i];
                    if (UserItem == null)
                    {
                        continue;
                    }
                    if (UserItem.MakeIndex == nItemIdx)
                    {
                        // 取自定义物品名称
                        sUserItemName = "";
                        if (UserItem.btValue[13] == 1)
                        {
                            sUserItemName = M2Share.ItemUnit.GetCustomItemName(UserItem.MakeIndex, UserItem.wIndex);
                        }
                        if (sUserItemName == "")
                        {
                            sUserItemName = M2Share.UserEngine.GetStdItemName(UserItem.wIndex);
                        }
                        if (string.Compare(sUserItemName, sItemName, StringComparison.OrdinalIgnoreCase) == 0 && m_SellOffItemList.Count < 9)
                        {
                            if (!CanMoveStandardItem(UserItem, GoodItem.BindDontTrade | GoodItem.BindUnableToRent, "寄售"))
                            {
                                this.SendMsg(this, Grobal2.RM_SellOffADDITEM_FAIL, 0, 0, 0, 0, "");
                                bo11 = true;
                                break;
                            }
                            //if (this.CheckItemValue(UserItem, 1))
                            //{
                            //    break;
                            //}
                            //else if (this.PlugOfCheckCanItem(1, sUserItemName, false, 0, 0)) // 禁止物品规则(管理插件功能)
                            //{
                            //    break;
                            //}
                            m_SellOffItemList.Add(UserItem);
                            this.SendMsg(this, Grobal2.RM_SELLOFFADDITEM_OK, 0, 0, 0, 0, ""); // 放物品成功
                            this.m_ItemList.RemoveAt(i);
                            //ClearCopyItem(0, UserItem.wIndex, UserItem.MakeIndex); // 清理包裹和仓库复制物品
                            bo11 = true;
                            break;
                        }
                    }
                }
            }
            if (!bo11)
            {
                this.SendMsg(this, Grobal2.RM_SellOffADDITEM_FAIL, 0, 0, 0, 0, "");
            }
        }

        /// <summary>
        /// 客户端删除出售物品窗里的物品
        /// </summary>
        /// <param name="nItemIdx"></param>
        /// <param name="sItemName"></param>
        private void ClientDelSellOffItem(int nItemIdx, string sItemName)
        {
            TUserItem UserItem;
            string sUserItemName = string.Empty;
            EnsureSellOffStagingList();
            if (sItemName.IndexOf(' ') >= 0)
            {
                // 折分物品名称(信件物品的名称后面加了使用次数)
                HUtil32.GetValidStr3(sItemName, ref sItemName, new char[] { ' ' });
            }
            bool bo11 = false;
            if (!m_boSellOffOK)
            {
                for (var i = m_SellOffItemList.Count - 1; i >= 0; i--)
                {
                    if (m_SellOffItemList.Count <= 0)
                    {
                        break;
                    }
                    UserItem = m_SellOffItemList[i];
                    if (UserItem == null)
                    {
                        continue;
                    }
                    if (UserItem.MakeIndex == nItemIdx)
                    {
                        if (UserItem.btValue[13] == 1)
                        {
                            sUserItemName = M2Share.ItemUnit.GetCustomItemName(UserItem.MakeIndex, UserItem.wIndex); // 取自定义物品名称
                        }
                        if (string.IsNullOrEmpty(sUserItemName))
                        {
                            sUserItemName = M2Share.UserEngine.GetStdItemName(UserItem.wIndex);
                        }
                        if (string.Compare(sUserItemName, sItemName, StringComparison.OrdinalIgnoreCase) == 0)
                        {
                            //ClearCopyItem(0, UserItem.wIndex, UserItem.MakeIndex); // 清理包裹和仓库复制物品 
                            if (AddItemToBag(UserItem))
                            {
                                this.SendMsg(this, Grobal2.RM_SELLOFFDELITEM_OK, 0, 0, 0, 0, "");
                                m_SellOffItemList.RemoveAt(i);
                                bo11 = true;
                                break;
                            }
                        }
                    }
                }
            }
            if (!bo11)
            {
                this.SendMsg(this, Grobal2.RM_SELLOFFDELITEM_FAIL, 0, 0, 0, 0, "");
            }
        }

        /// <summary>
        /// 出售人取消正在出售中的交易
        /// </summary>
        private void ClientCancelSellOffIng(bool triggerShopStallFunctionNpc = true)
        {
            SellOffSellerActionReservation reservation = default;
            var reservationActive = false;
            MarketPersistenceTransaction persistenceTransaction = null;
            var marketCommitted = false;
            try
            {
                if (!IsEnoughBag())
                {
                    return;
                }

                var listings = M2Share.SellOffMarket.Snapshot();
                for (var i = listings.Length - 1; i >= 0; i--)
                {
                    var DealOffInfo = listings[i];
                    if (DealOffInfo != null)
                    {
                        if (string.Compare(DealOffInfo.sDealCharName, this.m_sCharName, StringComparison.OrdinalIgnoreCase) == 0 && (DealOffInfo.N == 0 || DealOffInfo.N == 3))
                        {
                            if (triggerShopStallFunctionNpc && TryCancelShopStallByFunctionNpc())
                            {
                                this.SendMsg(this, Grobal2.RM_MENU_OK, 0, this.ObjectId, 0, 0, "[错误] 取消摆摊被脚本拒绝");
                                break;
                            }

                            if (TryCancelSellOffWithdrawByFunctionNpc(DealOffInfo))
                            {
                                this.SendMsg(this, Grobal2.RM_MENU_OK, 0, this.ObjectId, 0, 0, "[错误] 取消寄售被脚本拒绝");
                                break;
                            }

                            if (!CanReceiveDealOffAssets(DealOffInfo))
                            {
                                this.SendMsg(this, Grobal2.RM_MENU_OK, 0, this.ObjectId, 0, 0, "[错误] 背包空间或负重不足");
                                break;
                            }

                            if (!M2Share.SellOffMarket.TryReserveSellerWithdrawal(
                                    DealOffInfo.ListingId,
                                    DealOffInfo.Revision,
                                    this.m_sCharName,
                                    out reservation))
                            {
                                this.SendMsg(this, Grobal2.RM_MENU_OK, 0, this.ObjectId, 0, 0, "[错误] 该寄售记录已被处理");
                                break;
                            }

                            reservationActive = true;
                            DealOffInfo = reservation.Deal;
                            persistenceTransaction = MarketAssetTransactionCoordinator.TryBegin(
                                "SellerWithdrawal",
                                DealOffInfo.ListingId,
                                m_sCharName);
                            if (persistenceTransaction == null)
                            {
                                reservationActive = !M2Share.SellOffMarket.TryCancelSellerAction(reservation);
                                this.SendMsg(this, Grobal2.RM_MENU_OK, 0, this.ObjectId, 0, 0, "[错误] 持久化队列繁忙，请稍后重试");
                                break;
                            }

                            if (!M2Share.SellOffMarket.TryCommitSellerWithdrawal(reservation))
                            {
                                M2Share.SellOffMarket.TryCancelSellerAction(reservation);
                                reservationActive = false;
                                MarketAssetTransactionCoordinator.Abort(persistenceTransaction);
                                persistenceTransaction = null;
                                this.SendMsg(this, Grobal2.RM_MENU_OK, 0, this.ObjectId, 0, 0, "[错误] 该寄售记录已被处理");
                                break;
                            }

                            reservationActive = false;
                            marketCommitted = true;
                            RestoreDealOffAssets(DealOffInfo, sendItemMessage: true);
                            bool prepared = MarketAssetTransactionCoordinator.TryPrepare(persistenceTransaction, this);
                            Dispose(DealOffInfo);
                            if (prepared)
                            {
                                this.SendMsg(this, Grobal2.RM_MENU_OK, 0, this.ObjectId, 0, 0, "取消寄售成功!");
                            }
                            else
                            {
                                this.SendMsg(this, Grobal2.RM_MENU_OK, 0, this.ObjectId, 0, 0, "[错误] 资产结果正在等待持久化确认");
                            }
                        }
                    }
                }
            }
            catch
            {
                if (marketCommitted && persistenceTransaction?.Packet == null)
                {
                    try
                    {
                        MarketAssetTransactionCoordinator.TryPrepare(persistenceTransaction, this);
                    }
                    catch
                    {
                    }
                }
                else if (reservationActive)
                {
                    try
                    {
                        M2Share.SellOffMarket.TryCancelSellerAction(reservation);
                    }
                    catch
                    {
                    }
                }
                else if (!marketCommitted)
                {
                    MarketAssetTransactionCoordinator.Abort(persistenceTransaction);
                }
                M2Share.MainOutMessage("{异常} TPlayObject.ClientCancelSellOffIng");
            }
        }

        /// <summary>
        /// 购买人取消交易
        /// </summary>
        /// <param name="dealCharName"></param>
        private void ClientBuyCancelSellOff(string dealCharName)
        {
            var listings = M2Share.SellOffMarket.Snapshot();
            for (var i = listings.Length - 1; i >= 0; i--)
            {
                var dealOffInfo = listings[i];
                if (dealOffInfo != null)
                {
                    if (string.Compare(dealOffInfo.sDealCharName, dealCharName, StringComparison.OrdinalIgnoreCase) == 0 &&
                        !IsPublicUserShopBuyer(dealOffInfo.sBuyCharName) &&
                        string.Compare(dealOffInfo.sBuyCharName, this.m_sCharName, StringComparison.OrdinalIgnoreCase) == 0 && dealOffInfo.N == 0)
                    {
                        MarketPersistenceTransaction persistenceTransaction = MarketAssetTransactionCoordinator.TryBegin(
                            "BuyerCancelDirectedPurchase",
                            dealOffInfo.ListingId,
                            m_sCharName);
                        if (persistenceTransaction == null)
                        {
                            this.SendMsg(this, Grobal2.RM_MENU_OK, 0, this.ObjectId, 0, 0, "[错误] 持久化队列繁忙，请稍后重试");
                            break;
                        }

                        var marketCommitted = false;
                        try
                        {
                            bool cancelled = M2Share.SellOffMarket.TryCancelDirectedPurchase(
                                dealOffInfo.ListingId,
                                dealOffInfo.Revision,
                                dealCharName,
                                this.m_sCharName);
                            if (!cancelled)
                            {
                                MarketAssetTransactionCoordinator.Abort(persistenceTransaction);
                                this.SendMsg(this, Grobal2.RM_MENU_OK, 0, this.ObjectId, 0, 0, "[错误] 该寄售记录已被处理");
                                break;
                            }

                            marketCommitted = true;
                            bool prepared = MarketAssetTransactionCoordinator.TryPrepare(persistenceTransaction, this);
                            this.SendMsg(
                                this,
                                Grobal2.RM_MENU_OK,
                                0,
                                this.ObjectId,
                                0,
                                0,
                                prepared ? "取消交易成功!" : "[错误] 资产结果正在等待持久化确认");
                        }
                        catch
                        {
                            if (marketCommitted && persistenceTransaction.Packet == null)
                            {
                                try
                                {
                                    MarketAssetTransactionCoordinator.TryPrepare(persistenceTransaction, this);
                                }
                                catch
                                {
                                }
                            }
                            else if (!marketCommitted)
                            {
                                MarketAssetTransactionCoordinator.Abort(persistenceTransaction);
                            }

                            this.SendMsg(this, Grobal2.RM_MENU_OK, 0, this.ObjectId, 0, 0, "[错误] 资产结果正在等待持久化确认");
                        }
                        break;
                    }
                }
            }
        }

        /// <summary>
        /// 购买寄售物品
        /// </summary>
        /// <param name="dealCharName"></param>
        private void ClientBuySellOffItme(string dealCharName)
        {
            TPlayObject PlayObject;
            SellOffPurchaseReservation reservation = default;
            var reservationActive = false;
            var debitedAmount = 0;
            MarketPersistenceTransaction persistenceTransaction = null;
            var marketCommitted = false;
            var postStateCaptured = false;
            PlayObject = null;
            try
            {
                var listings = M2Share.SellOffMarket.Snapshot();
                for (var i = listings.Length - 1; i >= 0; i--)
                {
                    var dealOffInfo = listings[i];
                    if (dealOffInfo != null)
                    {
                        if (string.Compare(dealOffInfo.sDealCharName, dealCharName, StringComparison.OrdinalIgnoreCase) == 0
                            && UserShopBuyerMatches(dealOffInfo, this.m_sCharName) && dealOffInfo.N == 0)
                        {
                            var requestedSellGold = dealOffInfo.nSellGold;
                            if (TryCancelBuyUserItemByFunctionNpc(dealOffInfo, requestedSellGold))
                            {
                                this.SendMsg(this, Grobal2.RM_MENU_OK, 0, this.ObjectId, 0, 0, "[错误] 购买个人商店物品被脚本拒绝");
                                break;
                            }

                            if (!M2Share.SellOffMarket.TryReservePurchase(
                                    dealOffInfo.ListingId,
                                    dealOffInfo.Revision,
                                    this.m_sCharName,
                                    out reservation))
                            {
                                this.SendMsg(this, Grobal2.RM_MENU_OK, 0, this.ObjectId, 0, 0, "[错误] 该寄售记录已被处理");
                                break;
                            }

                            reservationActive = true;
                            dealOffInfo = reservation.Deal;
                            if (!CanReceiveDealOffAssets(dealOffInfo))
                            {
                                reservationActive = !M2Share.SellOffMarket.TryCancelPurchase(reservation);
                                this.SendMsg(this, Grobal2.RM_MENU_OK, 0, this.ObjectId, 0, 0, "[错误] 背包空间或负重不足");
                                break;
                            }

                            var commissionResult = ResolveSellOffMarketFee(
                                MarketFeeOperation.Commission,
                                dealOffInfo,
                                GetFirstDealOffItem(dealOffInfo),
                                ToMarketAmount(requestedSellGold),
                                IsPublicUserShopBuyer(dealOffInfo.sBuyCharName) ? 0U : ToMarketAmount(M2Share.g_Config.nDecUserGameGold),
                                baseCommissionRate: 0d);
                            if (commissionResult.Decision == ScriptHookResult.Cancel)
                            {
                                reservationActive = !M2Share.SellOffMarket.TryCancelPurchase(reservation);
                                this.SendMsg(this, Grobal2.RM_MENU_OK, 0, this.ObjectId, 0, 0, "[错误] 您的申请提交不成功");
                                break;
                            }

                            var buyerFee = ToIntAmount(commissionResult.ListingFee);
                            var sellerReceives = ToIntAmount(commissionResult.SellerReceives);
                            if (TryCalculateUserShopCharge(requestedSellGold, buyerFee, out var buyerCharge))
                            {
                                persistenceTransaction = MarketAssetTransactionCoordinator.TryBegin(
                                    "Purchase",
                                    dealOffInfo.ListingId,
                                    m_sCharName,
                                    dealOffInfo.sDealCharName);
                                if (persistenceTransaction == null)
                                {
                                    reservationActive = !M2Share.SellOffMarket.TryCancelPurchase(reservation);
                                    this.SendMsg(this, Grobal2.RM_MENU_OK, 0, this.ObjectId, 0, 0, "[错误] 持久化队列繁忙，请稍后重试");
                                    break;
                                }

                                if (!TryTakeUserShopCurrency(this, dealOffInfo.nMoneyType, buyerCharge))
                                {
                                    MarketAssetTransactionCoordinator.Abort(persistenceTransaction);
                                    persistenceTransaction = null;
                                    reservationActive = !M2Share.SellOffMarket.TryCancelPurchase(reservation);
                                    this.SendMsg(this, Grobal2.RM_MENU_OK, 0, this.ObjectId, 0, 0, "[错误] 您的申请提交不成功");
                                    break;
                                }

                                debitedAmount = buyerCharge;
                                PlayObject = M2Share.UserEngine.GetPlayObject(dealOffInfo.sDealCharName);
                                byte completedState = PlayObject == null || PlayObject.m_boOffLineFlag ? (byte)1 : (byte)2;
                                if (completedState == 2)
                                {
                                    UpdateSellOffInfo(1);
                                }
                                if (!M2Share.SellOffMarket.TryCommitPurchase(reservation, completedState, sellerReceives))
                                {
                                    if (debitedAmount > 0)
                                    {
                                        TryGiveUserShopCurrency(this, dealOffInfo.nMoneyType, debitedAmount);
                                        debitedAmount = 0;
                                    }
                                    reservationActive = !M2Share.SellOffMarket.TryCancelPurchase(reservation);
                                    MarketAssetTransactionCoordinator.Abort(persistenceTransaction);
                                    persistenceTransaction = null;
                                    this.SendMsg(this, Grobal2.RM_MENU_OK, 0, this.ObjectId, 0, 0, "[错误] 该寄售记录已被处理");
                                    break;
                                }

                                reservationActive = false;
                                marketCommitted = true;
                                if (completedState == 2)
                                {
                                    var settledByScript = PlayObject.TriggerSelledUserItemFunctionNpc(dealOffInfo);
                                    if (!settledByScript)
                                    {
                                        TryGiveUserShopCurrency(PlayObject, dealOffInfo.nMoneyType, dealOffInfo.nSellGold);
                                        PlayObject.SysMsg(string.Format(M2Share.sGetSellOffGlod, new object[] { dealOffInfo.nSellGold, ResolveUserShopMoneyTypeName(dealOffInfo.nMoneyType) }), MsgColor.Red, MsgType.Hint);
                                        PlayObject.TriggerSellUserItemWithdrawalsFunctionNpc(dealOffInfo);
                                    }
                                    if (M2Share.g_boGameLogGameGold)
                                    {
                                        M2Share.AddGameDataLog(string.Format(M2Share.g_sGameLogMsg1, new object[] { Grobal2.LOG_GAMEGOLD, PlayObject.m_sMapName, PlayObject.m_nCurrX, PlayObject.m_nCurrY, PlayObject.m_sCharName, ResolveUserShopMoneyTypeName(dealOffInfo.nMoneyType), GetUserShopCurrency(PlayObject, dealOffInfo.nMoneyType), "寄售获得(" + dealOffInfo.nSellGold + ')', this.m_sCharName }));
                                    }
                                }
                                RestoreDealOffAssets(dealOffInfo, sendItemMessage: true);
                                TriggerBuyUserItemFunctionNpc(dealOffInfo, requestedSellGold);
                                bool prepared = PlayObject == null || PlayObject.m_boOffLineFlag
                                    ? MarketAssetTransactionCoordinator.TryPrepare(persistenceTransaction, this)
                                    : MarketAssetTransactionCoordinator.TryPrepare(persistenceTransaction, this, PlayObject);
                                postStateCaptured = persistenceTransaction.Packet != null;
                                debitedAmount = 0;
                                if (prepared)
                                {
                                    this.SendMsg(this, Grobal2.RM_SELLOFFBUY_OK, 0, 0, 0, 0, "");// 购买成功
                                    this.SendMsg(this, Grobal2.RM_MENU_OK, 0, this.ObjectId, 0, 0, "[成功] 系统已经成功接受您的申请");
                                }
                                else
                                {
                                    this.SendMsg(this, Grobal2.RM_MENU_OK, 0, this.ObjectId, 0, 0, "[错误] 资产结果正在等待持久化确认");
                                }
                                break;
                            }
                            else
                            {
                                reservationActive = !M2Share.SellOffMarket.TryCancelPurchase(reservation);
                                this.SendMsg(this, Grobal2.RM_MENU_OK, 0, this.ObjectId, 0, 0, "[错误] 您的申请提交不成功");
                                break;
                            }
                        }
                    }
                }
            }
            catch
            {
                if (marketCommitted && persistenceTransaction != null && !postStateCaptured)
                {
                    try
                    {
                        if (PlayObject == null || PlayObject.m_boOffLineFlag)
                        {
                            MarketAssetTransactionCoordinator.TryPrepare(persistenceTransaction, this);
                        }
                        else
                        {
                            MarketAssetTransactionCoordinator.TryPrepare(persistenceTransaction, this, PlayObject);
                        }
                        postStateCaptured = persistenceTransaction.Packet != null;
                    }
                    catch
                    {
                    }
                }

                if (!marketCommitted && debitedAmount > 0)
                {
                    try
                    {
                        TryGiveUserShopCurrency(this, reservation.Deal?.nMoneyType ?? 0, debitedAmount);
                    }
                    catch
                    {
                    }
                }
                if (!marketCommitted && reservationActive)
                {
                    try
                    {
                        M2Share.SellOffMarket.TryCancelPurchase(reservation);
                    }
                    catch
                    {
                    }
                }
                if (!marketCommitted)
                {
                    MarketAssetTransactionCoordinator.Abort(persistenceTransaction);
                }
                M2Share.MainOutMessage("{异常} TPlayObject.ClientBuySellOffItme");
            }
        }

        /// <summary>
        /// 人物上线,检查是否有交易结束还没得到元宝 
        /// </summary>
        private void GetSellOffGlod()
        {
            //if (m_boNotOnlineAddExp) // 挂机则退出  
            //{
            //    return;
            //}
            MarketPersistenceTransaction persistenceTransaction = null;
            var marketCommitted = false;
            try
            {
                var listings = M2Share.SellOffMarket.Snapshot();
                for (var i = listings.Length - 1; i >= 0; i--)
                {
                    var dealOffInfo = listings[i];
                    if (dealOffInfo != null)
                    {
                        if (string.Compare(dealOffInfo.sDealCharName, this.m_sCharName, StringComparison.OrdinalIgnoreCase) == 0 && dealOffInfo.N == 1)
                        {
                            if (!M2Share.SellOffMarket.TryReserveSellerProceeds(
                                    dealOffInfo.ListingId,
                                    dealOffInfo.Revision,
                                    this.m_sCharName,
                                    out SellOffSellerActionReservation reservation))
                            {
                                continue;
                            }

                            dealOffInfo = reservation.Deal;
                            persistenceTransaction = MarketAssetTransactionCoordinator.TryBegin(
                                "SellerProceeds",
                                dealOffInfo.ListingId,
                                m_sCharName);
                            if (persistenceTransaction == null)
                            {
                                M2Share.SellOffMarket.TryCancelSellerAction(reservation);
                                continue;
                            }

                            UpdateSellOffInfo(0);
                            if (!M2Share.SellOffMarket.TryCommitSellerProceeds(reservation))
                            {
                                M2Share.SellOffMarket.TryCancelSellerAction(reservation);
                                MarketAssetTransactionCoordinator.Abort(persistenceTransaction);
                                persistenceTransaction = null;
                                continue;
                            }
                            marketCommitted = true;

                            var settledByScript = TriggerSelledUserItemFunctionNpc(dealOffInfo);
                            if (!settledByScript)
                            {
                                TryGiveUserShopCurrency(this, dealOffInfo.nMoneyType, dealOffInfo.nSellGold);
                                this.SysMsg(string.Format(M2Share.sGetSellOffGlod, new object[] { dealOffInfo.nSellGold, ResolveUserShopMoneyTypeName(dealOffInfo.nMoneyType) }), MsgColor.Red, MsgType.Hint);
                                TriggerSellUserItemWithdrawalsFunctionNpc(dealOffInfo);
                            }
                            if (M2Share.g_boGameLogGameGold)
                            {
                                M2Share.AddGameDataLog(string.Format(M2Share.g_sGameLogMsg1, new object[] { Grobal2.LOG_GAMEGOLD, this.m_sMapName, this.m_nCurrX, this.m_nCurrY,
                                        this.m_sCharName, ResolveUserShopMoneyTypeName(dealOffInfo.nMoneyType), GetUserShopCurrency(this, dealOffInfo.nMoneyType), "寄售获得(" + dealOffInfo.nSellGold + ')', dealOffInfo.sBuyCharName }));
                            }
                            if (!MarketAssetTransactionCoordinator.TryPrepare(persistenceTransaction, this))
                            {
                                this.SysMsg("寄售收益正在等待持久化确认", MsgColor.Red, MsgType.Hint);
                            }
                            break;
                        }
                    }
                }
            }
            catch
            {
                if (marketCommitted && persistenceTransaction?.Packet == null)
                {
                    try
                    {
                        MarketAssetTransactionCoordinator.TryPrepare(persistenceTransaction, this);
                    }
                    catch
                    {
                    }
                }
                else if (!marketCommitted)
                {
                    MarketAssetTransactionCoordinator.Abort(persistenceTransaction);
                }
                M2Share.MainOutMessage("{异常} TPlayObject.GetSellOffGlod");
            }
        }

        /// <summary>
        /// 客户端取消元宝寄售
        /// </summary>
        private void ClientCancelSellOff()
        {
            SellOffCancel();
        }

        /// <summary>
        /// 查询玩家交易记录
        /// </summary>
        /// <returns></returns>
        public string SelectSellDate()
        {
            var result = "您未开通" + M2Share.g_Config.sGameGoldName + "寄售服务,请先开通!!!\\ \\<返回/@main>";
            if (bo_YBDEAL)
            {
                // 已开通元宝服务
                var listings = M2Share.SellOffMarket.Snapshot();
                if (listings.Length > 0)
                {
                    for (var i = 0; i < listings.Length; i++)
                    {
                        var dealOffInfo = listings[i];
                        if (dealOffInfo != null)
                        {
                            if (string.Compare(dealOffInfo.sDealCharName, this.m_sCharName, StringComparison.OrdinalIgnoreCase) == 0 && dealOffInfo.N == 2)
                            {
                                result = "最后一笔出售记录:\\   " + dealOffInfo.dSellDateTime.ToString("yyyy年mm月dd日 hh时ss分") + ",\\  您与" + dealOffInfo.sBuyCharName + "交易成功,获得了" + dealOffInfo.nSellGold + '个' + ResolveUserShopMoneyTypeName(dealOffInfo.nMoneyType) + "。\\ \\<返回/@main>";
                                return result;
                            }
                            else if (UserShopBuyerMatches(dealOffInfo, this.m_sCharName) && (dealOffInfo.N == 1 || dealOffInfo.N == 2))
                            {
                                result = "最后一笔购买记录:\\   " + dealOffInfo.dSellDateTime.ToString("yyyy年mm月dd日 hh时ss分") + ",\\  您与" + dealOffInfo.sDealCharName + "交易成功,支付了" + dealOffInfo.nSellGold + '个' + ResolveUserShopMoneyTypeName(dealOffInfo.nMoneyType) + "。\\ \\<返回/@main>";
                                return result;
                            }
                        }
                    }
                }
                result = "您未进行任何寄售交易!!!\\ \\<返回/@main>";
            }
            return result;
        }

        /// <summary>
        /// 查询玩家是否操作过寄售
        /// </summary>
        /// <param name="nCode"></param>
        /// <returns></returns>
        public bool SellOffInTime(int nCode)
        {
            var result = false;
            var listings = M2Share.SellOffMarket.Snapshot();
            if (listings.Length > 0)
            {
                for (var i = 0; i < listings.Length; i++)
                {
                    var dealOffInfo = listings[i];
                    if (dealOffInfo != null)
                    {
                        switch (nCode)
                        {
                            case 0: // 出售者
                                if (string.Compare(dealOffInfo.sDealCharName, this.m_sCharName, StringComparison.OrdinalIgnoreCase) == 0 && (dealOffInfo.N == 0 || dealOffInfo.N == 3))
                                {
                                    result = true;
                                    break;
                                }
                                break;
                            case 1: // 购买者
                                if (UserShopBuyerMatches(dealOffInfo, this.m_sCharName) && dealOffInfo.N == 0)
                                {
                                    result = true;
                                    break;
                                }
                                break;
                        }
                    }
                }
            }
            return result;
        }

        internal bool HeroM2AddUserItemFromScript(string itemName, int singleItemPrice, int moneyType)
        {
            EnsureSellOffStagingList();
            if (M2Share.UserEngine == null
                || string.IsNullOrWhiteSpace(itemName)
                || singleItemPrice <= 0
                || m_SellOffItemList.Count >= 9)
            {
                return false;
            }

            TUserItem userItem = null;
            if (!M2Share.UserEngine.CopyToUserItemFromName(itemName.Trim(), ref userItem)
                || userItem == null
                || userItem.wIndex <= 0
                || userItem.MakeIndex <= 0)
            {
                return false;
            }

            var stdItem = M2Share.UserEngine.GetStdItem(userItem.wIndex);
            if (stdItem == null || !CanMoveStandardItem(userItem, GoodItem.BindDontTrade | GoodItem.BindUnableToRent, "假人摆摊"))
            {
                return false;
            }

            userItem.Dura = userItem.Dura == 0 ? stdItem.DuraMax : userItem.Dura;
            userItem.DuraMax = userItem.DuraMax == 0 ? stdItem.DuraMax : userItem.DuraMax;
            userItem.btValue ??= new byte[22];
            m_SellOffItemList.Add(userItem);
            var normalizedMoneyType = NormalizeUserShopMoneyType(moneyType);
            EnsureHeroM2ShopItemPrices()[userItem.MakeIndex] = (singleItemPrice, normalizedMoneyType);
            m_nScriptUserShopPrices = singleItemPrice;
            m_nScriptUserShopMoneyTypeValue = normalizedMoneyType;
            m_sScriptUserShopMoneyType = ResolveUserShopMoneyTypeName(m_nScriptUserShopMoneyTypeValue);
            return true;
        }

        internal bool HeroM2DelUserItemFromScript(string itemName)
        {
            EnsureSellOffStagingList();
            if (string.IsNullOrWhiteSpace(itemName))
            {
                return false;
            }

            var normalizedItemName = itemName.Trim();
            for (var i = m_SellOffItemList.Count - 1; i >= 0; i--)
            {
                var userItem = m_SellOffItemList[i];
                if (UserShopItemNameEquals(userItem, normalizedItemName))
                {
                    m_HeroM2ShopItemPrices?.Remove(userItem.MakeIndex);
                    m_SellOffItemList.RemoveAt(i);
                    return true;
                }
            }

            var listings = M2Share.SellOffMarket.Snapshot();
            for (var i = listings.Length - 1; i >= 0; i--)
            {
                var dealOffInfo = listings[i];
                if (dealOffInfo == null
                    || dealOffInfo.N != 0
                    || !IsPublicUserShopBuyer(dealOffInfo.sBuyCharName)
                    || !string.Equals(dealOffInfo.sDealCharName, m_sCharName, StringComparison.OrdinalIgnoreCase)
                    || !DealOffContainsItemName(dealOffInfo, normalizedItemName))
                {
                    continue;
                }

                if (TryCancelSellOffWithdrawByFunctionNpc(dealOffInfo))
                {
                    return false;
                }

                if (!CanReceiveDealOffAssets(dealOffInfo))
                {
                    return false;
                }

                if (!M2Share.SellOffMarket.TryReserveSellerWithdrawal(
                        dealOffInfo.ListingId,
                        dealOffInfo.Revision,
                        m_sCharName,
                        out SellOffSellerActionReservation reservation))
                {
                    return false;
                }

                var reservationActive = true;
                MarketPersistenceTransaction persistenceTransaction = null;
                var marketCommitted = false;
                try
                {
                    dealOffInfo = reservation.Deal;
                    persistenceTransaction = MarketAssetTransactionCoordinator.TryBegin(
                        "HeroM2SellerWithdrawal",
                        dealOffInfo.ListingId,
                        m_sCharName);
                    if (persistenceTransaction == null)
                    {
                        return false;
                    }

                    if (!M2Share.SellOffMarket.TryCommitSellerWithdrawal(reservation))
                    {
                        return false;
                    }

                    reservationActive = false;
                    marketCommitted = true;
                    RestoreDealOffAssets(dealOffInfo, sendItemMessage: false);
                    bool prepared = MarketAssetTransactionCoordinator.TryPrepare(persistenceTransaction, this);
                    Dispose(dealOffInfo);
                    return prepared;
                }
                finally
                {
                    if (reservationActive)
                    {
                        M2Share.SellOffMarket.TryCancelSellerAction(reservation);
                        MarketAssetTransactionCoordinator.Abort(persistenceTransaction);
                    }
                    else if (marketCommitted && persistenceTransaction?.Packet == null)
                    {
                        MarketAssetTransactionCoordinator.TryPrepare(persistenceTransaction, this);
                    }
                }
            }

            return false;
        }

        internal bool HeroM2StartShopStallFromScript(string shopName)
        {
            EnsureSellOffStagingList();
            if (m_SellOffItemList.Count <= 0)
            {
                return false;
            }

            var cancelledAny = false;
            var pendingListings = new List<TDealOffInfo>();
            var priceMap = EnsureHeroM2ShopItemPrices();
            for (var i = 0; i < m_SellOffItemList.Count; i++)
            {
                var userItem = m_SellOffItemList[i];
                if (userItem == null || userItem.wIndex <= 0 || userItem.MakeIndex <= 0)
                {
                    continue;
                }

                if (!priceMap.TryGetValue(userItem.MakeIndex, out var priceInfo) || priceInfo.Price <= 0)
                {
                    continue;
                }

                var dealOffInfo = new TDealOffInfo
                {
                    UseItems = new TUserItem[9],
                    sDealCharName = m_sCharName,
                    sBuyCharName = PublicUserShopBuyerName,
                    nSellGold = priceInfo.Price,
                    nMoneyType = priceInfo.MoneyType,
                    dSellDateTime = DateTime.Now,
                    N = 0
                };
                dealOffInfo.UseItems[0] = userItem;
                if (TryCancelHeroM2SellOffListingByFunctionNpc(dealOffInfo))
                {
                    cancelledAny = true;
                    continue;
                }

                pendingListings.Add(dealOffInfo);
            }

            if (pendingListings.Count == 0)
            {
                return cancelledAny;
            }

            MarketPersistenceTransaction persistenceTransaction = MarketAssetTransactionCoordinator.TryBegin(
                "HeroM2CreateListings",
                0,
                m_sCharName);
            if (persistenceTransaction == null)
            {
                return false;
            }

            var marketCommitted = false;
            try
            {
                M2Share.SellOffMarket.AddRange(pendingListings);
                marketCommitted = true;

                bo_YBDEAL = true;
                if (!string.IsNullOrWhiteSpace(shopName))
                {
                    m_sMyShopName = shopName.Trim();
                }

                m_SellOffItemList.Clear();
                m_HeroM2ShopItemPrices?.Clear();
                m_boSellOffOK = false;
                return MarketAssetTransactionCoordinator.TryPrepare(persistenceTransaction, this);
            }
            catch
            {
                if (marketCommitted && persistenceTransaction.Packet == null)
                {
                    try
                    {
                        MarketAssetTransactionCoordinator.TryPrepare(persistenceTransaction, this);
                    }
                    catch
                    {
                    }
                }
                else if (!marketCommitted)
                {
                    MarketAssetTransactionCoordinator.Abort(persistenceTransaction);
                }

                return false;
            }
        }

        internal bool HeroM2StopShopStallFromScript()
        {
            var removed = false;
            var listings = M2Share.SellOffMarket.Snapshot();
            for (var i = listings.Length - 1; i >= 0; i--)
            {
                var dealOffInfo = listings[i];
                if (dealOffInfo == null
                    || dealOffInfo.N != 0
                    || !IsPublicUserShopBuyer(dealOffInfo.sBuyCharName)
                    || !string.Equals(dealOffInfo.sDealCharName, m_sCharName, StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                if (TryCancelSellOffWithdrawByFunctionNpc(dealOffInfo))
                {
                    continue;
                }

                if (!CanReceiveDealOffAssets(dealOffInfo))
                {
                    continue;
                }

                if (!M2Share.SellOffMarket.TryReserveSellerWithdrawal(
                        dealOffInfo.ListingId,
                        dealOffInfo.Revision,
                        m_sCharName,
                        out SellOffSellerActionReservation reservation))
                {
                    continue;
                }

                var reservationActive = true;
                MarketPersistenceTransaction persistenceTransaction = null;
                var marketCommitted = false;
                try
                {
                    dealOffInfo = reservation.Deal;
                    persistenceTransaction = MarketAssetTransactionCoordinator.TryBegin(
                        "HeroM2StopSellerWithdrawal",
                        dealOffInfo.ListingId,
                        m_sCharName);
                    if (persistenceTransaction == null)
                    {
                        continue;
                    }

                    if (!M2Share.SellOffMarket.TryCommitSellerWithdrawal(reservation))
                    {
                        continue;
                    }

                    reservationActive = false;
                    marketCommitted = true;
                    RestoreDealOffAssets(dealOffInfo, sendItemMessage: false);
                    bool prepared = MarketAssetTransactionCoordinator.TryPrepare(persistenceTransaction, this);
                    Dispose(dealOffInfo);
                    removed |= prepared;
                }
                finally
                {
                    if (reservationActive)
                    {
                        M2Share.SellOffMarket.TryCancelSellerAction(reservation);
                        MarketAssetTransactionCoordinator.Abort(persistenceTransaction);
                    }
                    else if (marketCommitted && persistenceTransaction?.Packet == null)
                    {
                        MarketAssetTransactionCoordinator.TryPrepare(persistenceTransaction, this);
                    }
                }
            }

            if (m_SellOffItemList is { Count: > 0 })
            {
                m_SellOffItemList.Clear();
                m_HeroM2ShopItemPrices?.Clear();
                removed = true;
            }

            return removed;
        }

        private static bool DealOffContainsItemName(TDealOffInfo dealOffInfo, string itemName)
        {
            foreach (var item in EnumerateDealOffItems(dealOffInfo))
            {
                if (UserShopItemNameEquals(item, itemName))
                {
                    return true;
                }
            }

            return false;
        }

        private static bool UserShopItemNameEquals(TUserItem userItem, string itemName)
        {
            if (userItem == null || string.IsNullOrWhiteSpace(itemName))
            {
                return false;
            }

            var userItemName = string.Empty;
            if (userItem.btValue != null && userItem.btValue.Length > 13 && userItem.btValue[13] == 1)
            {
                userItemName = M2Share.ItemUnit?.GetCustomItemName(userItem.MakeIndex, userItem.wIndex) ?? string.Empty;
            }

            if (string.IsNullOrWhiteSpace(userItemName))
            {
                userItemName = M2Share.UserEngine?.GetStdItemName(userItem.wIndex) ?? string.Empty;
            }

            return string.Equals(userItemName, itemName, StringComparison.OrdinalIgnoreCase);
        }

        private bool CanReceiveDealOffAssets(TDealOffInfo dealOffInfo)
        {
            var requiredSlots = 0;
            long requiredWeight = 0;
            foreach (TUserItem userItem in EnumerateDealOffItems(dealOffInfo))
            {
                GoodItem standardItem = userItem == null ? null : M2Share.UserEngine?.GetStdItem(userItem.wIndex);
                if (standardItem == null)
                {
                    if (IsDealOffGameDiamond(userItem))
                    {
                        continue;
                    }

                    return false;
                }

                requiredSlots++;
                requiredWeight += Math.Max(0, (int)standardItem.Weight);
                if (requiredWeight > int.MaxValue)
                {
                    return false;
                }
            }

            return m_ItemList != null
                && m_ItemList.Count + requiredSlots <= Grobal2.MAXBAGITEM
                && IsAddWeightAvailable((int)requiredWeight);
        }

        private void RestoreDealOffAssets(TDealOffInfo dealOffInfo, bool sendItemMessage)
        {
            foreach (var userItem in EnumerateDealOffItems(dealOffInfo))
            {
                if (userItem == null)
                {
                    continue;
                }

                if (IsDealOffGameDiamond(userItem))
                {
                    if (!TryGiveUserShopCurrency(this, UserShopMoneyTypeGameDiamond, userItem.MakeIndex))
                    {
                        throw new InvalidOperationException("寄售金刚石返还失败。");
                    }
                    if (sendItemMessage)
                    {
                        SysMsg(userItem.MakeIndex + " 颗金刚石增加", MsgColor.Blue, MsgType.Hint);
                    }
                    continue;
                }

                if (M2Share.UserEngine?.GetStdItem(userItem.wIndex) == null)
                {
                    throw new InvalidOperationException("寄售资产缺少有效物品模板，拒绝返还。");
                }

                if (AddItemToBag(userItem))
                {
                    if (sendItemMessage)
                    {
                        SendAddItem(userItem);
                    }

                    continue;
                }

                throw new InvalidOperationException("寄售资产返还已通过容量预检，但写入背包失败。");
            }
        }

        /// <summary>
        /// 客户端元宝寄售结束
        /// 把临时列表数据写入元宝寄售列表中,并清空临时列表
        /// </summary>
        /// <param name="sBuyCharName">买方</param>
        /// <param name="nSellGold">元宝数</param>
        /// <param name="nGameDiamond">金刚石数</param>
        /// <param name="nCode">金刚石特征,类型上限表示</param>
        private void ClientSellOffEnd(string sBuyCharName, int nSellGold, int nGameDiamond, int nCode)
        {
            TUserItem UserItem;
            GoodItem StdItem;
            TDealOffInfo DealOffInfo;
            EnsureSellOffStagingList();
            m_boSellOffOK = true;
            var bo11 = false;
            var diamondDebit = 0;
            if (m_boSellOffOK && (m_SellOffItemList.Count > 0 || nGameDiamond > 0) && m_SellOffItemList.Count < 10 && sBuyCharName.Length < 20 && nSellGold > 0 && nSellGold < 100000000
                && string.Compare(sBuyCharName, this.m_sCharName, StringComparison.OrdinalIgnoreCase) != 0)
            {
                // 不能自己寄售给自己
                if (TryCancelShopStallByFunctionNpc())
                {
                    this.SendMsg(this, Grobal2.RM_SELLOFFEND_FAIL, 0, 0, 0, 0, "");
                    this.SendMsg(this, Grobal2.RM_MENU_OK, 0, this.ObjectId, 0, 0, "[错误:] 摆摊被脚本拒绝");
                    GetBackSellOffItems();
                    return;
                }

                DealOffInfo = new TDealOffInfo() { UseItems = new TUserItem[9] };
                if (m_SellOffItemList.Count > 0)
                {
                    for (var i = 0; i < m_SellOffItemList.Count; i++)
                    {
                        UserItem = m_SellOffItemList[i];
                        StdItem = M2Share.UserEngine.GetStdItem(UserItem.wIndex);
                        if (StdItem != null && UserItem != null && UserItem.MakeIndex > 0)
                        {
                            if (!CanMoveStandardItem(UserItem, GoodItem.BindDontTrade | GoodItem.BindUnableToRent, "寄售"))
                            {
                                this.SendMsg(this, Grobal2.RM_SELLOFFEND_FAIL, 0, 0, 0, 0, "");
                                this.SendMsg(this, Grobal2.RM_MENU_OK, 0, this.ObjectId, 0, 0, "[错误:] 该物品禁止寄售");
                                GetBackSellOffItems();
                                return;
                            }

                            DealOffInfo.UseItems[i] = UserItem;
                        }
                    }
                }
                for (var j = 0; j < 9; j++)
                {
                    if (DealOffInfo.UseItems[j] == null)
                    {
                        continue;
                    }
                    StdItem = M2Share.UserEngine.GetStdItem(DealOffInfo.UseItems[j].wIndex);
                    if (StdItem == null && nGameDiamond > 0 && nGameDiamond < 10000 && nCode == short.MaxValue)// 物品是金刚石
                    {
                        if (nGameDiamond > m_nGold) // 金刚石数量大于玩家的数量时则反回失败
                        {
                            this.SendMsg(this, Grobal2.RM_SELLOFFEND_FAIL, 0, 0, 0, 0, "");
                            this.SendMsg(this, Grobal2.RM_MENU_OK, 0, this.ObjectId, 0, 0, "[错误] 你没有那么多金币");
                            GetBackSellOffItems(); // 返回物品
                            return;
                        }
                        diamondDebit = nGameDiamond;
                        DealOffInfo.UseItems[j].MakeIndex = nGameDiamond; // 金刚石数量
                        DealOffInfo.UseItems[j].wIndex = ushort.MaxValue;
                        DealOffInfo.UseItems[j].Dura = ushort.MaxValue;
                        DealOffInfo.UseItems[j].DuraMax = ushort.MaxValue;
                        break;
                    }
                }
                DealOffInfo.sDealCharName = this.m_sCharName; // 寄售人
                DealOffInfo.sBuyCharName = sBuyCharName.Trim(); // 购买人
                DealOffInfo.nSellGold = nSellGold; // 元宝数
                DealOffInfo.nMoneyType = UserShopMoneyTypeGameGold;
                DealOffInfo.dSellDateTime = DateTime.Now; // 操作时间
                DealOffInfo.N = 0; // 标识
                if (TryCancelSellOffListingByFunctionNpc(DealOffInfo))
                {
                    this.SendMsg(this, Grobal2.RM_SELLOFFEND_FAIL, 0, 0, 0, 0, "");
                    this.SendMsg(this, Grobal2.RM_MENU_OK, 0, this.ObjectId, 0, 0, "[错误:] 个人商店上架被脚本拒绝");
                    GetBackSellOffItems();
                    return;
                }

                var listingFeeResult = ResolveSellOffMarketFee(
                    MarketFeeOperation.Listing,
                    DealOffInfo,
                    GetFirstDealOffItem(DealOffInfo) ?? GetFirstSellOffStagingItem(),
                    ToMarketAmount(nSellGold),
                    ToMarketAmount(M2Share.g_Config.nDecUserGameGold),
                    baseCommissionRate: 0d);
                if (listingFeeResult.Decision == ScriptHookResult.Cancel)
                {
                    this.SendMsg(this, Grobal2.RM_SELLOFFEND_FAIL, 0, 0, 0, 0, "");
                    this.SendMsg(this, Grobal2.RM_MENU_OK, 0, this.ObjectId, 0, 0, "[错误:] 寄售手续费被脚本拒绝");
                    GetBackSellOffItems();
                    return;
                }

                MarketPersistenceTransaction persistenceTransaction = MarketAssetTransactionCoordinator.TryBegin(
                    "CreateListing",
                    0,
                    m_sCharName);
                if (persistenceTransaction == null)
                {
                    this.SendMsg(this, Grobal2.RM_SELLOFFEND_FAIL, 0, 0, 0, 0, "");
                    this.SendMsg(this, Grobal2.RM_MENU_OK, 0, this.ObjectId, 0, 0, "[错误:] 持久化队列繁忙，请稍后重试");
                    GetBackSellOffItems();
                    return;
                }

                var marketCommitted = false;
                try
                {
                    M2Share.SellOffMarket.Add(DealOffInfo); // 增加到元宝寄售列表中
                    marketCommitted = true;
                    if (diamondDebit > 0)
                    {
                        m_nGold -= diamondDebit;
                        this.GameGoldChanged();
                    }
                    m_nGameGold -= ToIntAmount(listingFeeResult.ListingFee); // 每次扣多少元宝(元宝寄售)
                    if (m_nGameGold < 0)
                    {
                        m_nGameGold = 0;
                    }
                    bo11 = true;
                    m_boSellOffOK = false;
                    m_SellOffItemList.Clear();
                    bool prepared = MarketAssetTransactionCoordinator.TryPrepare(persistenceTransaction, this);
                    if (prepared)
                    {
                        this.SendMsg(this, Grobal2.RM_SELLOFFEND_OK, 0, 0, 0, 0, "");
                        this.SendMsg(this, Grobal2.RM_MENU_OK, 0, this.ObjectId, 0, 0, "[成功] 系统已经成功接受您的申请");
                    }
                    else
                    {
                        this.SendMsg(this, Grobal2.RM_MENU_OK, 0, this.ObjectId, 0, 0, "[错误] 资产结果正在等待持久化确认");
                    }
                }
                catch
                {
                    if (marketCommitted)
                    {
                        bo11 = true;
                        if (persistenceTransaction.Packet == null)
                        {
                            try
                            {
                                MarketAssetTransactionCoordinator.TryPrepare(persistenceTransaction, this);
                            }
                            catch
                            {
                            }
                        }

                        this.SendMsg(this, Grobal2.RM_MENU_OK, 0, this.ObjectId, 0, 0, "[错误] 资产结果正在等待持久化确认");
                    }
                    else
                    {
                        MarketAssetTransactionCoordinator.Abort(persistenceTransaction);
                    }
                }
            }
            if (!bo11)
            {
                // 失败则返回物品给玩家
                this.SendMsg(this, Grobal2.RM_SELLOFFEND_FAIL, 0, 0, 0, 0, "");
                this.SendMsg(this, Grobal2.RM_MENU_OK, 0, this.ObjectId, 0, 0, "[错误:] 寄售物品失败");
                GetBackSellOffItems();
            }
        }

        /// <summary>
        /// 元宝寄售取消出售
        /// </summary>
        private void SellOffCancel()
        {
            this.SendMsg(this, Grobal2.RM_SELLOFFCANCEL, 0, 0, 0, 0, "");
            GetBackSellOffItems();
        }

        /// <summary>
        /// 取备份元宝寄售列表物品
        /// </summary>
        public void GetBackSellOffItems()
        {
            EnsureSellOffStagingList();
            if (m_SellOffItemList.Count > 0)
            {
                for (var i = m_SellOffItemList.Count - 1; i >= 0; i--)
                {
                    if (AddItemToBag(m_SellOffItemList[i]))
                    {
                        m_SellOffItemList.RemoveAt(i);
                    }
                }
            }
            m_boSellOffOK = false;// 确认元宝寄售标志
        }

        public void ClientAddSellOffItemForValidation(int nItemIdx, string sItemName)
        {
            ClientAddSellOffItem(nItemIdx, sItemName);
        }

        public void ClientSellOffEndForValidation(string buyCharName, int sellGold, int gameDiamond, int code)
        {
            ClientSellOffEnd(buyCharName, sellGold, gameDiamond, code);
        }

        public void ClientCancelSellOffIngForValidation()
        {
            ClientCancelSellOffIng();
        }

        internal void ClientCancelSellOffIngFromScript()
        {
            ClientCancelSellOffIng(false);
        }

        public void ClientBuySellOffItemForValidation(string dealCharName)
        {
            ClientBuySellOffItme(dealCharName);
        }

        public void GetSellOffGoldForValidation()
        {
            GetSellOffGlod();
        }

        public int SellOffStagingItemCountForValidation()
        {
            return EnsureSellOffStagingList().Count;
        }

        public void AddSellOffStagingItemForValidation(TUserItem userItem)
        {
            EnsureSellOffStagingList().Add(userItem);
        }
    }
}
