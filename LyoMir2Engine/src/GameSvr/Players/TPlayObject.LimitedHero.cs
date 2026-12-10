using GameSvr.Scripting;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using SystemModule;

namespace GameSvr
{
    public partial class TPlayObject
    {
        private static readonly int[] LimitedHeroWizardAttackMagicPriority =
        {
            SpellsDef.SKILL_SNOWWIND,
            SpellsDef.SKILL_FIREBOOM,
            SpellsDef.SKILL_GROUPLIGHTENING,
            SpellsDef.SKILL_LIGHTFLOWER,
            SpellsDef.SKILL_EARTHFIRE,
            SpellsDef.SKILL_47,
            SpellsDef.SKILL_45,
            SpellsDef.SKILL_44,
            SpellsDef.SKILL_KILLUNDEAD,
            SpellsDef.SKILL_SHOOTLIGHTEN,
            SpellsDef.SKILL_FIRE,
            SpellsDef.SKILL_LIGHTENING,
            SpellsDef.SKILL_FIREBALL2,
            SpellsDef.SKILL_FIREBALL
        };

        private static readonly int[] LimitedHeroWizardDefenceMagicPriority =
        {
            SpellsDef.SKILL_SHIELD
        };

        private static readonly int[] LimitedHeroWizardRepulseMagicPriority =
        {
            SpellsDef.SKILL_FIREWIND
        };

        private static readonly int[] LimitedHeroTaoistAttackMagicPriority =
        {
            SpellsDef.SKILL_GROUPAMYOUNSUL,
            SpellsDef.SKILL_AMYOUNSUL,
            SpellsDef.SKILL_FIRECHARM
        };

        private static readonly int[] LimitedHeroTaoistHealingMagicPriority =
        {
            SpellsDef.SKILL_BIGHEALLING,
            SpellsDef.SKILL_HEALLING
        };

        private static readonly int[] LimitedHeroTaoistSummonMagicPriority =
        {
            SpellsDef.SKILL_SINSU,
            SpellsDef.SKILL_SKELLETON
        };

        private static readonly int[] LimitedHeroTaoistDefenceMagicPriority =
        {
            SpellsDef.SKILL_HANGMAJINBUB,
            SpellsDef.SKILL_DEJIWONHO
        };

        private static readonly int[] LimitedHeroTaoistCloakMagicPriority =
        {
            SpellsDef.SKILL_BIGCLOAK,
            SpellsDef.SKILL_CLOAK
        };

        private static readonly int[] LimitedHeroWarriorAttackMagicPriority =
        {
            SpellsDef.SKILL_GROUPDEDING
        };

        private static readonly int[] EmptyLimitedHeroAttackMagicPriority = Array.Empty<int>();
        private const int LegacyHeroProtectHpIndex = 7;
        private const int LegacyHeroProtectMpIndex = 8;
        private const int LegacyHeroProtectSpecialIndex = 9;
        private const int LegacyHeroProtectSpecialOnMpLowIndex = 11;
        private const int LimitedHeroDefaultSupplyPercent = 88;
        private const int LimitedHeroDefaultSupplyInterval = 4000;
        private const int LimitedHeroDefaultSpecialSupplyInterval = 1000;
        private const int LimitedHeroSupplyTypeHp = 1;
        private const int LimitedHeroSupplyTypeMp = 2;
        private const int LimitedHeroSupplyTypeSpecial = 3;
        private const int LimitedHeroSupplyPackageCount = 6;
        private const int LimitedHeroSupplyPackageAniCountHp = 1;
        private const int LimitedHeroSupplyPackageAniCountMp = 2;
        private const int LimitedHeroSupplyPackageAniCountSpecial = 3;
        private const int LimitedHeroPickupRange = 12;
        private const int LimitedHeroPickupInterval = 100;
        private const int LimitedHeroPickupCombatPriorityBias = 2;
        private const int LimitedHeroPathSearchRange = 18;
        private const int LimitedHeroWizardFireWallInterval = 10000;
        private const int LimitedHeroWizardKillUndeadInterval = 10000;
        private const int LimitedHeroWizardLineAttackRange = 4;
        private const int LimitedHeroWarriorFireSwordInterval = 9000;
        private const int LimitedHeroWarriorPowerHitInterval = 3000;
        private const int LimitedHeroWarriorGroupDeDingInterval = 3000;
        private const int LimitedHeroWarriorMooteBoInterval = 3000;
        private const int LimitedHeroWarriorMooteBoLongInterval = 10000;
        private const int LimitedHeroWarriorMooteBoCautionHpPercent = 60;
        private const int LimitedHeroWarriorErgumRange = 2;
        private const int LegacyHeroJointAttackCooldown = 3000;
        private const int LegacyHeroAngryValueRecoverInterval = 1000;

        private enum LegacyHeroBagFailure
        {
            General,
            HeroBagFull,
            OwnerBagFull,
            ItemRejected
        }

        public bool ClientOpenLimitedHeroPanel()
        {
            if (m_boGhost)
            {
                return false;
            }

            var payload = BuildLimitedHeroPanelPayload();
            SendLimitedHeroDefMessage(Grobal2.SM_LIMITEDHERO_PANEL, ObjectId, 0, 0, 0, payload);
            ClientQueryLimitedHeroDetail();
            return true;
        }

        public bool ClientQueryLimitedHeroDetail()
        {
            if (m_boGhost)
            {
                return false;
            }

            var payload = BuildLimitedHeroDetailPayload();
            SendLimitedHeroDefMessage(Grobal2.SM_LIMITEDHERO_DETAIL, ObjectId, 0, 0, 0, payload);
            return true;
        }

        public bool ClientLimitedHeroCreate()
        {
            return ClientLimitedHeroAction("Create", api => api.CreateHero(this));
        }

        public bool ClientLimitedHeroSeal()
        {
            return ClientLimitedHeroAction("Seal", api => api.SealHero(this));
        }

        public bool ClientLimitedHeroDelete()
        {
            return ClientLimitedHeroAction("Delete", api => api.DeleteHero(this));
        }

        public bool ClientLimitedHeroRevive()
        {
            return ClientLimitedHeroAction("Revive", api => api.ReviveHero(this));
        }

        public bool ClientLimitedHeroPutBag(string payload)
        {
            return ClientLimitedHeroItemAction("PutBag", () =>
            {
                if (!TryParseLimitedHeroInt(payload, 0, out var makeIndex)
                    || !TryGetAttachedLimitedHero(out var hero)
                    || !TryFindLimitedHeroBagItem(this, makeIndex, out var item, out var bagIndex))
                {
                    return false;
                }

                if (!CanMoveStandardItem(item, GoodItem.BindNoHero, "给英雄使用"))
                {
                    return false;
                }

                if (!HasLimitedHeroBagSpace(hero))
                {
                    SysMsg("英雄背包空间不足。", MsgColor.Red, MsgType.Hint);
                    return false;
                }

                m_ItemList.RemoveAt(bagIndex);
                hero.m_ItemList.Add(item);
                hero.WeightChanged();
                return true;
            });
        }

        public bool ClientLimitedHeroEquip(string payload)
        {
            return ClientLimitedHeroItemAction("Equip", () =>
            {
                if (!TryParseLimitedHeroInt(payload, 0, out var makeIndex)
                    || !TryParseLimitedHeroInt(payload, 1, out var slot)
                    || slot < 0
                    || slot >= TLimitedHeroData.LegacyHeroUseItemSlotCount
                    || !TryGetAttachedLimitedHero(out var hero)
                    || !TryFindLimitedHeroBagItem(this, makeIndex, out var item, out var bagIndex))
                {
                    return false;
                }

                var stdItem = M2Share.UserEngine?.GetStdItem(item.wIndex);
                if (stdItem == null
                    || !CanMoveStandardItem(item, GoodItem.BindNoHero, "给英雄使用")
                    || !M2Share.CheckUserItems(slot, stdItem)
                    || !CanLimitedHeroTakeOnItem(hero, (byte)slot, item, stdItem, bagIndex))
                {
                    return false;
                }

                var takeOffItem = hero.m_UseItems[slot];
                if (takeOffItem != null && takeOffItem.wIndex > 0 && !CanLimitedHeroTakeOffItem(hero, (byte)slot, takeOffItem))
                {
                    return false;
                }

                if (takeOffItem != null && takeOffItem.wIndex > 0 && !HasLimitedHeroBagSpace(hero))
                {
                    SysMsg("英雄背包空间不足，无法替换装备。", MsgColor.Red, MsgType.Hint);
                    return false;
                }

                m_ItemList.RemoveAt(bagIndex);
                if (takeOffItem != null && takeOffItem.wIndex > 0)
                {
                    hero.m_ItemList.Add(takeOffItem);
                }

                if (IsLimitedHeroDurabilityLockMode(stdItem) && item.btValue[8] != 0)
                {
                    item.btValue[8] = 0;
                }

                hero.m_UseItems[slot] = item;
                hero.ApplyBindOnEquip(stdItem, item);
                RefreshLimitedHeroAbilities(hero);
                return true;
            });
        }

        public bool ClientLimitedHeroTakeBack(string payload)
        {
            return ClientLimitedHeroItemAction("TakeBack", () =>
            {
                var parts = SplitLimitedHeroPayload(payload);
                if (parts.Length == 0 || !TryGetAttachedLimitedHero(out var hero))
                {
                    return false;
                }

                if (IsLimitedHeroPayloadKind(parts[0], "Equip"))
                {
                    if (!TryParseLimitedHeroInt(parts, 1, out var slot) || slot < 0 || slot >= TLimitedHeroData.LegacyHeroUseItemSlotCount)
                    {
                        return false;
                    }

                    var item = hero.m_UseItems[slot];
                    if (item == null || item.wIndex <= 0 || item.MakeIndex <= 0 || !CanLimitedHeroTakeOffItem(hero, (byte)slot, item))
                    {
                        return false;
                    }

                    if (!AddItemToBag(item))
                    {
                        SysMsg("背包空间不足，无法取回英雄装备。", MsgColor.Red, MsgType.Hint);
                        return false;
                    }

                    hero.m_UseItems[slot] = null;
                    RefreshLimitedHeroAbilities(hero);
                    return true;
                }

                var makeIndexPosition = IsLimitedHeroPayloadKind(parts[0], "Bag") ? 1 : 0;
                if (!TryParseLimitedHeroInt(parts, makeIndexPosition, out var makeIndex)
                    || !TryFindLimitedHeroBagItem(hero, makeIndex, out var itemFromBag, out var bagIndex))
                {
                    return false;
                }

                if (!AddItemToBag(itemFromBag))
                {
                    SysMsg("背包空间不足，无法取回英雄背包物品。", MsgColor.Red, MsgType.Hint);
                    return false;
                }

                hero.m_ItemList.RemoveAt(bagIndex);
                hero.WeightChanged();
                return true;
            });
        }

        public bool ClientQueryLegacyHeroBagItems()
        {
            if (m_boGhost)
            {
                return false;
            }

            SendLimitedHeroRawMessage(
                Grobal2.SM_HEROBAGITEMS,
                ObjectId,
                0,
                0,
                GetLegacyHeroBagSize(),
                BuildLegacyHeroBagItemsPayload(GetLimitedHeroBagItemsForLegacy()));
            return true;
        }

        public bool ClientQueryLegacyHeroUseItems()
        {
            if (m_boGhost)
            {
                return false;
            }

            SendLimitedHeroRawMessage(
                Grobal2.SM_HEROUSEITEMS,
                ObjectId,
                0,
                0,
                0,
                BuildLegacyHeroUseItemsPayload(GetLimitedHeroUseItemsForLegacy()));
            return true;
        }

        public bool ClientQueryLegacyHeroMagics()
        {
            if (m_boGhost)
            {
                return false;
            }

            var payload = BuildLegacyHeroMagicPayload(out var count);
            if (count == 0)
            {
                payload = "/";
            }

            SendLimitedHeroRawMessage(
                Grobal2.SM_HEROMYMAGICS,
                ObjectId,
                0,
                0,
                count,
                payload);
            return true;
        }

        public bool ClientLegacyHeroPutBag(int makeIndex, string itemName)
        {
            try
            {
                if (TryLegacyHeroPutBag(makeIndex, itemName, out var failure))
                {
                    SendLimitedHeroDefMessage(Grobal2.SM_ADDITEMTOHEROBAG, ObjectId, 0, 0, 0, string.Empty);
                    return true;
                }

                SendLegacyHeroExchangeFail(failure);
                return false;
            }
            catch (Exception ex)
            {
                M2Share.MainOutMessage("[LimitedHero] 旧客户端英雄放入背包失败 player=" + (m_sCharName ?? string.Empty)
                    + " error=" + ex.Message);
                SendLegacyHeroExchangeFail(LegacyHeroBagFailure.ItemRejected);
                return false;
            }
        }

        public bool ClientLegacyHeroTakeBack(int makeIndex, string itemName)
        {
            try
            {
                if (TryLegacyHeroTakeBack(makeIndex, itemName, out var failure))
                {
                    SendLimitedHeroDefMessage(Grobal2.SM_GETITEMFROMHEROBAG, ObjectId, 0, 0, 0, string.Empty);
                    return true;
                }

                SendLegacyHeroExchangeFail(failure);
                return false;
            }
            catch (Exception ex)
            {
                M2Share.MainOutMessage("[LimitedHero] 旧客户端英雄取回物品失败 player=" + (m_sCharName ?? string.Empty)
                    + " error=" + ex.Message);
                SendLegacyHeroExchangeFail(LegacyHeroBagFailure.OwnerBagFull);
                return false;
            }
        }

        public bool ClientLegacyHeroTakeOn(int makeIndex, int slot, string itemName)
        {
            try
            {
                if (TryLegacyHeroTakeOn(makeIndex, slot, itemName))
                {
                    SendLimitedHeroDefMessage(Grobal2.SM_HEROTAKEON_OK, ObjectId, slot, 0, 0, string.Empty);
                    return true;
                }

                SendLimitedHeroDefMessage(Grobal2.SM_HEROTAKEON_FAIL, ObjectId, slot, 0, 0, string.Empty);
                return false;
            }
            catch (Exception ex)
            {
                M2Share.MainOutMessage("[LimitedHero] 旧客户端英雄穿戴失败 player=" + (m_sCharName ?? string.Empty)
                    + " error=" + ex.Message);
                SendLimitedHeroDefMessage(Grobal2.SM_HEROTAKEON_FAIL, ObjectId, slot, 0, 0, string.Empty);
                return false;
            }
        }

        public bool ClientLegacyHeroTakeOff(int makeIndex, int slot, string itemName)
        {
            try
            {
                if (TryLegacyHeroTakeOff(makeIndex, slot, itemName))
                {
                    SendLimitedHeroDefMessage(Grobal2.SM_HEROTAKEOFF_OK, ObjectId, slot, 0, 0, string.Empty);
                    return true;
                }

                SendLimitedHeroDefMessage(Grobal2.SM_HEROTAKEOFF_FAIL, ObjectId, slot, 0, 0, string.Empty);
                return false;
            }
            catch (Exception ex)
            {
                M2Share.MainOutMessage("[LimitedHero] 旧客户端英雄取下装备失败 player=" + (m_sCharName ?? string.Empty)
                    + " error=" + ex.Message);
                SendLimitedHeroDefMessage(Grobal2.SM_HEROTAKEOFF_FAIL, ObjectId, slot, 0, 0, string.Empty);
                return false;
            }
        }

        public bool ClientLegacyHeroEat(int makeIndex, int itemType, int unbindItem)
        {
            try
            {
                if (TryLegacyHeroEat(makeIndex, out var restoreDura))
                {
                    SendLimitedHeroDefMessage(Grobal2.SM_HEROEAT_OK, makeIndex, itemType, 0, unbindItem, string.Empty);
                    return true;
                }

                SendLimitedHeroDefMessage(Grobal2.SM_HEROEAT_FAIL, makeIndex, itemType, restoreDura, unbindItem, string.Empty);
                return false;
            }
            catch (Exception ex)
            {
                M2Share.MainOutMessage("[LimitedHero] 旧客户端英雄使用物品失败 player=" + (m_sCharName ?? string.Empty)
                    + " error=" + ex.Message);
                SendLimitedHeroDefMessage(Grobal2.SM_HEROEAT_FAIL, makeIndex, itemType, 0, unbindItem, string.Empty);
                return false;
            }
        }

        public bool ClientLegacyHeroMagicKeyChange(int magicId, int key)
        {
            if (magicId <= 0)
            {
                return false;
            }

            var legacyKey = ClampLegacyHeroMagicKey(key);
            if (TryGetAttachedLimitedHero(out var hero)
                && TryUpdateLegacyHeroMagicKey(hero.m_MagicList, (ushort)magicId, legacyKey))
            {
                return true;
            }

            var snapshot = LimitedHeroSnapshots.GetRecallSnapshot(this);
            if (snapshot != null && TryUpdateLegacyHeroMagicKey(snapshot.Magic, (ushort)magicId, legacyKey))
            {
                LimitedHeroSnapshots.Upsert(this, snapshot);
                return true;
            }

            SysMsg("英雄技能快捷键修改失败，未找到对应英雄技能。", MsgColor.Red, MsgType.Hint);
            return false;
        }

        public bool ClientLegacyHeroDropItem(int makeIndex, int dropCount, string itemName)
        {
            try
            {
                if (TryLegacyHeroDropItem(makeIndex, dropCount, itemName, out var responseItemName))
                {
                    SendLimitedHeroDefMessage(Grobal2.SM_HERODROPITEM_SUCCESS, makeIndex, 0, 0, 0, responseItemName);
                    return true;
                }

                SendLimitedHeroDefMessage(Grobal2.SM_HERODROPITEM_FAIL, makeIndex, 0, 0, 0, responseItemName);
                return false;
            }
            catch (Exception ex)
            {
                M2Share.MainOutMessage("[LimitedHero] 旧客户端英雄丢弃物品失败 player=" + (m_sCharName ?? string.Empty)
                    + " error=" + ex.Message);
                SendLimitedHeroDefMessage(Grobal2.SM_HERODROPITEM_FAIL, makeIndex, 0, 0, 0, itemName ?? string.Empty);
                return false;
            }
        }

        public bool ClientLegacyHeroSetTarget(int targetObjectId, int targetX, int targetY)
        {
            try
            {
                if (TryLegacyHeroSetTarget(targetObjectId, targetX, targetY, out var failMessage))
                {
                    return true;
                }

                if (!string.IsNullOrWhiteSpace(failMessage))
                {
                    SysMsg(failMessage, MsgColor.Red, MsgType.Hint);
                }

                LogUnsupportedLegacyHeroControl("SetTarget", targetObjectId, targetX, targetY, 0, failMessage);
                return false;
            }
            catch (Exception ex)
            {
                M2Share.MainOutMessage("[LimitedHero] 旧客户端英雄目标/守护处理失败 player=" + (m_sCharName ?? string.Empty)
                    + " error=" + ex.Message);
                return false;
            }
        }

        public bool ClientLegacyHeroRecallSlave()
        {
            try
            {
                if (TryLegacyHeroRecallSlave(out var recalledCount))
                {
                    M2Share.MainOutMessage("[LimitedHero] 旧客户端英雄召回宠物已处理 player=" + (m_sCharName ?? string.Empty)
                        + " count=" + recalledCount.ToString(CultureInfo.InvariantCulture));
                    return true;
                }

                SysMsg("英雄没有可召回的宠物。", MsgColor.Red, MsgType.Hint);
                LogUnsupportedLegacyHeroControl("RecallSlave", 0, 0, 0, 0, "no attached hero slave");
                return false;
            }
            catch (Exception ex)
            {
                M2Share.MainOutMessage("[LimitedHero] 旧客户端英雄召回宠物失败 player=" + (m_sCharName ?? string.Empty)
                    + " error=" + ex.Message);
                return false;
            }
        }

        public bool ClientLegacyHeroJointAttack()
        {
            try
            {
                if (TryLegacyHeroJointAttack(out var magicId, out var targetObjectId, out var damage, out var failMessage))
                {
                    SysMsg("英雄合击已触发。", MsgColor.Green, MsgType.Hint);
                    M2Share.MainOutMessage("[LimitedHero] 旧客户端英雄合击已触发 player=" + (m_sCharName ?? string.Empty)
                        + " magic=" + magicId.ToString(CultureInfo.InvariantCulture)
                        + " target=" + targetObjectId.ToString(CultureInfo.InvariantCulture)
                        + " damage=" + damage.ToString(CultureInfo.InvariantCulture));
                    return true;
                }

                if (!string.IsNullOrWhiteSpace(failMessage))
                {
                    SysMsg(failMessage, MsgColor.Red, MsgType.Hint);
                }

                LogUnsupportedLegacyHeroControl("JointAttack", 0, 0, 0, 0, failMessage);
                return false;
            }
            catch (Exception ex)
            {
                M2Share.MainOutMessage("[LimitedHero] 旧客户端英雄合击请求失败 player=" + (m_sCharName ?? string.Empty)
                    + " error=" + ex.Message);
                return false;
            }
        }

        internal string BuildLegacyHeroBagItemsPayloadForValidation()
        {
            return BuildLegacyHeroBagItemsPayload(GetLimitedHeroBagItemsForLegacy());
        }

        internal string BuildLegacyHeroUseItemsPayloadForValidation()
        {
            return BuildLegacyHeroUseItemsPayload(GetLimitedHeroUseItemsForLegacy());
        }

        internal string BuildLegacyHeroMagicPayloadForValidation()
        {
            return BuildLegacyHeroMagicPayload(out _);
        }

        private bool ClientLimitedHeroAction(string action, Func<ScriptApi, bool> execute)
        {
            var ok = false;
            try
            {
                ok = execute(new ScriptApi());
            }
            catch (Exception ex)
            {
                SendLimitedHeroFail(action, ex.Message);
                return false;
            }

            if (!ok)
            {
                SendLimitedHeroFail(action, "受限英雄操作未完成。");
                return false;
            }

            SendLimitedHeroDefMessage(Grobal2.SM_LIMITEDHERO_RESULT, ObjectId, 1, 0, 0, SanitizeLimitedHeroField(action) + "|OK");
            ClientOpenLimitedHeroPanel();
            return true;
        }

        private bool ClientLimitedHeroItemAction(string action, Func<bool> execute)
        {
            var ok = false;
            try
            {
                ok = execute();
            }
            catch (Exception ex)
            {
                SendLimitedHeroFail(action, ex.Message);
                return false;
            }

            if (!ok)
            {
                SendLimitedHeroFail(action, "受限英雄物品操作未完成。");
                return false;
            }

            SendLimitedHeroDefMessage(Grobal2.SM_LIMITEDHERO_RESULT, ObjectId, 1, 0, 0, SanitizeLimitedHeroField(action) + "|OK");
            RefreshLimitedHeroOwnerBag();
            ClientOpenLimitedHeroPanel();
            return true;
        }

        private string BuildLimitedHeroPanelPayload()
        {
            if (TryGetAttachedLimitedHero(out var hero))
            {
                return BuildLimitedHeroPayload(
                    "Online",
                    hero.m_sCharName,
                    hero.m_btJob,
                    hero.m_Abil,
                    sealedState: false,
                    CountHeroItems(hero.m_UseItems),
                    CountHeroItems(hero.m_ItemList),
                    hero.m_MagicList?.Count ?? 0);
            }

            var snapshot = LimitedHeroSnapshots.GetRecallSnapshot(this);
            if (snapshot != null)
            {
                return BuildLimitedHeroPayload(
                    snapshot.boSealed ? "Sealed" : "Offline",
                    snapshot.sHeroName,
                    snapshot.btJob,
                    snapshot.Abil,
                    snapshot.boSealed,
                    CountHeroItems(snapshot.HumItems),
                    CountHeroItems(snapshot.BagItems),
                    CountHeroMagics(snapshot.Magic));
            }

            return string.Join("|", "None", string.Empty, string.Empty, "0", "0", "0", "0", "0", "0", "0", "0", "0");
        }

        internal string BuildLimitedHeroPanelPayloadForValidation()
        {
            return BuildLimitedHeroPanelPayload();
        }

        internal string BuildLimitedHeroDetailPayloadForValidation()
        {
            return BuildLimitedHeroDetailPayload();
        }

        internal string BuildLimitedHeroProtectionPayloadForValidation()
        {
            return BuildLimitedHeroProtectionPayload();
        }

        internal bool ApplyLimitedHeroProtectionPayloadForValidation(string payload)
        {
            return TryApplyLimitedHeroProtectionPayload(payload, out _);
        }

        internal bool RunLimitedHeroAiForValidation()
        {
            return RunLimitedHeroAi();
        }

        internal bool CancelHeroForcePeaceMode(int seconds)
        {
            if (seconds < 0 || !TryGetAttachedLimitedHero(out var hero))
            {
                return false;
            }

            var now = HUtil32.GetTickCount();
            ProcessLimitedHeroForcePeaceCancelTimer(hero, now);
            if (m_dwLimitedHeroForcePeaceCancelTick <= 0)
            {
                m_boLimitedHeroForcePeaceRestoreNoAttack = hero.m_boNoAttackMode;
            }

            m_dwLimitedHeroForcePeaceCancelTick = Math.Max(
                m_dwLimitedHeroForcePeaceCancelTick,
                CalculateLimitedHeroForcePeaceCancelExpireTick(seconds, now));
            hero.m_boNoAttackMode = false;
            return true;
        }

        private string BuildLimitedHeroProtectionPayload()
        {
            return string.Join("|",
                "LegacyHeroProtectHpIndex=" + LegacyHeroProtectHpIndex.ToString(CultureInfo.InvariantCulture),
                "LegacyHeroProtectMpIndex=" + LegacyHeroProtectMpIndex.ToString(CultureInfo.InvariantCulture),
                "LegacyHeroProtectSpecialIndex=" + LegacyHeroProtectSpecialIndex.ToString(CultureInfo.InvariantCulture),
                "LegacyHeroProtectSpecialOnMpLowIndex=" + LegacyHeroProtectSpecialOnMpLowIndex.ToString(CultureInfo.InvariantCulture),
                "HeroRenewHPIsAuto=" + FormatLimitedHeroProtectionBool(m_boLimitedHeroProtectionHpEnabled),
                "HeroRenewMPIsAuto=" + FormatLimitedHeroProtectionBool(m_boLimitedHeroProtectionMpEnabled),
                "HeroRenewSpecialIsAuto=" + FormatLimitedHeroProtectionBool(m_boLimitedHeroProtectionSpecialEnabled),
                "RenewSpecialIsAuto_MP=" + FormatLimitedHeroProtectionBool(m_boLimitedHeroProtectionSpecialOnMpLow),
                "HeroRenewHPPercent=" + m_nLimitedHeroProtectionHpPercent.ToString(CultureInfo.InvariantCulture),
                "HeroRenewMPPercent=" + m_nLimitedHeroProtectionMpPercent.ToString(CultureInfo.InvariantCulture),
                "HeroRenewSpecialPercent=" + m_nLimitedHeroProtectionSpecialPercent.ToString(CultureInfo.InvariantCulture),
                "HeroRenewHPTime=" + m_nLimitedHeroProtectionHpInterval.ToString(CultureInfo.InvariantCulture),
                "HeroRenewMPTime=" + m_nLimitedHeroProtectionMpInterval.ToString(CultureInfo.InvariantCulture),
                "HeroRenewSpecialTime=" + m_nLimitedHeroProtectionSpecialInterval.ToString(CultureInfo.InvariantCulture));
        }

        private bool TryApplyLimitedHeroProtectionPayload(string payload, out string error)
        {
            error = string.Empty;
            if (string.IsNullOrWhiteSpace(payload))
            {
                error = "empty protection payload";
                return false;
            }

            var parts = payload.Split('|');
            for (var i = 0; i < parts.Length; i++)
            {
                var pair = parts[i].Split(new[] { '=' }, 2);
                if (pair.Length != 2)
                {
                    error = "invalid protection entry";
                    return false;
                }

                var key = pair[0].Trim();
                var value = pair[1].Trim();
                switch (key)
                {
                    case "HeroRenewHPIsAuto":
                        if (!TryParseLimitedHeroProtectionBool(value, out m_boLimitedHeroProtectionHpEnabled))
                        {
                            error = key;
                            return false;
                        }
                        break;
                    case "HeroRenewMPIsAuto":
                        if (!TryParseLimitedHeroProtectionBool(value, out m_boLimitedHeroProtectionMpEnabled))
                        {
                            error = key;
                            return false;
                        }
                        break;
                    case "HeroRenewSpecialIsAuto":
                        if (!TryParseLimitedHeroProtectionBool(value, out m_boLimitedHeroProtectionSpecialEnabled))
                        {
                            error = key;
                            return false;
                        }
                        break;
                    case "RenewSpecialIsAuto_MP":
                        if (!TryParseLimitedHeroProtectionBool(value, out m_boLimitedHeroProtectionSpecialOnMpLow))
                        {
                            error = key;
                            return false;
                        }
                        break;
                    case "HeroRenewHPPercent":
                        if (!TryParseLimitedHeroProtectionPercent(value, out m_nLimitedHeroProtectionHpPercent))
                        {
                            error = key;
                            return false;
                        }
                        break;
                    case "HeroRenewMPPercent":
                        if (!TryParseLimitedHeroProtectionPercent(value, out m_nLimitedHeroProtectionMpPercent))
                        {
                            error = key;
                            return false;
                        }
                        break;
                    case "HeroRenewSpecialPercent":
                        if (!TryParseLimitedHeroProtectionPercent(value, out m_nLimitedHeroProtectionSpecialPercent))
                        {
                            error = key;
                            return false;
                        }
                        break;
                    case "HeroRenewHPTime":
                        if (!TryParseLimitedHeroProtectionInterval(value, out m_nLimitedHeroProtectionHpInterval))
                        {
                            error = key;
                            return false;
                        }
                        break;
                    case "HeroRenewMPTime":
                        if (!TryParseLimitedHeroProtectionInterval(value, out m_nLimitedHeroProtectionMpInterval))
                        {
                            error = key;
                            return false;
                        }
                        break;
                    case "HeroRenewSpecialTime":
                        if (!TryParseLimitedHeroProtectionInterval(value, out m_nLimitedHeroProtectionSpecialInterval))
                        {
                            error = key;
                            return false;
                        }
                        break;
                    case "LegacyHeroProtectHpIndex":
                    case "LegacyHeroProtectMpIndex":
                    case "LegacyHeroProtectSpecialIndex":
                    case "LegacyHeroProtectSpecialOnMpLowIndex":
                        break;
                    default:
                        error = key;
                        return false;
                }
            }

            return true;
        }

        private static string FormatLimitedHeroProtectionBool(bool value)
        {
            return value ? "1" : "0";
        }

        private static bool TryParseLimitedHeroProtectionBool(string value, out bool result)
        {
            if (string.Equals(value, "1", StringComparison.Ordinal)
                || string.Equals(value, "true", StringComparison.OrdinalIgnoreCase))
            {
                result = true;
                return true;
            }

            if (string.Equals(value, "0", StringComparison.Ordinal)
                || string.Equals(value, "false", StringComparison.OrdinalIgnoreCase))
            {
                result = false;
                return true;
            }

            result = false;
            return false;
        }

        private static bool TryParseLimitedHeroProtectionPercent(string value, out int result)
        {
            if (!int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var parsed))
            {
                result = LimitedHeroDefaultSupplyPercent;
                return false;
            }

            result = Math.Clamp(parsed, 1, 100);
            return true;
        }

        private static bool TryParseLimitedHeroProtectionInterval(string value, out int result)
        {
            if (!int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var parsed))
            {
                result = LimitedHeroDefaultSupplyInterval;
                return false;
            }

            result = Math.Clamp(parsed, 0, 600000);
            return true;
        }

        private static int CalculateLimitedHeroForcePeaceCancelExpireTick(int seconds, int now)
        {
            if (seconds == 0)
            {
                return int.MaxValue;
            }

            var expireTick = (long)now + (long)seconds * 1000;
            return expireTick >= int.MaxValue ? int.MaxValue : (int)expireTick;
        }

        private void ProcessLimitedHeroForcePeaceCancelTimer(TPlayObject hero, int now)
        {
            if (m_dwLimitedHeroForcePeaceCancelTick <= 0
                || m_dwLimitedHeroForcePeaceCancelTick == int.MaxValue
                || now <= m_dwLimitedHeroForcePeaceCancelTick)
            {
                return;
            }

            m_dwLimitedHeroForcePeaceCancelTick = 0;
            if (hero != null && m_boLimitedHeroForcePeaceRestoreNoAttack)
            {
                hero.m_boNoAttackMode = true;
            }

            m_boLimitedHeroForcePeaceRestoreNoAttack = false;
        }

        private bool RunLimitedHeroAi()
        {
            if (m_Master != null || m_boDeath || m_boGhost || !TryGetAttachedLimitedHero(out var hero))
            {
                return false;
            }

            var now = HUtil32.GetTickCount();
            ProcessLimitedHeroForcePeaceCancelTimer(hero, now);
            if (!CanRunLimitedHeroAi(hero))
            {
                return false;
            }

            ProcessLimitedHeroAngryRecover(hero, now);

            if (EnsureLimitedHeroNearOwner(hero))
            {
                return true;
            }

            if (hero.RunScriptAutoPickItem())
            {
                return true;
            }

            if (TryRunLimitedHeroSupplyAi(hero, now))
            {
                return true;
            }

            var target = ResolveLimitedHeroAiTarget(hero);
            if (TrySelectLimitedHeroSupportMagic(hero, target, now, out var supportMagic, out var supportTarget, out var supportX, out var supportY)
                && TryCastLimitedHeroSupportMagic(hero, target, supportMagic, supportTarget, supportX, supportY, now))
            {
                return true;
            }

            if (!m_boLimitedHeroGuardPointActive
                && TryRunLimitedHeroPickupAi(hero, now, target))
            {
                return true;
            }

            if (target != null)
            {
                hero.SetTargetCreat(target);
                hero.m_nTargetX = target.m_nCurrX;
                hero.m_nTargetY = target.m_nCurrY;
                m_boLimitedHeroGuardPointActive = false;
                return RunLimitedHeroTargetAi(hero, target);
            }

            return RunLimitedHeroGuardOrFollowAi(hero);
        }

        private bool CanRunLimitedHeroAi(TPlayObject hero)
        {
            return hero != null
                && hero.m_Master == this
                && hero.m_PEnvir != null
                && !hero.m_boDeath
                && !hero.m_boGhost
                && !hero.m_boNoAttackMode
                && hero.m_wStatusTimeArr[Grobal2.POISON_STONE] == 0;
        }

        private void ProcessLimitedHeroAngryRecover(TPlayObject hero, int now)
        {
            ProcessLimitedHeroAngryRecoverReductionTimer(now);
            if (!TryGetLegacyHeroFireDragonHeart(hero, out var fireDragonHeart, out _))
            {
                return;
            }

            var maxEnergy = Math.Max(1, (int)fireDragonHeart.DuraMax);
            if (fireDragonHeart.Dura >= maxEnergy)
            {
                return;
            }

            if (m_dwLimitedHeroAngryRecoverTick == 0)
            {
                m_dwLimitedHeroAngryRecoverTick = now;
                return;
            }

            var elapsed = unchecked(now - m_dwLimitedHeroAngryRecoverTick);
            if (elapsed < 0)
            {
                m_dwLimitedHeroAngryRecoverTick = now;
                return;
            }

            if (elapsed < GetLimitedHeroAngryRecoverInterval())
            {
                return;
            }

            var newEnergy = Math.Min(maxEnergy, (int)fireDragonHeart.Dura + 1);
            if (newEnergy == fireDragonHeart.Dura)
            {
                m_dwLimitedHeroAngryRecoverTick = now;
                return;
            }

            fireDragonHeart.Dura = (ushort)newEnergy;
            m_dwLimitedHeroAngryRecoverTick = now;
            SendLegacyHeroAngryValueChange(fireDragonHeart);
            LimitedHeroSnapshots.Upsert(this, LimitedHeroSnapshots.Capture(this, hero, sealedState: false));
        }

        private void ProcessLimitedHeroAngryRecoverReductionTimer(int now)
        {
            if (m_nLimitedHeroAngryRecoverIntervalReduction <= 0)
            {
                m_nLimitedHeroAngryRecoverIntervalReduction = 0;
                m_dwLimitedHeroAngryRecoverReductionExpireTick = 0;
                return;
            }

            if (m_dwLimitedHeroAngryRecoverReductionExpireTick == 0
                || m_dwLimitedHeroAngryRecoverReductionExpireTick == int.MaxValue
                || unchecked(now - m_dwLimitedHeroAngryRecoverReductionExpireTick) <= 0)
            {
                return;
            }

            m_nLimitedHeroAngryRecoverIntervalReduction = 0;
            m_dwLimitedHeroAngryRecoverReductionExpireTick = 0;
        }

        private int GetLimitedHeroAngryRecoverInterval()
        {
            return Math.Max(
                1,
                LegacyHeroAngryValueRecoverInterval - Math.Max(0, m_nLimitedHeroAngryRecoverIntervalReduction));
        }

        private bool TryRunLimitedHeroSupplyAi(TPlayObject hero, int now)
        {
            if (hero?.m_ItemList == null
                || hero.m_WAbil == null
                || !hero.m_boCanUseItem)
            {
                return false;
            }

            var needsHpSupply = NeedsLimitedHeroHpSupply(hero);
            var needsMpSupply = NeedsLimitedHeroMpSupply(hero);
            var canFallbackToSpecial = false;
            if (needsHpSupply && CanRunLimitedHeroSupplyType(LimitedHeroSupplyTypeHp, now))
            {
                if (TryConsumeLimitedHeroSupplyItem(hero, LimitedHeroSupplyTypeHp, now))
                {
                    return true;
                }

                canFallbackToSpecial = true;
            }

            if (needsMpSupply && CanRunLimitedHeroSupplyType(LimitedHeroSupplyTypeMp, now))
            {
                if (TryConsumeLimitedHeroSupplyItem(hero, LimitedHeroSupplyTypeMp, now))
                {
                    return true;
                }

                canFallbackToSpecial = m_boLimitedHeroProtectionSpecialOnMpLow;
            }

            return CanRunLimitedHeroSupplyType(LimitedHeroSupplyTypeSpecial, now)
                && NeedsLimitedHeroSpecialSupply(hero, canFallbackToSpecial)
                && TryConsumeLimitedHeroSupplyItem(hero, LimitedHeroSupplyTypeSpecial, now);
        }

        private bool TryConsumeLimitedHeroSupplyItem(TPlayObject hero, int supplyType, int now)
        {
            if (!TrySelectLimitedHeroSupplyItem(hero, supplyType, out var item, out var stdItem))
            {
                return false;
            }

            var makeIndex = item.MakeIndex;
            var stdMode = stdItem.StdMode;
            if (!TryLegacyHeroEat(makeIndex, out _))
            {
                return false;
            }

            SendLimitedHeroDefMessage(Grobal2.SM_HEROEAT_OK, makeIndex, 0, 0, stdMode, string.Empty);
            m_nLimitedHeroAiSupplyCount++;
            m_nLimitedHeroAiLastSupplyMakeIndex = makeIndex;
            m_nLimitedHeroAiLastSupplyStdMode = stdMode;
            m_nLimitedHeroAiLastSupplyType = supplyType;
            if (supplyType == LimitedHeroSupplyTypeSpecial)
            {
                m_dwLimitedHeroAiSpecialSupplyTick = now;
            }
            else
            {
                m_dwLimitedHeroAiSupplyTick = now;
            }

            m_dwLimitedHeroAiTick = now;
            return true;
        }

        private bool TrySelectLimitedHeroSupplyItem(
            TPlayObject hero,
            int supplyType,
            out TUserItem item,
            out GoodItem stdItem)
        {
            item = null;
            stdItem = null;
            if (hero?.m_ItemList == null || M2Share.UserEngine == null)
            {
                return false;
            }

            if (TrySelectLimitedHeroRegularSupplyItem(hero, supplyType, out item, out stdItem))
            {
                return true;
            }

            return TrySelectLimitedHeroSupplyPackageItem(hero, supplyType, out item, out stdItem);
        }

        private bool TrySelectLimitedHeroRegularSupplyItem(
            TPlayObject hero,
            int supplyType,
            out TUserItem item,
            out GoodItem stdItem)
        {
            item = null;
            stdItem = null;
            var bestValue = int.MaxValue;
            for (var i = hero.m_ItemList.Count - 1; i >= 0; i--)
            {
                var candidate = hero.m_ItemList[i];
                if (candidate == null || candidate.MakeIndex <= 0 || candidate.wIndex <= 0)
                {
                    continue;
                }

                var candidateStdItem = M2Share.UserEngine.GetStdItem(candidate.wIndex);
                if (!CanUseLimitedHeroSupplyItem(hero, candidate, candidateStdItem, supplyType))
                {
                    continue;
                }

                var value = GetLimitedHeroSupplyItemValue(supplyType, candidateStdItem);
                if (value <= 0 || value >= bestValue)
                {
                    continue;
                }

                item = candidate;
                stdItem = candidateStdItem;
                bestValue = value;
            }

            return item != null && stdItem != null;
        }

        private bool TrySelectLimitedHeroSupplyPackageItem(
            TPlayObject hero,
            int supplyType,
            out TUserItem item,
            out GoodItem stdItem)
        {
            item = null;
            stdItem = null;
            if (!HasLimitedHeroUnbindPackageSpace(hero)
                || !TryGetLimitedHeroSupplyPackageAniCount(supplyType, out var packageAniCount))
            {
                return false;
            }

            for (var i = hero.m_ItemList.Count - 1; i >= 0; i--)
            {
                var candidate = hero.m_ItemList[i];
                if (candidate == null || candidate.MakeIndex <= 0 || candidate.wIndex <= 0)
                {
                    continue;
                }

                var candidateStdItem = M2Share.UserEngine.GetStdItem(candidate.wIndex);
                if (!CanUseLimitedHeroSupplyPackageItem(hero, candidate, candidateStdItem, packageAniCount))
                {
                    continue;
                }

                item = candidate;
                stdItem = candidateStdItem;
                return true;
            }

            return false;
        }

        private bool CanUseLimitedHeroSupplyItem(TPlayObject hero, TUserItem item, GoodItem stdItem, int supplyType)
        {
            var shape = supplyType == LimitedHeroSupplyTypeSpecial ? 1 : 0;
            return hero != null
                && item != null
                && stdItem != null
                && stdItem.StdMode == 0
                && stdItem.Shape == shape
                && !HasStandardItemBindFlag(item, GoodItem.BindNoHero)
                && hero.CheckItemBindUse(item);
        }

        private static int GetLimitedHeroSupplyItemValue(int supplyType, GoodItem stdItem)
        {
            if (stdItem == null)
            {
                return 0;
            }

            switch (supplyType)
            {
                case LimitedHeroSupplyTypeHp:
                case LimitedHeroSupplyTypeSpecial:
                    return stdItem.Ac;
                case LimitedHeroSupplyTypeMp:
                    return stdItem.Mac;
                default:
                    return 0;
            }
        }

        private bool CanUseLimitedHeroSupplyPackageItem(
            TPlayObject hero,
            TUserItem item,
            GoodItem stdItem,
            int packageAniCount)
        {
            return hero != null
                && item != null
                && stdItem != null
                && stdItem.StdMode == 31
                && stdItem.AniCount == packageAniCount
                && !string.IsNullOrWhiteSpace(ClientUseItems_GetUnbindItemName(stdItem.Shape))
                && !HasStandardItemBindFlag(item, GoodItem.BindNoHero)
                && hero.CheckItemBindUse(item);
        }

        private static bool TryGetLimitedHeroSupplyPackageAniCount(int supplyType, out int packageAniCount)
        {
            switch (supplyType)
            {
                case LimitedHeroSupplyTypeHp:
                    packageAniCount = LimitedHeroSupplyPackageAniCountHp;
                    return true;
                case LimitedHeroSupplyTypeMp:
                    packageAniCount = LimitedHeroSupplyPackageAniCountMp;
                    return true;
                case LimitedHeroSupplyTypeSpecial:
                    packageAniCount = LimitedHeroSupplyPackageAniCountSpecial;
                    return true;
                default:
                    packageAniCount = 0;
                    return false;
            }
        }

        private static bool HasLimitedHeroUnbindPackageSpace(TPlayObject hero)
        {
            return hero?.m_ItemList != null
                && hero.m_ItemList.Count + LimitedHeroSupplyPackageCount - 1 <= Grobal2.MAXBAGITEM;
        }

        private bool CanRunLimitedHeroSupplyType(int supplyType, int now)
        {
            var interval = GetLimitedHeroSupplyInterval(supplyType);
            var lastTick = supplyType == LimitedHeroSupplyTypeSpecial
                ? m_dwLimitedHeroAiSpecialSupplyTick
                : m_dwLimitedHeroAiSupplyTick;
            return lastTick == 0 || now - lastTick >= interval;
        }

        private int GetLimitedHeroSupplyInterval(int supplyType)
        {
            switch (supplyType)
            {
                case LimitedHeroSupplyTypeHp:
                    return Math.Max(0, m_nLimitedHeroProtectionHpInterval);
                case LimitedHeroSupplyTypeMp:
                    return Math.Max(0, m_nLimitedHeroProtectionMpInterval);
                case LimitedHeroSupplyTypeSpecial:
                    return Math.Max(0, m_nLimitedHeroProtectionSpecialInterval);
                default:
                    return LimitedHeroDefaultSupplyInterval;
            }
        }

        private bool NeedsLimitedHeroHpSupply(TPlayObject hero)
        {
            return m_boLimitedHeroProtectionHpEnabled
                && IsLimitedHeroAbilityBelowPercent(hero?.m_WAbil?.HP ?? 0, hero?.m_WAbil?.MaxHP ?? 0, m_nLimitedHeroProtectionHpPercent);
        }

        private bool NeedsLimitedHeroMpSupply(TPlayObject hero)
        {
            return m_boLimitedHeroProtectionMpEnabled
                && IsLimitedHeroAbilityBelowPercent(hero?.m_WAbil?.MP ?? 0, hero?.m_WAbil?.MaxMP ?? 0, m_nLimitedHeroProtectionMpPercent);
        }

        private bool NeedsLimitedHeroSpecialSupply(TPlayObject hero, bool fallbackFromRegular)
        {
            return m_boLimitedHeroProtectionSpecialEnabled
                && (fallbackFromRegular
                    || IsLimitedHeroAbilityBelowPercent(hero?.m_WAbil?.HP ?? 0, hero?.m_WAbil?.MaxHP ?? 0, m_nLimitedHeroProtectionSpecialPercent)
                    || m_boLimitedHeroProtectionSpecialOnMpLow
                    && IsLimitedHeroAbilityBelowPercent(hero?.m_WAbil?.MP ?? 0, hero?.m_WAbil?.MaxMP ?? 0, m_nLimitedHeroProtectionSpecialPercent));
        }

        private static bool IsLimitedHeroAbilityBelowPercent(int current, int max, int percent)
        {
            return max > 0
                && current < max
                && (long)Math.Max(0, current) * 100 < (long)max * Math.Clamp(percent, 1, 100);
        }

        private bool TryRunLimitedHeroPickupAi(TPlayObject hero, int now, TBaseObject combatTarget)
        {
            if (hero?.m_PEnvir == null
                || hero.m_ItemList == null
                || m_dwLimitedHeroAiPickupTick != 0 && now - m_dwLimitedHeroAiPickupTick < LimitedHeroPickupInterval)
            {
                return false;
            }

            if (TryPickupLimitedHeroCurrentItem(hero, now))
            {
                return true;
            }

            if (now - hero.m_dwWalkTick < Math.Max(250, hero.m_nWalkSpeed)
                || !TryFindLimitedHeroPickupItem(hero, now, out var targetX, out var targetY, out var itemDistanceScore)
                || !ShouldLimitedHeroPrioritizePickup(hero, combatTarget, itemDistanceScore))
            {
                return false;
            }

            return MoveLimitedHeroToward(hero, targetX, targetY, now);
        }

        private bool TryPickupLimitedHeroCurrentItem(TPlayObject hero, int now)
        {
            var mapItem = hero?.m_PEnvir?.GetItem(hero.m_nCurrX, hero.m_nCurrY);
            if (!CanLimitedHeroAutoPickupMapItem(hero, mapItem, now))
            {
                return false;
            }

            var makeIndex = mapItem.UserItem?.MakeIndex ?? 0;
            var itemX = hero.m_nCurrX;
            var itemY = hero.m_nCurrY;
            if (!hero.ClientPickUpItem())
            {
                return false;
            }

            m_nLimitedHeroAiPickupCount++;
            m_nLimitedHeroAiLastPickupMakeIndex = makeIndex;
            m_nLimitedHeroAiLastPickupX = itemX;
            m_nLimitedHeroAiLastPickupY = itemY;
            m_dwLimitedHeroAiPickupTick = now;
            m_dwLimitedHeroAiTick = now;
            return true;
        }

        private bool TryFindLimitedHeroPickupItem(
            TPlayObject hero,
            int now,
            out short targetX,
            out short targetY,
            out int itemDistanceScore)
        {
            targetX = 0;
            targetY = 0;
            itemDistanceScore = int.MaxValue;
            if (hero?.m_PEnvir == null)
            {
                return false;
            }

            for (var range = 1; range <= LimitedHeroPickupRange; range++)
            {
                for (var dx = -range; dx <= range; dx++)
                {
                    for (var dy = -range; dy <= range; dy++)
                    {
                        if (Math.Max(Math.Abs(dx), Math.Abs(dy)) != range)
                        {
                            continue;
                        }

                        var x = hero.m_nCurrX + dx;
                        var y = hero.m_nCurrY + dy;
                        if (!IsLegacyHeroCoordinateInMap(hero, x, y))
                        {
                            continue;
                        }

                        var mapItem = hero.m_PEnvir.GetItem(x, y);
                        if (!CanLimitedHeroAutoPickupMapItem(hero, mapItem, now))
                        {
                            continue;
                        }

                        if (!CanLimitedHeroReachPickupCell(hero, (short)x, (short)y))
                        {
                            RecordLimitedHeroPickupFilterSkip(mapItem);
                            continue;
                        }

                        var score = dx * dx + dy * dy;
                        if (score >= itemDistanceScore)
                        {
                            continue;
                        }

                        targetX = (short)x;
                        targetY = (short)y;
                        itemDistanceScore = score;
                    }
                }
            }

            return itemDistanceScore < int.MaxValue;
        }

        private static bool CanLimitedHeroReachPickupCell(TPlayObject hero, short x, short y)
        {
            if (hero?.m_PEnvir == null || !IsLegacyHeroCoordinateInMap(hero, x, y))
            {
                return false;
            }

            if (GetLimitedHeroDistance(hero, x, y) <= 1)
            {
                return hero.m_PEnvir.CanWalkEx(x, y, false);
            }

            return TryFindLimitedHeroPathStep(hero, x, y, out _, out _);
        }

        private static bool ShouldLimitedHeroPrioritizePickup(TPlayObject hero, TBaseObject combatTarget, int itemDistanceScore)
        {
            if (combatTarget == null)
            {
                return true;
            }

            var targetDistanceScore = GetLimitedHeroDistanceScore(hero, combatTarget.m_nCurrX, combatTarget.m_nCurrY);
            return itemDistanceScore + LimitedHeroPickupCombatPriorityBias < targetDistanceScore;
        }

        private bool CanLimitedHeroAutoPickupMapItem(TPlayObject hero, MapItem mapItem, int now)
        {
            if (hero?.m_PEnvir == null || mapItem == null || string.IsNullOrWhiteSpace(mapItem.Name))
            {
                return false;
            }

            if (mapItem.NoAutoRangePickItem)
            {
                RecordLimitedHeroPickupFilterSkip(mapItem);
                return false;
            }

            var legacyHasPickupPermission = mapItem.CanBePickedUpBy(hero, now, M2Share.g_Config.dwFloorItemCanPickUpTime);
            if (!legacyHasPickupPermission)
            {
                var ownershipRequest = new PlayerItemPickupCheckRequest(mapItem, legacyHasPickupPermission: false, legacyCanGain: true);
                if (!CanLimitedHeroAutoPickupByHook(hero, ownershipRequest))
                {
                    RecordLimitedHeroPickupFilterSkip(mapItem);
                    return false;
                }

                if (!ownershipRequest.IgnoreOwnership)
                {
                    RecordLimitedHeroPickupFilterSkip(mapItem);
                    return false;
                }
            }

            var legacyCanGain = false;
            if (mapItem.Name.Equals(Grobal2.sSTRING_GOLDNAME, StringComparison.OrdinalIgnoreCase))
            {
                legacyCanGain = hero.m_nGold + mapItem.Count <= M2Share.g_Config.nHumanMaxGold;
                if (!legacyCanGain)
                {
                    RecordLimitedHeroPickupFilterSkip(mapItem);
                    return false;
                }

                var goldRequest = new PlayerItemPickupCheckRequest(mapItem, legacyHasPickupPermission, legacyCanGain);
                if (!CanLimitedHeroAutoPickupByHook(hero, goldRequest))
                {
                    RecordLimitedHeroPickupFilterSkip(mapItem);
                    return false;
                }

                return true;
            }

            if (mapItem.UserItem == null || mapItem.UserItem.wIndex <= 0 || M2Share.UserEngine == null)
            {
                RecordLimitedHeroPickupFilterSkip(mapItem);
                return false;
            }

            var stdItem = M2Share.UserEngine.GetStdItem(mapItem.UserItem.wIndex);
            legacyCanGain = stdItem != null
                && hero.IsEnoughBag()
                && hero.IsAddWeightAvailable(M2Share.UserEngine.GetStdItemWeight(mapItem.UserItem.wIndex));
            if (!legacyCanGain)
            {
                RecordLimitedHeroPickupFilterSkip(mapItem);
                return false;
            }

            var pickupRequest = new PlayerItemPickupCheckRequest(mapItem, legacyHasPickupPermission, legacyCanGain);
            if (!CanLimitedHeroAutoPickupByHook(hero, pickupRequest))
            {
                RecordLimitedHeroPickupFilterSkip(mapItem);
                return false;
            }

            return true;
        }

        private static bool CanLimitedHeroAutoPickupByHook(TPlayObject hero, PlayerItemPickupCheckRequest pickupRequest)
        {
            if (hero == null || pickupRequest == null)
            {
                return false;
            }

            var pickupHookResult = M2Share.CSharpScriptManager?.TryHandlePlayerItemPickupCheck(hero, pickupRequest) ?? ScriptHookResult.Continue;
            return pickupHookResult != ScriptHookResult.Cancel;
        }

        private void RecordLimitedHeroPickupFilterSkip(MapItem mapItem)
        {
            m_nLimitedHeroAiPickupFilterSkipCount++;
            m_nLimitedHeroAiLastPickupFilterMakeIndex = mapItem?.UserItem?.MakeIndex ?? 0;
        }

        private bool EnsureLimitedHeroNearOwner(TPlayObject hero)
        {
            if (hero?.m_PEnvir == null || m_PEnvir == null)
            {
                return false;
            }

            if (hero.m_PEnvir == m_PEnvir && GetLimitedHeroDistance(hero, m_nCurrX, m_nCurrY) <= 18)
            {
                return false;
            }

            var targetX = m_nCurrX;
            var targetY = m_nCurrY;
            GetBackPosition(ref targetX, ref targetY);
            if (!IsLegacyHeroCoordinateInMapForOwner(targetX, targetY) || !m_PEnvir.CanWalk(targetX, targetY, true))
            {
                targetX = m_nCurrX;
                targetY = m_nCurrY;
            }

            hero.SpaceMove(m_PEnvir.sMapName, targetX, targetY, 1);
            hero.m_nTargetX = targetX;
            hero.m_nTargetY = targetY;
            m_nLimitedHeroAiMoveCount++;
            m_dwLimitedHeroAiTick = HUtil32.GetTickCount();
            return true;
        }

        private TBaseObject ResolveLimitedHeroAiTarget(TPlayObject hero)
        {
            if (CanLegacyHeroAttackTarget(hero, hero.m_TargetCret, out _))
            {
                return hero.m_TargetCret;
            }

            hero.m_TargetCret = null;
            if (m_boLimitedHeroGuardPointActive)
            {
                return null;
            }

            if (CanLegacyHeroAttackTarget(hero, m_TargetCret, out _)
                && GetLimitedHeroDistance(hero, m_TargetCret.m_nCurrX, m_TargetCret.m_nCurrY) <= 12)
            {
                return m_TargetCret;
            }

            return null;
        }

        private bool RunLimitedHeroTargetAi(TPlayObject hero, TBaseObject target)
        {
            var now = HUtil32.GetTickCount();
            AssignLimitedHeroSlaveTargets(hero, target, now);
            var distance = GetLimitedHeroDistance(hero, target.m_nCurrX, target.m_nCurrY);
            if (TrySelectLimitedHeroAttackMagic(hero, target, distance, now, out var attackMagic)
                && TryCastLimitedHeroAttackMagic(hero, target, attackMagic, now))
            {
                return true;
            }

            if (TryMoveLimitedHeroToLineAttackPosition(hero, target, now))
            {
                return true;
            }

            if (TryRunLimitedHeroWarriorAttackSkill(hero, target, now, out var waitingForWarriorHit))
            {
                return true;
            }

            if (TryRunLimitedHeroWarriorMooteBo(hero, target, now))
            {
                return true;
            }

            if (waitingForWarriorHit)
            {
                return false;
            }

            var attackDir = hero.m_btDirection;
            if (hero.GetAttackDir(target, ref attackDir))
            {
                if (!CanLimitedHeroAttackNow(hero, now))
                {
                    return false;
                }

                var hpBefore = target.m_WAbil?.HP ?? 0;
                hero.AttackDir(target, 0, attackDir);
                hero.m_dwHitTick = now;
                hero.m_dwAttackTick = now;
                RecordLimitedHeroAttackAi(target, hpBefore, now);
                return true;
            }

            if (now - hero.m_dwWalkTick < Math.Max(250, hero.m_nWalkSpeed))
            {
                return false;
            }

            return MoveLimitedHeroToward(hero, target.m_nCurrX, target.m_nCurrY, now);
        }

        private bool TryRunLimitedHeroWarriorAttackSkill(TPlayObject hero, TBaseObject target, int now, out bool waitingForHit)
        {
            waitingForHit = false;
            if (!TrySelectLimitedHeroWarriorAttackMode(hero, target, now, out var hitMode, out var attackDir))
            {
                return false;
            }

            if (!CanLimitedHeroAttackNow(hero, now))
            {
                waitingForHit = true;
                return false;
            }

            if (hitMode == 7)
            {
                hero.m_boFireHitSkill = true;
            }
            else if (hitMode == 3)
            {
                hero.m_boPowerHit = true;
                hero.m_dwLimitedHeroAiWarriorPowerHitTick = now;
            }

            var hpBefore = target.m_WAbil?.HP ?? 0;
            hero.AttackDir(target, hitMode, attackDir);
            hero.m_dwHitTick = now;
            hero.m_dwAttackTick = now;
            RecordLimitedHeroAttackAi(target, hpBefore, now);
            return true;
        }

        private void RecordLimitedHeroAttackAi(TBaseObject target, int hpBefore, int now)
        {
            m_nLimitedHeroAiAttackCount++;
            m_nLimitedHeroAiLastTargetId = target?.ObjectId ?? 0;
            m_nLimitedHeroAiLastDamage = Math.Max(0, hpBefore - (target?.m_WAbil?.HP ?? hpBefore));
            m_dwLimitedHeroAiTick = now;
        }

        private static bool CanLimitedHeroAttackNow(TPlayObject hero, int now)
        {
            return hero != null && now - hero.m_dwHitTick >= Math.Max(500, hero.m_nNextHitTime);
        }

        private static bool TrySelectLimitedHeroWarriorAttackMode(
            TPlayObject hero,
            TBaseObject target,
            int now,
            out short hitMode,
            out byte attackDir)
        {
            hitMode = 0;
            attackDir = hero?.m_btDirection ?? 0;
            if (hero == null
                || target == null
                || hero.m_btJob != M2Share.jWarr
                || hero.m_PEnvir == null
                || target.m_PEnvir != hero.m_PEnvir
                || target.m_boDeath
                || target.m_boGhost)
            {
                return false;
            }

            var meleeDir = hero.m_btDirection;
            var canMeleeHit = hero.GetAttackDir(target, ref meleeDir);
            if (canMeleeHit && CanLimitedHeroUseWarriorFireSword(hero, now))
            {
                hitMode = 7;
                attackDir = meleeDir;
                return true;
            }

            if (canMeleeHit && CanLimitedHeroUseWarriorHalfMoon(hero))
            {
                hitMode = 5;
                attackDir = meleeDir;
                return true;
            }

            if (CanLimitedHeroUseWarriorErgum(hero)
                && TryGetLimitedHeroWarriorErgumAttackDirection(hero, target, canMeleeHit, meleeDir, out var ergumDir))
            {
                hitMode = 4;
                attackDir = ergumDir;
                return true;
            }

            if (canMeleeHit && CanLimitedHeroUseWarriorPowerHit(hero, now))
            {
                hitMode = 3;
                attackDir = meleeDir;
                return true;
            }

            return false;
        }

        private static bool TryGetLimitedHeroWarriorErgumAttackDirection(
            TPlayObject hero,
            TBaseObject target,
            bool canMeleeHit,
            byte meleeDir,
            out byte attackDir)
        {
            attackDir = meleeDir;
            if (hero == null || target == null)
            {
                return false;
            }

            if (canMeleeHit)
            {
                return true;
            }

            attackDir = hero.m_btDirection;
            return hero.GetAttackDir(target, LimitedHeroWarriorErgumRange, ref attackDir);
        }

        private static bool CanLimitedHeroUseWarriorFireSword(TPlayObject hero, int now)
        {
            return TryFindReadyLimitedHeroWarriorMagic(hero, SpellsDef.SKILL_FIRESWORD, out _)
                && now - hero.m_dwLatestFireHitTick > LimitedHeroWarriorFireSwordInterval;
        }

        private static bool CanLimitedHeroUseWarriorHalfMoon(TPlayObject hero)
        {
            return TryFindReadyLimitedHeroWarriorMagic(hero, SpellsDef.SKILL_BANWOL, out _)
                && hero.m_WAbil.MP > 0
                && CountLimitedHeroProperTargetsAround(hero, hero.m_nCurrX, hero.m_nCurrY, 1) > 1;
        }

        private static bool CanLimitedHeroUseWarriorErgum(TPlayObject hero)
        {
            return TryFindReadyLimitedHeroWarriorMagic(hero, SpellsDef.SKILL_ERGUM, out _);
        }

        private static bool CanLimitedHeroUseWarriorPowerHit(TPlayObject hero, int now)
        {
            return TryFindReadyLimitedHeroWarriorMagic(hero, SpellsDef.SKILL_YEDO, out _)
                && now - hero.m_dwLimitedHeroAiWarriorPowerHitTick >= LimitedHeroWarriorPowerHitInterval;
        }

        private bool TryRunLimitedHeroWarriorMooteBo(TPlayObject hero, TBaseObject target, int now)
        {
            if (!CanLimitedHeroUseWarriorMooteBo(hero, target, now, out var magic, out var attackDir))
            {
                return false;
            }

            var mpBefore = hero.m_WAbil.MP;
            var spellPoint = hero.GetSpellPoint(magic);
            if (spellPoint > 0)
            {
                hero.DamageSpell(spellPoint);
                hero.HealthSpellChanged();
            }

            hero.m_dwDoMotaeboTick = now;
            var cast = hero.DoMotaebo(attackDir, magic.btLevel);
            if (!cast)
            {
                return false;
            }

            TrainLimitedHeroWarriorSpell(hero, magic, 1, 1000);
            RecordLimitedHeroWarriorSpellAi(hero, target, SpellsDef.SKILL_MOOTEBO, mpBefore, now);
            return true;
        }

        private static bool CanLimitedHeroUseWarriorMooteBo(
            TPlayObject hero,
            TBaseObject target,
            int now,
            out TUserMagic magic,
            out byte attackDir)
        {
            magic = null;
            attackDir = hero?.m_btDirection ?? 0;
            if (hero == null
                || target == null
                || hero.m_btJob != M2Share.jWarr
                || hero.m_PEnvir == null
                || target.m_PEnvir != hero.m_PEnvir
                || target.m_boDeath
                || target.m_boGhost
                || !hero.m_boCanSpell
                || M2Share.g_Config?.ClientConf == null
                || hero.m_wStatusTimeArr[Grobal2.POISON_STONE] != 0 && !M2Share.g_Config.ClientConf.boParalyCanSpell
                || target.m_Abil.Level >= hero.m_Abil.Level
                || !TryFindReadyLimitedHeroWarriorMagic(hero, SpellsDef.SKILL_MOOTEBO, out magic)
                || !hero.GetAttackDir(target, ref attackDir))
            {
                return false;
            }

            var spellPoint = hero.GetSpellPoint(magic);
            if (spellPoint > hero.m_WAbil.MP)
            {
                return false;
            }

            var targetIsPlayerOrPet = target.m_btRaceServer == Grobal2.RC_PLAYOBJECT || target.m_Master != null;
            var longIntervalReady = now - hero.m_dwDoMotaeboTick >= LimitedHeroWarriorMooteBoLongInterval;
            if (targetIsPlayerOrPet && longIntervalReady)
            {
                return true;
            }

            var cautionReady = now - hero.m_dwDoMotaeboTick >= LimitedHeroWarriorMooteBoInterval
                && hero.m_WAbil.MaxHP > 0
                && hero.m_WAbil.HP * 100 <= hero.m_WAbil.MaxHP * LimitedHeroWarriorMooteBoCautionHpPercent;
            return cautionReady;
        }

        private void RecordLimitedHeroWarriorSpellAi(
            TPlayObject hero,
            TBaseObject target,
            int magicId,
            int mpBefore,
            int now)
        {
            m_nLimitedHeroAiSpellCount++;
            m_nLimitedHeroAiLastSpellId = magicId;
            m_nLimitedHeroAiLastSpellTargetId = target?.ObjectId ?? 0;
            m_nLimitedHeroAiLastSpellMpCost = Math.Max(0, mpBefore - (hero?.m_WAbil?.MP ?? mpBefore));
            m_dwLimitedHeroAiSpellTick = now;
            m_dwLimitedHeroAiTick = now;
        }

        private static void TrainLimitedHeroWarriorSpell(TPlayObject hero, TUserMagic magic, int point, int delay)
        {
            if (hero == null
                || magic?.MagicInfo == null
                || magic.btLevel >= 3
                || magic.MagicInfo.TrainLevel[magic.btLevel] >= hero.m_Abil.Level)
            {
                return;
            }

            hero.TrainSkill(magic, point);
            if (!hero.CheckMagicLevelup(magic))
            {
                hero.SendDelayMsg(hero, Grobal2.RM_MAGIC_LVEXP, 0, magic.MagicInfo.wMagicID, magic.btLevel, magic.nTranPoint, string.Empty, delay);
            }
        }

        private static bool TryFindReadyLimitedHeroWarriorMagic(TPlayObject hero, int magicId, out TUserMagic magic)
        {
            magic = null;
            if (hero?.m_MagicArr == null
                || magicId <= 0
                || magicId >= hero.m_MagicArr.Length)
            {
                return false;
            }

            magic = FindLegacyHeroMagic(hero, magicId);
            if (magic == null
                || !TryResolveLimitedHeroRuntimeMagic(magic, magicId)
                || !CanLimitedHeroUseMagicId(hero, magicId)
                || hero.m_PEnvir != null && !hero.m_PEnvir.AllowMagics(magic.MagicInfo.sMagicName))
            {
                magic = null;
                return false;
            }

            hero.m_MagicArr[magicId] = magic;
            return true;
        }

        private static bool TrySelectLimitedHeroAttackMagic(
            TPlayObject hero,
            TBaseObject target,
            int distance,
            int now,
            out TUserMagic magic)
        {
            magic = null;
            if (hero == null
                || target == null
                || distance <= 1
                || distance > M2Share.g_Config.nMagicAttackRage
                || !hero.MagCanHitTarget(hero.m_nCurrX, hero.m_nCurrY, target))
            {
                return false;
            }

            var priority = GetLimitedHeroAttackMagicPriority(hero);
            for (var i = 0; i < priority.Length; i++)
            {
                var magicId = priority[i];
                var candidate = FindLegacyHeroMagic(hero, magicId);
                if (candidate == null
                    || !CanLimitedHeroUseWizardAreaAttackMagic(hero, target, magicId)
                    || !CanLimitedHeroUseWizardFireWallMagic(hero, target, magicId, now)
                    || !CanLimitedHeroUseWizardKillUndeadMagic(hero, target, magicId, now)
                    || !CanLimitedHeroUseWizardLineAttackMagic(hero, target, magicId)
                    || !CanLimitedHeroUseWarriorAttackMagic(hero, target, magicId, now)
                    || !CanLimitedHeroUseTaoistAttackMagic(hero, target, magicId, candidate)
                    || !TryResolveLimitedHeroRuntimeMagic(candidate, magicId)
                    || !CanLimitedHeroUseMagicId(hero, magicId)
                    || !CanLimitedHeroCastMagicNow(hero, candidate, now)
                    || !CanLimitedHeroUseMagicConsumables(hero, target, magicId))
                {
                    continue;
                }

                magic = candidate;
                return true;
            }

            return false;
        }

        private static bool CanLimitedHeroUseWizardFireWallMagic(TPlayObject hero, TBaseObject target, int magicId, int now)
        {
            if (magicId != SpellsDef.SKILL_EARTHFIRE)
            {
                return true;
            }

            if (hero == null
                || target == null
                || hero.m_btJob != M2Share.jWizard
                || hero.m_PEnvir == null
                || M2Share.EventManager == null
                || target.m_boDeath
                || target.m_boGhost
                || IsLimitedHeroFireWallBlockedRace(target)
                || now - hero.m_dwLimitedHeroAiFireWallTick < LimitedHeroWizardFireWallInterval)
            {
                return false;
            }

            if (M2Share.g_Config.boDisableInSafeZoneFireCross && hero.InSafeZone(hero.m_PEnvir, target.m_nCurrX, target.m_nCurrY))
            {
                return false;
            }

            return HasLimitedHeroFireWallOpenCell(hero.m_PEnvir, target.m_nCurrX, target.m_nCurrY);
        }

        private static bool CanLimitedHeroUseWizardKillUndeadMagic(TPlayObject hero, TBaseObject target, int magicId, int now)
        {
            if (magicId != SpellsDef.SKILL_KILLUNDEAD)
            {
                return true;
            }

            if (hero == null
                || target == null
                || hero.m_btJob != M2Share.jWizard
                || target.m_boDeath
                || target.m_boGhost
                || hero.m_WAbil == null
                || target.m_Abil == null
                || target.m_WAbil == null
                || target is not AnimalObject
                || target.m_btLifeAttrib != Grobal2.LA_UNDEAD
                || target.m_Abil.Level >= M2Share.g_Config.nMagTurnUndeadLevel
                || target.m_WAbil.Level >= hero.m_WAbil.Level - 1
                || now - hero.m_dwLimitedHeroAiWizardKillUndeadTick < LimitedHeroWizardKillUndeadInterval)
            {
                return false;
            }

            return true;
        }

        private static bool IsLimitedHeroFireWallBlockedRace(TBaseObject target)
        {
            return target != null
                && (target.m_btRaceServer == 101
                    || target.m_btRaceServer == 102
                    || target.m_btRaceServer == 104);
        }

        private static bool HasLimitedHeroFireWallOpenCell(Envirnoment envir, short x, short y)
        {
            if (envir == null)
            {
                return false;
            }

            return envir.GetEvent(x, y - 1) == null
                || envir.GetEvent(x - 1, y) == null
                || envir.GetEvent(x, y) == null
                || envir.GetEvent(x + 1, y) == null
                || envir.GetEvent(x, y + 1) == null;
        }

        private static bool CanLimitedHeroUseWizardLineAttackMagic(TPlayObject hero, TBaseObject target, int magicId)
        {
            if (hero == null || target == null || hero.m_btJob != M2Share.jWizard || !IsLimitedHeroWizardLineAttackMagic(magicId))
            {
                return true;
            }

            return CanLimitedHeroLineReachTarget(hero, hero.m_nCurrX, hero.m_nCurrY, target, LimitedHeroWizardLineAttackRange);
        }

        private static bool IsLimitedHeroWizardLineAttackMagic(int magicId)
        {
            return magicId == SpellsDef.SKILL_SHOOTLIGHTEN
                || magicId == SpellsDef.SKILL_FIRE;
        }

        private static bool CanLimitedHeroLineReachTarget(
            TPlayObject hero,
            short fromX,
            short fromY,
            TBaseObject target,
            int range)
        {
            if (hero?.m_PEnvir == null
                || target == null
                || target.m_boDeath
                || target.m_boGhost
                || range <= 0)
            {
                return false;
            }

            var direction = M2Share.GetNextDirection(fromX, fromY, target.m_nCurrX, target.m_nCurrY);
            for (var step = 1; step <= range; step++)
            {
                var nextX = fromX;
                var nextY = fromY;
                if (!hero.m_PEnvir.GetNextPosition(fromX, fromY, direction, step, ref nextX, ref nextY))
                {
                    break;
                }

                if (nextX == target.m_nCurrX && nextY == target.m_nCurrY)
                {
                    return true;
                }
            }

            return false;
        }

        private static bool CanLimitedHeroUseWizardAreaAttackMagic(TPlayObject hero, TBaseObject target, int magicId)
        {
            if (hero == null || target == null || hero.m_btJob != M2Share.jWizard || !IsLimitedHeroWizardAreaAttackMagic(magicId))
            {
                return true;
            }

            switch (magicId)
            {
                case SpellsDef.SKILL_SNOWWIND:
                    return CountLimitedHeroProperTargetsAround(hero, target.m_nCurrX, target.m_nCurrY, Math.Max(1, M2Share.g_Config.nSnowWindRange)) > 1;
                case SpellsDef.SKILL_FIREBOOM:
                    return CountLimitedHeroProperTargetsAround(hero, target.m_nCurrX, target.m_nCurrY, Math.Max(1, M2Share.g_Config.nFireBoomRage)) > 1;
                case SpellsDef.SKILL_GROUPLIGHTENING:
                    return CountLimitedHeroProperTargetsAround(hero, target.m_nCurrX, target.m_nCurrY, 3) > 1;
                case SpellsDef.SKILL_LIGHTFLOWER:
                    return CountLimitedHeroProperTargetsAround(hero, hero.m_nCurrX, hero.m_nCurrY, Math.Max(1, M2Share.g_Config.nElecBlizzardRange)) > 2;
                default:
                    return true;
            }
        }

        private static bool IsLimitedHeroWizardAreaAttackMagic(int magicId)
        {
            return magicId == SpellsDef.SKILL_SNOWWIND
                || magicId == SpellsDef.SKILL_FIREBOOM
                || magicId == SpellsDef.SKILL_GROUPLIGHTENING
                || magicId == SpellsDef.SKILL_LIGHTFLOWER;
        }

        private static bool CanLimitedHeroUseWarriorAttackMagic(TPlayObject hero, TBaseObject target, int magicId, int now)
        {
            if (hero == null || hero.m_btJob != M2Share.jWarr)
            {
                return true;
            }

            if (magicId != SpellsDef.SKILL_GROUPDEDING
                || target == null
                || target.m_boDeath
                || target.m_boGhost
                || hero.m_PEnvir == null
                || target.m_PEnvir != hero.m_PEnvir
                || now - hero.m_dwLimitedHeroAiWarriorGroupDeDingTick < LimitedHeroWarriorGroupDeDingInterval)
            {
                return false;
            }

            return GetLimitedHeroDistance(hero, target.m_nCurrX, target.m_nCurrY) > 1;
        }

        private static bool CanLimitedHeroUseTaoistAttackMagic(TPlayObject hero, TBaseObject target, int magicId, TUserMagic magic)
        {
            if (hero == null || hero.m_btJob != M2Share.jTaos)
            {
                return true;
            }

            switch (magicId)
            {
                case SpellsDef.SKILL_GROUPAMYOUNSUL:
                    return target != null
                        && HasLimitedHeroPoisonGap(target)
                        && CountLimitedHeroPoisonTargetsAround(hero, target.m_nCurrX, target.m_nCurrY, Math.Max(1, (int)(magic?.btLevel ?? 1))) > 1;
                case SpellsDef.SKILL_AMYOUNSUL:
                    return HasLimitedHeroPoisonGap(target);
                default:
                    return true;
            }
        }

        private static int CountLimitedHeroProperTargetsAround(TPlayObject hero, short x, short y, int range)
        {
            if (hero?.m_PEnvir == null)
            {
                return 0;
            }

            var count = 0;
            IList<TBaseObject> baseObjects = new List<TBaseObject>();
            hero.GetMapBaseObjects(hero.m_PEnvir, x, y, Math.Max(1, range), baseObjects);
            for (var i = 0; i < baseObjects.Count; i++)
            {
                var actor = baseObjects[i];
                if (actor == null
                    || ReferenceEquals(actor, hero)
                    || actor.m_boDeath
                    || actor.m_boGhost
                    || !hero.IsProperTarget(actor))
                {
                    continue;
                }

                count++;
            }

            baseObjects.Clear();
            return count;
        }

        private static int CountLimitedHeroPoisonTargetsAround(TPlayObject hero, short x, short y, int range)
        {
            if (hero?.m_PEnvir == null)
            {
                return 0;
            }

            var count = 0;
            IList<TBaseObject> baseObjects = new List<TBaseObject>();
            hero.GetMapBaseObjects(hero.m_PEnvir, x, y, Math.Max(1, range), baseObjects);
            for (var i = 0; i < baseObjects.Count; i++)
            {
                var actor = baseObjects[i];
                if (actor == null
                    || ReferenceEquals(actor, hero)
                    || actor.m_boDeath
                    || actor.m_boGhost
                    || !hero.IsProperTarget(actor)
                    || !HasLimitedHeroPoisonGap(actor))
                {
                    continue;
                }

                count++;
            }

            baseObjects.Clear();
            return count;
        }

        private static bool TrySelectLimitedHeroSupportMagic(
            TPlayObject hero,
            TBaseObject attackTarget,
            int now,
            out TUserMagic magic,
            out TBaseObject castTarget,
            out short targetX,
            out short targetY)
        {
            magic = null;
            castTarget = null;
            targetX = hero?.m_nCurrX ?? 0;
            targetY = hero?.m_nCurrY ?? 0;
            if (hero == null || M2Share.UserEngine == null)
            {
                return false;
            }

            if (hero.m_btJob == M2Share.jWizard)
            {
                return TrySelectLimitedHeroWizardSupportMagic(
                    hero,
                    attackTarget,
                    now,
                    out magic,
                    out castTarget,
                    out targetX,
                    out targetY);
            }

            if (hero.m_btJob != M2Share.jTaos)
            {
                return false;
            }

            if (NeedsLimitedHeroHealing(hero)
                && TrySelectLimitedHeroMagicFromPriority(hero, LimitedHeroTaoistHealingMagicPriority, null, now, out magic))
            {
                castTarget = hero;
                targetX = hero.m_nCurrX;
                targetY = hero.m_nCurrY;
                return true;
            }

            if (attackTarget != null
                && !HasLimitedHeroCombatSlave(hero)
                && TrySelectLimitedHeroMagicFromPriority(hero, LimitedHeroTaoistSummonMagicPriority, attackTarget, now, out magic))
            {
                castTarget = attackTarget;
                targetX = attackTarget.m_nCurrX;
                targetY = attackTarget.m_nCurrY;
                return true;
            }

            if (attackTarget != null
                && TrySelectLimitedHeroStatusMagicFromPriority(hero, LimitedHeroTaoistDefenceMagicPriority, now, out magic))
            {
                castTarget = hero;
                targetX = hero.m_nCurrX;
                targetY = hero.m_nCurrY;
                return true;
            }

            if (attackTarget != null
                && TrySelectLimitedHeroStatusMagicFromPriority(hero, LimitedHeroTaoistCloakMagicPriority, now, out magic))
            {
                castTarget = hero;
                targetX = hero.m_nCurrX;
                targetY = hero.m_nCurrY;
                return true;
            }

            return false;
        }

        private static bool TrySelectLimitedHeroWizardSupportMagic(
            TPlayObject hero,
            TBaseObject attackTarget,
            int now,
            out TUserMagic magic,
            out TBaseObject castTarget,
            out short targetX,
            out short targetY)
        {
            magic = null;
            castTarget = null;
            targetX = hero?.m_nCurrX ?? 0;
            targetY = hero?.m_nCurrY ?? 0;
            if (hero == null || attackTarget == null)
            {
                return false;
            }

            for (var i = 0; i < LimitedHeroWizardDefenceMagicPriority.Length; i++)
            {
                var magicId = LimitedHeroWizardDefenceMagicPriority[i];
                var candidate = FindLegacyHeroMagic(hero, magicId);
                if (candidate == null
                    || !CanLimitedHeroUseWizardDefenceMagic(hero, magicId)
                    || !TryResolveLimitedHeroRuntimeMagic(candidate, magicId)
                    || !CanLimitedHeroUseMagicId(hero, magicId)
                    || !CanLimitedHeroCastMagicNow(hero, candidate, now)
                    || !CanLimitedHeroUseMagicConsumables(hero, hero, magicId))
                {
                    continue;
                }

                magic = candidate;
                castTarget = hero;
                targetX = hero.m_nCurrX;
                targetY = hero.m_nCurrY;
                return true;
            }

            for (var i = 0; i < LimitedHeroWizardRepulseMagicPriority.Length; i++)
            {
                var magicId = LimitedHeroWizardRepulseMagicPriority[i];
                var candidate = FindLegacyHeroMagic(hero, magicId);
                if (candidate == null
                    || !CanLimitedHeroUseWizardRepulseMagic(hero, attackTarget, magicId, out var repulseTarget)
                    || !TryResolveLimitedHeroRuntimeMagic(candidate, magicId)
                    || !CanLimitedHeroUseMagicId(hero, magicId)
                    || !CanLimitedHeroCastMagicNow(hero, candidate, now)
                    || !CanLimitedHeroUseMagicConsumables(hero, repulseTarget, magicId))
                {
                    continue;
                }

                magic = candidate;
                castTarget = repulseTarget;
                targetX = repulseTarget.m_nCurrX;
                targetY = repulseTarget.m_nCurrY;
                return true;
            }

            return false;
        }

        private static bool CanLimitedHeroUseWizardDefenceMagic(TPlayObject hero, int magicId)
        {
            if (hero?.m_wStatusTimeArr == null)
            {
                return false;
            }

            return magicId == SpellsDef.SKILL_SHIELD
                && hero.m_wStatusTimeArr[Grobal2.STATE_BUBBLEDEFENCEUP] == 0
                && !hero.m_boAbilMagBubbleDefence;
        }

        private static bool CanLimitedHeroUseWizardRepulseMagic(TPlayObject hero, TBaseObject attackTarget, int magicId, out TBaseObject repulseTarget)
        {
            repulseTarget = null;
            return magicId == SpellsDef.SKILL_FIREWIND
                && hero != null
                && attackTarget != null
                && hero.m_Abil.Level > attackTarget.m_Abil.Level
                && TryFindLimitedHeroAdjacentRepulseTarget(hero, out repulseTarget);
        }

        private static bool HasLimitedHeroAdjacentRepulseTarget(TPlayObject hero)
        {
            return TryFindLimitedHeroAdjacentRepulseTarget(hero, out _);
        }

        private static bool TryFindLimitedHeroAdjacentRepulseTarget(TPlayObject hero, out TBaseObject repulseTarget)
        {
            if (hero?.m_VisibleActors == null)
            {
                repulseTarget = null;
                return false;
            }

            repulseTarget = null;
            for (var i = 0; i < hero.m_VisibleActors.Count; i++)
            {
                var actor = hero.m_VisibleActors[i]?.BaseObject;
                if (actor == null
                    || ReferenceEquals(actor, hero)
                    || actor.m_boDeath
                    || actor.m_boGhost
                    || actor.m_boStickMode
                    || hero.m_Abil.Level <= actor.m_Abil.Level
                    || Math.Abs(hero.m_nCurrX - actor.m_nCurrX) > 1
                    || Math.Abs(hero.m_nCurrY - actor.m_nCurrY) > 1
                    || !hero.IsProperTarget(actor))
                {
                    continue;
                }

                if (hero.m_PEnvir != null)
                {
                    var pushedX = actor.m_nCurrX;
                    var pushedY = actor.m_nCurrY;
                    var pushDirection = M2Share.GetNextDirection(hero.m_nCurrX, hero.m_nCurrY, actor.m_nCurrX, actor.m_nCurrY);
                    if (!hero.m_PEnvir.GetNextPosition(actor.m_nCurrX, actor.m_nCurrY, pushDirection, 1, ref pushedX, ref pushedY)
                        || !hero.m_PEnvir.CanWalk(pushedX, pushedY, true))
                    {
                        continue;
                    }
                }

                repulseTarget = actor;
                return true;
            }

            return false;
        }

        private static bool TrySelectLimitedHeroStatusMagicFromPriority(
            TPlayObject hero,
            int[] priority,
            int now,
            out TUserMagic magic)
        {
            magic = null;
            if (hero == null || priority == null)
            {
                return false;
            }

            for (var i = 0; i < priority.Length; i++)
            {
                var magicId = priority[i];
                var candidate = FindLegacyHeroMagic(hero, magicId);
                if (candidate == null
                    || !CanLimitedHeroUseStatusSupportMagic(hero, magicId)
                    || !TryResolveLimitedHeroRuntimeMagic(candidate, magicId)
                    || !CanLimitedHeroUseMagicId(hero, magicId)
                    || !CanLimitedHeroCastMagicNow(hero, candidate, now)
                    || !CanLimitedHeroUseMagicConsumables(hero, hero, magicId))
                {
                    continue;
                }

                magic = candidate;
                return true;
            }

            return false;
        }

        private static bool TrySelectLimitedHeroMagicFromPriority(
            TPlayObject hero,
            int[] priority,
            TBaseObject target,
            int now,
            out TUserMagic magic)
        {
            magic = null;
            if (hero == null || priority == null)
            {
                return false;
            }

            for (var i = 0; i < priority.Length; i++)
            {
                var magicId = priority[i];
                var candidate = FindLegacyHeroMagic(hero, magicId);
                if (candidate == null
                    || !TryResolveLimitedHeroRuntimeMagic(candidate, magicId)
                    || !CanLimitedHeroUseMagicId(hero, magicId)
                    || !CanLimitedHeroCastMagicNow(hero, candidate, now)
                    || !CanLimitedHeroUseMagicConsumables(hero, target, magicId))
                {
                    continue;
                }

                magic = candidate;
                return true;
            }

            return false;
        }

        private static bool CanLimitedHeroUseStatusSupportMagic(TPlayObject hero, int magicId)
        {
            if (hero?.m_wStatusTimeArr == null)
            {
                return false;
            }

            switch (magicId)
            {
                case SpellsDef.SKILL_HANGMAJINBUB:
                    return hero.m_wStatusTimeArr[Grobal2.STATE_MAGDEFENCEUP] == 0;
                case SpellsDef.SKILL_DEJIWONHO:
                    return hero.m_wStatusTimeArr[Grobal2.STATE_DEFENCEUP] == 0;
                case SpellsDef.SKILL_BIGCLOAK:
                case SpellsDef.SKILL_CLOAK:
                    return hero.m_wStatusTimeArr[Grobal2.STATE_TRANSPARENT] == 0;
                default:
                    return false;
            }
        }

        private static bool NeedsLimitedHeroHealing(TPlayObject hero)
        {
            return hero?.m_WAbil != null
                && hero.m_WAbil.MaxHP > 0
                && hero.m_WAbil.HP < hero.m_WAbil.MaxHP
                && hero.m_WAbil.HP * 100 <= hero.m_WAbil.MaxHP * 70;
        }

        private static bool HasLimitedHeroCombatSlave(TPlayObject hero)
        {
            if (hero?.m_SlaveList == null)
            {
                return false;
            }

            for (var i = 0; i < hero.m_SlaveList.Count; i++)
            {
                var slave = hero.m_SlaveList[i];
                if (slave != null
                    && !ReferenceEquals(slave, hero)
                    && slave.m_Master == hero
                    && slave.m_PEnvir == hero.m_PEnvir
                    && !slave.m_boDeath
                    && !slave.m_boGhost)
                {
                    return true;
                }
            }

            return false;
        }

        private int AssignLimitedHeroSlaveTargets(TPlayObject hero, TBaseObject target, int now)
        {
            if (hero?.m_SlaveList == null
                || target == null
                || hero.m_PEnvir == null
                || target.m_PEnvir != hero.m_PEnvir
                || target.m_boDeath
                || target.m_boGhost
                || !hero.IsProperTarget(target))
            {
                return 0;
            }

            var assigned = 0;
            for (var i = 0; i < hero.m_SlaveList.Count; i++)
            {
                var slave = hero.m_SlaveList[i];
                if (slave == null
                    || ReferenceEquals(slave, hero)
                    || ReferenceEquals(slave, target)
                    || slave.m_Master != hero
                    || slave.m_PEnvir != hero.m_PEnvir
                    || slave.m_boDeath
                    || slave.m_boGhost)
                {
                    continue;
                }

                slave.SetTargetCreat(target);
                if (slave is AnimalObject animal)
                {
                    animal.m_nTargetX = target.m_nCurrX;
                    animal.m_nTargetY = target.m_nCurrY;
                }

                assigned++;
            }

            if (assigned <= 0)
            {
                return 0;
            }

            m_nLimitedHeroAiSlaveTargetCount += assigned;
            m_nLimitedHeroAiLastSlaveTargetId = target.ObjectId;
            m_dwLimitedHeroAiSlaveTargetTick = now;
            m_dwLimitedHeroAiTick = now;
            return assigned;
        }

        private static int[] GetLimitedHeroAttackMagicPriority(TPlayObject hero)
        {
            if (hero == null)
            {
                return EmptyLimitedHeroAttackMagicPriority;
            }

            if (hero.m_btJob == M2Share.jWizard)
            {
                return LimitedHeroWizardAttackMagicPriority;
            }

            if (hero.m_btJob == M2Share.jWarr)
            {
                return LimitedHeroWarriorAttackMagicPriority;
            }

            if (hero.m_btJob == M2Share.jTaos)
            {
                return LimitedHeroTaoistAttackMagicPriority;
            }

            return EmptyLimitedHeroAttackMagicPriority;
        }

        private static bool TryResolveLimitedHeroRuntimeMagic(TUserMagic magic, int magicId)
        {
            if (magic == null || magicId <= 0)
            {
                return false;
            }

            if (magic.MagicInfo == null || magic.MagicInfo.wMagicID != magicId)
            {
                var resolved = M2Share.UserEngine?.FindMagic((ushort)magicId);
                if (resolved == null)
                {
                    return false;
                }

                magic.MagicInfo = resolved;
            }

            ResolveLegacyHeroMagicInfo((ushort)magicId, magic.MagicInfo);
            return magic.MagicInfo != null && magic.MagicInfo.wMagicID == magicId;
        }

        private static bool CanLimitedHeroUseMagicId(TPlayObject hero, int magicId)
        {
            if (hero == null || magicId <= 0)
            {
                return false;
            }

            return magicId <= 40 || hero.m_nSoftVersionDateEx != 0 || hero.m_dwClientTick != 0;
        }

        private static bool CanLimitedHeroUseMagicConsumables(TPlayObject hero, TBaseObject target, int magicId)
        {
            if (hero == null)
            {
                return false;
            }

            if (M2Share.UserEngine == null)
            {
                return false;
            }

            switch (magicId)
            {
                case SpellsDef.SKILL_FIRECHARM:
                case SpellsDef.SKILL_HANGMAJINBUB:
                case SpellsDef.SKILL_DEJIWONHO:
                case SpellsDef.SKILL_CLOAK:
                case SpellsDef.SKILL_BIGCLOAK:
                case SpellsDef.SKILL_SKELLETON:
                    return EnsureLimitedHeroTaoistConsumable(hero, 1, 1, 5, Grobal2.U_BUJUK);
                case SpellsDef.SKILL_SINSU:
                    return EnsureLimitedHeroTaoistConsumable(hero, 5, 1, 5, Grobal2.U_BUJUK);
                case SpellsDef.SKILL_AMYOUNSUL:
                case SpellsDef.SKILL_GROUPAMYOUNSUL:
                    return CanLimitedHeroUsePoisonMagic(hero, target);
                default:
                    return true;
            }
        }

        private static bool CanLimitedHeroUsePoisonMagic(TPlayObject hero, TBaseObject target)
        {
            if (hero == null
                || target == null
                || target.m_boDeath
                || target.m_boGhost
                || IsLimitedHeroPoisonBlockedRace(target)
                || !HasLimitedHeroPoisonGap(target))
            {
                return false;
            }

            if (TryGetLimitedHeroFirstConsumableShape(hero, 1, 2, out var equippedPoisonShape)
                && DoesLimitedHeroTargetNeedPoisonShape(target, equippedPoisonShape))
            {
                return true;
            }

            foreach (var desiredShape in GetLimitedHeroDesiredPoisonShapes(target))
            {
                if (desiredShape <= 0)
                {
                    continue;
                }

                if (TryEquipLimitedHeroTaoistConsumable(hero, 1, 2, desiredShape, Grobal2.U_ARMRINGL)
                    && TryGetLimitedHeroFirstConsumableShape(hero, 1, 2, out equippedPoisonShape)
                    && equippedPoisonShape == desiredShape)
                {
                    return true;
                }
            }

            return false;
        }

        private static bool EnsureLimitedHeroTaoistConsumable(TPlayObject hero, int count, int type, int shape, int preferredSlot)
        {
            if (TryFindLimitedHeroEquippedConsumable(hero, count, type, shape, out _))
            {
                return true;
            }

            return TryEquipLimitedHeroTaoistConsumable(hero, count, type, shape, preferredSlot)
                && TryFindLimitedHeroEquippedConsumable(hero, count, type, shape, out _);
        }

        private static bool TryEquipLimitedHeroTaoistConsumable(TPlayObject hero, int count, int type, int shape, int preferredSlot)
        {
            if (hero?.m_ItemList == null
                || hero.m_UseItems == null
                || M2Share.UserEngine == null
                || !TryFindLimitedHeroBagConsumable(hero, count, type, shape, out var bagIndex, out var item, out var stdItem))
            {
                return false;
            }

            if (!TrySelectLimitedHeroConsumableEquipSlot(hero, stdItem, preferredSlot, out var slot))
            {
                return false;
            }

            var takeOffItem = hero.m_UseItems[slot];
            hero.m_ItemList.RemoveAt(bagIndex);
            if (IsValidLimitedHeroItem(takeOffItem))
            {
                hero.m_ItemList.Add(takeOffItem);
            }

            hero.m_UseItems[slot] = item;
            hero.ApplyBindOnEquip(stdItem, item);
            RefreshLimitedHeroAbilities(hero);
            return true;
        }

        private static bool TryFindLimitedHeroBagConsumable(
            TPlayObject hero,
            int count,
            int type,
            int shape,
            out int bagIndex,
            out TUserItem item,
            out GoodItem stdItem)
        {
            bagIndex = -1;
            item = null;
            stdItem = null;
            if (hero?.m_ItemList == null || M2Share.UserEngine == null)
            {
                return false;
            }

            for (var i = 0; i < hero.m_ItemList.Count; i++)
            {
                var candidate = hero.m_ItemList[i];
                var candidateStdItem = candidate == null || candidate.wIndex <= 0
                    ? null
                    : M2Share.UserEngine.GetStdItem(candidate.wIndex);
                if (!IsLimitedHeroTaoistConsumable(candidate, candidateStdItem, count, type, shape)
                    || !hero.CheckItemBindUse(candidate))
                {
                    continue;
                }

                bagIndex = i;
                item = candidate;
                stdItem = candidateStdItem;
                return true;
            }

            return false;
        }

        private static bool TrySelectLimitedHeroConsumableEquipSlot(TPlayObject hero, GoodItem stdItem, int preferredSlot, out int slot)
        {
            slot = -1;
            var firstSlot = preferredSlot == Grobal2.U_ARMRINGL ? Grobal2.U_ARMRINGL : Grobal2.U_BUJUK;
            var secondSlot = firstSlot == Grobal2.U_ARMRINGL ? Grobal2.U_BUJUK : Grobal2.U_ARMRINGL;
            var slots = new[] { firstSlot, secondSlot };

            for (var i = 0; i < slots.Length; i++)
            {
                var candidateSlot = slots[i];
                if (CanLimitedHeroEquipConsumableSlot(hero, stdItem, candidateSlot)
                    && !IsValidLimitedHeroItem(hero.m_UseItems[candidateSlot]))
                {
                    slot = candidateSlot;
                    return true;
                }
            }

            if (!HasLimitedHeroBagSpace(hero))
            {
                return false;
            }

            for (var i = 0; i < slots.Length; i++)
            {
                var candidateSlot = slots[i];
                if (CanLimitedHeroEquipConsumableSlot(hero, stdItem, candidateSlot))
                {
                    slot = candidateSlot;
                    return true;
                }
            }

            return false;
        }

        private static bool CanLimitedHeroEquipConsumableSlot(TPlayObject hero, GoodItem stdItem, int slot)
        {
            return hero?.m_UseItems != null
                && stdItem != null
                && slot >= 0
                && slot < hero.m_UseItems.Length
                && M2Share.CheckUserItems(slot, stdItem);
        }

        private static bool TryFindLimitedHeroEquippedConsumable(TPlayObject hero, int count, int type, int shape, out short slot)
        {
            slot = -1;
            if (hero?.m_UseItems == null || M2Share.UserEngine == null)
            {
                return false;
            }

            var slots = new[] { Grobal2.U_ARMRINGL, Grobal2.U_BUJUK };
            for (var i = 0; i < slots.Length; i++)
            {
                var candidateSlot = slots[i];
                if (candidateSlot < 0 || candidateSlot >= hero.m_UseItems.Length)
                {
                    continue;
                }

                var item = hero.m_UseItems[candidateSlot];
                var stdItem = item == null || item.wIndex <= 0
                    ? null
                    : M2Share.UserEngine.GetStdItem(item.wIndex);
                if (!IsLimitedHeroTaoistConsumable(item, stdItem, count, type, shape))
                {
                    continue;
                }

                slot = (short)candidateSlot;
                return true;
            }

            return false;
        }

        private static bool TryGetLimitedHeroFirstConsumableShape(TPlayObject hero, int count, int type, out int shape)
        {
            shape = 0;
            if (hero?.m_UseItems == null || M2Share.UserEngine == null)
            {
                return false;
            }

            var slots = new[] { Grobal2.U_ARMRINGL, Grobal2.U_BUJUK };
            for (var i = 0; i < slots.Length; i++)
            {
                var slot = slots[i];
                if (slot < 0 || slot >= hero.m_UseItems.Length)
                {
                    continue;
                }

                var item = hero.m_UseItems[slot];
                var stdItem = item == null || item.wIndex <= 0
                    ? null
                    : M2Share.UserEngine.GetStdItem(item.wIndex);
                if (!IsLimitedHeroTaoistConsumable(item, stdItem, count, type, 0))
                {
                    continue;
                }

                shape = stdItem.Shape;
                return true;
            }

            return false;
        }

        private static bool IsLimitedHeroTaoistConsumable(TUserItem item, GoodItem stdItem, int count, int type, int shape)
        {
            if (item == null
                || stdItem == null
                || stdItem.StdMode != 25
                || HUtil32.Round(item.Dura / 100) < count)
            {
                return false;
            }

            return type switch
            {
                1 => stdItem.Shape == 5 && (shape <= 0 || shape == 5),
                2 => stdItem.Shape <= 2 && (shape <= 0 || stdItem.Shape == shape),
                _ => false
            };
        }

        private static bool HasLimitedHeroPoisonGap(TBaseObject target)
        {
            return target?.m_wStatusTimeArr != null
                && !IsLimitedHeroPoisonBlockedRace(target)
                && (target.m_wStatusTimeArr[Grobal2.POISON_DECHEALTH] == 0
                    || target.m_wStatusTimeArr[Grobal2.POISON_DAMAGEARMOR] == 0);
        }

        private static IEnumerable<int> GetLimitedHeroDesiredPoisonShapes(TBaseObject target)
        {
            if (target?.m_wStatusTimeArr == null)
            {
                yield break;
            }

            if (target.m_wStatusTimeArr[Grobal2.POISON_DECHEALTH] == 0)
            {
                yield return 1;
            }

            if (target.m_wStatusTimeArr[Grobal2.POISON_DAMAGEARMOR] == 0)
            {
                yield return 2;
            }
        }

        private static bool DoesLimitedHeroTargetNeedPoisonShape(TBaseObject target, int shape)
        {
            if (target?.m_wStatusTimeArr == null)
            {
                return false;
            }

            return shape switch
            {
                1 => target.m_wStatusTimeArr[Grobal2.POISON_DECHEALTH] == 0,
                2 => target.m_wStatusTimeArr[Grobal2.POISON_DAMAGEARMOR] == 0,
                _ => false
            };
        }

        private static bool IsLimitedHeroPoisonBlockedRace(TBaseObject target)
        {
            return target != null
                && (target.m_btRaceServer == 55
                    || target.m_btRaceServer == 79
                    || target.m_btRaceServer == 109
                    || target.m_btRaceServer == 110
                    || target.m_btRaceServer == 111
                    || target.m_btRaceServer == 128
                    || target.m_btRaceServer == 143
                    || target.m_btRaceServer == 145
                    || target.m_btRaceServer == 147
                    || target.m_btRaceServer == 151
                    || target.m_btRaceServer == 153
                    || target.m_btRaceServer == 156);
        }

        private static bool CanLimitedHeroCastMagicNow(TPlayObject hero, TUserMagic magic, int now)
        {
            var config = M2Share.g_Config;
            var magicManager = M2Share.MagicManager;
            if (hero == null
                || magic?.MagicInfo == null
                || config?.ClientConf == null
                || magicManager == null
                || !hero.m_boCanSpell
                || hero.m_boDeath
                || hero.m_boGhost
                || hero.m_wStatusTimeArr[Grobal2.POISON_STONE] != 0 && !config.ClientConf.boParalyCanSpell
                || magicManager.IsWarrSkill(GetLegacyHeroMagicId(magic))
                || hero.m_PEnvir != null && !hero.m_PEnvir.AllowMagics(magic.MagicInfo.sMagicName))
            {
                return false;
            }

            var spellPoint = hero.GetSpellPoint(magic);
            if (spellPoint > hero.m_WAbil.MP)
            {
                return false;
            }

            var interval = Math.Max(300, hero.GetScriptAdjustedMagicAttackInterval(magic, config.dwMagicHitIntervalTime));
            return now - hero.m_dwMagicAttackTick >= interval;
        }

        private bool TryCastLimitedHeroAttackMagic(TPlayObject hero, TBaseObject target, TUserMagic magic, int now)
        {
            if (hero == null || target == null || magic?.MagicInfo == null)
            {
                return false;
            }

            return TryCastLimitedHeroMagic(hero, target, magic, target, target.m_nCurrX, target.m_nCurrY, now);
        }

        private bool TryCastLimitedHeroSupportMagic(
            TPlayObject hero,
            TBaseObject fallbackTarget,
            TUserMagic magic,
            TBaseObject castTarget,
            short targetX,
            short targetY,
            int now)
        {
            if (hero == null || magic?.MagicInfo == null)
            {
                return false;
            }

            return TryCastLimitedHeroMagic(hero, fallbackTarget, magic, castTarget, targetX, targetY, now);
        }

        private bool TryCastLimitedHeroMagic(
            TPlayObject hero,
            TBaseObject fallbackTarget,
            TUserMagic magic,
            TBaseObject castTarget,
            short targetX,
            short targetY,
            int now)
        {
            if (hero == null || magic?.MagicInfo == null)
            {
                return false;
            }

            hero.m_btDirection = M2Share.GetNextDirection(hero.m_nCurrX, hero.m_nCurrY, targetX, targetY);
            var castRequest = new PlayerMagicCastRequest(magic, targetX, targetY, castTarget, lateDelivery: false);
            var beforeResult = M2Share.CSharpScriptManager?.TryHandlePlayerMagicCastBefore(hero, castRequest) ?? ScriptHookResult.Continue;
            if (beforeResult == ScriptHookResult.Cancel)
            {
                return false;
            }

            targetX = (short)castRequest.TargetX;
            targetY = (short)castRequest.TargetY;
            var actualCastTarget = castRequest.TargetObject;
            var mpBefore = hero.m_WAbil.MP;
            var cast = hero.DoSpell(magic, targetX, targetY, actualCastTarget);
            M2Share.CSharpScriptManager?.TryHandlePlayerMagicCastAfter(
                hero,
                new PlayerMagicCastResult(magic, targetX, targetY, actualCastTarget, cast));
            if (!cast)
            {
                hero.SendRefMsg(Grobal2.RM_MAGICFIREFAIL, 0, 0, 0, 0, string.Empty);
                return false;
            }

            hero.m_dwMagicAttackInterval = hero.GetScriptAdjustedMagicAttackInterval(magic, M2Share.g_Config.dwMagicHitIntervalTime);
            hero.m_dwMagicAttackTick = now;
            hero.m_dwHitTick = now;
            var magicId = GetLegacyHeroMagicId(magic);
            if (magicId == SpellsDef.SKILL_EARTHFIRE)
            {
                hero.m_dwLimitedHeroAiFireWallTick = now;
            }
            else if (magicId == SpellsDef.SKILL_KILLUNDEAD && hero.m_btJob == M2Share.jWizard)
            {
                hero.m_dwLimitedHeroAiWizardKillUndeadTick = now;
            }
            else if (magicId == SpellsDef.SKILL_GROUPDEDING && hero.m_btJob == M2Share.jWarr)
            {
                hero.m_dwLimitedHeroAiWarriorGroupDeDingTick = now;
            }
            else if (IsLimitedHeroSummonMagic(magicId))
            {
                AssignLimitedHeroSlaveTargets(hero, actualCastTarget ?? fallbackTarget, now);
            }

            m_nLimitedHeroAiSpellCount++;
            m_nLimitedHeroAiLastSpellId = magicId;
            m_nLimitedHeroAiLastSpellTargetId = actualCastTarget?.ObjectId ?? fallbackTarget?.ObjectId ?? 0;
            m_nLimitedHeroAiLastSpellMpCost = Math.Max(0, mpBefore - hero.m_WAbil.MP);
            m_dwLimitedHeroAiSpellTick = now;
            m_dwLimitedHeroAiTick = now;
            return true;
        }

        private static bool IsLimitedHeroSummonMagic(int magicId)
        {
            return magicId == SpellsDef.SKILL_SKELLETON
                || magicId == SpellsDef.SKILL_SINSU;
        }

        private bool TryMoveLimitedHeroToLineAttackPosition(TPlayObject hero, TBaseObject target, int now)
        {
            if (hero == null
                || target == null
                || hero.m_btJob != M2Share.jWizard
                || GetLimitedHeroDistance(hero, target.m_nCurrX, target.m_nCurrY) <= 1
                || now - hero.m_dwWalkTick < Math.Max(250, hero.m_nWalkSpeed)
                || CanLimitedHeroLineReachTarget(hero, hero.m_nCurrX, hero.m_nCurrY, target, LimitedHeroWizardLineAttackRange)
                || !HasReadyLimitedHeroWizardLineAttackMagic(hero, target, now)
                || !TryFindLimitedHeroWizardLineAttackPosition(hero, target, out var lineX, out var lineY))
            {
                return false;
            }

            return MoveLimitedHeroToward(hero, lineX, lineY, now);
        }

        private static bool HasReadyLimitedHeroWizardLineAttackMagic(TPlayObject hero, TBaseObject target, int now)
        {
            if (hero == null || target == null)
            {
                return false;
            }

            for (var i = 0; i < LimitedHeroWizardAttackMagicPriority.Length; i++)
            {
                var magicId = LimitedHeroWizardAttackMagicPriority[i];
                if (!IsLimitedHeroWizardLineAttackMagic(magicId))
                {
                    continue;
                }

                var candidate = FindLegacyHeroMagic(hero, magicId);
                if (candidate == null
                    || !TryResolveLimitedHeroRuntimeMagic(candidate, magicId)
                    || !CanLimitedHeroUseMagicId(hero, magicId)
                    || !CanLimitedHeroCastMagicNow(hero, candidate, now)
                    || !CanLimitedHeroUseMagicConsumables(hero, target, magicId))
                {
                    continue;
                }

                return true;
            }

            return false;
        }

        private static bool TryFindLimitedHeroWizardLineAttackPosition(
            TPlayObject hero,
            TBaseObject target,
            out short x,
            out short y)
        {
            x = 0;
            y = 0;
            if (hero?.m_PEnvir == null || target == null)
            {
                return false;
            }

            var bestScore = int.MaxValue;
            for (byte direction = Grobal2.DR_UP; direction <= Grobal2.DR_UPLEFT; direction++)
            {
                var backDirection = (direction + 4) % 8;
                for (var range = 2; range <= LimitedHeroWizardLineAttackRange; range++)
                {
                    var candidateX = target.m_nCurrX;
                    var candidateY = target.m_nCurrY;
                    if (!hero.m_PEnvir.GetNextPosition(target.m_nCurrX, target.m_nCurrY, backDirection, range, ref candidateX, ref candidateY)
                        || !hero.m_PEnvir.CanWalk(candidateX, candidateY, false)
                        || !CanLimitedHeroLineReachTarget(hero, candidateX, candidateY, target, LimitedHeroWizardLineAttackRange))
                    {
                        continue;
                    }

                    var score = GetLimitedHeroDistance(hero, candidateX, candidateY) * 10 + range;
                    if (score >= bestScore)
                    {
                        continue;
                    }

                    bestScore = score;
                    x = candidateX;
                    y = candidateY;
                }
            }

            return bestScore != int.MaxValue;
        }

        private bool RunLimitedHeroGuardOrFollowAi(TPlayObject hero)
        {
            var now = HUtil32.GetTickCount();
            if (now - hero.m_dwWalkTick < Math.Max(250, hero.m_nWalkSpeed))
            {
                return false;
            }

            if (m_boLimitedHeroGuardPointActive)
            {
                if (GetLimitedHeroDistance(hero, m_nLimitedHeroGuardX, m_nLimitedHeroGuardY) == 0)
                {
                    return false;
                }

                return MoveLimitedHeroToward(hero, m_nLimitedHeroGuardX, m_nLimitedHeroGuardY, now);
            }

            if (m_PEnvir == null || hero.m_PEnvir != m_PEnvir || GetLimitedHeroDistance(hero, m_nCurrX, m_nCurrY) <= 3)
            {
                return false;
            }

            var followX = m_nCurrX;
            var followY = m_nCurrY;
            GetBackPosition(ref followX, ref followY);
            return MoveLimitedHeroToward(hero, followX, followY, now);
        }

        private bool MoveLimitedHeroToward(TPlayObject hero, short targetX, short targetY, int now)
        {
            if (hero?.m_PEnvir == null || GetLimitedHeroDistance(hero, targetX, targetY) == 0)
            {
                return false;
            }

            var startX = hero.m_nCurrX;
            var startY = hero.m_nCurrY;
            var movedByPath = false;
            var dir = M2Share.GetNextDirection(hero.m_nCurrX, hero.m_nCurrY, targetX, targetY);
            if (!TryLimitedHeroWalk(hero, dir))
            {
                movedByPath = TryMoveLimitedHeroByPath(hero, targetX, targetY);
                if (!movedByPath)
                {
                    for (var offset = 1; offset <= 4; offset++)
                    {
                        if (TryLimitedHeroWalk(hero, (byte)((dir + offset) % 8))
                            || TryLimitedHeroWalk(hero, (byte)((dir + 8 - offset) % 8)))
                        {
                            break;
                        }
                    }
                }
            }

            if (hero.m_nCurrX != startX || hero.m_nCurrY != startY)
            {
                hero.m_nTargetX = targetX;
                hero.m_nTargetY = targetY;
                hero.m_dwWalkTick = now;
                m_nLimitedHeroAiMoveCount++;
                if (movedByPath)
                {
                    m_nLimitedHeroAiPathMoveCount++;
                    m_nLimitedHeroAiLastPathTargetX = targetX;
                    m_nLimitedHeroAiLastPathTargetY = targetY;
                }

                m_dwLimitedHeroAiTick = now;
                return true;
            }

            return false;
        }

        private static bool TryMoveLimitedHeroByPath(TPlayObject hero, short targetX, short targetY)
        {
            if (hero?.m_PEnvir == null
                || !IsLegacyHeroCoordinateInMap(hero, targetX, targetY))
            {
                return false;
            }

            if (!TryFindLimitedHeroPathStep(hero, targetX, targetY, out var nextX, out var nextY))
            {
                return false;
            }

            var dir = M2Share.GetNextDirection(hero.m_nCurrX, hero.m_nCurrY, nextX, nextY);
            return TryLimitedHeroWalk(hero, dir);
        }

        private static bool TryFindLimitedHeroPathStep(TPlayObject hero, short targetX, short targetY, out short nextX, out short nextY)
        {
            nextX = 0;
            nextY = 0;
            if (hero?.m_PEnvir == null
                || !IsLegacyHeroCoordinateInMap(hero, targetX, targetY)
                || !hero.m_PEnvir.CanWalkEx(targetX, targetY, false))
            {
                return false;
            }

            if (TryFindLimitedHeroTFindPathStep(hero, targetX, targetY, out nextX, out nextY))
            {
                return true;
            }

            return TryFindLimitedHeroLocalPathStep(hero, targetX, targetY, out nextX, out nextY);
        }

        private static bool TryFindLimitedHeroTFindPathStep(TPlayObject hero, short targetX, short targetY, out short nextX, out short nextY)
        {
            nextX = 0;
            nextY = 0;
            try
            {
                var findPath = EnsureLimitedHeroFindPath();
                var path = findPath.FindPath(hero.m_PEnvir, hero.m_nCurrX, hero.m_nCurrY, targetX, targetY, false);
                if (path == null || path.Length == 0)
                {
                    return false;
                }

                for (var i = 0; i < path.Length; i++)
                {
                    var next = path[i];
                    if (next == null
                        || next.nX == hero.m_nCurrX && next.nY == hero.m_nCurrY
                        || !IsLegacyHeroCoordinateInMap(hero, next.nX, next.nY)
                        || !hero.m_PEnvir.CanWalkEx(next.nX, next.nY, false))
                    {
                        continue;
                    }

                    nextX = next.nX;
                    nextY = next.nY;
                    return true;
                }
            }
            catch
            {
                return false;
            }

            return false;
        }

        private static bool TryFindLimitedHeroLocalPathStep(TPlayObject hero, short targetX, short targetY, out short nextX, out short nextY)
        {
            nextX = 0;
            nextY = 0;
            var startX = hero.m_nCurrX;
            var startY = hero.m_nCurrY;
            var nodes = new List<PointInfo> { new(startX, startY) };
            var parents = new List<int> { -1 };
            var visited = new HashSet<int> { BuildLimitedHeroPathKey(startX, startY) };
            for (var cursor = 0; cursor < nodes.Count && nodes.Count < 512; cursor++)
            {
                var current = nodes[cursor];
                for (byte dir = 0; dir < 8; dir++)
                {
                    var candidateX = current.nX;
                    var candidateY = current.nY;
                    if (!hero.m_PEnvir.GetNextPosition(current.nX, current.nY, dir, 1, ref candidateX, ref candidateY)
                        || Math.Abs(candidateX - startX) > LimitedHeroPathSearchRange
                        || Math.Abs(candidateY - startY) > LimitedHeroPathSearchRange
                        || !hero.m_PEnvir.CanWalkEx(candidateX, candidateY, false))
                    {
                        continue;
                    }

                    var key = BuildLimitedHeroPathKey(candidateX, candidateY);
                    if (!visited.Add(key))
                    {
                        continue;
                    }

                    nodes.Add(new PointInfo(candidateX, candidateY));
                    parents.Add(cursor);
                    var nodeIndex = nodes.Count - 1;
                    if (candidateX != targetX || candidateY != targetY)
                    {
                        continue;
                    }

                    while (parents[nodeIndex] > 0)
                    {
                        nodeIndex = parents[nodeIndex];
                    }

                    nextX = nodes[nodeIndex].nX;
                    nextY = nodes[nodeIndex].nY;
                    return true;
                }
            }

            return false;
        }

        private static int BuildLimitedHeroPathKey(int x, int y)
        {
            return (x << 16) ^ (y & 0xFFFF);
        }

        private static TFindPath EnsureLimitedHeroFindPath()
        {
            M2Share.g_FindPath ??= new TFindPath();
            return M2Share.g_FindPath;
        }

        private static bool TryLimitedHeroWalk(TPlayObject hero, byte dir)
        {
            if (hero == null)
            {
                return false;
            }

            if (!hero.WalkTo(dir, false))
            {
                return false;
            }

            hero.m_dwWalkTick = HUtil32.GetTickCount();
            return true;
        }

        private bool IsLegacyHeroCoordinateInMapForOwner(short x, short y)
        {
            return m_PEnvir != null && x >= 0 && y >= 0 && x < m_PEnvir.wWidth && y < m_PEnvir.wHeight;
        }

        private static int GetLimitedHeroDistance(TBaseObject actor, int x, int y)
        {
            if (actor == null)
            {
                return int.MaxValue;
            }

            return Math.Max(Math.Abs(actor.m_nCurrX - x), Math.Abs(actor.m_nCurrY - y));
        }

        private static int GetLimitedHeroDistanceScore(TBaseObject actor, int x, int y)
        {
            if (actor == null)
            {
                return int.MaxValue;
            }

            var dx = actor.m_nCurrX - x;
            var dy = actor.m_nCurrY - y;
            return dx * dx + dy * dy;
        }

        private string BuildLimitedHeroDetailPayload()
        {
            if (TryGetAttachedLimitedHero(out var hero))
            {
                return BuildLimitedHeroPayload(
                    "Online",
                    hero.m_sCharName,
                    hero.m_btJob,
                    hero.m_Abil,
                    sealedState: false,
                    CountHeroItems(hero.m_UseItems),
                    CountHeroItems(hero.m_ItemList),
                    hero.m_MagicList?.Count ?? 0)
                    + "|Equip=" + BuildHeroItemSection(hero.m_UseItems)
                    + "|Bag=" + BuildHeroItemSection(hero.m_ItemList)
                    + "|Skills=" + BuildHeroMagicSection(hero.m_MagicList);
            }

            var snapshot = LimitedHeroSnapshots.GetRecallSnapshot(this);
            if (snapshot != null)
            {
                return BuildLimitedHeroPayload(
                    snapshot.boSealed ? "Sealed" : "Offline",
                    snapshot.sHeroName,
                    snapshot.btJob,
                    snapshot.Abil,
                    snapshot.boSealed,
                    CountHeroItems(snapshot.HumItems),
                    CountHeroItems(snapshot.BagItems),
                    CountHeroMagics(snapshot.Magic))
                    + "|Equip=" + BuildHeroItemSection(snapshot.HumItems)
                    + "|Bag=" + BuildHeroItemSection(snapshot.BagItems)
                    + "|Skills=" + BuildHeroMagicSection(snapshot.Magic);
            }

            return BuildLimitedHeroPanelPayload() + "|Equip=|Bag=|Skills=";
        }

        private static string BuildLimitedHeroPayload(
            string state,
            string name,
            byte job,
            TAbility ability,
            bool sealedState,
            int equipCount,
            int bagCount,
            int skillCount)
        {
            ability ??= new TAbility();
            return string.Join("|",
                SanitizeLimitedHeroField(state),
                SanitizeLimitedHeroField(name),
                GetLimitedHeroJobName(job),
                ability.Level.ToString(CultureInfo.InvariantCulture),
                ability.HP.ToString(CultureInfo.InvariantCulture),
                ability.MaxHP.ToString(CultureInfo.InvariantCulture),
                ability.MP.ToString(CultureInfo.InvariantCulture),
                ability.MaxMP.ToString(CultureInfo.InvariantCulture),
                sealedState ? "1" : "0",
                equipCount.ToString(CultureInfo.InvariantCulture),
                bagCount.ToString(CultureInfo.InvariantCulture),
                skillCount.ToString(CultureInfo.InvariantCulture));
        }

        private bool TryGetAttachedLimitedHero(out TPlayObject hero)
        {
            hero = null;
            if (m_SlaveList == null)
            {
                return false;
            }

            for (var i = 0; i < m_SlaveList.Count; i++)
            {
                if (LimitedHeroSnapshots.TryGetAttachedPlayerHero(this, m_SlaveList[i], out hero))
                {
                    return true;
                }
            }

            return false;
        }

        private static bool TryFindLimitedHeroBagItem(TPlayObject owner, int makeIndex, out TUserItem item, out int bagIndex)
        {
            item = null;
            bagIndex = -1;
            if (owner?.m_ItemList == null || makeIndex <= 0)
            {
                return false;
            }

            for (var i = 0; i < owner.m_ItemList.Count; i++)
            {
                var candidate = owner.m_ItemList[i];
                if (candidate == null || candidate.wIndex <= 0 || candidate.MakeIndex != makeIndex)
                {
                    continue;
                }

                item = candidate;
                bagIndex = i;
                return true;
            }

            return false;
        }

        private bool TryLegacyHeroPutBag(int makeIndex, string itemName, out LegacyHeroBagFailure failure)
        {
            failure = LegacyHeroBagFailure.General;
            if (!TryGetAttachedLimitedHero(out var hero)
                || !TryFindLimitedHeroBagItem(this, makeIndex, out var item, out var bagIndex)
                || !MatchesLimitedHeroItemName(item, itemName))
            {
                failure = LegacyHeroBagFailure.ItemRejected;
                return false;
            }

            if (!CanMoveStandardItem(item, GoodItem.BindNoHero, "给英雄使用"))
            {
                failure = LegacyHeroBagFailure.ItemRejected;
                return false;
            }

            if (!HasLimitedHeroBagSpace(hero))
            {
                SysMsg("英雄背包空间不足。", MsgColor.Red, MsgType.Hint);
                failure = LegacyHeroBagFailure.HeroBagFull;
                return false;
            }

            m_ItemList.RemoveAt(bagIndex);
            hero.m_ItemList.Add(item);
            WeightChanged();
            hero.WeightChanged();
            return true;
        }

        private bool TryLegacyHeroTakeBack(int makeIndex, string itemName, out LegacyHeroBagFailure failure)
        {
            failure = LegacyHeroBagFailure.OwnerBagFull;
            if (!TryGetAttachedLimitedHero(out var hero)
                || !TryFindLimitedHeroBagItem(hero, makeIndex, out var item, out var bagIndex)
                || !MatchesLimitedHeroItemName(item, itemName))
            {
                return false;
            }

            if (!AddItemToBag(item))
            {
                SysMsg("背包空间不足，无法取回英雄背包物品。", MsgColor.Red, MsgType.Hint);
                return false;
            }

            hero.m_ItemList.RemoveAt(bagIndex);
            hero.WeightChanged();
            return true;
        }

        private bool TryLegacyHeroTakeOn(int makeIndex, int slot, string itemName)
        {
            if (slot < 0
                || slot >= TLimitedHeroData.LegacyHeroUseItemSlotCount
                || !TryGetAttachedLimitedHero(out var hero)
                || !TryFindLimitedHeroBagItem(hero, makeIndex, out var item, out var bagIndex)
                || !MatchesLimitedHeroItemName(item, itemName))
            {
                return false;
            }

            var stdItem = M2Share.UserEngine?.GetStdItem(item.wIndex);
            if (stdItem == null
                || !CanMoveStandardItem(item, GoodItem.BindNoHero, "给英雄使用")
                || !M2Share.CheckUserItems(slot, stdItem)
                || !CanLimitedHeroTakeOnItem(hero, (byte)slot, item, stdItem, bagIndex))
            {
                return false;
            }

            var takeOffItem = hero.m_UseItems[slot];
            var takeOffStdItem = IsValidLimitedHeroItem(takeOffItem)
                ? M2Share.UserEngine?.GetStdItem(takeOffItem.wIndex)
                : null;
            if (IsValidLimitedHeroItem(takeOffItem) && !CanLimitedHeroTakeOffItem(hero, (byte)slot, takeOffItem))
            {
                return false;
            }

            hero.m_ItemList.RemoveAt(bagIndex);
            if (IsValidLimitedHeroItem(takeOffItem))
            {
                hero.m_ItemList.Add(takeOffItem);
            }

            if (IsLimitedHeroDurabilityLockMode(stdItem) && item.btValue[8] != 0)
            {
                item.btValue[8] = 0;
            }

            hero.m_UseItems[slot] = item;
            hero.ApplyBindOnEquip(stdItem, item);
            RefreshLimitedHeroAbilities(hero);
            if (IsValidLimitedHeroItem(takeOffItem))
            {
                hero.RunTakeOffSuccessFunctionNpc(this, (byte)slot, takeOffItem, takeOffStdItem);
            }
            hero.RunTakeOnSuccessFunctionNpc(this, (byte)slot, item, stdItem);
            return true;
        }

        private bool TryLegacyHeroTakeOff(int makeIndex, int slot, string itemName)
        {
            if (slot < 0 || slot >= TLimitedHeroData.LegacyHeroUseItemSlotCount || !TryGetAttachedLimitedHero(out var hero))
            {
                return false;
            }

            var item = hero.m_UseItems[slot];
            var stdItem = IsValidLimitedHeroItem(item)
                ? M2Share.UserEngine?.GetStdItem(item.wIndex)
                : null;
            if (!IsValidLimitedHeroItem(item)
                || item.MakeIndex != makeIndex
                || !MatchesLimitedHeroItemName(item, itemName)
                || !CanLimitedHeroTakeOffItem(hero, (byte)slot, item))
            {
                return false;
            }

            if (!HasLimitedHeroBagSpace(hero))
            {
                SysMsg("英雄背包空间不足，无法取下装备。", MsgColor.Red, MsgType.Hint);
                return false;
            }

            hero.m_ItemList.Add(item);
            hero.m_UseItems[slot] = null;
            RefreshLimitedHeroAbilities(hero);
            hero.RunTakeOffSuccessFunctionNpc(this, (byte)slot, item, stdItem);
            return true;
        }

        private bool TryLegacyHeroEat(int makeIndex, out int restoreDura)
        {
            restoreDura = 0;
            if (makeIndex <= 0
                || !TryGetAttachedLimitedHero(out var hero)
                || hero.m_boDeath
                || !hero.m_boCanUseItem
                || !TryFindLimitedHeroBagItem(hero, makeIndex, out var item, out var bagIndex))
            {
                return false;
            }

            restoreDura = item.Dura;
            var stdItem = M2Share.UserEngine?.GetStdItem(item.wIndex);
            if (stdItem == null
                || !CanMoveStandardItem(item, GoodItem.BindNoHero, "给英雄使用")
                || !hero.CheckItemBindUse(item))
            {
                return false;
            }

            var useRequest = new PlayerItemUseCheckRequest("HeroUse", item, bagIndex, hero.m_boDeath);
            var useHookResult = M2Share.CSharpScriptManager?.TryHandlePlayerItemUseCheck(hero, useRequest) ?? ScriptHookResult.Continue;
            if (useHookResult == ScriptHookResult.Cancel)
            {
                if (!string.IsNullOrWhiteSpace(useRequest.FailMessage))
                {
                    SysMsg(useRequest.FailMessage, MsgColor.Red, MsgType.Hint);
                }

                return false;
            }

            if (stdItem.StdMode == 49
                && hero.TryCancelUseBeadByFunctionNpc(this, item, stdItem, "@HeroBeginUseBead", "@BeginUseExpSpiritBeads"))
            {
                return false;
            }

            if (!TryConsumeLimitedHeroUseItem(hero, item, stdItem, out var removeItem))
            {
                return false;
            }

            if (removeItem)
            {
                hero.ClearDeletedBagItemScriptReferences(item);
                Dispose(item);
                hero.m_ItemList.RemoveAt(bagIndex);
            }

            hero.WeightChanged();
            return true;
        }

        private bool TryConsumeLimitedHeroUseItem(TPlayObject hero, TUserItem item, GoodItem stdItem, out bool removeItem)
        {
            removeItem = true;
            switch (stdItem.StdMode)
            {
                case 0:
                case 1:
                case 3:
                    return hero.EatItems(stdItem, item);
                case 2:
                    if (IsDurableStdModeFunItem(stdItem))
                    {
                        if (hero.UseStdmodeFunItem(item, stdItem, out var removeStdMode2Item, out _))
                        {
                            removeItem = removeStdMode2Item;
                            return true;
                        }

                        return false;
                    }

                    return hero.EatItems(stdItem, item);
                case 4:
                    return hero.ReadBook(stdItem, item);
                case 31:
                    if (stdItem.AniCount == 0)
                    {
                        if (hero.TryHandleCSharpUseItem(item, stdItem, out var csharpHandled))
                        {
                            return true;
                        }

                        return !csharpHandled
                            && hero.m_ItemList.Count + 6 - 1 <= Grobal2.MAXBAGITEM
                            && TryAddLimitedHeroUnbindItems(hero, ClientUseItems_GetUnbindItemName(stdItem.Shape), 6);
                    }

                    if (stdItem.AniCount == LimitedHeroSupplyPackageAniCountHp
                        || stdItem.AniCount == LimitedHeroSupplyPackageAniCountMp
                        || stdItem.AniCount == LimitedHeroSupplyPackageAniCountSpecial)
                    {
                        if (hero.TryHandleCSharpUseItem(item, stdItem, out var csharpHandled))
                        {
                            return true;
                        }

                        if (csharpHandled)
                        {
                            return false;
                        }

                        if (TryConsumeLimitedHeroSupplyPackageItem(hero, stdItem))
                        {
                            return true;
                        }
                    }

                    if (hero.UseStdmodeFunItem(item, stdItem, out var removeFunItem, out _))
                    {
                        removeItem = removeFunItem;
                        return true;
                    }

                    return false;
                case 42:
                    return hero.TryHandleCSharpUseItem(item, stdItem, out _);
                case 49:
                    return hero.TryUseExpSpiritBeadItem(item, stdItem);
                default:
                    return false;
            }
        }

        private bool TryConsumeLimitedHeroSupplyPackageItem(TPlayObject hero, GoodItem stdItem)
        {
            return (stdItem.AniCount == LimitedHeroSupplyPackageAniCountHp
                    || stdItem.AniCount == LimitedHeroSupplyPackageAniCountMp
                    || stdItem.AniCount == LimitedHeroSupplyPackageAniCountSpecial)
                && HasLimitedHeroUnbindPackageSpace(hero)
                && TryAddLimitedHeroUnbindItems(
                    hero,
                    ClientUseItems_GetUnbindItemName(stdItem.Shape),
                    LimitedHeroSupplyPackageCount);
        }

        private bool TryAddLimitedHeroUnbindItems(TPlayObject hero, string itemName, int count)
        {
            if (hero?.m_ItemList == null || string.IsNullOrWhiteSpace(itemName) || count <= 0)
            {
                return false;
            }

            if (hero.m_ItemList.Count + count - 1 > Grobal2.MAXBAGITEM)
            {
                return false;
            }

            var createdItems = new List<TUserItem>();
            for (var i = 0; i < count; i++)
            {
                var userItem = new TUserItem();
                if (!M2Share.UserEngine.CopyToUserItemFromName(itemName, ref userItem))
                {
                    Dispose(userItem);
                    for (var j = 0; j < createdItems.Count; j++)
                    {
                        Dispose(createdItems[j]);
                    }

                    return false;
                }

                createdItems.Add(userItem);
            }

            for (var i = 0; i < createdItems.Count; i++)
            {
                hero.m_ItemList.Add(createdItems[i]);
                if (TryBuildLegacyHeroClientItem(createdItems[i], out var clientItem))
                {
                    SendLimitedHeroRawMessage(Grobal2.SM_HEROADDITEM, 0, 0, 0, 0, EDcode.EncodeBuffer(clientItem));
                }
            }

            return true;
        }

        private static bool HasLimitedHeroBagSpace(TPlayObject hero)
        {
            return hero?.m_ItemList != null && hero.m_ItemList.Count < Grobal2.MAXBAGITEM;
        }

        private bool CanLimitedHeroTakeOnItem(TPlayObject hero, byte slot, TUserItem item, GoodItem stdItem, int ownerBagIndex)
        {
            TStdItem standardItem = null;
            stdItem.GetStandardItem(ref standardItem);
            stdItem.GetItemAddValue(item, ref standardItem);
            standardItem.Name = ItmUnit.GetItemName(item);
            if (!hero.CheckTakeOnItems(slot, stdItem, ref standardItem) || !hero.CheckItemBindUse(item))
            {
                return false;
            }

            if (hero.TryCancelTakeOnByFunctionNpc(this, slot, item, stdItem, "@HeroBeginTakeOn"))
            {
                return false;
            }

            var equipRequest = new PlayerItemUseCheckRequest("HeroEquip", item, ownerBagIndex, hero.m_boDeath, slot);
            var equipHookResult = M2Share.CSharpScriptManager?.TryHandlePlayerItemUseCheck(hero, equipRequest) ?? ScriptHookResult.Continue;
            if (equipHookResult != ScriptHookResult.Cancel)
            {
                return true;
            }

            if (!string.IsNullOrWhiteSpace(equipRequest.FailMessage))
            {
                SysMsg(equipRequest.FailMessage, MsgColor.Red, MsgType.Hint);
            }

            return false;
        }

        private bool CanLimitedHeroTakeOffItem(TPlayObject hero, byte slot, TUserItem item)
        {
            var stdItem = M2Share.UserEngine?.GetStdItem(item.wIndex);
            if (stdItem != null)
            {
                if (IsLimitedHeroDurabilityLockMode(stdItem) && !hero.m_boUserUnLockDurg && item.btValue[7] != 0)
                {
                    SysMsg(M2Share.g_sCanotTakeOffItem, MsgColor.Red, MsgType.Hint);
                    return false;
                }

                if (!hero.m_boUserUnLockDurg && (stdItem.Reserved & 2) != 0)
                {
                    SysMsg(M2Share.g_sCanotTakeOffItem, MsgColor.Red, MsgType.Hint);
                    return false;
                }

                if ((stdItem.Reserved & 4) != 0 || M2Share.InDisableTakeOffList(item.wIndex))
                {
                    SysMsg(M2Share.g_sCanotTakeOffItem, MsgColor.Red, MsgType.Hint);
                    return false;
                }
            }

            if (hero.TryCancelTakeOffByFunctionNpc(this, slot, item, stdItem, "@HeroBeginTakeOff"))
            {
                return false;
            }

            var takeOffRequest = new PlayerItemUseCheckRequest("HeroTakeOff", item, -1, hero.m_boDeath, slot);
            var takeOffHookResult = M2Share.CSharpScriptManager?.TryHandlePlayerItemUseCheck(hero, takeOffRequest) ?? ScriptHookResult.Continue;
            if (takeOffHookResult != ScriptHookResult.Cancel)
            {
                return true;
            }

            if (!string.IsNullOrWhiteSpace(takeOffRequest.FailMessage))
            {
                SysMsg(takeOffRequest.FailMessage, MsgColor.Red, MsgType.Hint);
            }

            return false;
        }

        private static bool IsLimitedHeroDurabilityLockMode(GoodItem stdItem)
        {
            return stdItem != null
                && (stdItem.StdMode == 15
                    || stdItem.StdMode == 19
                    || stdItem.StdMode == 20
                    || stdItem.StdMode == 21
                    || stdItem.StdMode == 22
                    || stdItem.StdMode == 23
                    || stdItem.StdMode == 24
                    || stdItem.StdMode == 26);
        }

        private static void RefreshLimitedHeroAbilities(TPlayObject hero)
        {
            if (hero == null)
            {
                return;
            }

            hero.RecalcAbilitys();
            hero.WeightChanged();
            hero.FeatureChanged();
        }

        private static string[] SplitLimitedHeroPayload(string payload)
        {
            return (payload ?? string.Empty)
                .Split(new[] { '|', ',', ';', ' ' }, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        }

        private static bool TryParseLimitedHeroInt(string payload, int position, out int value)
        {
            return TryParseLimitedHeroInt(SplitLimitedHeroPayload(payload), position, out value);
        }

        private static bool TryParseLimitedHeroInt(string[] parts, int position, out int value)
        {
            value = 0;
            return parts != null
                && position >= 0
                && position < parts.Length
                && int.TryParse(parts[position], NumberStyles.Integer, CultureInfo.InvariantCulture, out value);
        }

        private static bool IsLimitedHeroPayloadKind(string value, string expected)
        {
            return string.Equals(value, expected, StringComparison.OrdinalIgnoreCase);
        }

        private void SendLimitedHeroFail(string action, string message)
        {
            SendLimitedHeroDefMessage(Grobal2.SM_LIMITEDHERO_FAIL, ObjectId, 0, 0, 0, SanitizeLimitedHeroField(action) + "|" + SanitizeLimitedHeroField(message));
        }

        private void RefreshLimitedHeroOwnerBag()
        {
            try
            {
                ClientQueryBagItems();
            }
            catch (Exception ex)
            {
                M2Share.MainOutMessage("[LimitedHero] 刷新主号背包失败 player=" + (m_sCharName ?? string.Empty)
                    + " error=" + ex.Message);
            }
        }

        internal bool RefreshAttachedHeroBagForScript(TPlayObject hero)
        {
            if (!LimitedHeroSnapshots.TryGetAttachedPlayerHero(this, hero, out _))
            {
                return false;
            }

            try
            {
                return ClientQueryLegacyHeroBagItems();
            }
            catch (Exception ex)
            {
                M2Share.MainOutMessage("[LimitedHero] 脚本刷新英雄背包失败 owner=" + (m_sCharName ?? string.Empty)
                    + " hero=" + (hero?.m_sCharName ?? string.Empty)
                    + " error=" + ex.Message);
                return false;
            }
        }

        private IEnumerable<TUserItem> GetLimitedHeroBagItemsForLegacy()
        {
            if (TryGetAttachedLimitedHero(out var hero))
            {
                return hero.m_ItemList ?? Array.Empty<TUserItem>();
            }

            var snapshot = LimitedHeroSnapshots.GetRecallSnapshot(this);
            return snapshot?.BagItems ?? Array.Empty<TUserItem>();
        }

        private IEnumerable<TUserItem> GetLimitedHeroUseItemsForLegacy()
        {
            if (TryGetAttachedLimitedHero(out var hero))
            {
                return hero.m_UseItems ?? Array.Empty<TUserItem>();
            }

            var snapshot = LimitedHeroSnapshots.GetRecallSnapshot(this);
            return snapshot?.HumItems ?? Array.Empty<TUserItem>();
        }

        private static int GetLegacyHeroBagSize()
        {
            return Math.Min(TLimitedHeroData.LegacyHeroClientBagSize, Grobal2.MAXBAGITEM);
        }

        private void SendLegacyHeroExchangeFail(LegacyHeroBagFailure failure)
        {
            SendLimitedHeroDefMessage(Grobal2.SM_HEROEXCHGBAGITEM_FAIL, GetLegacyHeroExchangeFailureRecog(failure), 0, 0, 0, string.Empty);
        }

        private bool TryLegacyHeroDropItem(int makeIndex, int dropCount, string itemName, out string responseItemName)
        {
            responseItemName = itemName ?? string.Empty;
            if (makeIndex <= 0 || !TryGetAttachedLimitedHero(out var hero) || hero.m_PEnvir == null)
            {
                return false;
            }

            if (M2Share.g_Config.boInSafeDisableDrop && hero.InSafeZone())
            {
                SysMsg(M2Share.g_sCanotDropInSafeZoneMsg, MsgColor.Red, MsgType.Hint);
                return false;
            }

            if (!hero.m_boCanDrop || hero.m_PEnvir.Flag.boNOTHROWITEM)
            {
                SysMsg(M2Share.g_sCanotDropItemMsg, MsgColor.Red, MsgType.Hint);
                return false;
            }

            if (!TryFindLimitedHeroBagItem(hero, makeIndex, out var item, out var bagIndex))
            {
                return false;
            }

            if (string.IsNullOrWhiteSpace(responseItemName))
            {
                responseItemName = GetHeroItemName(item);
            }

            var stdItem = M2Share.UserEngine?.GetStdItem(item.wIndex);
            if (stdItem == null || !CanMoveStandardItem(item, GoodItem.BindDontDrop, "丢弃"))
            {
                return false;
            }

            if (stdItem.HasBindFlag(GoodItem.BindDestroyOnDrop)
                || (M2Share.g_Config.boControlDropItem
                && stdItem.Price < M2Share.g_Config.nCanDropPrice
                && m_btPermission < 10))
            {
                Dispose(item);
                hero.m_ItemList.RemoveAt(bagIndex);
                hero.WeightChanged();
                return true;
            }

            if (!hero.DropItemDown(item, 1, false, null, hero))
            {
                return false;
            }

            Dispose(item);
            hero.m_ItemList.RemoveAt(bagIndex);
            hero.WeightChanged();
            return true;
        }

        private bool TryLegacyHeroSetTarget(int targetObjectId, int targetX, int targetY, out string failMessage)
        {
            failMessage = string.Empty;
            if (!TryGetAttachedLimitedHero(out var hero) || hero.m_PEnvir == null)
            {
                failMessage = "未找到在线英雄。";
                return false;
            }

            if (targetObjectId > 0)
            {
                var target = M2Share.ObjectManager?.Get(targetObjectId);
                if (!CanLegacyHeroAttackTarget(hero, target, out failMessage))
                {
                    return false;
                }

                hero.SetTargetCreat(target);
                hero.m_nTargetX = target.m_nCurrX;
                hero.m_nTargetY = target.m_nCurrY;
                m_boLimitedHeroGuardPointActive = false;
                m_nLimitedHeroGuardX = 0;
                m_nLimitedHeroGuardY = 0;
                return true;
            }

            if (!IsLegacyHeroCoordinateInMap(hero, targetX, targetY))
            {
                failMessage = "英雄守护坐标无效。";
                return false;
            }

            hero.m_TargetCret = null;
            hero.m_nTargetX = (short)targetX;
            hero.m_nTargetY = (short)targetY;
            hero.m_dwTargetFocusTick = 0;
            m_boLimitedHeroGuardPointActive = true;
            m_nLimitedHeroGuardX = (short)targetX;
            m_nLimitedHeroGuardY = (short)targetY;
            return true;
        }

        private static bool CanLegacyHeroAttackTarget(TPlayObject hero, TBaseObject target, out string failMessage)
        {
            failMessage = string.Empty;
            if (target == null)
            {
                failMessage = "英雄目标不存在。";
                return false;
            }

            if (ReferenceEquals(hero, target) || ReferenceEquals(hero.m_Master, target))
            {
                failMessage = "英雄目标无效。";
                return false;
            }

            if (target.m_boDeath || target.m_boGhost || target.m_PEnvir == null || target.m_PEnvir != hero.m_PEnvir)
            {
                failMessage = "英雄目标已失效。";
                return false;
            }

            if (!hero.IsProperTarget(target))
            {
                failMessage = "英雄无法攻击该目标。";
                return false;
            }

            return true;
        }

        private bool TryLegacyHeroRecallSlave(out int recalledCount)
        {
            recalledCount = 0;
            if (!TryGetAttachedLimitedHero(out var hero) || hero.m_PEnvir == null || hero.m_SlaveList == null)
            {
                return false;
            }

            var now = HUtil32.GetTickCount();
            var inheritedTarget = ResolveLimitedHeroRecallTarget(hero);
            var recalledFollowCount = 0;
            var recalledGuardCount = 0;
            var lastRecalledSlaveId = 0;
            for (var i = hero.m_SlaveList.Count - 1; i >= 0; i--)
            {
                var slave = hero.m_SlaveList[i];
                if (slave == null
                    || ReferenceEquals(slave, hero)
                    || slave.m_Master != hero
                    || slave.m_boDeath
                    || slave.m_boGhost)
                {
                    continue;
                }

                var targetX = hero.m_nCurrX;
                var targetY = hero.m_nCurrY;
                if (!TryGetLegacyHeroRecallPosition(hero, recalledCount, ref targetX, ref targetY))
                {
                    hero.GetFrontPosition(ref targetX, ref targetY);
                }

                slave.m_TargetCret = null;
                if (inheritedTarget == null
                    && TryApplyLimitedHeroRecalledSlaveIdleState(hero, slave, out var guardState))
                {
                    if (guardState)
                    {
                        recalledGuardCount++;
                    }
                    else
                    {
                        recalledFollowCount++;
                    }
                }

                slave.SpaceMove(hero.m_PEnvir.sMapName, targetX, targetY, 1);
                lastRecalledSlaveId = slave.ObjectId;
                recalledCount++;
            }

            if (recalledCount > 0)
            {
                var recalledTargetCount = inheritedTarget == null
                    ? 0
                    : AssignLimitedHeroSlaveTargets(hero, inheritedTarget, now);
                RecordLimitedHeroRecallAi(
                    recalledCount,
                    lastRecalledSlaveId,
                    recalledTargetCount,
                    recalledFollowCount,
                    recalledGuardCount,
                    now);
            }

            return recalledCount > 0;
        }

        private TBaseObject ResolveLimitedHeroRecallTarget(TPlayObject hero)
        {
            if (hero == null || m_boLimitedHeroGuardPointActive)
            {
                return null;
            }

            if (CanLegacyHeroAttackTarget(hero, hero.m_TargetCret, out _))
            {
                return hero.m_TargetCret;
            }

            hero.m_TargetCret = null;
            if (CanLegacyHeroAttackTarget(hero, m_TargetCret, out _))
            {
                return m_TargetCret;
            }

            return null;
        }

        private bool TryApplyLimitedHeroRecalledSlaveIdleState(TPlayObject hero, TBaseObject slave, out bool guardState)
        {
            guardState = false;
            if (hero?.m_PEnvir == null || slave is not AnimalObject animal)
            {
                return false;
            }

            short targetX;
            short targetY;
            if (m_boLimitedHeroGuardPointActive
                && IsLegacyHeroCoordinateInMap(hero, m_nLimitedHeroGuardX, m_nLimitedHeroGuardY))
            {
                targetX = m_nLimitedHeroGuardX;
                targetY = m_nLimitedHeroGuardY;
                guardState = true;
            }
            else
            {
                targetX = hero.m_nCurrX;
                targetY = hero.m_nCurrY;
                hero.GetBackPosition(ref targetX, ref targetY);
                if (!IsLegacyHeroCoordinateInMap(hero, targetX, targetY))
                {
                    targetX = hero.m_nCurrX;
                    targetY = hero.m_nCurrY;
                }
            }

            animal.m_nTargetX = targetX;
            animal.m_nTargetY = targetY;
            return true;
        }

        private void RecordLimitedHeroRecallAi(
            int recalledCount,
            int lastRecalledSlaveId,
            int targetCount,
            int followCount,
            int guardCount,
            int now)
        {
            if (recalledCount <= 0)
            {
                return;
            }

            m_nLimitedHeroAiRecallCount += recalledCount;
            m_nLimitedHeroAiLastRecallCount = recalledCount;
            m_nLimitedHeroAiLastRecalledSlaveId = lastRecalledSlaveId;
            m_nLimitedHeroAiRecallTargetCount += Math.Max(0, targetCount);
            m_nLimitedHeroAiRecallFollowCount += Math.Max(0, followCount);
            m_nLimitedHeroAiRecallGuardCount += Math.Max(0, guardCount);
            m_dwLimitedHeroAiRecallTick = now;
            m_dwLimitedHeroAiTick = now;
        }

        private bool TryLegacyHeroJointAttack(out int magicId, out int targetObjectId, out int damage, out string failMessage)
        {
            magicId = 0;
            targetObjectId = 0;
            damage = 0;
            failMessage = string.Empty;
            ClearLegacyHeroJointAttackState();
            var now = HUtil32.GetTickCount();

            if (!TryGetAttachedLimitedHero(out var hero) || hero.m_PEnvir == null)
            {
                RecordLegacyHeroJointAttackFailure(0, null, "未找到在线英雄。", now, false);
                failMessage = m_sLimitedHeroJointAttackLastFailReason;
                return false;
            }

            var target = hero.m_TargetCret ?? m_TargetCret;
            if (!CanLegacyHeroAttackTarget(hero, target, out failMessage))
            {
                RecordLegacyHeroJointAttackFailure(0, target, failMessage, now, false);
                return false;
            }

            magicId = ResolveLegacyHeroJointAttackMagicId(m_btJob, hero.m_btJob);
            if (magicId == 0)
            {
                RecordLegacyHeroJointAttackFailure(0, target, "英雄职业组合无法触发合击。", now, false);
                failMessage = m_sLimitedHeroJointAttackLastFailReason;
                return false;
            }

            var heroMagic = FindLegacyHeroMagic(hero, magicId);
            if (heroMagic == null)
            {
                RecordLegacyHeroJointAttackFailure(magicId, target, "英雄未学习对应合击技能。", now, false);
                failMessage = m_sLimitedHeroJointAttackLastFailReason;
                return false;
            }

            if (!CanRunLegacyHeroJointAttackActors(hero, target, out failMessage))
            {
                RecordLegacyHeroJointAttackFailure(magicId, target, failMessage, now, false);
                return false;
            }

            if (!CanRunLegacyHeroJointAttackCooldown(now, out _))
            {
                RecordLegacyHeroJointAttackFailure(magicId, target, "英雄合击冷却中。", now, true);
                failMessage = m_sLimitedHeroJointAttackLastFailReason;
                return false;
            }

            if (!TryGetLegacyHeroFireDragonHeart(hero, out var fireDragonHeart, out _))
            {
                RecordLegacyHeroJointAttackFailure(magicId, target, "英雄未佩戴火龙之心。", now, false);
                failMessage = m_sLimitedHeroJointAttackLastFailReason;
                return false;
            }

            if (!HasLegacyHeroFireDragonHeartEnergy(fireDragonHeart))
            {
                RecordLegacyHeroJointAttackFailure(magicId, target, "火龙之心能量不足。", now, false);
                failMessage = m_sLimitedHeroJointAttackLastFailReason;
                return false;
            }

            LockLegacyHeroJointAttackTarget(hero, target, magicId, now);
            if (!ExecuteLegacyHeroJointAttack(hero, target, heroMagic, fireDragonHeart, magicId, out damage, out failMessage))
            {
                ClearLegacyHeroJointAttackState();
                RecordLegacyHeroJointAttackFailure(magicId, target, failMessage, HUtil32.GetTickCount(), false);
                return false;
            }

            targetObjectId = target.ObjectId;
            return true;
        }

        private void ClearLegacyHeroJointAttackState()
        {
            m_boLimitedHeroJointAttackQueued = false;
            m_boLimitedHeroJointAttackExecuted = false;
            m_nLimitedHeroJointAttackMagicId = 0;
            m_nLimitedHeroJointAttackTargetId = 0;
            m_nLimitedHeroJointAttackDamage = 0;
            m_dwLimitedHeroJointAttackTick = 0;
            m_dwLimitedHeroJointAttackExecutedTick = 0;
            m_nLimitedHeroJointAttackLockedTargetId = 0;
            m_nLimitedHeroJointAttackLockedTargetX = 0;
            m_nLimitedHeroJointAttackLockedTargetY = 0;
            m_nLimitedHeroJointAttackDuraMessageCount = 0;
            m_nLimitedHeroJointAttackPowerMessageCount = 0;
            m_nLimitedHeroJointAttackSpellMessageCount = 0;
            m_nLimitedHeroJointAttackLastDuraMessageDura = 0;
            m_nLimitedHeroJointAttackLastDuraMessageMax = 0;
            m_nLimitedHeroJointAttackLastPowerMessageEnergy = 0;
            m_nLimitedHeroJointAttackLastPowerMessageMax = 0;
            m_nLimitedHeroJointAttackLastSpellMessageHeroId = 0;
            m_nLimitedHeroJointAttackLastSpellMessageMagicId = 0;
            m_nLimitedHeroJointAttackLastSpellMessageTargetX = 0;
            m_nLimitedHeroJointAttackLastSpellMessageTargetY = 0;
        }

        private bool CanRunLegacyHeroJointAttackActors(TPlayObject hero, TBaseObject target, out string failMessage)
        {
            failMessage = string.Empty;
            ProcessLimitedHeroForcePeaceCancelTimer(hero, HUtil32.GetTickCount());
            if (hero == null || target == null)
            {
                failMessage = "英雄合击状态不完整。";
                return false;
            }

            if (m_boDeath || m_boGhost || m_PEnvir == null)
            {
                failMessage = "主号当前无法触发合击。";
                return false;
            }

            if (m_PEnvir != hero.m_PEnvir || m_PEnvir != target.m_PEnvir)
            {
                failMessage = "主号、英雄和目标不在同一地图。";
                return false;
            }

            if (m_wStatusTimeArr != null
                && (m_wStatusTimeArr[Grobal2.POISON_LOCKSPELL] != 0
                    || m_wStatusTimeArr[Grobal2.POISON_DONTMOVE] != 0
                    || m_wStatusTimeArr[Grobal2.POISON_STONE] != 0 && !(M2Share.g_Config?.ClientConf?.boParalyCanSpell ?? false)))
            {
                failMessage = "主号当前状态无法触发合击。";
                return false;
            }

            if (m_btJob == M2Share.jWarr)
            {
                if (!m_boCanHit)
                {
                    failMessage = "主号当前无法执行合击攻击动作。";
                    return false;
                }
            }
            else if (!m_boCanSpell)
            {
                failMessage = "主号当前无法执行合击施法动作。";
                return false;
            }

            if (hero.m_Master != this
                || hero.m_boDeath
                || hero.m_boGhost
                || hero.m_boNoAttackMode)
            {
                failMessage = "英雄当前无法参与合击。";
                return false;
            }

            if (hero.m_wStatusTimeArr != null
                && (hero.m_wStatusTimeArr[Grobal2.POISON_LOCKSPELL] != 0
                    || hero.m_wStatusTimeArr[Grobal2.POISON_DONTMOVE] != 0
                    || hero.m_wStatusTimeArr[Grobal2.POISON_STONE] != 0 && !(M2Share.g_Config?.ClientConf?.boParalyCanSpell ?? false)))
            {
                failMessage = "英雄当前状态无法参与合击。";
                return false;
            }

            if (hero.m_btJob == M2Share.jWarr)
            {
                if (!hero.m_boCanHit)
                {
                    failMessage = "英雄当前无法执行合击攻击动作。";
                    return false;
                }
            }
            else if (!hero.m_boCanSpell)
            {
                failMessage = "英雄当前无法执行合击施法动作。";
                return false;
            }

            return true;
        }

        private bool CanRunLegacyHeroJointAttackCooldown(int now, out int remaining)
        {
            remaining = 0;
            if (m_dwLimitedHeroJointAttackLastSuccessTick <= 0)
            {
                return true;
            }

            var elapsed = now - m_dwLimitedHeroJointAttackLastSuccessTick;
            if (elapsed < 0 || elapsed >= LegacyHeroJointAttackCooldown)
            {
                return true;
            }

            remaining = LegacyHeroJointAttackCooldown - elapsed;
            return false;
        }

        private void LockLegacyHeroJointAttackTarget(TPlayObject hero, TBaseObject target, int magicId, int now)
        {
            hero.SetTargetCreat(target);
            hero.m_nTargetX = target.m_nCurrX;
            hero.m_nTargetY = target.m_nCurrY;
            m_boLimitedHeroGuardPointActive = false;
            m_nLimitedHeroGuardX = 0;
            m_nLimitedHeroGuardY = 0;
            m_boLimitedHeroJointAttackQueued = true;
            m_nLimitedHeroJointAttackMagicId = magicId;
            m_nLimitedHeroJointAttackTargetId = target.ObjectId;
            m_nLimitedHeroJointAttackLockedTargetId = target.ObjectId;
            m_nLimitedHeroJointAttackLockedTargetX = target.m_nCurrX;
            m_nLimitedHeroJointAttackLockedTargetY = target.m_nCurrY;
            m_dwLimitedHeroJointAttackTick = now;
        }

        private void RecordLegacyHeroJointAttackFailure(
            int magicId,
            TBaseObject target,
            string reason,
            int now,
            bool cooldownReject)
        {
            m_nLimitedHeroJointAttackFailCount++;
            if (cooldownReject)
            {
                m_nLimitedHeroJointAttackCooldownRejectCount++;
            }

            m_nLimitedHeroJointAttackLastFailMagicId = magicId;
            m_nLimitedHeroJointAttackLastFailTargetId = target?.ObjectId ?? 0;
            m_dwLimitedHeroJointAttackLastFailTick = now;
            m_sLimitedHeroJointAttackLastFailReason = reason ?? string.Empty;
        }

        private bool ExecuteLegacyHeroJointAttack(
            TPlayObject hero,
            TBaseObject target,
            TUserMagic heroMagic,
            TUserItem fireDragonHeart,
            int magicId,
            out int damage,
            out string failMessage)
        {
            damage = 0;
            failMessage = string.Empty;

            if (hero == null || target == null || heroMagic == null || fireDragonHeart == null)
            {
                failMessage = "英雄合击状态不完整。";
                return false;
            }

            if (!CanLegacyHeroAttackTarget(hero, target, out failMessage))
            {
                return false;
            }

            var rawDamage = CalculateLegacyHeroJointAttackRawDamage(hero, heroMagic, magicId);
            if (rawDamage <= 0)
            {
                failMessage = "英雄合击伤害不足。";
                return false;
            }

            var useMagicDefense = UsesLegacyHeroJointAttackMagicDefense(magicId);
            damage = useMagicDefense
                ? target.GetMagStruckDamage(hero, rawDamage)
                : target.GetHitStruckDamage(hero, rawDamage);
            if (damage <= 0)
            {
                failMessage = "英雄合击未能造成有效伤害。";
                return false;
            }

            target.SetLastHiter(hero);
            target.StruckDamage(damage);
            target.HealthSpellChanged();
            target.SendRefMsg(useMagicDefense ? Grobal2.RM_STRUCK_MAG : Grobal2.RM_STRUCK, (short)damage, target.m_WAbil.HP, target.m_WAbil.MaxHP, hero.ObjectId, string.Empty);
            if (target.m_btRaceServer != Grobal2.RC_PLAYOBJECT)
            {
                target.SendMsg(target, Grobal2.RM_STRUCK, (short)damage, target.m_WAbil.HP, target.m_WAbil.MaxHP, hero.ObjectId, string.Empty);
            }

            fireDragonHeart.Dura = 0;
            SendLegacyHeroJointAttackMessages(hero, target, fireDragonHeart, magicId);

            var now = HUtil32.GetTickCount();
            m_boLimitedHeroJointAttackExecuted = true;
            m_nLimitedHeroJointAttackDamage = damage;
            m_dwLimitedHeroJointAttackExecutedTick = now;
            m_dwLimitedHeroJointAttackLastSuccessTick = now;
            m_dwLimitedHeroJointAttackCooldownUntilTick = now + LegacyHeroJointAttackCooldown;
            m_dwLimitedHeroAngryRecoverTick = now;
            TriggerContinueMagicFinishedFunctionNpc();
            return true;
        }

        private void SendLegacyHeroJointAttackMessages(TPlayObject hero, TBaseObject target, TUserItem fireDragonHeart, int magicId)
        {
            var spellTargetX = target.m_nCurrX;
            var spellTargetY = target.m_nCurrY;
            if (m_nLimitedHeroJointAttackLockedTargetId == target.ObjectId)
            {
                spellTargetX = m_nLimitedHeroJointAttackLockedTargetX;
                spellTargetY = m_nLimitedHeroJointAttackLockedTargetY;
            }

            SendLegacyHeroAngryValueChange(fireDragonHeart);

            SendLimitedHeroDefMessage(Grobal2.SM_HEROSPELL, hero.ObjectId, spellTargetX, spellTargetY, magicId, string.Empty);
            m_nLimitedHeroJointAttackSpellMessageCount++;
            m_nLimitedHeroJointAttackLastSpellMessageHeroId = hero.ObjectId;
            m_nLimitedHeroJointAttackLastSpellMessageMagicId = magicId;
            m_nLimitedHeroJointAttackLastSpellMessageTargetX = spellTargetX;
            m_nLimitedHeroJointAttackLastSpellMessageTargetY = spellTargetY;
        }

        private void SendLegacyHeroAngryValueChange(TUserItem fireDragonHeart)
        {
            var currentEnergy = (int)fireDragonHeart.Dura;
            var maxEnergy = Math.Max(1, (int)fireDragonHeart.DuraMax);

            SendLimitedHeroDefMessage(Grobal2.SM_HERODURACHANGE, fireDragonHeart.Dura, Grobal2.U_BUJUK, fireDragonHeart.DuraMax, 0, string.Empty);
            m_nLimitedHeroJointAttackDuraMessageCount++;
            m_nLimitedHeroJointAttackLastDuraMessageDura = currentEnergy;
            m_nLimitedHeroJointAttackLastDuraMessageMax = fireDragonHeart.DuraMax;

            SendLimitedHeroDefMessage(Grobal2.SM_HEROPOWERUP, fireDragonHeart.Dura, 0, maxEnergy, 0, string.Empty);
            m_nLimitedHeroJointAttackPowerMessageCount++;
            m_nLimitedHeroJointAttackLastPowerMessageEnergy = currentEnergy;
            m_nLimitedHeroJointAttackLastPowerMessageMax = maxEnergy;
        }

        private int CalculateLegacyHeroJointAttackRawDamage(TPlayObject hero, TUserMagic heroMagic, int magicId)
        {
            var ownerPower = GetLegacyHeroJointAttackActorPower(this, m_btJob);
            var heroPower = GetLegacyHeroJointAttackActorPower(hero, hero.m_btJob);
            var magicPower = GetLegacyHeroJointAttackMagicPower(heroMagic);
            var rawDamage = ownerPower + heroPower + magicPower;
            if (rawDamage <= 0)
            {
                rawDamage = 30 + Math.Max(0, (int)heroMagic.btLevel) * 10;
            }

            return magicId switch
            {
                60 => HUtil32.Round(rawDamage * 1.20),
                61 => HUtil32.Round(rawDamage * 1.15),
                62 => HUtil32.Round(rawDamage * 1.15),
                63 => HUtil32.Round(rawDamage * 1.10),
                64 => HUtil32.Round(rawDamage * 1.15),
                65 => HUtil32.Round(rawDamage * 1.20),
                _ => rawDamage
            };
        }

        private static int GetLegacyHeroJointAttackActorPower(TPlayObject actor, byte job)
        {
            if (actor == null)
            {
                return 0;
            }

            var ability = job switch
            {
                var value when value == M2Share.jWizard => actor.m_WAbil.MC,
                var value when value == M2Share.jTaos => actor.m_WAbil.SC,
                _ => actor.m_WAbil.DC
            };
            var min = HUtil32.LoWord(ability);
            var max = HUtil32.HiWord(ability);
            return actor.GetAttackPower(min, max - min);
        }

        private static int GetLegacyHeroJointAttackMagicPower(TUserMagic heroMagic)
        {
            if (heroMagic?.MagicInfo == null)
            {
                return 0;
            }

            if (heroMagic.MagicInfo.wMaxPower < heroMagic.MagicInfo.wPower
                || heroMagic.MagicInfo.btDefMaxPower < heroMagic.MagicInfo.btDefPower)
            {
                return 0;
            }

            return Magic.GetPower(Magic.MPow(heroMagic), heroMagic);
        }

        private static bool UsesLegacyHeroJointAttackMagicDefense(int magicId)
        {
            return magicId == 62 || magicId == 63 || magicId == 64 || magicId == 65;
        }

        private static int ResolveLegacyHeroJointAttackMagicId(byte ownerJob, byte heroJob)
        {
            if (ownerJob == M2Share.jWarr && heroJob == M2Share.jWarr)
            {
                return 60;
            }

            if ((ownerJob == M2Share.jWarr && heroJob == M2Share.jTaos)
                || (ownerJob == M2Share.jTaos && heroJob == M2Share.jWarr))
            {
                return 61;
            }

            if ((ownerJob == M2Share.jWarr && heroJob == M2Share.jWizard)
                || (ownerJob == M2Share.jWizard && heroJob == M2Share.jWarr))
            {
                return 62;
            }

            if (ownerJob == M2Share.jTaos && heroJob == M2Share.jTaos)
            {
                return 63;
            }

            if ((ownerJob == M2Share.jTaos && heroJob == M2Share.jWizard)
                || (ownerJob == M2Share.jWizard && heroJob == M2Share.jTaos))
            {
                return 64;
            }

            if (ownerJob == M2Share.jWizard && heroJob == M2Share.jWizard)
            {
                return 65;
            }

            return 0;
        }

        private static TUserMagic FindLegacyHeroMagic(TPlayObject hero, int magicId)
        {
            if (hero?.m_MagicList == null || magicId <= 0)
            {
                return null;
            }

            foreach (var magic in hero.m_MagicList)
            {
                if (GetLegacyHeroMagicId(magic) == magicId)
                {
                    return magic;
                }
            }

            return null;
        }

        private static bool TryGetLegacyHeroFireDragonHeart(TPlayObject hero, out TUserItem item, out GoodItem stdItem)
        {
            item = null;
            stdItem = null;
            if (hero?.m_UseItems == null || Grobal2.U_BUJUK < 0 || Grobal2.U_BUJUK >= hero.m_UseItems.Length)
            {
                return false;
            }

            item = hero.m_UseItems[Grobal2.U_BUJUK];
            if (item == null || item.wIndex <= 0)
            {
                return false;
            }

            stdItem = M2Share.UserEngine?.GetStdItem(item.wIndex);
            return string.Equals(stdItem?.Name ?? GetHeroItemName(item), "火龙之心", StringComparison.OrdinalIgnoreCase)
                || stdItem?.StdMode == 51;
        }

        private static bool HasLegacyHeroFireDragonHeartEnergy(TUserItem item)
        {
            if (item == null || item.wIndex <= 0)
            {
                return false;
            }

            var maxEnergy = Math.Max(1, (int)item.DuraMax);
            return item.Dura > 0 && item.Dura >= maxEnergy;
        }

        private static bool TryGetLegacyHeroRecallPosition(TPlayObject hero, int offset, ref short targetX, ref short targetY)
        {
            if (hero?.m_PEnvir == null)
            {
                return false;
            }

            var baseX = hero.m_nCurrX;
            var baseY = hero.m_nCurrY;
            hero.GetFrontPosition(ref baseX, ref baseY);
            if (offset == 0 && IsLegacyHeroCoordinateInMap(hero, baseX, baseY))
            {
                targetX = baseX;
                targetY = baseY;
                return true;
            }

            var range = Math.Min(2 + offset, 5);
            for (var distance = 0; distance <= range; distance++)
            {
                for (var dx = -distance; dx <= distance; dx++)
                {
                    for (var dy = -distance; dy <= distance; dy++)
                    {
                        var x = baseX + dx;
                        var y = baseY + dy;
                        if (!IsLegacyHeroCoordinateInMap(hero, x, y))
                        {
                            continue;
                        }

                        targetX = (short)x;
                        targetY = (short)y;
                        return true;
                    }
                }
            }

            return false;
        }

        private static bool IsLegacyHeroCoordinateInMap(TPlayObject hero, int x, int y)
        {
            return hero?.m_PEnvir != null
                && x >= 0
                && y >= 0
                && x < hero.m_PEnvir.wWidth
                && y < hero.m_PEnvir.wHeight
                && x <= short.MaxValue
                && y <= short.MaxValue;
        }

        private void LogUnsupportedLegacyHeroControl(string action, int recog, int param, int tag, int series, string message)
        {
            M2Share.MainOutMessage("[LimitedHero] 旧客户端英雄控制入口已接管但完整独立英雄 AI 未迁移 action=" + action
                + " player=" + (m_sCharName ?? string.Empty)
                + " recog=" + recog.ToString(CultureInfo.InvariantCulture)
                + " param=" + param.ToString(CultureInfo.InvariantCulture)
                + " tag=" + tag.ToString(CultureInfo.InvariantCulture)
                + " series=" + series.ToString(CultureInfo.InvariantCulture)
                + " msg=" + (message ?? string.Empty));
        }

        private static int GetLegacyHeroExchangeFailureRecog(LegacyHeroBagFailure failure)
        {
            return failure switch
            {
                LegacyHeroBagFailure.HeroBagFull => 0,
                LegacyHeroBagFailure.OwnerBagFull => 1,
                LegacyHeroBagFailure.ItemRejected => 2,
                _ => 2
            };
        }

        private void SendLimitedHeroRawMessage(short ident, int recog, int param, int tag, int series, string message)
        {
            try
            {
                m_DefMsg = Grobal2.MakeDefaultMsg(ident, recog, param, tag, series);
                SendSocket(m_DefMsg, message ?? string.Empty);
            }
            catch (Exception ex)
            {
                M2Share.MainOutMessage("[LimitedHero] 发送旧客户端英雄消息失败 ident=" + ident.ToString(CultureInfo.InvariantCulture)
                    + " player=" + (m_sCharName ?? string.Empty)
                    + " error=" + ex.Message);
            }
        }

        private void SendLimitedHeroDefMessage(short ident, int recog, int param, int tag, int series, string message)
        {
            try
            {
                SendDefMessage(ident, recog, param, tag, series, message);
            }
            catch (Exception ex)
            {
                M2Share.MainOutMessage("[LimitedHero] 发送客户端消息失败 ident=" + ident.ToString(CultureInfo.InvariantCulture)
                    + " player=" + (m_sCharName ?? string.Empty)
                    + " error=" + ex.Message);
            }
        }

        private static string BuildLegacyHeroBagItemsPayload(IEnumerable<TUserItem> items)
        {
            var builder = new StringBuilder();
            foreach (var item in items ?? Array.Empty<TUserItem>())
            {
                if (!TryBuildLegacyHeroClientItem(item, out var clientItem))
                {
                    continue;
                }

                builder.Append(EDcode.EncodeBuffer(clientItem));
                builder.Append('/');
            }

            return builder.ToString();
        }

        private static string BuildLegacyHeroUseItemsPayload(IEnumerable<TUserItem> items)
        {
            var builder = new StringBuilder();
            var slot = 0;
            foreach (var item in items ?? Array.Empty<TUserItem>())
            {
                if (TryBuildLegacyHeroClientItem(item, out var clientItem))
                {
                    AppendInvariant(builder, slot);
                    builder.Append('/');
                    builder.Append(EDcode.EncodeBuffer(clientItem));
                    builder.Append('/');
                }

                slot++;
            }

            return builder.ToString();
        }

        private string BuildLegacyHeroMagicPayload(out int count)
        {
            if (TryGetAttachedLimitedHero(out var hero))
            {
                return BuildLegacyHeroMagicPayload(hero.m_MagicList, out count);
            }

            var snapshot = LimitedHeroSnapshots.GetRecallSnapshot(this);
            return BuildLegacyHeroMagicPayload(snapshot?.Magic, out count);
        }

        private static string BuildLegacyHeroMagicPayload(IEnumerable<TUserMagic> magics, out int count)
        {
            var builder = new StringBuilder();
            count = 0;
            foreach (var magic in magics ?? Array.Empty<TUserMagic>())
            {
                if (!TryBuildLegacyHeroClientMagic(magic, out var clientMagic))
                {
                    continue;
                }

                builder.Append(EDcode.EncodeBuffer(clientMagic));
                builder.Append('/');
                count++;
            }

            return builder.ToString();
        }

        private static string BuildLegacyHeroMagicPayload(IEnumerable<TMagicRcd> magics, out int count)
        {
            var builder = new StringBuilder();
            count = 0;
            foreach (var magic in magics ?? Array.Empty<TMagicRcd>())
            {
                if (!TryBuildLegacyHeroClientMagic(magic, out var clientMagic))
                {
                    continue;
                }

                builder.Append(EDcode.EncodeBuffer(clientMagic));
                builder.Append('/');
                count++;
            }

            return builder.ToString();
        }

        private static bool TryBuildLegacyHeroClientItem(TUserItem userItem, out TClientItem clientItem)
        {
            clientItem = null;
            if (!IsValidLimitedHeroItem(userItem))
            {
                return false;
            }

            var stdItem = M2Share.UserEngine?.GetStdItem(userItem.wIndex);
            if (stdItem == null)
            {
                return false;
            }

            clientItem = new TClientItem();
            stdItem.GetStandardItem(ref clientItem.Item);
            stdItem.GetItemAddValue(userItem, ref clientItem.Item);
            clientItem.Item.Name = ItmUnit.GetItemName(userItem);
            clientItem.MakeIndex = userItem.MakeIndex;
            clientItem.Dura = userItem.Dura;
            clientItem.DuraMax = userItem.DuraMax;
            if (stdItem.StdMode == 50)
            {
                clientItem.Item.Name = clientItem.Item.Name + " #" + userItem.Dura.ToString(CultureInfo.InvariantCulture);
            }

            if (IsLimitedHeroDurabilityLockMode(stdItem))
            {
                clientItem.Item.Shape = userItem.btValue[8] == 0 ? (byte)0 : (byte)130;
            }

            return true;
        }

        private static bool TryBuildLegacyHeroClientMagic(TUserMagic userMagic, out TClientMagic clientMagic)
        {
            clientMagic = null;
            if (userMagic == null)
            {
                return false;
            }

            var magicId = GetLegacyHeroMagicId(userMagic);
            if (magicId == 0)
            {
                return false;
            }

            clientMagic = new TClientMagic
            {
                Key = userMagic.btKey,
                Level = userMagic.btLevel,
                CurTrain = userMagic.nTranPoint,
                Def = ResolveLegacyHeroMagicInfo(magicId, userMagic.MagicInfo)
            };
            return true;
        }

        private static bool TryBuildLegacyHeroClientMagic(TMagicRcd magic, out TClientMagic clientMagic)
        {
            clientMagic = null;
            if (magic == null || magic.wMagIdx == 0)
            {
                return false;
            }

            clientMagic = new TClientMagic
            {
                Key = magic.btKey,
                Level = magic.btLevel,
                CurTrain = magic.nTranPoint,
                Def = ResolveLegacyHeroMagicInfo(magic.wMagIdx, null)
            };
            return true;
        }

        private static ushort GetLegacyHeroMagicId(TUserMagic magic)
        {
            if (magic == null)
            {
                return 0;
            }

            if (magic.wMagIdx > 0)
            {
                return magic.wMagIdx;
            }

            return magic.MagicInfo?.wMagicID ?? 0;
        }

        private static TMagic ResolveLegacyHeroMagicInfo(ushort magicId, TMagic magicInfo)
        {
            var resolved = magicInfo != null && magicInfo.wMagicID > 0
                ? magicInfo
                : M2Share.UserEngine?.FindMagic(magicId);
            if (resolved == null)
            {
                resolved = new TMagic
                {
                    wMagicID = magicId,
                    sMagicName = magicInfo?.sMagicName ?? string.Empty,
                    sDescr = magicInfo?.sDescr ?? string.Empty
                };
            }

            return EnsureLegacyHeroMagicPacketDefaults(resolved, magicId);
        }

        private static TMagic EnsureLegacyHeroMagicPacketDefaults(TMagic magic, ushort magicId)
        {
            magic ??= new TMagic();
            if (magic.wMagicID == 0)
            {
                magic.wMagicID = magicId;
            }

            magic.sMagicName ??= string.Empty;
            magic.sDescr ??= string.Empty;
            if (magic.TrainLevel == null || magic.TrainLevel.Length < 4)
            {
                var trainLevel = new byte[4];
                if (magic.TrainLevel != null)
                {
                    Array.Copy(magic.TrainLevel, trainLevel, Math.Min(magic.TrainLevel.Length, trainLevel.Length));
                }

                magic.TrainLevel = trainLevel;
            }

            if (magic.MaxTrain == null || magic.MaxTrain.Length < 4)
            {
                var maxTrain = new int[4];
                if (magic.MaxTrain != null)
                {
                    Array.Copy(magic.MaxTrain, maxTrain, Math.Min(magic.MaxTrain.Length, maxTrain.Length));
                }

                magic.MaxTrain = maxTrain;
            }

            return magic;
        }

        private static bool TryUpdateLegacyHeroMagicKey(IEnumerable<TUserMagic> magics, ushort magicId, byte key)
        {
            foreach (var magic in magics ?? Array.Empty<TUserMagic>())
            {
                if (GetLegacyHeroMagicId(magic) != magicId)
                {
                    continue;
                }

                magic.btKey = key;
                return true;
            }

            return false;
        }

        private static bool TryUpdateLegacyHeroMagicKey(IEnumerable<TMagicRcd> magics, ushort magicId, byte key)
        {
            foreach (var magic in magics ?? Array.Empty<TMagicRcd>())
            {
                if (magic == null || magic.wMagIdx != magicId)
                {
                    continue;
                }

                magic.btKey = key;
                return true;
            }

            return false;
        }

        private static byte ClampLegacyHeroMagicKey(int key)
        {
            if (key < byte.MinValue)
            {
                return byte.MinValue;
            }

            if (key > byte.MaxValue)
            {
                return byte.MaxValue;
            }

            return (byte)key;
        }

        private static bool IsValidLimitedHeroItem(TUserItem item)
        {
            return item != null && item.wIndex > 0 && item.MakeIndex > 0;
        }

        private static bool MatchesLimitedHeroItemName(TUserItem item, string itemName)
        {
            if (string.IsNullOrWhiteSpace(itemName))
            {
                return true;
            }

            var currentName = GetHeroItemName(item);
            if (string.Equals(currentName, itemName, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }

            var stdName = M2Share.UserEngine?.GetStdItemName(item?.wIndex ?? 0) ?? string.Empty;
            return string.Equals(stdName, itemName, StringComparison.OrdinalIgnoreCase);
        }

        private static int CountHeroItems(IEnumerable<TUserItem> items)
        {
            return (items ?? Array.Empty<TUserItem>()).Count(item => item != null && item.wIndex > 0 && item.MakeIndex > 0);
        }

        private static int CountHeroMagics(IEnumerable<TMagicRcd> magics)
        {
            return (magics ?? Array.Empty<TMagicRcd>()).Count(magic => magic != null && magic.wMagIdx > 0);
        }

        private static string BuildHeroItemSection(IEnumerable<TUserItem> items)
        {
            var builder = new StringBuilder();
            var slot = 0;
            foreach (var item in items ?? Array.Empty<TUserItem>())
            {
                if (item != null && item.wIndex > 0 && item.MakeIndex > 0)
                {
                    AppendSeparator(builder);
                    AppendInvariant(builder, slot);
                    builder.Append(':');
                    AppendInvariant(builder, item.MakeIndex);
                    builder.Append(':');
                    AppendInvariant(builder, item.wIndex);
                    builder.Append(':');
                    builder.Append(SanitizeLimitedHeroToken(GetHeroItemName(item)));
                    builder.Append(':');
                    AppendInvariant(builder, item.Dura);
                    builder.Append(':');
                    AppendInvariant(builder, item.DuraMax);
                }

                slot++;
            }

            return builder.ToString();
        }

        private static string BuildHeroMagicSection(IEnumerable<TUserMagic> magics)
        {
            var builder = new StringBuilder();
            var slot = 0;
            foreach (var magic in magics ?? Array.Empty<TUserMagic>())
            {
                var magicId = magic?.wMagIdx ?? 0;
                if (magicId == 0 && magic?.MagicInfo != null)
                {
                    magicId = magic.MagicInfo.wMagicID;
                }

                if (magic != null && magicId > 0)
                {
                    AppendHeroMagicEntry(builder, slot, magicId, magic.MagicInfo?.sMagicName, magic.btLevel, magic.btKey, magic.nTranPoint);
                }

                slot++;
            }

            return builder.ToString();
        }

        private static string BuildHeroMagicSection(IEnumerable<TMagicRcd> magics)
        {
            var builder = new StringBuilder();
            var slot = 0;
            foreach (var magic in magics ?? Array.Empty<TMagicRcd>())
            {
                if (magic != null && magic.wMagIdx > 0)
                {
                    var magicInfo = M2Share.UserEngine?.FindMagic(magic.wMagIdx);
                    AppendHeroMagicEntry(builder, slot, magic.wMagIdx, magicInfo?.sMagicName, magic.btLevel, magic.btKey, magic.nTranPoint);
                }

                slot++;
            }

            return builder.ToString();
        }

        private static void AppendHeroMagicEntry(StringBuilder builder, int slot, ushort magicId, string magicName, byte level, byte key, int train)
        {
            AppendSeparator(builder);
            AppendInvariant(builder, slot);
            builder.Append(':');
            AppendInvariant(builder, magicId);
            builder.Append(':');
            builder.Append(SanitizeLimitedHeroToken(magicName));
            builder.Append(':');
            AppendInvariant(builder, level);
            builder.Append(':');
            AppendInvariant(builder, key);
            builder.Append(':');
            AppendInvariant(builder, train);
        }

        private static string GetHeroItemName(TUserItem item)
        {
            if (item == null)
            {
                return string.Empty;
            }

            var name = ItmUnit.GetItemName(item);
            if (!string.IsNullOrWhiteSpace(name))
            {
                return name;
            }

            return M2Share.UserEngine?.GetStdItem(item.wIndex)?.Name ?? string.Empty;
        }

        private static void AppendSeparator(StringBuilder builder)
        {
            if (builder.Length > 0)
            {
                builder.Append(';');
            }
        }

        private static void AppendInvariant(StringBuilder builder, int value)
        {
            builder.Append(value.ToString(CultureInfo.InvariantCulture));
        }

        private static string GetLimitedHeroJobName(byte job)
        {
            return job switch
            {
                var value when value == M2Share.jWizard => "法师",
                var value when value == M2Share.jTaos => "道士",
                _ => "战士"
            };
        }

        private static string SanitizeLimitedHeroField(string value)
        {
            return (value ?? string.Empty)
                .Replace("|", "/", StringComparison.Ordinal)
                .Replace("\r", " ", StringComparison.Ordinal)
                .Replace("\n", " ", StringComparison.Ordinal);
        }

        private static string SanitizeLimitedHeroToken(string value)
        {
            return SanitizeLimitedHeroField(value)
                .Replace(";", ",", StringComparison.Ordinal)
                .Replace(":", "-", StringComparison.Ordinal);
        }
    }
}
