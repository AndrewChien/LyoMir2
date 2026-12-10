using GameSvr.Scripting;
using SystemModule;

namespace GameSvr
{
    public partial class TPlayObject
    {
        private const int GameShopScriptMoneyTypeGameGold = 0;
        private const int GameShopScriptMoneyTypeGold = 2;
        private const string BeginGiveShopItemLabel = "@BeginGiveShopItem";

        internal void OpenGameShop()
        {
            SendGameShopItems(0);
        }

        private void ClientGetGameShopItems(int sellType)
        {
            SendGameShopItems(sellType);
        }

        private void SendGameShopItems(int sellType)
        {
            m_DefMsg = Grobal2.MakeDefaultMsg(Grobal2.SM_OFFERITEM, ObjectId, sellType, 0, 0);
            SendSocket(m_DefMsg, GameShopService.BuildOfferPayload(sellType));
        }

        private void ClientBuyGameShopItem(string itemName)
        {
            var result = GameShopService.TryBuy(this, itemName);
            if (!result.Success)
            {
                SendDefMessage(Grobal2.SM_BUGITEMFAIL, result.FailureCode, 0, 0, 0, "");
            }
        }

        private void ClientGiftGameShopItem(string payload, int currencyTag)
        {
            var result = GameShopService.TryGift(this, payload, currencyTag);
            SendDefMessage(Grobal2.SM_PRESENDITEMFAIL, result.Success ? 1 : result.FailureCode, 0, currencyTag, 0, "");
        }

        internal void TriggerBuyShopItemFunctionNpc(GameShopActionResult result)
        {
            if (result?.Success != true
                || M2Share.g_FunctionNPC == null
                || m_nScriptBuyShopItemTriggerDepth > 0
                || !M2Share.g_FunctionNPC.HasGotoLabel("@BuyShopItem"))
            {
                return;
            }

            var itemName = result.ShopItem?.ItemName ?? string.Empty;
            if (string.IsNullOrWhiteSpace(itemName))
            {
                itemName = ResolveScriptUserItemName(result.UserItem);
            }

            SetScriptStringVariable(0, itemName);
            SetScriptStringVariable(1, ResolveUserShopMoneyTypeNameForScript(GameShopScriptMoneyTypeGameGold));
            SetScriptMapIntegerVariable(0, Math.Max(0, result.Price));
            SetScriptMapIntegerVariable(1, GameShopScriptMoneyTypeGameGold);
            SetScriptMapIntegerVariable(2, 1);
            SetScriptMapIntegerVariable(3, 1);

            try
            {
                m_nScriptBuyShopItemTriggerDepth++;
                M2Share.g_FunctionNPC.GotoLable(this, "@BuyShopItem", false);
            }
            finally
            {
                m_nScriptBuyShopItemTriggerDepth = Math.Max(0, m_nScriptBuyShopItemTriggerDepth - 1);
            }
        }

        internal bool TriggerBeginGiveShopItemFunctionNpc(TPlayObject sender, TUserItem userItem, int price, bool payGameGold)
        {
            if (M2Share.g_FunctionNPC == null
                || userItem == null
                || m_nScriptGiveShopItemTriggerDepth > 0
                || !M2Share.g_FunctionNPC.HasGotoLabel(BeginGiveShopItemLabel))
            {
                return false;
            }

            try
            {
                m_nScriptGiveShopItemTriggerDepth++;
                return RunUserShopItemFunctionNpc(
                    BeginGiveShopItemLabel,
                    userItem,
                    price,
                    sender?.m_sCharName ?? string.Empty,
                    "系统商铺",
                    allowStopShopItem: true,
                    allowStopBuyUserItem: false,
                    moneyType: payGameGold ? GameShopScriptMoneyTypeGameGold : GameShopScriptMoneyTypeGold);
            }
            finally
            {
                m_nScriptGiveShopItemTriggerDepth = Math.Max(0, m_nScriptGiveShopItemTriggerDepth - 1);
            }
        }

        private void SetScriptStringVariable(int index, string value)
        {
            if (m_sString != null && index >= 0 && index < m_sString.Length)
            {
                m_sString[index] = value ?? string.Empty;
            }
        }

        private void SetScriptMapIntegerVariable(int index, int value)
        {
            if (m_nMval != null && index >= 0 && index < m_nMval.Length)
            {
                m_nMval[index] = value;
            }
        }
    }
}
