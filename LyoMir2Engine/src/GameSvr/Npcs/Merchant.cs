using SystemModule;

using GameSvr.Scripting;

namespace GameSvr
{
    /// <summary>
    /// 交易NPC类
    /// 普通商人 如：药店和杂货店都在此实现
    /// </summary>
    public class Merchant : NormNpc
    {
        public string m_sScript = string.Empty;
        /// <summary>
        /// 物品价格倍率 默认为 100%
        /// </summary>
        public int m_nPriceRate = 0;
        public bool m_boCastle = false;
        public int dwRefillGoodsTick = 0;
        public int dwClearExpreUpgradeTick = 0;
        /// <summary>
        /// NPC买卖物品类型列表，脚本中前面的 +1 +30 之类的
        /// </summary>
        public IList<int> m_ItemTypeList = null;
        public IList<TGoods> m_RefillGoodsList = null;
        /// <summary>
        /// 商品列表
        /// </summary>
        private readonly IList<IList<TUserItem>> m_GoodsList = null;
        private readonly IList<string> m_CraftRecipeOutputItemNames = null;
        public IList<int> m_UsedItemTypeList = null;
        public IList<int> m_CSharpShopQuestIndexList = null;
        /// <summary>
        /// 物品价格列表
        /// </summary>
        private readonly IList<TItemPrice> m_ItemPriceList = null;
        /// <summary>
        /// 物品升级列表
        /// </summary>
        private readonly IList<TUpgradeInfo> m_UpgradeWeaponList = null;
        public bool m_boCanMove = false;
        public int m_dwMoveTime = 0;
        public int m_dwMoveTick = 0;
        /// <summary>
        /// 是否购买物品
        /// </summary>
        public bool m_boBuy = false;
        /// <summary>
        /// 是否交易物品
        /// </summary>
        public bool m_boSell = false;
        public bool m_boMakeDrug = false;
        public bool m_boPrices = false;
        public bool m_boStorage = false;
        public bool m_boGetback = false;
        public bool m_boUpgradenow = false;
        public bool m_boGetBackupgnow = false;
        public bool m_boRepair = false;
        public bool m_boS_repair = false;
        public bool m_boSendmsg = false;
        public bool m_boGetMarry = false;
        public bool m_boGetMaster = false;
        public bool m_boUseItemName = false;
        public bool m_boOffLineMsg = false;
        public bool m_boYBDeal = false;
        public bool m_boUseExactScriptName = false;

        public IList<IList<TUserItem>> GoodsList => m_GoodsList;
        public IList<TItemPrice> ItemPriceList => m_ItemPriceList;
        public IList<TUpgradeInfo> UpgradeWeaponList => m_UpgradeWeaponList;

        private string GetMerchantScriptKey()
        {
            return m_boUseExactScriptName ? m_sScript : m_sScript + '-' + m_sMapName;
        }

        internal string GetMerchantScriptKeyForReload()
        {
            return GetMerchantScriptKey();
        }

        private void AddItemPrice(int nIndex, int nPrice)
        {
            TItemPrice ItemPrice;
            ItemPrice = new TItemPrice
            {
                wIndex = (short)nIndex,
                nPrice = nPrice
            };
            m_ItemPriceList.Add(ItemPrice);
            M2Share.LocalDB.SaveGoodPriceRecord(this, GetMerchantScriptKey());
        }

        private void CheckItemPrice(int nIndex)
        {
            TItemPrice ItemPrice;
            double n10;
            GoodItem StdItem;
            for (var i = 0; i < m_ItemPriceList.Count; i++)
            {
                ItemPrice = m_ItemPriceList[i];
                if (ItemPrice.wIndex == nIndex)
                {
                    n10 = ItemPrice.nPrice;
                    if (Math.Round(n10 * 1.1) > n10)
                    {
                        n10 = HUtil32.Round(n10 * 1.1);
                    }
                    else
                    {
                        n10++;
                    }
                    return;
                }
            }
            StdItem = M2Share.UserEngine.GetStdItem(nIndex);
            if (StdItem != null)
            {
                AddItemPrice(nIndex, HUtil32.Round(StdItem.Price * 1.1));
            }
        }

        private IList<TUserItem> GetRefillList(int nIndex)
        {
            IList<TUserItem> result = null;
            IList<TUserItem> List;
            if (nIndex <= 0)
            {
                return result;
            }
            for (var i = 0; i < m_GoodsList.Count; i++)
            {
                List = m_GoodsList[i];
                if (List.Count > 0)
                {
                    if (List[0].wIndex == nIndex)
                    {
                        result = List;
                        break;
                    }
                }
            }
            return result;
        }

        private void RefillGoods_RefillItems(ref IList<TUserItem> List, string sItemName, int nInt)
        {
            TUserItem UserItem;
            if (List == null)
            {
                List = new List<TUserItem>();
                m_GoodsList.Add(List);
            }
            for (var i = 0; i < nInt; i++)
            {
                UserItem = new TUserItem();
                if (M2Share.UserEngine.CopyToUserItemFromName(sItemName, ref UserItem))
                {
                    List.Insert(0, UserItem);
                }
                else
                {
                    Dispose(UserItem);
                }
            }
        }

        private void RefillGoods_DelReFillItem(ref IList<TUserItem> List, int nInt)
        {
            for (var i = List.Count - 1; i >= 0; i--)
            {
                if (nInt <= 0)
                {
                    break;
                }
                Dispose(List[i]);
                List.RemoveAt(i);
                nInt -= 1;
            }
        }

        private void RefillGoods()
        {
            TGoods Goods;
            int nIndex;
            int nRefillCount;
            IList<TUserItem> RefillList;
            IList<TUserItem> RefillList20;
            bool bo21;
            const string sExceptionMsg = "[Exception] TMerchant::RefillGoods {0}/{1}:{2} [{3}] Code:{4}";
            try
            {
                for (var i = 0; i < m_RefillGoodsList.Count; i++)
                {
                    Goods = m_RefillGoodsList[i];
                    if ((HUtil32.GetTickCount() - Goods.dwRefillTick) > (Goods.dwRefillTime * 60 * 1000))
                    {
                        Goods.dwRefillTick = HUtil32.GetTickCount();
                        nIndex = M2Share.UserEngine.GetStdItemIdx(Goods.sItemName);
                        if (nIndex >= 0)
                        {
                            RefillList = GetRefillList(nIndex);
                            nRefillCount = 0;
                            if (RefillList != null)
                            {
                                nRefillCount = RefillList.Count;
                            }
                            if (Goods.nCount > nRefillCount)
                            {
                                CheckItemPrice(nIndex);
                                RefillGoods_RefillItems(ref RefillList, Goods.sItemName, Goods.nCount - nRefillCount);
                                M2Share.LocalDB.SaveGoodRecord(this, GetMerchantScriptKey());
                                M2Share.LocalDB.SaveGoodPriceRecord(this, GetMerchantScriptKey());
                            }
                            if (Goods.nCount < nRefillCount)
                            {
                                RefillGoods_DelReFillItem(ref RefillList, nRefillCount - Goods.nCount);
                                M2Share.LocalDB.SaveGoodRecord(this, GetMerchantScriptKey());
                                M2Share.LocalDB.SaveGoodPriceRecord(this, GetMerchantScriptKey());
                            }
                        }
                    }
                }
                for (var i = 0; i < m_GoodsList.Count; i++)
                {
                    RefillList20 = m_GoodsList[i];
                    if (RefillList20.Count > 1000)
                    {
                        bo21 = false;
                        for (var j = 0; j < m_RefillGoodsList.Count; j++)
                        {
                            Goods = m_RefillGoodsList[j];
                            nIndex = M2Share.UserEngine.GetStdItemIdx(Goods.sItemName);
                            if (RefillList20[0].wIndex == nIndex)
                            {
                                bo21 = true;
                                break;
                            }
                        }
                        if (!bo21)
                        {
                            RefillGoods_DelReFillItem(ref RefillList20, RefillList20.Count - 1000);
                        }
                        else
                        {
                            RefillGoods_DelReFillItem(ref RefillList20, RefillList20.Count - 5000);
                        }
                    }
                }
            }
            catch (Exception e)
            {
                M2Share.MainOutMessage(format(sExceptionMsg, m_sCharName, m_nCurrX, m_nCurrY, e.Message, M2Share.nCHECK));
            }
        }

        private bool CheckItemType(int nStdMode)
        {
            var result = false;
            for (var i = 0; i < m_ItemTypeList.Count; i++)
            {
                if (m_ItemTypeList[i] == nStdMode)
                {
                    result = true;
                    break;
                }
            }
            return result;
        }

        private double GetItemPrice(int nIndex)
        {
            double result = -1;
            TItemPrice ItemPrice;
            GoodItem StdItem;
            for (var i = 0; i < m_ItemPriceList.Count; i++)
            {
                ItemPrice = m_ItemPriceList[i];
                if (ItemPrice.wIndex == nIndex)
                {
                    result = ItemPrice.nPrice;
                    break;
                }
            }
            if (result < 0)
            {
                StdItem = M2Share.UserEngine.GetStdItem(nIndex);
                if (StdItem != null)
                {
                    if (CheckItemType(StdItem.StdMode))
                    {
                        result = StdItem.Price;
                    }
                }
            }
            return result;
        }

        private void SaveUpgradingList()
        {
            try
            {
                M2Share.LocalDB.SaveUpgradeWeaponRecord(GetMerchantScriptKey(), m_UpgradeWeaponList);
            }
            catch
            {
                M2Share.MainOutMessage("Failure in saving upgradinglist - " + m_sCharName);
            }
        }

        private void UpgradeWaponAddValue(TPlayObject User, IList<TUserItem> ItemList, ref byte btDc, ref byte btSc, ref byte btMc, ref byte btDura)
        {
            TUserItem UserItem;
            GoodItem StdItem;
            TStdItem StdItem80 = null;
            IList<TDeleteItem> DelItemList = null;
            int nDc;
            int nSc;
            int nMc;
            var nDcMin = 0;
            var nDcMax = 0;
            var nScMin = 0;
            var nScMax = 0;
            var nMcMin = 0;
            var nMcMax = 0;
            var nDura = 0;
            var nItemCount = 0;
            IList<double> DuraList = new List<double>();
            for (var i = ItemList.Count - 1; i >= 0; i--)
            {
                UserItem = ItemList[i];
                if (M2Share.UserEngine.GetStdItemName(UserItem.wIndex) == M2Share.g_Config.sBlackStone)
                {
                    DuraList.Add(Math.Round(UserItem.Dura / 1.0e3));
                    if (DelItemList == null)
                    {
                        DelItemList = new List<TDeleteItem>();
                    }
                    DelItemList.Add(new TDeleteItem()
                    {
                        MakeIndex = UserItem.MakeIndex,
                        sItemName = M2Share.g_Config.sBlackStone
                    });
                    DisPose(UserItem);
                    ItemList.RemoveAt(i);
                }
                else
                {
                    if (M2Share.IsAccessory(UserItem.wIndex))
                    {
                        StdItem = M2Share.UserEngine.GetStdItem(UserItem.wIndex);
                        if (StdItem != null)
                        {
                            StdItem.GetStandardItem(ref StdItem80);
                            StdItem.GetItemAddValue(UserItem, ref StdItem80);
                            nDc = 0;
                            nSc = 0;
                            nMc = 0;
                            switch (StdItem80.StdMode)
                            {
                                case 19:
                                case 20:
                                case 21:
                                    nDc = HUtil32.HiWord(StdItem80.DC) + HUtil32.LoWord(StdItem80.DC);
                                    nSc = HUtil32.HiWord(StdItem80.SC) + HUtil32.LoWord(StdItem80.SC);
                                    nMc = HUtil32.HiWord(StdItem80.MC) + HUtil32.LoWord(StdItem80.MC);
                                    break;
                                case 22:
                                case 23:
                                    nDc = HUtil32.HiWord(StdItem80.DC) + HUtil32.LoWord(StdItem80.DC);
                                    nSc = HUtil32.HiWord(StdItem80.SC) + HUtil32.LoWord(StdItem80.SC);
                                    nMc = HUtil32.HiWord(StdItem80.MC) + HUtil32.LoWord(StdItem80.MC);
                                    break;
                                case 24:
                                case 26:
                                    nDc = HUtil32.HiWord(StdItem80.DC) + HUtil32.LoWord(StdItem80.DC) + 1;
                                    nSc = HUtil32.HiWord(StdItem80.SC) + HUtil32.LoWord(StdItem80.SC) + 1;
                                    nMc = HUtil32.HiWord(StdItem80.MC) + HUtil32.LoWord(StdItem80.MC) + 1;
                                    break;
                            }
                            if (nDcMin < nDc)
                            {
                                nDcMax = nDcMin;
                                nDcMin = nDc;
                            }
                            else
                            {
                                if (nDcMax < nDc)
                                {
                                    nDcMax = nDc;
                                }
                            }
                            if (nScMin < nSc)
                            {
                                nScMax = nScMin;
                                nScMin = nSc;
                            }
                            else
                            {
                                if (nScMax < nSc)
                                {
                                    nScMax = nSc;
                                }
                            }
                            if (nMcMin < nMc)
                            {
                                nMcMax = nMcMin;
                                nMcMin = nMc;
                            }
                            else
                            {
                                if (nMcMax < nMc)
                                {
                                    nMcMax = nMc;
                                }
                            }
                            if (DelItemList == null)
                            {
                                DelItemList = new List<TDeleteItem>();
                            }
                            DelItemList.Add(new TDeleteItem()
                            {
                                sItemName = StdItem.Name,
                                MakeIndex = UserItem.MakeIndex
                            });
                            if (StdItem.NeedIdentify == 1)
                            {
                                M2Share.AddGameDataLog("26" + "\t" + User.m_sMapName + "\t" + User.m_nCurrX + "\t" + User.m_nCurrY + "\t" + User.m_sCharName + "\t" + StdItem.Name + "\t" + UserItem.MakeIndex + "\t" + '1' + "\t" + '0');
                            }
                            DisPose(UserItem);
                            ItemList.RemoveAt(i);
                        }
                    }
                }
            }
            for (var i = 0; i < DuraList.Count; i++)
            {
                for (var j = DuraList.Count - 1; j > i; j--)
                {
                    if (DuraList[j] > DuraList[j - 1])
                    {
                        DuraList.Reverse();
                    }
                }
            }
            for (var i = 0; i < DuraList.Count; i++)
            {
                nDura = nDura + (int)DuraList[i];
                nItemCount++;
                if (nItemCount >= 5)
                {
                    break;
                }
            }
            btDura = (byte)HUtil32.Round(HUtil32._MIN(5, nItemCount) + HUtil32._MIN(5, nItemCount) * (nDura / nItemCount / 5.0));
            btDc = (byte)(nDcMin / 5 + nDcMax / 3);
            btSc = (byte)(nScMin / 5 + nScMax / 3);
            btMc = (byte)(nMcMin / 5 + nMcMax / 3);
            if (DelItemList != null)
            {
                var objectId = HUtil32.Sequence();
                M2Share.ObjectManager.AddOhter(objectId, DelItemList);
                User.SendMsg(this, Grobal2.RM_SENDDELITEMLIST, 0, objectId, 0, 0, "");
            }
            if (DuraList != null)
            {
                DuraList = null;
            }
        }

        private void UpgradeWapon(TPlayObject User)
        {
            var bo0D = false;
            TUpgradeInfo upgradeInfo;
            for (var i = 0; i < m_UpgradeWeaponList.Count; i++)
            {
                upgradeInfo = m_UpgradeWeaponList[i];
                if (upgradeInfo.sUserName == User.m_sCharName)
                {
                    GotoLable(User, M2Share.sUPGRADEING, false);
                    return;
                }
            }
            if (User.m_UseItems[Grobal2.U_WEAPON] != null && User.m_UseItems[Grobal2.U_WEAPON].wIndex != 0 && User.m_nGold >= M2Share.g_Config.nUpgradeWeaponPrice
                && User.CheckItems(M2Share.g_Config.sBlackStone) != null)
            {
                if (!User.CanMoveStandardItem(User.m_UseItems[Grobal2.U_WEAPON], GoodItem.BindDontUpgrade, "升级"))
                {
                    GotoLable(User, M2Share.sUPGRADEFAIL, false);
                    return;
                }
                User.DecGold(M2Share.g_Config.nUpgradeWeaponPrice);
                if (m_boCastle || M2Share.g_Config.boGetAllNpcTax)
                {
                    if (m_Castle != null)
                    {
                        m_Castle.IncRateGold(M2Share.g_Config.nUpgradeWeaponPrice);
                    }
                    else if (M2Share.g_Config.boGetAllNpcTax)
                    {
                        M2Share.CastleManager.IncRateGold(M2Share.g_Config.nUpgradeWeaponPrice);
                    }
                }
                User.GoldChanged();
                var userItem = new TUserItem(User.m_UseItems[Grobal2.U_WEAPON]);
                upgradeInfo = new TUpgradeInfo
                {
                    sUserName = User.m_sCharName,
                    UserItem = userItem
                };
                var StdItem = M2Share.UserEngine.GetStdItem(User.m_UseItems[Grobal2.U_WEAPON].wIndex);
                if (StdItem.NeedIdentify == 1)
                {
                    M2Share.AddGameDataLog("25" + "\t" + User.m_sMapName + "\t" + User.m_nCurrX + "\t" + User.m_nCurrY + "\t" + User.m_sCharName + "\t" + StdItem.Name + "\t" + User.m_UseItems[Grobal2.U_WEAPON].MakeIndex + "\t" + '1' + "\t" + '0');
                }
                User.SendDelItems(User.m_UseItems[Grobal2.U_WEAPON]);
                User.m_UseItems[Grobal2.U_WEAPON].wIndex = 0;
                User.RecalcAbilitys();
                User.FeatureChanged();
                User.SendMsg(User, Grobal2.RM_ABILITY, 0, 0, 0, 0, "");
                UpgradeWaponAddValue(User, User.m_ItemList, ref upgradeInfo.btDc, ref upgradeInfo.btSc, ref upgradeInfo.btMc, ref upgradeInfo.btDura);
                upgradeInfo.dtTime = DateTime.Now;
                upgradeInfo.dwGetBackTick = HUtil32.GetTickCount();
                m_UpgradeWeaponList.Add(upgradeInfo);
                SaveUpgradingList();
                bo0D = true;
                userItem = null;
            }
            if (bo0D)
            {
                GotoLable(User, M2Share.sUPGRADEOK, false);
            }
            else
            {
                GotoLable(User, M2Share.sUPGRADEFAIL, false);
            }
        }

        /// <summary>
        /// 取回升级武器
        /// </summary>
        /// <param name="User"></param>
        private void GetBackupgWeapon(TPlayObject User)
        {
            TUpgradeInfo UpgradeInfo = null;
            int n18 = 0;
            if (!User.IsEnoughBag())
            {
                GotoLable(User, M2Share.sGETBACKUPGFULL, false);
                return;
            }
            for (var i = 0; i < m_UpgradeWeaponList.Count; i++)
            {
                if (m_UpgradeWeaponList[i].sUserName == User.m_sCharName)
                {
                    n18 = 1;
                    if (((HUtil32.GetTickCount() - m_UpgradeWeaponList[i].dwGetBackTick) > M2Share.g_Config.dwUPgradeWeaponGetBackTime) || User.m_btPermission >= 4)
                    {
                        UpgradeInfo = m_UpgradeWeaponList[i];
                        m_UpgradeWeaponList.RemoveAt(i);
                        SaveUpgradingList();
                        n18 = 2;
                        break;
                    }
                }
            }
            if (UpgradeInfo != null)
            {
                if (HUtil32.RangeInDefined(UpgradeInfo.btDura, 0, 8))
                {
                    if (UpgradeInfo.UserItem.DuraMax > 3000)
                    {
                        UpgradeInfo.UserItem.DuraMax -= 3000;
                    }
                    else
                    {
                        UpgradeInfo.UserItem.DuraMax = (ushort)(UpgradeInfo.UserItem.DuraMax >> 1);
                    }
                    if (UpgradeInfo.UserItem.Dura > UpgradeInfo.UserItem.DuraMax)
                    {
                        UpgradeInfo.UserItem.Dura = UpgradeInfo.UserItem.DuraMax;
                    }
                }
                else if (HUtil32.RangeInDefined(UpgradeInfo.btDura, 9, 15))
                {
                    if (M2Share.RandomNumber.Random(UpgradeInfo.btDura) < 6)
                    {
                        if (UpgradeInfo.UserItem.DuraMax > 1000)
                        {
                            UpgradeInfo.UserItem.DuraMax -= 1000;
                        }
                        if (UpgradeInfo.UserItem.Dura > UpgradeInfo.UserItem.DuraMax)
                        {
                            UpgradeInfo.UserItem.Dura = UpgradeInfo.UserItem.DuraMax;
                        }
                    }
                }
                else if (HUtil32.RangeInDefined(UpgradeInfo.btDura, 18, 255))
                {
                    var r = M2Share.RandomNumber.Random(UpgradeInfo.btDura - 18);
                    if (HUtil32.RangeInDefined(r, 1, 4))
                    {
                        UpgradeInfo.UserItem.DuraMax += 1000;
                    }
                    else if (HUtil32.RangeInDefined(r, 5, 7))
                    {
                        UpgradeInfo.UserItem.DuraMax += 2000;
                    }
                    else if (HUtil32.RangeInDefined(r, 8, 255))
                    {
                        UpgradeInfo.UserItem.DuraMax += 4000;
                    }
                }
                int n1C;
                if (UpgradeInfo.btDc == UpgradeInfo.btMc && UpgradeInfo.btMc == UpgradeInfo.btSc)
                {
                    n1C = M2Share.RandomNumber.Random(3);
                }
                else
                {
                    n1C = -1;
                }
                int n90;
                int n10;
                if (UpgradeInfo.btDc >= UpgradeInfo.btMc && (UpgradeInfo.btDc >= UpgradeInfo.btSc) || (n1C == 0))
                {
                    n90 = HUtil32._MIN(11, UpgradeInfo.btDc);
                    n10 = HUtil32._MIN(85, (n90 << 3 - n90) + 10 + UpgradeInfo.UserItem.btValue[3] - UpgradeInfo.UserItem.btValue[4] + User.m_nBodyLuckLevel);
                    if (M2Share.RandomNumber.Random(M2Share.g_Config.nUpgradeWeaponDCRate) < n10)
                    {
                        UpgradeInfo.UserItem.btValue[10] = 10;
                        if (n10 > 63 && M2Share.RandomNumber.Random(M2Share.g_Config.nUpgradeWeaponDCTwoPointRate) == 0)
                        {
                            UpgradeInfo.UserItem.btValue[10] = 11;
                        }
                        if (n10 > 79 && M2Share.RandomNumber.Random(M2Share.g_Config.nUpgradeWeaponDCThreePointRate) == 0)
                        {
                            UpgradeInfo.UserItem.btValue[10] = 12;
                        }
                    }
                    else
                    {
                        UpgradeInfo.UserItem.btValue[10] = 1;
                    }
                }
                if (UpgradeInfo.btMc >= UpgradeInfo.btDc && UpgradeInfo.btMc >= UpgradeInfo.btSc || n1C == 1)
                {
                    n90 = HUtil32._MIN(11, UpgradeInfo.btMc);
                    n10 = HUtil32._MIN(85, (n90 << 3 - n90) + 10 + UpgradeInfo.UserItem.btValue[3] - UpgradeInfo.UserItem.btValue[4] + User.m_nBodyLuckLevel);
                    if (M2Share.RandomNumber.Random(M2Share.g_Config.nUpgradeWeaponMCRate) < n10)
                    {
                        UpgradeInfo.UserItem.btValue[10] = 20;
                        if (n10 > 63 && M2Share.RandomNumber.Random(M2Share.g_Config.nUpgradeWeaponMCTwoPointRate) == 0)
                        {
                            UpgradeInfo.UserItem.btValue[10] = 21;
                        }
                        if (n10 > 79 && M2Share.RandomNumber.Random(M2Share.g_Config.nUpgradeWeaponMCThreePointRate) == 0)
                        {
                            UpgradeInfo.UserItem.btValue[10] = 22;
                        }
                    }
                    else
                    {
                        UpgradeInfo.UserItem.btValue[10] = 1;
                    }
                }
                if (UpgradeInfo.btSc >= UpgradeInfo.btMc && UpgradeInfo.btSc >= UpgradeInfo.btDc || n1C == 2)
                {
                    n90 = HUtil32._MIN(11, UpgradeInfo.btMc);
                    n10 = HUtil32._MIN(85, (n90 << 3 - n90) + 10 + UpgradeInfo.UserItem.btValue[3] - UpgradeInfo.UserItem.btValue[4] + User.m_nBodyLuckLevel);
                    if (M2Share.RandomNumber.Random(M2Share.g_Config.nUpgradeWeaponSCRate) < n10)
                    {
                        UpgradeInfo.UserItem.btValue[10] = 30;
                        if (n10 > 63 && M2Share.RandomNumber.Random(M2Share.g_Config.nUpgradeWeaponSCTwoPointRate) == 0)
                        {
                            UpgradeInfo.UserItem.btValue[10] = 31;
                        }
                        if (n10 > 79 && M2Share.RandomNumber.Random(M2Share.g_Config.nUpgradeWeaponSCThreePointRate) == 0)
                        {
                            UpgradeInfo.UserItem.btValue[10] = 32;
                        }
                    }
                    else
                    {
                        UpgradeInfo.UserItem.btValue[10] = 1;
                    }
                }
                var UserItem = UpgradeInfo.UserItem;
                var StdItem = M2Share.UserEngine.GetStdItem(UserItem.wIndex);
                if (StdItem.NeedIdentify == 1)
                {
                    M2Share.AddGameDataLog("24" + "\t" + User.m_sMapName + "\t" + User.m_nCurrX + "\t" + User.m_nCurrY + "\t" + User.m_sCharName + "\t" + StdItem.Name + "\t" + UserItem.MakeIndex + "\t" + '1' + "\t" + '0');
                }
                User.AddItemToBag(UserItem);
                User.SendAddItem(UserItem);
                DisPose(UpgradeInfo);
            }
            switch (n18)
            {
                case 0:
                    GotoLable(User, M2Share.sGETBACKUPGFAIL, false);
                    break;
                case 1:
                    GotoLable(User, M2Share.sGETBACKUPGING, false);
                    break;
                case 2:
                    GotoLable(User, M2Share.sGETBACKUPGOK, false);
                    break;
            }
        }

        /// <summary>
        /// 获取物品售卖价格
        /// </summary>
        /// <param name="PlayObject"></param>
        /// <param name="nPrice"></param>
        /// <returns></returns>
        private int GetUserPrice(TPlayObject PlayObject, double nPrice)
        {
            return ShopPriceRequest.RoundPrice(nPrice * (GetUserPriceRatePercent(PlayObject) / 100d));
        }

        private int GetUserPriceRatePercent(TPlayObject PlayObject)
        {
            if (m_boCastle && m_Castle != null && PlayObject != null && m_Castle.IsMasterGuild(PlayObject.m_MyGuild)) // 沙巴克成员修复物品打折
            {
                return HUtil32._MAX(60, HUtil32.Round(m_nPriceRate * (M2Share.g_Config.nCastleMemberPriceRate / 100)));
            }

            return m_nPriceRate;
        }

        private int ResolveShopBuyPrice(TPlayObject playObject, TUserItem userItem, double baseItemPrice, bool previewOnly)
        {
            var totalPrice = ResolveShopBuyPriceResult(playObject, userItem, baseItemPrice, previewOnly).TotalPrice;
            return totalPrice > 0 ? Math.Max(1, totalPrice) : totalPrice;
        }

        private double GetUserShopBuyRate(TPlayObject playObject)
        {
            var priceRate = playObject?.m_nShopItemPriceRate ?? 100;
            priceRate = Math.Clamp(priceRate, 1, 100);
            return GetUserPriceRatePercent(playObject) / 100d * priceRate / 100d;
        }

        private ShopPriceResult ResolveShopBuyPriceResult(TPlayObject playObject, TUserItem userItem, double baseItemPrice, bool previewOnly)
        {
            var result = ResolveShopPrice(
                playObject,
                userItem,
                baseItemPrice,
                GetUserShopBuyRate(playObject),
                ShopPriceOperation.Buy,
                previewOnly,
                isBuyBack: false);
            if (result.TotalPrice > 0)
            {
                return result;
            }

            if (result.BaseItemPrice <= 0 || result.Decision != ScriptHookResult.Continue)
            {
                return result;
            }

            return new ShopPriceResult(
                result.Player,
                result.NPC,
                result.Operation,
                result.Currency,
                result.Item,
                result.StandardItem,
                result.Count,
                result.PreviewOnly,
                result.IsUsedGoods,
                result.IsBuyBack,
                result.BaseItemPrice,
                result.BaseRate,
                1d / result.BaseItemPrice,
                result.ConquestTaxRatePercent,
                result.DepositTaxToConquest,
                result.ExecutedLegacy,
                result.Decision);
        }

        private int ResolveShopSellPrice(TPlayObject playObject, TUserItem userItem, double baseItemPrice, bool previewOnly)
        {
            return ResolveShopSellPriceResult(playObject, userItem, baseItemPrice, previewOnly).TotalPrice;
        }

        private ShopPriceResult ResolveShopSellPriceResult(TPlayObject playObject, TUserItem userItem, double baseItemPrice, bool previewOnly)
        {
            return ResolveShopPrice(
                playObject,
                userItem,
                baseItemPrice,
                0.5d,
                ShopPriceOperation.Sell,
                previewOnly,
                isBuyBack: false);
        }

        private ShopPriceResult ResolveShopPrice(
            TPlayObject playObject,
            TUserItem userItem,
            double baseItemPrice,
            double rate,
            ShopPriceOperation operation,
            bool previewOnly,
            bool isBuyBack)
        {
            var standardItem = userItem == null ? null : M2Share.UserEngine?.GetStdItem(userItem.wIndex);
            var request = new ShopPriceRequest(
                playObject,
                this,
                operation,
                ShopPriceCurrency.Gold,
                userItem,
                standardItem,
                count: 1,
                previewOnly,
                isUsedGoods: userItem != null && userItem.MakeIndex > 0,
                isBuyBack,
                baseItemPrice,
                rate,
                rate,
                M2Share.g_Config?.nCastleTaxRate ?? 0,
                ShouldDepositShopTax());

            var scriptManager = ScriptModePolicy.ShouldRunCSharp() ? M2Share.CSharpScriptManager : null;
            var decision = scriptManager?.TryHandleShopPriceBefore(request) ?? ScriptHookResult.Continue;
            if (decision != ScriptHookResult.Continue)
            {
                request.Decision = decision;
            }

            if (request.Decision == ScriptHookResult.Cancel)
            {
                request.Rate = 0;
            }

            var result = new ShopPriceResult(
                request.Player,
                request.NPC,
                request.Operation,
                request.Currency,
                request.Item,
                request.StandardItem,
                request.Count,
                request.PreviewOnly,
                request.IsUsedGoods,
                request.IsBuyBack,
                request.BaseItemPrice,
                request.BaseRate,
                request.Rate,
                request.ConquestTaxRatePercent,
                request.DepositTaxToConquest,
                executedLegacy: request.Decision == ScriptHookResult.Continue,
                request.Decision);
            scriptManager?.TryHandleShopPriceAfter(result);
            return result;
        }

        private bool ShouldDepositShopTax()
        {
            return m_boCastle || (M2Share.g_Config?.boGetAllNpcTax ?? false);
        }

        private void DepositShopPriceTax(ShopPriceResult priceResult)
        {
            if (priceResult == null || !priceResult.DepositTaxToConquest || priceResult.TotalPrice <= 0 || M2Share.g_Config == null)
            {
                return;
            }

            var previousTaxRate = M2Share.g_Config.nCastleTaxRate;
            try
            {
                M2Share.g_Config.nCastleTaxRate = priceResult.ConquestTaxRatePercent;
                if (m_Castle != null)
                {
                    m_Castle.IncRateGold(priceResult.TotalPrice);
                }
                else if (M2Share.g_Config.boGetAllNpcTax)
                {
                    M2Share.CastleManager.IncRateGold(M2Share.g_Config.nUpgradeWeaponPrice);
                }
            }
            finally
            {
                M2Share.g_Config.nCastleTaxRate = previousTaxRate;
            }
        }

        private void UserSelect_SuperRepairItem(TPlayObject User)
        {
            User.SendMsg(this, Grobal2.RM_SENDUSERSREPAIR, 0, ObjectId, 0, 0, "");
        }

        private void UserSelect_BuyItem(TPlayObject User, int nInt)
        {
            var sSendMsg = string.Empty;
            var n10 = 0;
            for (var i = 0; i < m_GoodsList.Count; i++)
            {
                var List14 = m_GoodsList[i];
                var UserItem = List14[0];
                var StdItem = M2Share.UserEngine.GetStdItem(UserItem.wIndex);
                if (StdItem != null)
                {
                    var sName = ItmUnit.GetItemName(UserItem);
                    var nPrice = ResolveShopBuyPrice(User, UserItem, GetItemPrice(UserItem.wIndex), previewOnly: true);
                    var nStock = List14.Count;
                    short nSubMenu;
                    if (StdItem.StdMode <= 4 || StdItem.StdMode == 42 || StdItem.StdMode == 31)
                    {
                        nSubMenu = 0;
                    }
                    else
                    {
                        nSubMenu = 1;
                    }
                    sSendMsg = sSendMsg + sName + '/' + nSubMenu + '/' + nPrice + '/' + nStock + '/';
                    n10++;
                }
            }
            User.SendMsg(this, Grobal2.RM_SENDGOODSLIST, 0, ObjectId, n10, 0, sSendMsg);
        }

        private void UserSelect_SellItem(TPlayObject User)
        {
            User.SendMsg(this, Grobal2.RM_SENDUSERSELL, 0, ObjectId, 0, 0, "");
        }

        private void UserSelect_RepairItem(TPlayObject User)
        {
            User.SendMsg(this, Grobal2.RM_SENDUSERREPAIR, 0, ObjectId, 0, 0, "");
        }

        private void UserSelect_MakeDurg(TPlayObject User)
        {
            if (m_CraftRecipeOutputItemNames.Count > 0)
            {
                var sCraftSendMsg = string.Empty;
                for (var i = 0; i < m_CraftRecipeOutputItemNames.Count; i++)
                {
                    var itemName = m_CraftRecipeOutputItemNames[i];
                    if (string.IsNullOrWhiteSpace(itemName))
                    {
                        continue;
                    }

                    if (!HasCraftRecipe(itemName))
                    {
                        continue;
                    }

                    if (!CanSeeCraftRecipe(User, itemName))
                    {
                        continue;
                    }

                    sCraftSendMsg = sCraftSendMsg + itemName + '/' + 0 + '/' + GetCraftRecipeGold(itemName) + '/' + GetCraftRecipeAmount(itemName) + '/';
                }

                if (sCraftSendMsg != "")
                {
                    User.SendMsg(this, Grobal2.RM_USERMAKEDRUGITEMLIST, 0, ObjectId, 0, 0, sCraftSendMsg);
                }

                return;
            }

            IList<TUserItem> List14;
            TUserItem UserItem;
            GoodItem StdItem;
            var sSendMsg = string.Empty;
            for (var i = 0; i < m_GoodsList.Count; i++)
            {
                List14 = m_GoodsList[i];
                UserItem = List14[0];
                StdItem = M2Share.UserEngine.GetStdItem(UserItem.wIndex);
                if (StdItem != null)
                {
                    if (!CanSeeCraftRecipe(User, StdItem.Name))
                    {
                        continue;
                    }

                    sSendMsg = sSendMsg + StdItem.Name + '/' + 0 + '/' + GetCraftRecipeGold(StdItem.Name) + '/' + GetCraftRecipeAmount(StdItem.Name) + '/';
                }
            }
            if (sSendMsg != "")
            {
                User.SendMsg(this, Grobal2.RM_USERMAKEDRUGITEMLIST, 0, ObjectId, 0, 0, sSendMsg);
            }
        }

        private void UserSelect_ItemPrices(TPlayObject User)
        {
        }

        private void UserSelect_Storage(TPlayObject User)
        {
            User.SendMsg(this, Grobal2.RM_USERSTORAGEITEM, 0, ObjectId, 0, 0, "");
        }

        private void UserSelect_GetBack(TPlayObject User)
        {
            User.SendMsg(this, Grobal2.RM_USERGETBACKITEM, 0, ObjectId, 0, 0, "");
        }

        /// <summary>
        /// 打开出售物品窗口
        /// </summary>
        /// <param name="User"></param>
        private void UserSelect_OpenDealOffForm(TPlayObject User)
        {
            if (User.bo_YBDEAL)
            {
                if (!User.SellOffInTime(0))
                {
                    User.SendMsg(this, Grobal2.RM_SENDDEALOFFFORM, 0, this.ObjectId, 0, 0, "");
                    User.GetBackSellOffItems();
                }
                else
                {
                    User.SendMsg(this, Grobal2.RM_MERCHANTSAY, 0, 0, 0, 0, this.m_sCharName + "/您还有元宝服务正在进行!!\\ \\<返回/@main>");
                }
            }
            else
            {
                User.SendMsg(this, Grobal2.RM_MERCHANTSAY, 0, 0, 0, 0, this.m_sCharName + "/您未开通元宝服务,请先开通元宝服务!!\\ \\<返回/@main>");
            }
        }

        public override void UserSelect(TPlayObject PlayObject, string sData)
        {
            var sLabel = string.Empty;
            const string sExceptionMsg = "[Exception] TMerchant::UserSelect... Data: {0}";
            if (TryHandleDealGoldSelection(this, PlayObject, sData))
            {
                return;
            }

            base.UserSelect(PlayObject, sData);
            if (PlayObject.ScriptCommandSelectionWasBlocked())
            {
                return;
            }

            if (this is not Merchant)// 如果类名不是 TMerchant 则不执行以下处理函数
            {
                return;
            }
            try
            {
                if (!m_boCastle || !(m_Castle != null && m_Castle.IsUnderWar))
                {
                    if (!PlayObject.m_boDeath && sData != "" && sData[0] == '@')
                    {
                        string sMsg = HUtil32.GetValidStr3(sData, ref sLabel, new char[] { '\r' });
                        var scriptParameterText = ExtractScriptLabelParameters(ref sLabel, sMsg);
                        PlayObject.m_sScriptLable = sData;
                        bool boCanJmp = PlayObject.LableIsCanJmp(sLabel);
                        if (string.Compare(sLabel, M2Share.sSL_SENDMSG, StringComparison.OrdinalIgnoreCase) == 0)
                        {
                            if (sMsg == "")
                            {
                                return;
                            }
                        }
                        GotoLable(PlayObject, sLabel, !boCanJmp, sMsg, scriptParameterText);
                        if (!boCanJmp)
                        {
                            return;
                        }
                        if (string.Compare(sLabel, M2Share.sOFFLINEMSG, StringComparison.OrdinalIgnoreCase) == 0)// 增加挂机
                        {
                            if (m_boOffLineMsg)
                            {
                                SetOffLineMsg(PlayObject, sMsg);
                            }
                        }
                        else if (string.Compare(sLabel, M2Share.sSL_SENDMSG, StringComparison.OrdinalIgnoreCase) == 0)
                        {
                            if (m_boSendmsg)
                            {
                                SendCustemMsg(PlayObject, sMsg);
                            }
                        }
                        else if (string.Compare(sLabel, M2Share.sSUPERREPAIR, StringComparison.OrdinalIgnoreCase) == 0)
                        {
                            if (m_boS_repair)
                            {
                                UserSelect_SuperRepairItem(PlayObject);
                            }
                        }
                        else if (string.Compare(sLabel, M2Share.sBUY, StringComparison.OrdinalIgnoreCase) == 0)
                        {
                            if (m_boBuy)
                            {
                                UserSelect_BuyItem(PlayObject, 0);
                            }
                        }
                        else if (string.Compare(sLabel, M2Share.sSELL, StringComparison.OrdinalIgnoreCase) == 0)
                        {
                            if (m_boSell)
                            {
                                UserSelect_SellItem(PlayObject);
                            }
                        }
                        else if (string.Compare(sLabel, M2Share.sREPAIR, StringComparison.OrdinalIgnoreCase) == 0)
                        {
                            if (m_boRepair)
                            {
                                UserSelect_RepairItem(PlayObject);
                            }
                        }
                        else if (string.Compare(sLabel, M2Share.sMAKEDURG, StringComparison.OrdinalIgnoreCase) == 0)
                        {
                            if (m_boMakeDrug)
                            {
                                UserSelect_MakeDurg(PlayObject);
                            }
                        }
                        else if (string.Compare(sLabel, M2Share.sPRICES, StringComparison.OrdinalIgnoreCase) == 0)
                        {
                            if (m_boPrices)
                            {
                                UserSelect_ItemPrices(PlayObject);
                            }
                        }
                        else if (string.Compare(sLabel, M2Share.sSTORAGE, StringComparison.OrdinalIgnoreCase) == 0)
                        {
                            if (m_boStorage)
                            {
                                UserSelect_Storage(PlayObject);
                            }
                        }
                        else if (string.Compare(sLabel, M2Share.sGETBACK, StringComparison.OrdinalIgnoreCase) == 0)
                        {
                            if (m_boGetback)
                            {
                                UserSelect_GetBack(PlayObject);
                            }
                        }
                        else if (string.Compare(sLabel, M2Share.sUPGRADENOW, StringComparison.OrdinalIgnoreCase) == 0)
                        {
                            if (m_boUpgradenow)
                            {
                                UpgradeWapon(PlayObject);
                            }
                        }
                        else if (string.Compare(sLabel, M2Share.sGETBACKUPGNOW, StringComparison.OrdinalIgnoreCase) == 0)
                        {
                            if (m_boGetBackupgnow)
                            {
                                GetBackupgWeapon(PlayObject);
                            }
                        }
                        else if (string.Compare(sLabel, M2Share.sGETMARRY, StringComparison.OrdinalIgnoreCase) == 0)
                        {
                            if (m_boGetMarry)
                            {
                                GetBackupgWeapon(PlayObject);
                            }
                        }
                        else if (string.Compare(sLabel, M2Share.sGETMASTER, StringComparison.OrdinalIgnoreCase) == 0)
                        {
                            if (m_boGetMaster)
                            {
                                GetBackupgWeapon(PlayObject);
                            }
                        }
                        else if (HUtil32.CompareLStr(sLabel, M2Share.sUSEITEMNAME, M2Share.sUSEITEMNAME.Length))
                        {
                            if (m_boUseItemName)
                            {
                                ChangeUseItemName(PlayObject, sLabel, sMsg);
                            }
                        }
                        else if (string.Compare(sLabel, M2Share.sEXIT, StringComparison.OrdinalIgnoreCase) == 0)
                        {
                            PlayObject.SendMsg(this, Grobal2.RM_MERCHANTDLGCLOSE, 0, ObjectId, 0, 0, "");
                        }
                        else if (string.Compare(sLabel, M2Share.sBACK, StringComparison.OrdinalIgnoreCase) == 0)
                        {
                            if (PlayObject.m_sScriptGoBackLable == "")
                            {
                                PlayObject.m_sScriptGoBackLable = M2Share.sMAIN;
                            }
                            GotoLable(PlayObject, PlayObject.m_sScriptGoBackLable, false);
                        }
                        else if (string.Compare(sLabel, M2Share.sDealYBme, StringComparison.OrdinalIgnoreCase) == 0) // 元宝寄售:出售物品 
                        {
                            if (m_boYBDeal)
                            {
                                UserSelect_OpenDealOffForm(PlayObject); // 打开出售物品窗口
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                M2Share.MainOutMessage(format(sExceptionMsg, sData));
                M2Share.MainOutMessage(ex.StackTrace);
            }
        }

        public override void Run()
        {
            try
            {
                ProcessNpcImageExpire(HUtil32.GetTickCount());
                if (m_boGhost)
                {
                    return;
                }

                if ((HUtil32.GetTickCount() - dwRefillGoodsTick) > 30000)
                {
                    dwRefillGoodsTick = HUtil32.GetTickCount();
                    RefillGoods();
                }
                if ((HUtil32.GetTickCount() - dwClearExpreUpgradeTick) > 10 * 60 * 1000)
                {
                    dwClearExpreUpgradeTick = HUtil32.GetTickCount();
                    ClearExpreUpgradeListData();
                }
                if (M2Share.RandomNumber.Random(50) == 0)
                {
                    TurnTo((byte)M2Share.RandomNumber.Random(8));
                }
                else
                {
                    if (M2Share.RandomNumber.Random(50) == 0)
                    {
                        SendRefMsg(Grobal2.RM_HIT, m_btDirection, m_nCurrX, m_nCurrY, 0, "");
                    }
                }
                if (m_boCastle && m_Castle != null && m_Castle.IsUnderWar)
                {
                    if (!m_boFixedHideMode)
                    {
                        SendRefMsg(Grobal2.RM_DISAPPEAR, 0, 0, 0, 0, "");
                        m_boFixedHideMode = true;
                    }
                }
                else
                {
                    if (m_boFixedHideMode)
                    {
                        m_boFixedHideMode = false;
                        SendRefMsg(Grobal2.RM_HIT, m_btDirection, m_nCurrX, m_nCurrY, 0, "");
                    }
                }
                if (m_boCanMove && (HUtil32.GetTickCount() - m_dwMoveTick) > m_dwMoveTime * 1000)
                {
                    m_dwMoveTick = HUtil32.GetTickCount();
                    SendRefMsg(Grobal2.RM_SPACEMOVE_FIRE, 0, 0, 0, 0, "");
                    MapRandomMove(m_sMapName, 0);
                }
            }
            catch (Exception e)
            {
                M2Share.ErrorMessage(e.Message);
            }
            base.Run();
        }

        public override bool Operate(TProcessMessage ProcessMsg)
        {
            return base.Operate(ProcessMsg);
        }

        public void LoadNPCData()
        {
            var sFile = GetMerchantScriptKey();
            M2Share.LocalDB.LoadGoodRecord(this, sFile);
            M2Share.LocalDB.LoadGoodPriceRecord(this, sFile);
            LoadUpgradeList();
        }

        private void SaveNPCData()
        {
            var sFile = GetMerchantScriptKey();
            M2Share.LocalDB.SaveGoodRecord(this, sFile);
            M2Share.LocalDB.SaveGoodPriceRecord(this, sFile);
        }

        public Merchant() : base()
        {
            m_btRaceImg = Grobal2.RCC_MERCHANT;
            m_wAppr = 0;
            m_nPriceRate = 100;
            m_boCastle = false;
            m_ItemTypeList = new List<int>();
            m_RefillGoodsList = new List<TGoods>();
            m_GoodsList = new List<IList<TUserItem>>();
            m_CraftRecipeOutputItemNames = new List<string>();
            m_UsedItemTypeList = new List<int>();
            m_CSharpShopQuestIndexList = new List<int>();
            m_ItemPriceList = new List<TItemPrice>();
            m_UpgradeWeaponList = new List<TUpgradeInfo>();
            dwRefillGoodsTick = HUtil32.GetTickCount();
            dwClearExpreUpgradeTick = HUtil32.GetTickCount();
            m_boBuy = false;
            m_boSell = false;
            m_boMakeDrug = false;
            m_boPrices = false;
            m_boStorage = false;
            m_boGetback = false;
            m_boUpgradenow = false;
            m_boGetBackupgnow = false;
            m_boRepair = false;
            m_boS_repair = false;
            m_boGetMarry = false;
            m_boGetMaster = false;
            m_boUseItemName = false;
            m_dwMoveTick = HUtil32.GetTickCount();
        }

        /// <summary>
        /// 清理武器升级过期数据
        /// </summary>
        private void ClearExpreUpgradeListData()
        {
            TUpgradeInfo UpgradeInfo;
            for (var i = m_UpgradeWeaponList.Count - 1; i >= 0; i--)
            {
                UpgradeInfo = m_UpgradeWeaponList[i];
                if ((int)Math.Round(DateTime.Now.ToOADate() - UpgradeInfo.dtTime.ToOADate()) >= M2Share.g_Config.nClearExpireUpgradeWeaponDays)
                {
                    Dispose(UpgradeInfo);
                    m_UpgradeWeaponList.RemoveAt(i);
                }
            }
        }

        public bool LoadMerchantScript()
        {
            var isolateCurrentTick = ScriptMainTickIsolation.ShouldIsolateCurrentTick;
            if (!isolateCurrentTick)
            {
                ResetMerchantScriptState();
            }

            m_sPath = M2Share.sMarket_Def;
            var sC = GetMerchantScriptKey();
            if (ScriptModePolicy.CanRunTxtScript(LegacyScriptKey.Build(M2Share.sMarket_Def, sC)))
            {
                return M2Share.ScriptSystem.LoadScriptFile(this, M2Share.sMarket_Def, sC, true) > 0;
            }

            if (TryResolveCSharpShopDefinition(sC, out var shopDefinition))
            {
                if (isolateCurrentTick)
                {
                    ClearScript();
                }

                var loadLegacyPage = ShouldLoadLegacyMerchantPage(sC);
                var legacyPageLoaded = false;
                if (loadLegacyPage)
                {
                    if (!TrySkipLegacyScriptLoad(M2Share.sMarket_Def, sC, "Merchant.LoadMerchantScript"))
                    {
                        legacyPageLoaded = M2Share.ScriptSystem.LoadScriptFile(
                            this,
                            M2Share.sMarket_Def,
                            sC,
                            true) > 0;
                    }
                }
                else if (!HasCSharpMerchantMainPage(sC))
                {
                    M2Share.MainOutMessage("[Scripts] 当前模式为仅 C#，商人商品已由 C# 商店定义加载，未加载旧 txt 页面: "
                        + LegacyScriptKey.Build(M2Share.sMarket_Def, sC)
                        + " source=Merchant.LoadMerchantScript");
                }

                return TryApplyCSharpShopDefinition(shopDefinition, legacyPageLoaded);
            }

            if (TrySkipCoveredLegacyScriptLoad(M2Share.sMarket_Def, sC, "Merchant.LoadMerchantScript"))
            {
                if (isolateCurrentTick)
                {
                    ResetMerchantScriptState();
                }

                return true;
            }

            return M2Share.ScriptSystem.LoadScriptFile(this, M2Share.sMarket_Def, sC, true) > 0;
        }

        private void ResetMerchantScriptState()
        {
            ClearScript();
            m_ItemTypeList.Clear();
            m_RefillGoodsList.Clear();
            m_CraftRecipeOutputItemNames?.Clear();
            m_UsedItemTypeList?.Clear();
            m_CSharpShopQuestIndexList?.Clear();
            m_nPriceRate = 100;
        }

        private bool TryResolveCSharpShopDefinition(string scriptName, out NpcShopDefinition definition)
        {
            definition = null;
            if (!GameSvr.Scripting.ScriptModePolicy.ShouldRunCSharp())
            {
                return false;
            }

            var registry = ScriptModePolicy.ShouldRunCSharp()
                ? M2Share.CSharpScriptManager?.CurrentRegistry
                : null;
            if (registry == null || registry.NpcShops.Count <= 0)
            {
                return false;
            }

            foreach (var candidate in EnumerateCSharpShopLookupNames(scriptName))
            {
                if (registry.NpcShops.TryGetByNpcFileName(candidate, out definition))
                {
                    return true;
                }
            }

            definition = null;
            return false;
        }

        private bool ShouldLoadLegacyMerchantPage(string scriptName)
        {
            return !HasCSharpMerchantMainPage(scriptName)
                   && ScriptModePolicy.CanRunTxtScript(ScriptHookKeys.OnNpcPage(GetCSharpNpcFileName(), "@main"));
        }

        private bool HasCSharpMerchantMainPage(string scriptName)
        {
            if (!ScriptModePolicy.ShouldRunCSharp())
            {
                return false;
            }

            var registry = M2Share.CSharpScriptManager?.CurrentRegistry;
            if (registry == null)
            {
                return false;
            }

            foreach (var candidate in EnumerateCSharpShopLookupNames(scriptName))
            {
                foreach (var alias in NpcFileNameAliases.Enumerate(candidate))
                {
                    if (registry.Contains(ScriptHookKeys.OnNpcPage(alias, "@main")))
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        private IEnumerable<string> EnumerateCSharpShopLookupNames(string scriptName)
        {
            if (!string.IsNullOrWhiteSpace(scriptName))
            {
                yield return scriptName.Trim().Replace('\\', '/');
            }

            var marketPath = (M2Share.sMarket_Def ?? string.Empty).Trim('\\', '/');
            if (!string.IsNullOrWhiteSpace(marketPath) && !string.IsNullOrWhiteSpace(scriptName))
            {
                yield return marketPath + "/" + scriptName.Trim().Replace('\\', '/');
            }

            var csharpNpcFileName = GetCSharpNpcFileName();
            if (!string.IsNullOrWhiteSpace(csharpNpcFileName))
            {
                yield return csharpNpcFileName.Trim().Replace('\\', '/');
            }
        }

        private bool TryApplyCSharpShopDefinition(NpcShopDefinition definition, bool loadedLegacyPage)
        {
            if (definition == null)
            {
                return false;
            }

            m_ItemTypeList.Clear();
            m_RefillGoodsList.Clear();
            m_CraftRecipeOutputItemNames.Clear();
            m_UsedItemTypeList.Clear();
            m_CSharpShopQuestIndexList.Clear();

            if (definition.PriceRate >= 55)
            {
                m_nPriceRate = definition.PriceRate;
            }

            foreach (var itemType in EnumerateCSharpShopStdModes(definition))
            {
                if (itemType >= 0 && !m_ItemTypeList.Contains(itemType))
                {
                    m_ItemTypeList.Add(itemType);
                }
            }

            for (var i = 0; i < definition.UsedTypes.Count; i++)
            {
                var itemType = (int)definition.UsedTypes[i];
                if (itemType >= 0 && !m_UsedItemTypeList.Contains(itemType))
                {
                    m_UsedItemTypeList.Add(itemType);
                }
            }

            for (var i = 0; i < definition.QuestIndices.Count; i++)
            {
                var questIndex = definition.QuestIndices[i];
                if (questIndex != 0 && !m_CSharpShopQuestIndexList.Contains(questIndex))
                {
                    m_CSharpShopQuestIndexList.Add(questIndex);
                }
            }

            var addedGoods = 0;
            var skippedDisabled = 0;
            var missingItemCount = 0;
            List<string> missingItemPreview = null;

            for (var i = 0; i < definition.Goods.Count; i++)
            {
                var good = definition.Goods[i];
                var itemName = (good.ItemName ?? string.Empty).Trim();
                if (itemName.Length == 0)
                {
                    continue;
                }

                if (!M2Share.CanSellItem(itemName))
                {
                    skippedDisabled++;
                    continue;
                }

                if (M2Share.UserEngine != null && M2Share.UserEngine.GetStdItemIdx(itemName) < 0)
                {
                    missingItemCount++;
                    if (missingItemPreview == null)
                    {
                        missingItemPreview = new List<string>();
                    }

                    if (missingItemPreview.Count < 8)
                    {
                        missingItemPreview.Add(itemName);
                    }

                    continue;
                }

                var goods = new TGoods
                {
                    sItemName = itemName,
                    nCount = Math.Max(1, (int)good.Count),
                    dwRefillTime = Math.Max(0, good.RefillTimeMinutes),
                    dwRefillTick = 0
                };
                m_RefillGoodsList.Add(goods);
                addedGoods++;
            }

            if (definition.Services != NpcShopServices.None)
            {
                ApplyCSharpShopServices(definition.Services);
            }
            else if (addedGoods > 0)
            {
                m_boBuy = true;
                m_boSell = true;
            }

            var craftAdded = ApplyCSharpCraftRecipeOutputs(definition);

            var source = loadedLegacyPage ? "，已按当前模式保留 txt 页面" : string.Empty;
            M2Share.MainOutMessage("[CSharpScripts] 已从 C# NpcShop 加载商店: " + definition.Key
                + ", goods=" + addedGoods
                + ", types=" + m_ItemTypeList.Count
                + ", craft=" + craftAdded
                + ", services=" + definition.Services
                + source);

            if (missingItemCount > 0)
            {
                var preview = missingItemPreview == null ? string.Empty : string.Join(", ", missingItemPreview);
                if (missingItemCount > (missingItemPreview?.Count ?? 0))
                {
                    preview += " ...";
                }

                M2Share.MainOutMessage("[CSharpScripts] C# NpcShop 跳过未找到物品: " + preview + " total=" + missingItemCount);
            }

            if (skippedDisabled > 0)
            {
                M2Share.MainOutMessage("[CSharpScripts] C# NpcShop 跳过禁止出售物品: " + skippedDisabled);
            }

            if (m_UsedItemTypeList.Count > 0)
            {
                M2Share.MainOutMessage("[CSharpScripts] C# NpcShop 已保留 UsedTypes 元数据，当前项目尚未接入 legacy UsedGoods 买回库存: " + m_UsedItemTypeList.Count);
            }

            if (m_CSharpShopQuestIndexList.Count > 0)
            {
                M2Share.MainOutMessage("[CSharpScripts] C# NpcShop 已保留 QuestIndices 元数据，当前任务 NPC 索引链路尚未接入: " + m_CSharpShopQuestIndexList.Count);
            }

            return true;
        }

        private static IEnumerable<int> EnumerateCSharpShopStdModes(NpcShopDefinition definition)
        {
            for (var i = 0; i < definition.StdModes.Count; i++)
            {
                yield return definition.StdModes[i];
            }

            for (var i = 0; i < definition.Types.Count; i++)
            {
                foreach (var stdMode in EnumerateLegacyStdModes(definition.Types[i]))
                {
                    yield return stdMode;
                }
            }
        }

        private static IEnumerable<int> EnumerateLegacyStdModes(ItemType itemType)
        {
            switch (itemType)
            {
                case ItemType.武器:
                    yield return 5;
                    yield return 6;
                    yield return 43;
                    break;
                case ItemType.盔甲:
                    yield return 10;
                    yield return 11;
                    break;
                case ItemType.头盔:
                    yield return 15;
                    break;
                case ItemType.项链:
                    yield return 19;
                    yield return 20;
                    yield return 21;
                    break;
                case ItemType.戒指:
                    yield return 22;
                    yield return 23;
                    break;
                case ItemType.手镯:
                    yield return 24;
                    yield return 26;
                    break;
                case ItemType.护身符:
                    yield return 25;
                    yield return 51;
                    break;
                case ItemType.腰带:
                    yield return 54;
                    yield return 64;
                    break;
                case ItemType.靴子:
                    yield return 52;
                    yield return 62;
                    break;
                case ItemType.照明物:
                    yield return 30;
                    break;
                case ItemType.药水:
                    yield return 0;
                    yield return 55;
                    yield return 58;
                    break;
                case ItemType.技能书:
                    yield return 4;
                    break;
                case ItemType.肉:
                    yield return 40;
                    break;
                case ItemType.卷轴:
                    yield return 31;
                    break;
                case ItemType.矿石:
                    yield return 43;
                    break;
            }
        }

        private void ApplyCSharpShopServices(NpcShopServices services)
        {
            m_boBuy |= services.HasFlag(NpcShopServices.Buy);
            m_boSell |= services.HasFlag(NpcShopServices.Sell);
            m_boMakeDrug |= services.HasFlag(NpcShopServices.Craft);
            m_boPrices |= services.HasFlag(NpcShopServices.Prices);
            m_boStorage |= services.HasFlag(NpcShopServices.Storage);
            m_boGetback |= services.HasFlag(NpcShopServices.BuyBack);
            m_boUpgradenow |= services.HasFlag(NpcShopServices.UpgradeNow);
            m_boGetBackupgnow |= services.HasFlag(NpcShopServices.GetBackUpgrade);
            m_boRepair |= services.HasFlag(NpcShopServices.Repair);
            m_boS_repair |= services.HasFlag(NpcShopServices.SpecialRepair);
            m_boSendmsg |= services.HasFlag(NpcShopServices.SendMessage);
            m_boUseItemName |= services.HasFlag(NpcShopServices.UseItemName);
            m_boOffLineMsg |= services.HasFlag(NpcShopServices.OfflineMessage);
            m_boYBDeal |= services.HasFlag(NpcShopServices.Consign);
        }

        private int ApplyCSharpCraftRecipeOutputs(NpcShopDefinition definition)
        {
            var added = 0;
            var missingItemCount = 0;
            List<string> missingItemPreview = null;

            for (var i = 0; i < definition.CraftRecipeOutputItemNames.Count; i++)
            {
                var itemName = (definition.CraftRecipeOutputItemNames[i] ?? string.Empty).Trim();
                if (itemName.Length == 0)
                {
                    continue;
                }

                if (M2Share.UserEngine != null && M2Share.UserEngine.GetStdItemIdx(itemName) < 0)
                {
                    AddPreview(ref missingItemPreview, itemName);
                    missingItemCount++;
                    continue;
                }

                if (!ContainsIgnoreCase(m_CraftRecipeOutputItemNames, itemName))
                {
                    m_CraftRecipeOutputItemNames.Add(itemName);
                    added++;
                }
            }

            if (added > 0)
            {
                m_boMakeDrug = true;
            }

            LogPreviewIssue("C# NpcShop 跳过未找到炼制输出物品", missingItemPreview, missingItemCount);
            return added;
        }

        private static void AddPreview(ref List<string> preview, string value)
        {
            preview ??= new List<string>();
            if (preview.Count < 8)
            {
                preview.Add(value);
            }
        }

        private static void LogPreviewIssue(string message, List<string> previewList, int total)
        {
            if (total <= 0)
            {
                return;
            }

            var preview = previewList == null ? string.Empty : string.Join(", ", previewList);
            if (total > (previewList?.Count ?? 0))
            {
                preview += " ...";
            }

            M2Share.MainOutMessage("[CSharpScripts] " + message + ": " + preview + " total=" + total);
        }

        private static bool ContainsIgnoreCase(IList<string> values, string value)
        {
            if (values == null || string.IsNullOrWhiteSpace(value))
            {
                return false;
            }

            for (var i = 0; i < values.Count; i++)
            {
                if (string.Equals(values[i], value, StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }

            return false;
        }

        private static bool HasCraftRecipe(string itemName)
        {
            if (string.IsNullOrWhiteSpace(itemName))
            {
                return false;
            }

            var registry = ScriptModePolicy.ShouldRunCSharp()
                ? M2Share.CSharpScriptManager?.CurrentRegistry
                : null;
            if (registry?.Recipes != null)
            {
                foreach (var recipe in registry.Recipes.Definitions.Values)
                {
                    if (recipe != null && string.Equals(recipe.OutputItemName, itemName, StringComparison.OrdinalIgnoreCase))
                    {
                        return true;
                    }
                }
            }

            var recipeItems = M2Share.GetMakeItemInfo(itemName);
            return recipeItems != null && recipeItems.Count > 0;
        }

        private static int GetCraftRecipeGold(string itemName)
        {
            var recipeItems = M2Share.GetMakeItemInfo(itemName);
            if (recipeItems != null && recipeItems.Count > 0 && recipeItems[0].RecipeGold >= 0)
            {
                return recipeItems[0].RecipeGold;
            }

            return M2Share.g_Config.nMakeDurgPrice;
        }

        private static int GetCraftRecipeChance(string itemName)
        {
            var recipeItems = M2Share.GetMakeItemInfo(itemName);
            if (recipeItems != null && recipeItems.Count > 0)
            {
                return Math.Max(0, Math.Min(100, recipeItems[0].RecipeChance));
            }

            return 100;
        }

        private static int GetCraftRecipeAmount(string itemName)
        {
            var metadata = GetCraftRecipeMetadata(itemName);
            return metadata != null && metadata.RecipeAmount > 0 ? metadata.RecipeAmount : 1;
        }

        private static bool IsCraftRecipeSuccess(string itemName)
        {
            var chance = GetCraftRecipeChance(itemName);
            if (chance >= 100)
            {
                return true;
            }

            if (chance <= 0)
            {
                return false;
            }

            return M2Share.RandomNumber.Random(100) < chance;
        }

        private static TMakeItem GetCraftRecipeMetadata(string itemName)
        {
            var recipeItems = M2Share.GetMakeItemInfo(itemName);
            return recipeItems != null && recipeItems.Count > 0 ? recipeItems[0] : null;
        }

        private static bool CanSeeCraftRecipe(TPlayObject playObject, string itemName)
        {
            var metadata = GetCraftRecipeMetadata(itemName);
            if (metadata == null)
            {
                return true;
            }

            return CraftRecipeConditionsMatch(playObject, metadata);
        }

        private static bool CanUseCraftRecipe(TPlayObject playObject, string itemName)
        {
            var metadata = GetCraftRecipeMetadata(itemName);
            if (metadata == null)
            {
                return true;
            }

            if (!CraftRecipeConditionsMatch(playObject, metadata))
            {
                return false;
            }

            return SelectCraftRecipeTools(playObject, metadata) != null;
        }

        private static bool CraftRecipeConditionsMatch(TPlayObject playObject, TMakeItem metadata)
        {
            if (playObject == null)
            {
                return false;
            }

            if (metadata.RequiredLevel.HasValue && playObject.m_Abil.Level < metadata.RequiredLevel.Value)
            {
                return false;
            }

            if (!CraftGenderMatches(playObject, metadata.RequiredGender))
            {
                return false;
            }

            if (!CraftClassMatches(playObject, metadata.RequiredClasses))
            {
                return false;
            }

            if (!CraftFlagsMatch(playObject, metadata.RequiredFlags))
            {
                return false;
            }

            if (!CraftQuestsMatch(playObject, metadata.RequiredQuests))
            {
                return false;
            }

            return true;
        }

        private static bool CraftGenderMatches(TPlayObject playObject, string requiredGender)
        {
            if (string.IsNullOrWhiteSpace(requiredGender))
            {
                return true;
            }

            var value = requiredGender.Trim().ToUpperInvariant();
            if (value == "*" || value == "ALL" || value == "不限" || value == "性别不限")
            {
                return true;
            }

            if (value == "0" || value == "MAN" || value == "MALE" || value == "男")
            {
                return playObject.m_btGender == PlayGender.Man;
            }

            if (value == "1" || value == "WOMAN" || value == "FEMALE" || value == "女")
            {
                return playObject.m_btGender == PlayGender.WoMan;
            }

            return false;
        }

        private static bool CraftClassMatches(TPlayObject playObject, string[] requiredClasses)
        {
            if (requiredClasses == null || requiredClasses.Length == 0)
            {
                return true;
            }

            for (var i = 0; i < requiredClasses.Length; i++)
            {
                if (IsAllCraftClass(requiredClasses[i]))
                {
                    return true;
                }

                if (TryParseCraftClass(requiredClasses[i], out var job) && playObject.m_btJob == job)
                {
                    return true;
                }
            }

            return false;
        }

        private static bool IsAllCraftClass(string value)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                return false;
            }

            var normalized = value.Trim().ToUpperInvariant();
            return normalized == "*" ||
                normalized == "ALL" ||
                normalized == "不限" ||
                normalized == "全职业";
        }

        private static bool TryParseCraftClass(string value, out int job)
        {
            job = -1;
            if (string.IsNullOrWhiteSpace(value))
            {
                return false;
            }

            switch (value.Trim().ToUpperInvariant())
            {
                case "0":
                case "WARRIOR":
                case "WARR":
                case "战士":
                    job = M2Share.jWarr;
                    return true;
                case "1":
                case "WIZARD":
                case "WIZ":
                case "法师":
                    job = M2Share.jWizard;
                    return true;
                case "2":
                case "TAOIST":
                case "TAOS":
                case "道士":
                    job = M2Share.jTaos;
                    return true;
                default:
                    return false;
            }
        }

        private static bool CraftFlagsMatch(TPlayObject playObject, int[] requiredFlags)
        {
            if (requiredFlags == null || requiredFlags.Length == 0)
            {
                return true;
            }

            for (var i = 0; i < requiredFlags.Length; i++)
            {
                if (requiredFlags[i] <= 0 || playObject.GetQuestFalgStatus(requiredFlags[i]) == 0)
                {
                    return false;
                }
            }

            return true;
        }

        private static bool CraftQuestsMatch(TPlayObject playObject, int[] requiredQuests)
        {
            if (requiredQuests == null || requiredQuests.Length == 0)
            {
                return true;
            }

            for (var i = 0; i < requiredQuests.Length; i++)
            {
                if (requiredQuests[i] <= 0 || playObject.GetQuestUnitStatus(requiredQuests[i]) == 0)
                {
                    return false;
                }
            }

            return true;
        }

        private static IList<TUserItem> SelectCraftRecipeTools(TPlayObject playObject, string itemName)
        {
            return SelectCraftRecipeTools(playObject, GetCraftRecipeMetadata(itemName));
        }

        private static IList<TUserItem> SelectCraftRecipeTools(TPlayObject playObject, TMakeItem metadata)
        {
            var result = new List<TUserItem>();
            if (metadata?.RecipeTools == null || metadata.RecipeTools.Length == 0)
            {
                return result;
            }

            if (playObject?.m_ItemList == null)
            {
                return null;
            }

            for (var i = 0; i < metadata.RecipeTools.Length; i++)
            {
                var toolName = metadata.RecipeTools[i];
                if (string.IsNullOrWhiteSpace(toolName))
                {
                    continue;
                }

                TUserItem selected = null;
                for (var j = 0; j < playObject.m_ItemList.Count; j++)
                {
                    var item = playObject.m_ItemList[j];
                    if (item == null || IsSelectedCraftTool(result, item))
                    {
                        continue;
                    }

                    if (string.Equals(M2Share.UserEngine.GetStdItemName(item.wIndex), toolName, StringComparison.OrdinalIgnoreCase) &&
                        item.Dura >= 1000)
                    {
                        selected = item;
                        break;
                    }
                }

                if (selected == null)
                {
                    return null;
                }

                result.Add(selected);
            }

            return result;
        }

        private static bool IsSelectedCraftTool(IList<TUserItem> selectedTools, TUserItem item)
        {
            if (selectedTools == null || item == null)
            {
                return false;
            }

            for (var i = 0; i < selectedTools.Count; i++)
            {
                var selected = selectedTools[i];
                if (selected != null && selected.MakeIndex == item.MakeIndex)
                {
                    return true;
                }
            }

            return false;
        }

        private void ApplyCraftRecipeToolCost(TPlayObject playObject, IList<TUserItem> selectedTools)
        {
            if (playObject?.m_ItemList == null || selectedTools == null || selectedTools.Count == 0)
            {
                return;
            }

            IList<TDeleteItem> deleteItems = null;
            for (var i = 0; i < selectedTools.Count; i++)
            {
                var tool = selectedTools[i];
                if (tool == null)
                {
                    continue;
                }

                if (tool.Dura <= 1000)
                {
                    deleteItems ??= new List<TDeleteItem>();
                    deleteItems.Add(new TDeleteItem
                    {
                        sItemName = M2Share.UserEngine.GetStdItemName(tool.wIndex),
                        MakeIndex = tool.MakeIndex
                    });
                    Dispose(tool);
                    playObject.m_ItemList.Remove(tool);
                    continue;
                }

                tool.Dura -= 1000;
                playObject.SendUpdateItem(tool);
            }

            if (deleteItems != null)
            {
                var objectId = HUtil32.Sequence();
                M2Share.ObjectManager.AddOhter(objectId, deleteItems);
                playObject.SendMsg(this, Grobal2.RM_SENDDELITEMLIST, 0, objectId, 0, 0, "");
            }
        }

        private static int CountCraftRecipeToolDeletes(IList<TUserItem> selectedTools)
        {
            if (selectedTools == null || selectedTools.Count == 0)
            {
                return 0;
            }

            var result = 0;
            for (var i = 0; i < selectedTools.Count; i++)
            {
                if (selectedTools[i] != null && selectedTools[i].Dura <= 1000)
                {
                    result++;
                }
            }

            return result;
        }

        private static bool TrySelectCraftRecipeIngredients(
            TPlayObject playObject,
            string itemName,
            IList<TUserItem> selectedTools,
            out IList<TUserItem> selectedIngredients)
        {
            selectedIngredients = new List<TUserItem>();
            IList<TMakeItem> recipeItems = M2Share.GetMakeItemInfo(itemName);
            if (playObject?.m_ItemList == null || recipeItems == null)
            {
                return false;
            }

            for (var i = 0; i < recipeItems.Count; i++)
            {
                var requiredName = recipeItems[i].ItemName;
                var remainingCount = recipeItems[i].ItemCount;
                var requiredDura = recipeItems[i].RequiredDura;
                if (string.IsNullOrWhiteSpace(requiredName) || remainingCount <= 0)
                {
                    continue;
                }

                for (var j = playObject.m_ItemList.Count - 1; j >= 0 && remainingCount > 0; j--)
                {
                    var item = playObject.m_ItemList[j];
                    if (item == null ||
                        IsSelectedCraftTool(selectedTools, item) ||
                        IsSelectedCraftIngredient(selectedIngredients, item))
                    {
                        continue;
                    }

                    if (string.Equals(M2Share.UserEngine.GetStdItemName(item.wIndex), requiredName, StringComparison.OrdinalIgnoreCase) &&
                        (requiredDura <= 0 || item.Dura >= requiredDura))
                    {
                        selectedIngredients.Add(item);
                        remainingCount--;
                    }
                }

                if (remainingCount > 0)
                {
                    selectedIngredients.Clear();
                    return false;
                }
            }

            return true;
        }

        private static bool IsSelectedCraftIngredient(IList<TUserItem> selectedIngredients, TUserItem item)
        {
            if (selectedIngredients == null || item == null)
            {
                return false;
            }

            for (var i = 0; i < selectedIngredients.Count; i++)
            {
                var selected = selectedIngredients[i];
                if (selected != null && selected.MakeIndex == item.MakeIndex)
                {
                    return true;
                }
            }

            return false;
        }

        private void ApplyCraftRecipeIngredientCost(TPlayObject playObject, IList<TUserItem> selectedIngredients)
        {
            if (playObject?.m_ItemList == null || selectedIngredients == null || selectedIngredients.Count == 0)
            {
                return;
            }

            IList<TDeleteItem> deleteItems = new List<TDeleteItem>();
            for (var i = 0; i < selectedIngredients.Count; i++)
            {
                var ingredient = selectedIngredients[i];
                if (ingredient == null)
                {
                    continue;
                }

                deleteItems.Add(new TDeleteItem
                {
                    sItemName = M2Share.UserEngine.GetStdItemName(ingredient.wIndex),
                    MakeIndex = ingredient.MakeIndex
                });

                Dispose(ingredient);
                playObject.m_ItemList.Remove(ingredient);
            }

            if (deleteItems.Count > 0)
            {
                var objectId = HUtil32.Sequence();
                M2Share.ObjectManager.AddOhter(objectId, deleteItems);
                playObject.SendMsg(this, Grobal2.RM_SENDDELITEMLIST, 0, objectId, 0, 0, "");
            }
        }

        private static bool CanCarryCraftOutputItemsAfterCosts(
            TPlayObject playObject,
            int outputItemCount,
            int ingredientDeleteCount,
            int toolDeleteCount)
        {
            if (playObject?.m_ItemList == null || outputItemCount <= 0)
            {
                return false;
            }

            var freeSlotsAfterCosts =
                Grobal2.MAXBAGITEM -
                playObject.m_ItemList.Count +
                Math.Max(0, ingredientDeleteCount) +
                Math.Max(0, toolDeleteCount);

            return outputItemCount <= freeSlotsAfterCosts;
        }

        private static bool IsDuraQuantityCraftItem(GoodItem stdItem)
        {
            return stdItem != null && stdItem.StdMode == 25;
        }

        internal static bool TryApplyCraftRecipeAmountToItem(TUserItem userItem, GoodItem stdItem, int recipeAmount)
        {
            if (userItem == null || recipeAmount <= 0)
            {
                return false;
            }

            if (!IsDuraQuantityCraftItem(stdItem))
            {
                return recipeAmount == 1;
            }

            var duraValue = recipeAmount * 100L;
            if (duraValue <= 0 || duraValue > ushort.MaxValue)
            {
                return false;
            }

            userItem.Dura = (ushort)duraValue;
            userItem.DuraMax = (ushort)duraValue;
            return true;
        }

        private static bool TryCreateCraftOutputItems(string itemName, out IList<TUserItem> outputItems)
        {
            outputItems = new List<TUserItem>();
            var amount = GetCraftRecipeAmount(itemName);
            if (amount <= 0)
            {
                amount = 1;
            }

            var firstItem = new TUserItem();
            if (M2Share.UserEngine == null || !M2Share.UserEngine.CopyToUserItemFromName(itemName, ref firstItem))
            {
                return false;
            }

            var stdItem = M2Share.UserEngine.GetStdItem(firstItem.wIndex);
            if (IsDuraQuantityCraftItem(stdItem))
            {
                if (!TryApplyCraftRecipeAmountToItem(firstItem, stdItem, amount))
                {
                    return false;
                }

                outputItems.Add(firstItem);
                return true;
            }

            if (amount > Grobal2.MAXBAGITEM)
            {
                return false;
            }

            outputItems.Add(firstItem);
            for (var i = 1; i < amount; i++)
            {
                var item = new TUserItem();
                if (M2Share.UserEngine.CopyToUserItemFromName(itemName, ref item))
                {
                    outputItems.Add(item);
                    continue;
                }

                DisposeCraftOutputItems(outputItems);
                outputItems = null;
                return false;
            }

            return true;
        }

        private static void DisposeCraftOutputItems(IList<TUserItem> outputItems)
        {
            if (outputItems == null)
            {
                return;
            }

            for (var i = 0; i < outputItems.Count; i++)
            {
                outputItems[i] = null;
            }
        }

        private bool TryGiveCraftOutputItems(TPlayObject playObject, IList<TUserItem> outputItems)
        {
            if (playObject == null || outputItems == null || outputItems.Count == 0)
            {
                return false;
            }

            for (var i = 0; i < outputItems.Count; i++)
            {
                var item = outputItems[i];
                if (item == null)
                {
                    continue;
                }

                if (!playObject.AddItemToBag(item))
                {
                    return false;
                }

                playObject.SendAddItem(item);
                var stdItem = M2Share.UserEngine.GetStdItem(item.wIndex);
                if (stdItem != null && stdItem.NeedIdentify == 1)
                {
                    M2Share.AddGameDataLog('2' + "\t" + playObject.m_sMapName + "\t" + playObject.m_nCurrX + "\t" + playObject.m_nCurrY + "\t" + playObject.m_sCharName + "\t" + stdItem.Name + "\t" + item.MakeIndex + "\t" + '1' + "\t" + m_sCharName);
                }
            }

            return true;
        }

        private bool TryExecuteCraftRecipe(
            TPlayObject playObject,
            string itemName,
            int craftPrice,
            IList<TUserItem> selectedTools,
            out int resultCode)
        {
            resultCode = 4;
            if (!TryCreateCraftOutputItems(itemName, out var outputItems))
            {
                return false;
            }

            if (!TrySelectCraftRecipeIngredients(playObject, itemName, selectedTools, out var selectedIngredients))
            {
                DisposeCraftOutputItems(outputItems);
                return false;
            }

            if (!CanCarryCraftOutputItemsAfterCosts(
                    playObject,
                    outputItems.Count,
                    selectedIngredients.Count,
                    CountCraftRecipeToolDeletes(selectedTools)))
            {
                DisposeCraftOutputItems(outputItems);
                resultCode = 2;
                return false;
            }

            ApplyCraftRecipeIngredientCost(playObject, selectedIngredients);
            ApplyCraftRecipeToolCost(playObject, selectedTools);
            if (!TryTakeCraftGold(playObject, craftPrice))
            {
                DisposeCraftOutputItems(outputItems);
                resultCode = 3;
                return false;
            }

            if (!IsCraftRecipeSuccess(itemName))
            {
                DisposeCraftOutputItems(outputItems);
                playObject.SysMsg("制作失败", MsgColor.Red, MsgType.Hint);
                resultCode = 1;
                return false;
            }

            if (!TryGiveCraftOutputItems(playObject, outputItems))
            {
                DisposeCraftOutputItems(outputItems);
                resultCode = 2;
                return false;
            }

            resultCode = 0;
            return true;
        }

        private static bool TryTakeCraftGold(TPlayObject playObject, int craftPrice)
        {
            if (playObject == null)
            {
                return false;
            }

            if (craftPrice <= 0)
            {
                return true;
            }

            if (playObject.m_nGold < craftPrice)
            {
                return false;
            }

            playObject.m_nGold -= craftPrice;
            playObject.GoldChanged();
            return true;
        }

        protected override string GetCSharpNpcFileName()
        {
            if (!string.IsNullOrWhiteSpace(m_sFilePath)
                && !string.Equals(m_sFilePath, M2Share.sMarket_Def, StringComparison.OrdinalIgnoreCase))
            {
                return m_sFilePath.Trim('\\', '/') + "/" + m_sCharName;
            }

            return M2Share.sMarket_Def + "/" + GetMerchantScriptKey();
        }

        public override void Click(TPlayObject PlayObject)
        {
            base.Click(PlayObject);
        }

        protected override void GetVariableText(TPlayObject PlayObject, ref string sMsg, string sVariable)
        {
            string sText;
            base.GetVariableText(PlayObject, ref sMsg, sVariable);
            switch (sVariable)
            {
                case "$PRICERATE":
                    sText = m_nPriceRate.ToString();
                    sMsg = ReplaceVariableText(sMsg, "<$PRICERATE>", sText);
                    break;
                case "$UPGRADEWEAPONFEE":
                    sText = M2Share.g_Config.nUpgradeWeaponPrice.ToString();
                    sMsg = ReplaceVariableText(sMsg, "<$UPGRADEWEAPONFEE>", sText);
                    break;
                case "$USERWEAPON":
                    {
                        if (PlayObject.m_UseItems[Grobal2.U_WEAPON].wIndex != 0)
                        {
                            sText = M2Share.UserEngine.GetStdItemName(PlayObject.m_UseItems[Grobal2.U_WEAPON].wIndex);
                        }
                        else
                        {
                            sText = "无";
                        }
                        sMsg = ReplaceVariableText(sMsg, "<$USERWEAPON>", sText);
                        break;
                    }
            }
        }

        private double GetUserItemPrice(TUserItem UserItem)
        {
            double result;
            GoodItem StdItem;
            double n20;
            int nC;
            int n14;
            var n10 = GetItemPrice(UserItem.wIndex);
            if (n10 > 0)
            {
                StdItem = M2Share.UserEngine.GetStdItem(UserItem.wIndex);
                if (StdItem != null && StdItem.StdMode > 4 && StdItem.DuraMax > 0 && UserItem.DuraMax > 0)
                {
                    if (StdItem.StdMode == 40)// 肉
                    {
                        if (UserItem.Dura <= UserItem.DuraMax)
                        {
                            n20 = n10 / 2.0 / UserItem.DuraMax * (UserItem.DuraMax - UserItem.Dura);
                            n10 = HUtil32._MAX(2, HUtil32.Round(n10 - n20));
                        }
                        else
                        {
                            n10 = n10 + HUtil32.Round(n10 / UserItem.DuraMax * 2.0 * (UserItem.DuraMax - UserItem.Dura));
                        }
                    }
                    if (StdItem.StdMode == 43)
                    {
                        if (UserItem.DuraMax < 10000)
                        {
                            UserItem.DuraMax = 10000;
                        }
                        if (UserItem.Dura <= UserItem.DuraMax)
                        {
                            n20 = n10 / 2.0 / UserItem.DuraMax * (UserItem.DuraMax - UserItem.Dura);
                            n10 = HUtil32._MAX(2, HUtil32.Round(n10 - n20));
                        }
                        else
                        {
                            n10 = n10 + HUtil32.Round(n10 / UserItem.DuraMax * 1.3 * (UserItem.DuraMax - UserItem.Dura));
                        }
                    }
                    if (StdItem.StdMode > 4)
                    {
                        n14 = 0;
                        nC = 0;
                        while (true)
                        {
                            if (StdItem.StdMode == 5 || StdItem.StdMode == 6)
                            {
                                if (nC != 4 || nC != 9)
                                {
                                    if (nC == 6)
                                    {
                                        if (UserItem.btValue[nC] > 10)
                                        {
                                            n14 = n14 + (UserItem.btValue[nC] - 10) * 2;
                                        }
                                    }
                                    else
                                    {
                                        n14 = n14 + UserItem.btValue[nC];
                                    }
                                }
                            }
                            else
                            {
                                n14 += UserItem.btValue[nC];
                            }
                            nC++;
                            if (nC >= 8)
                            {
                                break;
                            }
                        }
                        if (n14 > 0)
                        {
                            n10 = n10 / 5 * n14;
                        }
                        n10 = HUtil32.Round(n10 / StdItem.DuraMax * UserItem.DuraMax);
                        n20 = n10 / 2.0 / UserItem.DuraMax * (UserItem.DuraMax - UserItem.Dura);
                        n10 = HUtil32._MAX(2, HUtil32.Round(n10 - n20));
                    }
                }
            }
            result = n10;
            return result;
        }

        public void ClientBuyItem(TPlayObject PlayObject, string sItemName, int nInt)
        {
            IList<TUserItem> List20;
            TUserItem UserItem;
            GoodItem StdItem;
            int nPrice;
            string sUserItemName;
            var bo29 = false;
            var n1C = 1;
            for (var i = 0; i < m_GoodsList.Count; i++)
            {
                if (bo29)
                {
                    break;
                }
                List20 = m_GoodsList[i];
                UserItem = List20[0];
                StdItem = M2Share.UserEngine.GetStdItem(UserItem.wIndex);
                if (StdItem != null)
                {
                    sUserItemName = ItmUnit.GetItemName(UserItem);
                    if (PlayObject.IsAddWeightAvailable(StdItem.Weight))
                    {
                        if (sUserItemName == sItemName)
                        {
                            for (var j = 0; j < List20.Count; j++)
                            {
                                UserItem = List20[j];
                                if (StdItem.StdMode <= 4 || StdItem.StdMode == 42 || StdItem.StdMode == 31 || UserItem.MakeIndex == nInt)
                                {
                                    var priceResult = ResolveShopBuyPriceResult(PlayObject, UserItem, GetUserItemPrice(UserItem), previewOnly: false);
                                    nPrice = priceResult.TotalPrice;
                                    if (PlayObject.m_nGold >= nPrice && nPrice > 0)
                                    {
                                        if (PlayObject.AddItemToBag(UserItem))
                                        {
                                            PlayObject.m_nGold -= nPrice;
                                            DepositShopPriceTax(priceResult);
                                            PlayObject.SendAddItem(UserItem);
                                            if (StdItem.NeedIdentify == 1)
                                            {
                                                M2Share.AddGameDataLog('9' + "\t" + PlayObject.m_sMapName + "\t" + PlayObject.m_nCurrX + "\t" + PlayObject.m_nCurrY + "\t" + PlayObject.m_sCharName + "\t" + StdItem.Name + "\t" + UserItem.MakeIndex + "\t" + '1' + "\t" + m_sCharName);
                                            }
                                            List20.RemoveAt(j);
                                            if (List20.Count <= 0)
                                            {
                                                m_GoodsList.RemoveAt(i);
                                            }
                                            n1C = 0;
                                        }
                                        else
                                        {
                                            n1C = 2;
                                        }
                                    }
                                    else
                                    {
                                        n1C = 3;
                                    }
                                    bo29 = true;
                                    break;
                                }
                            }
                        }
                    }
                    else
                    {
                        n1C = 2;
                    }
                }
            }
            if (n1C == 0)
            {
                PlayObject.SendMsg(this, Grobal2.RM_BUYITEM_SUCCESS, 0, PlayObject.m_nGold, nInt, 0, "");
            }
            else
            {
                PlayObject.SendMsg(this, Grobal2.RM_BUYITEM_FAIL, 0, n1C, 0, 0, "");
            }
        }

        public void ClientGetDetailGoodsList(TPlayObject PlayObject, string sItemName, int nInt)
        {
            int nItemCount;
            IList<TUserItem> List20;
            TStdItem StdItem = null;
            TClientItem ClientItem = null;
            TOClientItem OClientItem = null;
            var sSendMsg = string.Empty;
            GoodItem Item;
            TUserItem UserItem;
            if (PlayObject.m_nSoftVersionDateEx == 0)
            {
                nItemCount = 0;
                for (var i = 0; i < m_GoodsList.Count; i++)
                {
                    List20 = m_GoodsList[i];
                    UserItem = List20[0];
                    Item = M2Share.UserEngine.GetStdItem(UserItem.wIndex);
                    if (Item != null && Item.Name == sItemName)
                    {
                        if (List20.Count - 1 < nInt)
                        {
                            nInt = HUtil32._MAX(0, List20.Count - 10);
                        }
                        for (var j = List20.Count - 1; j >= 0; j--)
                        {
                            UserItem = List20[j];
                            Item.GetStandardItem(ref StdItem);
                            Item.GetItemAddValue(UserItem, ref StdItem);
                            M2Share.CopyStdItemToOStdItem(StdItem, OClientItem.Item);
                            OClientItem.Dura = UserItem.Dura;
                            OClientItem.DuraMax = (ushort)ResolveShopBuyPrice(PlayObject, UserItem, GetUserItemPrice(UserItem), previewOnly: true);
                            OClientItem.MakeIndex = UserItem.MakeIndex;
                            sSendMsg = sSendMsg + EDcode.EncodeBuffer(OClientItem) + '/';
                            nItemCount++;
                            if (nItemCount >= 10)
                            {
                                break;
                            }
                        }
                        break;
                    }
                }
                PlayObject.SendMsg(this, Grobal2.RM_SENDDETAILGOODSLIST, 0, ObjectId, nItemCount, nInt, sSendMsg);
            }
            else
            {
                nItemCount = 0;
                for (var i = 0; i < m_GoodsList.Count; i++)
                {
                    List20 = m_GoodsList[i];
                    if (List20.Count <= 0)
                    {
                        continue;
                    }
                    UserItem = List20[0];
                    Item = M2Share.UserEngine.GetStdItem(UserItem.wIndex);
                    if (Item != null && Item.Name == sItemName)
                    {
                        if (List20.Count - 1 < nInt)
                        {
                            nInt = HUtil32._MAX(0, List20.Count - 10);
                        }
                        for (var j = List20.Count - 1; j >= 0; j--)
                        {
                            UserItem = List20[j];
                            ClientItem = new TClientItem();
                            Item.GetStandardItem(ref ClientItem.Item);
                            Item.GetItemAddValue(UserItem, ref ClientItem.Item);
                            ClientItem.Dura = UserItem.Dura;
                            ClientItem.DuraMax = (ushort)ResolveShopBuyPrice(PlayObject, UserItem, GetUserItemPrice(UserItem), previewOnly: true);
                            ClientItem.MakeIndex = UserItem.MakeIndex;
                            sSendMsg = sSendMsg + EDcode.EncodeBuffer(ClientItem) + "/";
                            nItemCount++;
                            if (nItemCount >= 10)
                            {
                                break;
                            }
                        }
                        break;
                    }
                }
                PlayObject.SendMsg(this, Grobal2.RM_SENDDETAILGOODSLIST, 0, ObjectId, nItemCount, nInt, sSendMsg);
            }
        }

        public void ClientQuerySellPrice(TPlayObject PlayObject, TUserItem UserItem)
        {
            if (TPlayObject.HasStandardItemBindFlag(UserItem, GoodItem.BindDontSell))
            {
                PlayObject.SendMsg(this, Grobal2.RM_SENDBUYPRICE, 0, 0, 0, 0, "");
                return;
            }

            var nC = ResolveShopSellPrice(PlayObject, UserItem, GetUserItemPrice(UserItem), previewOnly: true);
            if (nC >= 0)
            {
                PlayObject.SendMsg(this, Grobal2.RM_SENDBUYPRICE, 0, nC, 0, 0, "");
            }
            else
            {
                PlayObject.SendMsg(this, Grobal2.RM_SENDBUYPRICE, 0, 0, 0, 0, "");
            }
        }

        private int GetSellItemPrice(double nPrice)
        {
            return HUtil32.Round(nPrice / 2.0);
        }

        private bool ClientSellItem_sub_4A1C84(TUserItem UserItem)
        {
            var result = true;
            var StdItem = M2Share.UserEngine.GetStdItem(UserItem.wIndex);
            if (StdItem != null && (StdItem.StdMode == 25 || StdItem.StdMode == 30))
            {
                if (UserItem.Dura < 4000)
                {
                    result = false;
                }
            }
            return result;
        }

        public bool ClientSellItem(TPlayObject PlayObject, TUserItem UserItem)
        {
            var result = false;
            GoodItem StdItem;
            var priceResult = ResolveShopSellPriceResult(PlayObject, UserItem, GetUserItemPrice(UserItem), previewOnly: false);
            var nPrice = priceResult.TotalPrice;
            if (!PlayObject.CanMoveStandardItem(UserItem, GoodItem.BindDontSell, "出售"))
            {
                PlayObject.SendMsg(this, Grobal2.RM_USERSELLITEM_FAIL, 0, 0, 0, 0, "");
                return result;
            }
            if (nPrice > 0 && ClientSellItem_sub_4A1C84(UserItem))
            {
                if (PlayObject.IncGold(nPrice))
                {
                    DepositShopPriceTax(priceResult);
                    PlayObject.SendMsg(this, Grobal2.RM_USERSELLITEM_OK, 0, PlayObject.m_nGold, 0, 0, "");
                    AddItemToGoodsList(UserItem);
                    StdItem = M2Share.UserEngine.GetStdItem(UserItem.wIndex);
                    if (StdItem.NeedIdentify == 1)
                    {
                        M2Share.AddGameDataLog("10" + "\t" + PlayObject.m_sMapName + "\t" + PlayObject.m_nCurrX + "\t" + PlayObject.m_nCurrY + "\t" + PlayObject.m_sCharName + "\t" + StdItem.Name + "\t" + UserItem.MakeIndex + "\t" + '1' + "\t" + m_sCharName);
                    }
                    result = true;
                }
                else
                {
                    PlayObject.SendMsg(this, Grobal2.RM_USERSELLITEM_FAIL, 0, 0, 0, 0, "");
                }
            }
            else
            {
                PlayObject.SendMsg(this, Grobal2.RM_USERSELLITEM_FAIL, 0, 0, 0, 0, "");
            }
            return result;
        }

        private bool AddItemToGoodsList(TUserItem UserItem)
        {
            var result = false;
            if (UserItem.Dura <= 0)
            {
                return result;
            }
            var ItemList = GetRefillList(UserItem.wIndex);
            if (ItemList == null)
            {
                ItemList = new List<TUserItem>();
                m_GoodsList.Add(ItemList);
            }
            ItemList.Insert(0, UserItem);
            result = true;
            return result;
        }

        public void ClientMakeDrugItem(TPlayObject PlayObject, string sItemName)
        {
            if (m_CraftRecipeOutputItemNames.Count > 0)
            {
                var nResult = 1;
                for (var i = 0; i < m_CraftRecipeOutputItemNames.Count; i++)
                {
                    if (!string.Equals(m_CraftRecipeOutputItemNames[i], sItemName, StringComparison.OrdinalIgnoreCase))
                    {
                        continue;
                    }

                    var craftPrice = GetCraftRecipeGold(sItemName);
                    if (PlayObject.m_nGold < craftPrice)
                    {
                        nResult = 3;
                        break;
                    }

                    if (!HasCraftRecipe(sItemName))
                    {
                        nResult = 4;
                        break;
                    }

                    if (!CanUseCraftRecipe(PlayObject, sItemName))
                    {
                        nResult = 4;
                        break;
                    }

                    var selectedTools = SelectCraftRecipeTools(PlayObject, sItemName);
                    if (selectedTools == null)
                    {
                        nResult = 4;
                        break;
                    }

                    if (TryExecuteCraftRecipe(PlayObject, sItemName, craftPrice, selectedTools, out nResult))
                    {
                        PlayObject.SendMsg(this, Grobal2.RM_MAKEDRUG_SUCCESS, 0, PlayObject.m_nGold, 0, 0, "");
                        return;
                    }

                    break;
                }

                PlayObject.SendMsg(this, Grobal2.RM_MAKEDRUG_FAIL, 0, nResult, 0, 0, "");
                return;
            }

            IList<TUserItem> List1C;
            TUserItem MakeItem;
            GoodItem StdItem;
            var n14 = 1;
            for (var i = 0; i < m_GoodsList.Count; i++)
            {
                List1C = m_GoodsList[i];
                MakeItem = List1C[0];
                StdItem = M2Share.UserEngine.GetStdItem(MakeItem.wIndex);
                if (StdItem != null && StdItem.Name == sItemName)
                {
                    var craftPrice = GetCraftRecipeGold(sItemName);
                    if (PlayObject.m_nGold >= craftPrice)
                    {
                        if (!CanUseCraftRecipe(PlayObject, sItemName))
                        {
                            n14 = 4;
                            break;
                        }

                        var selectedTools = SelectCraftRecipeTools(PlayObject, sItemName);
                        if (selectedTools == null)
                        {
                            n14 = 4;
                            break;
                        }

                        if (TryExecuteCraftRecipe(PlayObject, sItemName, craftPrice, selectedTools, out n14))
                        {
                            n14 = 0;
                            break;
                        }
                    }
                    else
                    {
                        n14 = 3;
                    }
                }
            }
            if (n14 == 0)
            {
                PlayObject.SendMsg(this, Grobal2.RM_MAKEDRUG_SUCCESS, 0, PlayObject.m_nGold, 0, 0, "");
            }
            else
            {
                PlayObject.SendMsg(this, Grobal2.RM_MAKEDRUG_FAIL, 0, n14, 0, 0, "");
            }
        }

        /// <summary>
        /// 客户查询修复所需成本
        /// </summary>
        /// <param name="PlayObject"></param>
        /// <param name="UserItem"></param>
        public void ClientQueryRepairCost(TPlayObject PlayObject, TUserItem UserItem)
        {
            int nRepairPrice;
            var nPrice = GetUserPrice(PlayObject, GetUserItemPrice(UserItem));
            if (nPrice > 0 && UserItem.DuraMax > UserItem.Dura)
            {
                if (UserItem.DuraMax > 0)
                {
                    nRepairPrice = HUtil32.Round(((double)(nPrice / 3) / UserItem.DuraMax) * (UserItem.DuraMax - UserItem.Dura));
                }
                else
                {
                    nRepairPrice = nPrice;
                }
                if (PlayObject.m_sScriptLable == M2Share.sSUPERREPAIR)
                {
                    if (m_boS_repair)
                    {
                        nRepairPrice = nRepairPrice * M2Share.g_Config.nSuperRepairPriceRate;
                    }
                    else
                    {
                        nRepairPrice = -1;
                    }
                }
                else
                {
                    if (!m_boRepair)
                    {
                        nRepairPrice = -1;
                    }
                }
                PlayObject.SendMsg(this, Grobal2.RM_SENDREPAIRCOST, 0, nRepairPrice, 0, 0, "");
            }
            else
            {
                PlayObject.SendMsg(this, Grobal2.RM_SENDREPAIRCOST, 0, -1, 0, 0, "");
            }
        }

        /// <summary>
        /// 修理物品
        /// </summary>
        /// <param name="PlayObject"></param>
        /// <param name="UserItem"></param>
        /// <returns></returns>
        public bool ClientRepairItem(TPlayObject PlayObject, TUserItem UserItem)
        {
            int nRepairPrice;
            var result = false;
            var boCanRepair = true;
            if (PlayObject.m_sScriptLable == M2Share.sSUPERREPAIR && !m_boS_repair)
            {
                boCanRepair = false;
            }
            if (PlayObject.m_sScriptLable != M2Share.sSUPERREPAIR && !m_boRepair)
            {
                boCanRepair = false;
            }
            if (PlayObject.m_sScriptLable == "@fail_s_repair")
            {
                SendMsgToUser(PlayObject, "对不起!我不能帮你修理这个物品。\\ \\ \\<返回/@main>");
                PlayObject.SendMsg(this, Grobal2.RM_USERREPAIRITEM_FAIL, 0, 0, 0, 0, "");
                return result;
            }
            var nPrice = GetUserPrice(PlayObject, GetUserItemPrice(UserItem));
            if (PlayObject.m_sScriptLable == M2Share.sSUPERREPAIR)
            {
                nPrice = nPrice * M2Share.g_Config.nSuperRepairPriceRate;
            }
            GoodItem StdItem = M2Share.UserEngine.GetStdItem(UserItem.wIndex);
            if (StdItem != null)
            {
                var repairBindFlag = PlayObject.m_sScriptLable == M2Share.sSUPERREPAIR
                    ? GoodItem.BindDontRepair | GoodItem.BindNoSpecialRepair
                    : GoodItem.BindDontRepair;
                if ((StdItem.BindMode & repairBindFlag) != 0)
                {
                    PlayObject.CanMoveStandardItem(UserItem, GoodItem.BindDontRepair, "修理");
                    if (PlayObject.m_sScriptLable == M2Share.sSUPERREPAIR)
                    {
                        PlayObject.CanMoveStandardItem(UserItem, GoodItem.BindNoSpecialRepair, "特殊修理");
                    }
                    PlayObject.SendMsg(this, Grobal2.RM_USERREPAIRITEM_FAIL, 0, 0, 0, 0, "");
                    return result;
                }
                if (boCanRepair && nPrice > 0 && UserItem.DuraMax > UserItem.Dura && StdItem.StdMode != 43)
                {
                    if (UserItem.DuraMax > 0)
                    {
                        nRepairPrice = HUtil32.Round(((nPrice / 3) / UserItem.DuraMax) * (UserItem.DuraMax - UserItem.Dura));
                    }
                    else
                    {
                        nRepairPrice = nPrice;
                    }
                    if (PlayObject.DecGold(nRepairPrice))
                    {
                        if (m_boCastle || M2Share.g_Config.boGetAllNpcTax)
                        {
                            if (m_Castle != null)
                            {
                                m_Castle.IncRateGold(nRepairPrice);
                            }
                            else if (M2Share.g_Config.boGetAllNpcTax)
                            {
                                M2Share.CastleManager.IncRateGold(M2Share.g_Config.nUpgradeWeaponPrice);
                            }
                        }
                        if (PlayObject.m_sScriptLable == M2Share.sSUPERREPAIR)
                        {
                            UserItem.Dura = UserItem.DuraMax;
                            PlayObject.SendMsg(this, Grobal2.RM_USERREPAIRITEM_OK, 0, PlayObject.m_nGold, UserItem.Dura, UserItem.DuraMax, "");
                            GotoLable(PlayObject, M2Share.sSUPERREPAIROK, false);
                        }
                        else
                        {
                            UserItem.DuraMax -= (ushort)((UserItem.DuraMax - UserItem.Dura) / M2Share.g_Config.nRepairItemDecDura);
                            UserItem.Dura = UserItem.DuraMax;
                            PlayObject.SendMsg(this, Grobal2.RM_USERREPAIRITEM_OK, 0, PlayObject.m_nGold, UserItem.Dura, UserItem.DuraMax, "");
                            GotoLable(PlayObject, M2Share.sREPAIROK, false);
                        }
                        result = true;
                    }
                    else
                    {
                        PlayObject.SendMsg(this, Grobal2.RM_USERREPAIRITEM_FAIL, 0, 0, 0, 0, "");
                    }
                }
                else
                {
                    PlayObject.SendMsg(this, Grobal2.RM_USERREPAIRITEM_FAIL, 0, 0, 0, 0, "");
                }
            }
            return result;
        }

        public override void ClearScript()
        {
            m_boBuy = false;
            m_boSell = false;
            m_boMakeDrug = false;
            m_boPrices = false;
            m_boStorage = false;
            m_boGetback = false;
            m_boUpgradenow = false;
            m_boGetBackupgnow = false;
            m_boRepair = false;
            m_boS_repair = false;
            m_boSendmsg = false;
            m_boGetMarry = false;
            m_boGetMaster = false;
            m_boUseItemName = false;
            m_boOffLineMsg = false;
            m_boYBDeal = false;
            m_CraftRecipeOutputItemNames?.Clear();
            m_UsedItemTypeList?.Clear();
            m_CSharpShopQuestIndexList?.Clear();
            base.ClearScript();
        }

        private void LoadUpgradeList()
        {
            for (var i = 0; i < m_UpgradeWeaponList.Count; i++)
            {
                m_UpgradeWeaponList[i] = null;
            }
            m_UpgradeWeaponList.Clear();
            try
            {
                M2Share.LocalDB.LoadUpgradeWeaponRecord(GetMerchantScriptKey(), m_UpgradeWeaponList);
            }
            catch
            {
                M2Share.MainOutMessage("Failure in loading upgradinglist - " + m_sCharName);
            }
        }

        /// <summary>
        /// 设置挂机留言信息
        /// </summary>
        /// <param name="PlayObject"></param>
        /// <param name="sMsg"></param>
        protected void SetOffLineMsg(TPlayObject PlayObject, string sMsg)
        {
            PlayObject.m_sOffLineLeaveword = sMsg;
        }

        protected override void SendCustemMsg(TPlayObject PlayObject, string sMsg)
        {
            base.SendCustemMsg(PlayObject, sMsg);
        }

        /// <summary>
        /// 清除临时文件，包括交易库存，价格表
        /// </summary>
        public void ClearData()
        {
            TUserItem UserItem;
            IList<TUserItem> ItemList;
            TItemPrice ItemPrice;
            const string sExceptionMsg = "[Exception] TMerchant::ClearData";
            try
            {
                for (var i = 0; i < m_GoodsList.Count; i++)
                {
                    ItemList = m_GoodsList[i];
                    for (var j = 0; j < ItemList.Count; j++)
                    {
                        UserItem = ItemList[j];
                        Dispose(UserItem);
                    }
                }
                m_GoodsList.Clear();
                for (var i = 0; i < m_ItemPriceList.Count; i++)
                {
                    ItemPrice = m_ItemPriceList[i];
                    Dispose(ItemPrice);
                }
                m_ItemPriceList.Clear();
                SaveNPCData();
            }
            catch (Exception e)
            {
                M2Share.ErrorMessage(sExceptionMsg);
                M2Share.ErrorMessage(e.Message);
            }
        }

        private void ChangeUseItemName(TPlayObject PlayObject, string sLabel, string sItemName)
        {
            if (!PlayObject.m_boChangeItemNameFlag)
            {
                return;
            }
            PlayObject.m_boChangeItemNameFlag = false;
            var sWhere = sLabel.Substring(M2Share.sUSEITEMNAME.Length, sLabel.Length - M2Share.sUSEITEMNAME.Length);
            var btWhere = (byte)HUtil32.Str_ToInt(sWhere, -1);
            if (btWhere >= PlayObject.m_UseItems.GetLowerBound(0) && btWhere <= PlayObject.m_UseItems.GetUpperBound(0))
            {
                var UserItem = PlayObject.m_UseItems[btWhere];
                if (UserItem.wIndex == 0)
                {
                    var sMsg = format(M2Share.g_sYourUseItemIsNul, M2Share.GetUseItemName(btWhere));
                    PlayObject.SendMsg(this, Grobal2.RM_MENU_OK, 0, PlayObject.ObjectId, 0, 0, sMsg);
                    return;
                }
                if (UserItem.btValue[13] == 1)
                {
                    M2Share.ItemUnit.DelCustomItemName(UserItem.MakeIndex, UserItem.wIndex);
                }
                if (!string.IsNullOrEmpty(sItemName))
                {
                    M2Share.ItemUnit.AddCustomItemName(UserItem.MakeIndex, UserItem.wIndex, sItemName);
                    UserItem.btValue[13] = 1;
                }
                else
                {
                    M2Share.ItemUnit.DelCustomItemName(UserItem.MakeIndex, UserItem.wIndex);
                    UserItem.btValue[13] = 0;
                }
                M2Share.ItemUnit.SaveCustomItemName();
                PlayObject.SendMsg(PlayObject, Grobal2.RM_SENDUSEITEMS, 0, 0, 0, 0, "");
                PlayObject.SendMsg(this, Grobal2.RM_MENU_OK, 0, PlayObject.ObjectId, 0, 0, "");
            }
        }

        private void DisPose(object obj)
        {
            obj = null;
        }
    }
}
