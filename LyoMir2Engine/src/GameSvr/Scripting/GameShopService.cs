using System.Globalization;
using System.Text;
using SystemModule;
using SystemModule.Common;

namespace GameSvr.Scripting
{
    public sealed class GameShopItemDefinition
    {
        public byte Class { get; set; }
        public string ItemName { get; set; } = string.Empty;
        public ushort Looks { get; set; }
        public uint Price { get; set; }
        public uint Price1 { get; set; }
        public uint Price2 { get; set; }
        public ushort Shape1 { get; set; }
        public ushort Shape2 { get; set; }
        public bool NoRedDiamond { get; set; }
        public bool AllowGift { get; set; } = true;
        public string Explain { get; set; } = string.Empty;
        public string ItemExtData { get; set; } = string.Empty;

        public TShopItem ToPacket()
        {
            return new TShopItem
            {
                sItemName = ItemName ?? string.Empty,
                btClass = Class,
                wLooks = Looks,
                wPrice = Price,
                wPrice1 = Price1,
                wPrice2 = Price2,
                wShape1 = Shape1,
                wShape2 = Shape2,
                boNoRedDiamond = NoRedDiamond,
                sExplain = Explain ?? string.Empty,
                sItemExtData = ItemExtData ?? string.Empty
            };
        }
    }

    public sealed class GameShopSaleItemDefinition
    {
        public string ItemName { get; set; } = string.Empty;
        public uint Price { get; set; }
        public string Explain { get; set; } = string.Empty;
    }

    public sealed class GameShopLoadResult
    {
        private readonly List<string> _errors = new List<string>();
        private readonly List<string> _warnings = new List<string>();

        public string ShopItemPath { get; set; } = string.Empty;
        public string SaleItemPath { get; set; } = string.Empty;
        public int ShopItemCount { get; set; }
        public int SaleItemCount { get; set; }
        public IReadOnlyList<string> Errors => _errors;
        public IReadOnlyList<string> Warnings => _warnings;
        public bool Success => _errors.Count == 0;

        public void AddError(string message)
        {
            if (!string.IsNullOrWhiteSpace(message))
            {
                _errors.Add(message);
            }
        }

        public void AddWarning(string message)
        {
            if (!string.IsNullOrWhiteSpace(message))
            {
                _warnings.Add(message);
            }
        }

        public string GetSummary()
        {
            var builder = new StringBuilder();
            builder.Append("ShopItemList=").Append(ShopItemCount)
                .Append(", SaleItemList=").Append(SaleItemCount);
            if (_errors.Count > 0)
            {
                builder.Append(", errors=").Append(string.Join(" | ", _errors));
            }
            if (_warnings.Count > 0)
            {
                builder.Append(", warnings=").Append(string.Join(" | ", _warnings));
            }

            return builder.ToString();
        }
    }

    public sealed class GameShopActionResult
    {
        private GameShopActionResult(
            bool success,
            int failureCode,
            int price,
            GameShopItemDefinition shopItem,
            TUserItem userItem,
            string message)
        {
            Success = success;
            FailureCode = failureCode;
            Price = price;
            ShopItem = shopItem;
            UserItem = userItem;
            Message = message ?? string.Empty;
        }

        public bool Success { get; }
        public int FailureCode { get; }
        public int Price { get; }
        public GameShopItemDefinition ShopItem { get; }
        public TUserItem UserItem { get; }
        public string Message { get; }

        public static GameShopActionResult Ok(int price, GameShopItemDefinition shopItem, TUserItem userItem)
        {
            return new GameShopActionResult(true, 1, price, shopItem, userItem, string.Empty);
        }

        public static GameShopActionResult Fail(int failureCode, string message)
        {
            return new GameShopActionResult(false, failureCode, 0, null, null, message);
        }
    }

    public static class GameShopService
    {
        public const int FailInvalidItemName = 0;
        public const int FailStdItemMissing = -1;
        public const int FailCurrencyMissing = -2;
        public const int FailCurrencyNotEnough = -3;
        public const int FailBagOrWeight = -4;
        public const int FailNotInShop = -5;
        public const int FailTooFast = -6;
        public const int FailReceiverMissing = -7;
        public const int FailGiftSelf = -8;
        public const int FailGiftForbidden = -9;

        private const int ActionIntervalMilliseconds = 1000;

        public static GameShopLoadResult LoadFromEnvir(bool requireShopData)
        {
            var result = new GameShopLoadResult
            {
                ShopItemPath = ResolveEnvirFile("ShopItemList.txt"),
                SaleItemPath = ResolveEnvirFile("SaleItemList.txt")
            };

            var shopItems = new List<GameShopItemDefinition>();
            var saleItems = new List<GameShopSaleItemDefinition>();

            LoadShopItemList(result.ShopItemPath, shopItems, result);
            LoadSaleItemList(result.SaleItemPath, saleItems, result);

            if (requireShopData && shopItems.Count == 0)
            {
                result.AddError("ShopItemList.txt 缺失或没有可用商城数据。");
            }

            M2Share.g_GameShopItemList = shopItems;
            M2Share.g_GameShopSaleItemList = saleItems;
            result.ShopItemCount = shopItems.Count;
            result.SaleItemCount = saleItems.Count;
            return result;
        }

        public static string BuildOfferPayload(int requestedClass = -1)
        {
            var items = M2Share.g_GameShopItemList;
            if (items == null || items.Count == 0)
            {
                return string.Empty;
            }

            var builder = new StringBuilder(items.Count * 360);
            for (var i = 0; i < items.Count; i++)
            {
                var item = items[i];
                if (item == null)
                {
                    continue;
                }

                builder.Append(EDcode.EncodeBuffer(item.ToPacket()));
                builder.Append('/');
            }

            return builder.ToString();
        }

        public static GameShopItemDefinition FindShopItem(string itemName)
        {
            if (string.IsNullOrWhiteSpace(itemName) || M2Share.g_GameShopItemList == null)
            {
                return null;
            }

            var normalized = itemName.Trim();
            for (var i = 0; i < M2Share.g_GameShopItemList.Count; i++)
            {
                var item = M2Share.g_GameShopItemList[i];
                if (item != null && string.Equals(item.ItemName, normalized, StringComparison.OrdinalIgnoreCase))
                {
                    return item;
                }
            }

            return null;
        }

        public static GameShopActionResult TryBuy(
            TPlayObject buyer,
            string itemName,
            bool sendClientUpdates = true,
            bool enforceThrottle = true)
        {
            if (buyer == null)
            {
                return GameShopActionResult.Fail(FailInvalidItemName, "购买角色为空。");
            }

            if (enforceThrottle && IsTooFast(buyer))
            {
                return GameShopActionResult.Fail(FailTooFast, "购买操作过快。");
            }

            if (!IsValidItemName(itemName))
            {
                TouchActionTick(buyer);
                return GameShopActionResult.Fail(FailInvalidItemName, "物品名非法。");
            }

            var shopItem = FindShopItem(itemName);
            if (shopItem == null)
            {
                TouchActionTick(buyer);
                return GameShopActionResult.Fail(FailNotInShop, "物品不在商城中。");
            }

            if (!TryCreateUserItem(shopItem.ItemName, out var userItem, out var stdItem))
            {
                TouchActionTick(buyer);
                return GameShopActionResult.Fail(FailStdItemMissing, "标准物品不存在。");
            }

            if (!CanReceiveItem(buyer, stdItem))
            {
                TouchActionTick(buyer);
                return GameShopActionResult.Fail(FailBagOrWeight, "背包或负重不足。");
            }

            var feeResult = ResolveGameShopMarketFee(
                buyer,
                MarketFeeOperation.Purchase,
                shopItem,
                userItem,
                stdItem,
                shopItem.Price);
            if (feeResult.Decision == ScriptHookResult.Cancel)
            {
                TouchActionTick(buyer);
                return GameShopActionResult.Fail(FailNotInShop, "商城购买费用 Hook 拒绝。");
            }

            if (!TryToIntAmount(feeResult.ListingFee, out var price))
            {
                TouchActionTick(buyer);
                return GameShopActionResult.Fail(FailCurrencyNotEnough, "商城价格超过服务端可扣费范围。");
            }

            if (!CanPayGameGold(buyer, price, out var payFailure))
            {
                TouchActionTick(buyer);
                return GameShopActionResult.Fail(payFailure, "元宝不足。");
            }

            buyer.m_nGameGold -= price;
            if (sendClientUpdates)
            {
                buyer.GameGoldChanged();
            }

            if (!buyer.AddItemToBag(userItem))
            {
                buyer.m_nGameGold += price;
                if (sendClientUpdates)
                {
                    buyer.GameGoldChanged();
                }

                TouchActionTick(buyer);
                return GameShopActionResult.Fail(FailBagOrWeight, "背包已满。");
            }

            if (sendClientUpdates)
            {
                buyer.SendAddItem(userItem);
            }

            var success = GameShopActionResult.Ok(price, shopItem, userItem);
            buyer.TriggerBuyShopItemFunctionNpc(success);
            TouchActionTick(buyer);
            return success;
        }

        public static GameShopActionResult TryGift(
            TPlayObject sender,
            string payload,
            int currencyTag,
            bool sendClientUpdates = true,
            bool enforceThrottle = true)
        {
            if (sender == null)
            {
                return GameShopActionResult.Fail(FailReceiverMissing, "赠送角色为空。");
            }

            if (enforceThrottle && IsTooFast(sender))
            {
                return GameShopActionResult.Fail(FailTooFast, "赠送操作过快。");
            }

            if (!TryParseGiftPayload(payload, out var receiverName, out var itemName))
            {
                TouchActionTick(sender);
                return GameShopActionResult.Fail(FailInvalidItemName, "赠送数据非法。");
            }

            if (string.Equals(receiverName, sender.m_sCharName, StringComparison.OrdinalIgnoreCase))
            {
                TouchActionTick(sender);
                return GameShopActionResult.Fail(FailGiftSelf, "不能赠送给自己。");
            }

            var receiver = M2Share.UserEngine?.GetPlayObject(receiverName);
            if (receiver == null || receiver.m_boOffLineFlag || receiver.m_boGhost)
            {
                TouchActionTick(sender);
                return GameShopActionResult.Fail(FailReceiverMissing, "接收方不在线。");
            }

            if (!IsValidItemName(itemName))
            {
                TouchActionTick(sender);
                return GameShopActionResult.Fail(FailInvalidItemName, "物品名非法。");
            }

            var shopItem = FindShopItem(itemName);
            if (shopItem == null)
            {
                TouchActionTick(sender);
                return GameShopActionResult.Fail(FailNotInShop, "物品不在商城中。");
            }

            if (!shopItem.AllowGift)
            {
                TouchActionTick(sender);
                return GameShopActionResult.Fail(FailGiftForbidden, "物品禁止赠送。");
            }

            if (!TryCreateUserItem(shopItem.ItemName, out var userItem, out var stdItem))
            {
                TouchActionTick(sender);
                return GameShopActionResult.Fail(FailStdItemMissing, "标准物品不存在。");
            }

            if (!CanReceiveItem(receiver, stdItem))
            {
                TouchActionTick(sender);
                return GameShopActionResult.Fail(FailBagOrWeight, "接收方背包或负重不足。");
            }

            var feeResult = ResolveGameShopMarketFee(
                sender,
                MarketFeeOperation.Gift,
                shopItem,
                userItem,
                stdItem,
                shopItem.Price);
            if (feeResult.Decision == ScriptHookResult.Cancel)
            {
                TouchActionTick(sender);
                return GameShopActionResult.Fail(FailNotInShop, "商城赠送费用 Hook 拒绝。");
            }

            if (!TryToIntAmount(feeResult.ListingFee, out var price))
            {
                TouchActionTick(sender);
                return GameShopActionResult.Fail(FailCurrencyNotEnough, "商城价格超过服务端可扣费范围。");
            }

            var payGameGold = currencyTag == 0;
            if (receiver.TriggerBeginGiveShopItemFunctionNpc(sender, userItem, price, payGameGold))
            {
                TouchActionTick(sender);
                return GameShopActionResult.Fail(FailGiftForbidden, "商城赠送已被脚本拒绝。");
            }

            if (payGameGold)
            {
                if (!CanPayGameGold(sender, price, out var payFailure))
                {
                    TouchActionTick(sender);
                    return GameShopActionResult.Fail(payFailure, "元宝不足。");
                }

                sender.m_nGameGold -= price;
                if (sendClientUpdates)
                {
                    sender.GameGoldChanged();
                }
            }
            else
            {
                if (!CanPayGold(sender, price, out var payFailure))
                {
                    TouchActionTick(sender);
                    return GameShopActionResult.Fail(payFailure, "金币不足。");
                }

                sender.m_nGold -= price;
                if (sendClientUpdates)
                {
                    sender.GoldChanged();
                }
            }

            if (!receiver.AddItemToBag(userItem))
            {
                if (payGameGold)
                {
                    sender.m_nGameGold += price;
                    if (sendClientUpdates)
                    {
                        sender.GameGoldChanged();
                    }
                }
                else
                {
                    sender.m_nGold += price;
                    if (sendClientUpdates)
                    {
                        sender.GoldChanged();
                    }
                }

                TouchActionTick(sender);
                return GameShopActionResult.Fail(FailBagOrWeight, "接收方背包已满。");
            }

            if (sendClientUpdates)
            {
                receiver.SendAddItem(userItem);
            }

            TouchActionTick(sender);
            return GameShopActionResult.Ok(price, shopItem, userItem);
        }

        private static void LoadShopItemList(string fileName, IList<GameShopItemDefinition> target, GameShopLoadResult result)
        {
            if (!File.Exists(fileName))
            {
                result.AddError("ShopItemList.txt 不存在: " + fileName);
                return;
            }

            foreach (var line in ReadDataLines(fileName))
            {
                if (line.IsCommentOrBlank)
                {
                    continue;
                }

                var parts = SplitFields(line.Text);
                if (parts.Length < 6)
                {
                    result.AddError("ShopItemList.txt 第 " + line.LineNumber.ToString(CultureInfo.InvariantCulture) + " 行字段不足。");
                    continue;
                }

                if (!TryParseByte(parts[0], out var itemClass)
                    || !TryParseUShort(parts[2], out var looks)
                    || !TryParseUInt(parts[3], out var price)
                    || !TryParseUShort(parts[4], out var shape1)
                    || !TryParseUShort(parts[5], out var shape2))
                {
                    result.AddError("ShopItemList.txt 第 " + line.LineNumber.ToString(CultureInfo.InvariantCulture) + " 行数值字段非法。");
                    continue;
                }

                var itemName = parts[1].Trim();
                if (!IsValidItemName(itemName))
                {
                    result.AddError("ShopItemList.txt 第 " + line.LineNumber.ToString(CultureInfo.InvariantCulture) + " 行物品名非法。");
                    continue;
                }

                target.Add(new GameShopItemDefinition
                {
                    Class = itemClass,
                    ItemName = itemName,
                    Looks = looks,
                    Price = price,
                    Shape1 = shape1,
                    Shape2 = shape2,
                    Explain = parts.Length >= 7 ? JoinTail(parts, 6) : string.Empty
                });
            }
        }

        private static void LoadSaleItemList(string fileName, IList<GameShopSaleItemDefinition> target, GameShopLoadResult result)
        {
            if (!File.Exists(fileName))
            {
                result.AddWarning("SaleItemList.txt 不存在: " + fileName);
                return;
            }

            foreach (var line in ReadDataLines(fileName))
            {
                if (line.IsCommentOrBlank)
                {
                    continue;
                }

                var parts = SplitFields(line.Text);
                if (parts.Length < 2)
                {
                    result.AddWarning("SaleItemList.txt 第 " + line.LineNumber.ToString(CultureInfo.InvariantCulture) + " 行字段不足，已跳过。");
                    continue;
                }

                if (!TryParseUInt(parts[1], out var price))
                {
                    result.AddWarning("SaleItemList.txt 第 " + line.LineNumber.ToString(CultureInfo.InvariantCulture) + " 行价格非法，已跳过。");
                    continue;
                }

                var itemName = parts[0].Trim();
                if (!IsValidItemName(itemName))
                {
                    result.AddWarning("SaleItemList.txt 第 " + line.LineNumber.ToString(CultureInfo.InvariantCulture) + " 行物品名非法，已跳过。");
                    continue;
                }

                target.Add(new GameShopSaleItemDefinition
                {
                    ItemName = itemName,
                    Price = price,
                    Explain = parts.Length >= 3 ? JoinTail(parts, 2) : string.Empty
                });
            }
        }

        private static IEnumerable<ShopConfigLine> ReadDataLines(string fileName)
        {
            var encoding = ConfigTextEncoding.DetectFile(fileName);
            using var reader = ConfigTextEncoding.OpenReader(fileName, encoding);
            var lineNumber = 0;
            while (!reader.EndOfStream)
            {
                lineNumber++;
                var text = reader.ReadLine() ?? string.Empty;
                var trimmed = text.TrimStart();
                yield return new ShopConfigLine(
                    lineNumber,
                    text,
                    string.IsNullOrWhiteSpace(text)
                    || trimmed.StartsWith(";", StringComparison.Ordinal)
                    || trimmed.StartsWith("#", StringComparison.Ordinal)
                    || trimmed.StartsWith("//", StringComparison.Ordinal));
            }
        }

        private static string[] SplitFields(string line)
        {
            var parts = line.Split('\t');
            if (parts.Length <= 1)
            {
                parts = line.Split((char[])null, StringSplitOptions.RemoveEmptyEntries);
            }

            return parts;
        }

        private static string JoinTail(string[] parts, int startIndex)
        {
            if (parts == null || parts.Length <= startIndex)
            {
                return string.Empty;
            }

            return string.Join("\t", parts, startIndex, parts.Length - startIndex).Trim();
        }

        private static bool TryCreateUserItem(string itemName, out TUserItem userItem, out GoodItem stdItem)
        {
            userItem = null;
            stdItem = null;
            if (M2Share.UserEngine?.CopyToUserItemFromName(itemName, ref userItem) != true || userItem == null)
            {
                return false;
            }

            stdItem = M2Share.UserEngine.GetStdItem(userItem.wIndex);
            return stdItem != null;
        }

        private static bool CanReceiveItem(TPlayObject player, GoodItem stdItem)
        {
            return player != null
                && stdItem != null
                && player.IsEnoughBag()
                && player.IsAddWeightAvailable(stdItem.Weight);
        }

        private static MarketFeeResult ResolveGameShopMarketFee(
            TPlayObject player,
            MarketFeeOperation operation,
            GameShopItemDefinition shopItem,
            TUserItem userItem,
            GoodItem stdItem,
            uint price)
        {
            var request = new MarketFeeRequest(
                player,
                null,
                operation,
                MarketPanelType.GameShop,
                MarketItemType.GameShop,
                null,
                userItem,
                stdItem,
                price,
                price,
                price,
                0d,
                0d);

            var decision = M2Share.CSharpScriptManager?.TryHandleMarketFeeBefore(request) ?? ScriptHookResult.Continue;
            if (decision != ScriptHookResult.Continue)
            {
                request.Decision = decision;
            }

            if (request.Decision == ScriptHookResult.Cancel)
            {
                request.ListingFee = 0;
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

        private static bool CanPayGameGold(TPlayObject player, int price, out int failureCode)
        {
            failureCode = 0;
            if (price <= 0)
            {
                return true;
            }

            if (player.m_nGameGold <= 0)
            {
                failureCode = FailCurrencyMissing;
                return false;
            }

            if (player.m_nGameGold < price)
            {
                failureCode = FailCurrencyNotEnough;
                return false;
            }

            return true;
        }

        private static bool CanPayGold(TPlayObject player, int price, out int failureCode)
        {
            failureCode = 0;
            if (price <= 0)
            {
                return true;
            }

            if (player.m_nGold <= 0)
            {
                failureCode = FailCurrencyMissing;
                return false;
            }

            if (player.m_nGold < price)
            {
                failureCode = FailCurrencyNotEnough;
                return false;
            }

            return true;
        }

        private static bool TryToIntAmount(uint value, out int amount)
        {
            if (value > int.MaxValue)
            {
                amount = 0;
                return false;
            }

            amount = (int)value;
            return true;
        }

        private static bool TryParseGiftPayload(string payload, out string receiverName, out string itemName)
        {
            receiverName = string.Empty;
            itemName = string.Empty;
            if (string.IsNullOrWhiteSpace(payload))
            {
                return false;
            }

            var index = payload.IndexOf('/');
            if (index <= 0 || index >= payload.Length - 1)
            {
                return false;
            }

            receiverName = payload.Substring(0, index).Trim();
            itemName = payload.Substring(index + 1).Trim();
            return !string.IsNullOrWhiteSpace(receiverName) && IsValidItemName(itemName);
        }

        private static bool IsValidItemName(string itemName)
        {
            if (string.IsNullOrWhiteSpace(itemName))
            {
                return false;
            }

            for (var i = 0; i < itemName.Length; i++)
            {
                if (char.IsControl(itemName[i]) || itemName[i] == '/')
                {
                    return false;
                }
            }

            return true;
        }

        private static bool IsTooFast(TPlayObject player)
        {
            return player != null
                && player.m_dwGameShopActionTick != 0
                && HUtil32.GetTickCount() - player.m_dwGameShopActionTick < ActionIntervalMilliseconds;
        }

        private static void TouchActionTick(TPlayObject player)
        {
            if (player != null)
            {
                player.m_dwGameShopActionTick = HUtil32.GetTickCount();
            }
        }

        private static bool TryParseByte(string value, out byte result)
        {
            return byte.TryParse(value?.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out result);
        }

        private static bool TryParseUShort(string value, out ushort result)
        {
            return ushort.TryParse(value?.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out result);
        }

        private static bool TryParseUInt(string value, out uint result)
        {
            return uint.TryParse(value?.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out result);
        }

        private static string ResolveEnvirFile(string fileName)
        {
            var basePath = string.IsNullOrWhiteSpace(M2Share.sConfigPath)
                ? AppContext.BaseDirectory
                : M2Share.sConfigPath;
            var envirDir = M2Share.g_Config?.sEnvirDir ?? ".\\Envir\\";
            return Path.GetFullPath(Path.Combine(basePath, envirDir, fileName));
        }

        private readonly struct ShopConfigLine
        {
            public ShopConfigLine(int lineNumber, string text, bool isCommentOrBlank)
            {
                LineNumber = lineNumber;
                Text = text;
                IsCommentOrBlank = isCommentOrBlank;
            }

            public int LineNumber { get; }
            public string Text { get; }
            public bool IsCommentOrBlank { get; }
        }
    }
}
