using SystemModule;

namespace GameSvr
{
    internal static class LimitedHeroSnapshots
    {
        private const int DefaultSlot = 0;
        private const int RuntimeStatusSlotCount = 12;
        private const int ScriptSuckDamageMax = 2_000_000_000;

        public static TLimitedHeroData[] BuildForSave(TPlayObject owner)
        {
            if (owner == null)
            {
                return Array.Empty<TLimitedHeroData>();
            }

            owner.m_LimitedHeroSnapshots ??= new List<TLimitedHeroData>();
            var snapshots = new Dictionary<int, TLimitedHeroData>();
            foreach (var snapshot in owner.m_LimitedHeroSnapshots)
            {
                var normalized = Normalize(Clone(snapshot));
                if (IsUsable(normalized))
                {
                    snapshots[normalized.Slot] = normalized;
                }
            }

            if (owner.m_SlaveList != null)
            {
                for (var i = 0; i < owner.m_SlaveList.Count; i++)
                {
                    if (!TryGetAttachedPlayerHero(owner, owner.m_SlaveList[i], out var hero))
                    {
                        continue;
                    }

                    var online = Capture(owner, hero, sealedState: false);
                    snapshots[online.Slot] = online;
                }
            }

            return snapshots.Values
                .OrderBy(snapshot => snapshot.Slot)
                .Select(Clone)
                .ToArray();
        }

        public static void LoadToPlayer(TPlayObject owner, IEnumerable<TLimitedHeroData> snapshots)
        {
            if (owner == null)
            {
                return;
            }

            owner.m_LimitedHeroSnapshots = new List<TLimitedHeroData>();
            foreach (var snapshot in snapshots ?? Array.Empty<TLimitedHeroData>())
            {
                var normalized = Normalize(Clone(snapshot));
                if (IsUsable(normalized))
                {
                    Upsert(owner, normalized);
                }
            }

            var recallSnapshot = GetRecallSnapshot(owner);
            if (recallSnapshot?.RuntimeState != null)
            {
                ApplyRuntimeStateToOwner(owner, recallSnapshot.RuntimeState);
            }
        }

        public static TLimitedHeroData GetRecallSnapshot(TPlayObject owner)
        {
            if (owner?.m_LimitedHeroSnapshots == null)
            {
                return null;
            }

            return owner.m_LimitedHeroSnapshots
                .Where(IsUsable)
                .OrderBy(snapshot => snapshot.Slot == DefaultSlot ? 0 : 1)
                .ThenByDescending(snapshot => snapshot.boSealed)
                .Select(Clone)
                .FirstOrDefault();
        }

        public static bool HasSnapshot(TPlayObject owner)
        {
            return owner?.m_LimitedHeroSnapshots != null && owner.m_LimitedHeroSnapshots.Any(IsUsable);
        }

        public static int RemoveAll(TPlayObject owner)
        {
            if (owner?.m_LimitedHeroSnapshots == null)
            {
                return 0;
            }

            var removed = owner.m_LimitedHeroSnapshots.Count;
            owner.m_LimitedHeroSnapshots.Clear();
            return removed;
        }

        public static void Upsert(TPlayObject owner, TLimitedHeroData snapshot)
        {
            if (owner == null || snapshot == null)
            {
                return;
            }

            owner.m_LimitedHeroSnapshots ??= new List<TLimitedHeroData>();
            var normalized = Normalize(Clone(snapshot));
            if (!IsUsable(normalized))
            {
                return;
            }

            for (var i = owner.m_LimitedHeroSnapshots.Count - 1; i >= 0; i--)
            {
                var existing = owner.m_LimitedHeroSnapshots[i];
                if (existing == null ||
                    existing.Slot == normalized.Slot ||
                    string.Equals(existing.sHeroName, normalized.sHeroName, StringComparison.OrdinalIgnoreCase))
                {
                    owner.m_LimitedHeroSnapshots.RemoveAt(i);
                }
            }

            owner.m_LimitedHeroSnapshots.Add(normalized);
        }

        public static TLimitedHeroData Capture(TPlayObject owner, TPlayObject hero, bool sealedState)
        {
            var snapshot = new TLimitedHeroData
            {
                Slot = DefaultSlot,
                sHeroName = string.IsNullOrWhiteSpace(hero?.m_sCharName) ? BuildDefaultHeroName(owner) : hero.m_sCharName,
                boSealed = sealedState,
                sMapName = hero?.m_sMapName ?? owner?.m_sMapName ?? string.Empty,
                wCurrX = hero?.m_nCurrX ?? owner?.m_nCurrX ?? 0,
                wCurrY = hero?.m_nCurrY ?? owner?.m_nCurrY ?? 0,
                btDir = hero?.m_btDirection ?? owner?.m_btDirection ?? 0,
                btSex = (byte)(hero?.m_btGender ?? owner?.m_btGender ?? PlayGender.Man),
                btJob = NormalizeJob(hero?.m_btJob ?? owner?.m_btJob ?? M2Share.jWarr),
                Abil = CloneAbility(hero?.m_Abil),
                WAbil = CloneAbility(hero?.m_WAbil ?? hero?.m_Abil),
                HumItems = CloneUseItems(hero?.m_UseItems),
                GodBlessItems = TPlayObject.NormalizeScriptGodBlessItems(hero?.m_GodBlessItems),
                FashionGodBlessItems = TPlayObject.NormalizeScriptGodBlessItems(hero?.m_FashionGodBlessItems),
                JewelryCasketItems = TPlayObject.NormalizeScriptJewelryCasketItems(hero?.m_JewelryCasketItems),
                FashionJewelryCasketItems = TPlayObject.NormalizeScriptJewelryCasketItems(hero?.m_FashionJewelryCasketItems),
                ExtendedEquipItems = TPlayObject.NormalizeScriptExtendedEquipItems(hero?.m_ExtendedEquipItems),
                BagItems = CloneItems(hero?.m_ItemList, TLimitedHeroData.LegacyHeroBagCapacity),
                StorageItems = CloneItems(hero?.m_StorageItemList, 50),
                Magic = CloneMagics(hero?.m_MagicList),
                nLegacyHeroBagSize = TLimitedHeroData.LegacyHeroClientBagSize,
                nLegacyHeroBagCapacity = TLimitedHeroData.LegacyHeroBagCapacity,
                nLegacyHeroUseItemSlotCount = TLimitedHeroData.LegacyHeroUseItemSlotCount,
                nLegacyHeroMagicCapacity = TLimitedHeroData.LegacyHeroMagicCapacity,
                nLegacyHeroMakeIndexOffset = TLimitedHeroData.HERO_MIIDX_OFFSET,
                nLegacyHeroSaveMakeIndexOffset = TLimitedHeroData.SAVE_MIIDX_OFFSET,
                RuntimeState = CaptureRuntimeState(owner, hero, sealedState),
                nPKPoint = hero == null || hero.m_nPkPoint < 0 ? 0 : hero.m_nPkPoint,
                nLoyalPoint = NormalizeHeroLoyalPoint(hero?.m_nHeroLoyalPoint ?? 0),
                nScriptSuckDamage = NormalizeScriptSuckDamage(hero?.m_nScriptSuckDamage ?? 0),
                nScriptSuckDamageRate = NormalizeScriptSuckDamageRate(hero?.m_nScriptSuckDamageRate ?? 0),
                nScriptSuckDamageSuccessRate = NormalizeScriptSuckDamageSuccessRate(hero?.m_nScriptSuckDamageSuccessRate ?? 0),
                sScriptCommandState = ScriptCommandStateCodec.Encode(hero?.m_ScriptCommandState),
                UpdatedUtcTicks = DateTime.UtcNow.Ticks
            };

            return Normalize(snapshot);
        }

        public static void ApplyToHero(TPlayObject owner, TPlayObject hero, TLimitedHeroData snapshot)
        {
            if (owner == null || hero == null || snapshot == null)
            {
                return;
            }

            var normalized = Normalize(Clone(snapshot));
            hero.m_sCharName = string.IsNullOrWhiteSpace(normalized.sHeroName)
                ? BuildDefaultHeroName(owner)
                : normalized.sHeroName;
            hero.m_btGender = (PlayGender)normalized.btSex;
            hero.m_btJob = NormalizeJob(normalized.btJob);
            hero.m_nPkPoint = normalized.nPKPoint < 0 ? 0 : normalized.nPKPoint;
            hero.m_nHeroLoyalPoint = normalized.nLoyalPoint;
            hero.m_nScriptSuckDamage = normalized.nScriptSuckDamage;
            hero.m_nScriptSuckDamageRate = normalized.nScriptSuckDamageRate;
            hero.m_nScriptSuckDamageSuccessRate = normalized.nScriptSuckDamageSuccessRate;
            hero.m_ScriptCommandState = ScriptCommandStateCodec.Decode(normalized.sScriptCommandState);
            hero.m_Abil = CloneAbility(normalized.Abil);
            hero.m_WAbil = CloneAbility(normalized.WAbil ?? normalized.Abil);
            hero.m_boDeath = false;
            hero.m_boGhost = false;
            hero.m_dwDeathTick = 0;
            hero.m_dwGhostTick = 0;

            hero.m_UseItems = CloneFixedItems(normalized.HumItems, TLimitedHeroData.LegacyHeroUseItemSlotCount);
            hero.LoadScriptGodBlessItems(false, normalized.GodBlessItems);
            hero.LoadScriptGodBlessItems(true, normalized.FashionGodBlessItems);
            hero.LoadScriptJewelryCasketItems(false, normalized.JewelryCasketItems);
            hero.LoadScriptJewelryCasketItems(true, normalized.FashionJewelryCasketItems);
            hero.LoadScriptExtendedEquipItems(normalized.ExtendedEquipItems);
            hero.m_ItemList.Clear();
            foreach (var item in CloneEnumerableItems(normalized.BagItems))
            {
                hero.m_ItemList.Add(item);
            }

            hero.m_StorageItemList.Clear();
            foreach (var item in CloneEnumerableItems(normalized.StorageItems))
            {
                hero.m_StorageItemList.Add(item);
            }

            hero.m_MagicList.Clear();
            foreach (var magic in normalized.Magic ?? Array.Empty<TMagicRcd>())
            {
                if (magic == null || magic.wMagIdx <= 0)
                {
                    continue;
                }

                var magicInfo = M2Share.UserEngine?.FindMagic(magic.wMagIdx) ?? new TMagic
                {
                    wMagicID = magic.wMagIdx,
                    sMagicName = string.Empty
                };
                hero.m_MagicList.Add(new TUserMagic
                {
                    MagicInfo = magicInfo,
                    wMagIdx = magic.wMagIdx,
                    btLevel = magic.btLevel,
                    btStrengthenLevel = magic.btStrengthenLevel,
                    btKey = magic.btKey,
                    nTranPoint = magic.nTranPoint
                });
            }

            ApplyRuntimeState(owner, hero, normalized.RuntimeState);
        }

        public static bool TryGetAttachedPlayerHero(TPlayObject owner, TBaseObject candidate, out TPlayObject hero)
        {
            hero = null;
            if (owner == null ||
                candidate == null ||
                ReferenceEquals(owner, candidate) ||
                candidate.m_Master != owner ||
                candidate is not TPlayObject playerHero)
            {
                return false;
            }

            hero = playerHero;
            return true;
        }

        public static TLimitedHeroData Clone(TLimitedHeroData source)
        {
            if (source == null)
            {
                return null;
            }

            return Normalize(new TLimitedHeroData
            {
                Slot = source.Slot,
                sHeroName = source.sHeroName ?? string.Empty,
                boSealed = source.boSealed,
                sMapName = source.sMapName ?? string.Empty,
                wCurrX = source.wCurrX,
                wCurrY = source.wCurrY,
                btDir = source.btDir,
                btSex = source.btSex,
                btJob = source.btJob,
                Abil = CloneAbility(source.Abil),
                WAbil = CloneAbility(source.WAbil),
                HumItems = CloneFixedItems(source.HumItems, TLimitedHeroData.LegacyHeroUseItemSlotCount),
                GodBlessItems = TPlayObject.NormalizeScriptGodBlessItems(source.GodBlessItems),
                FashionGodBlessItems = TPlayObject.NormalizeScriptGodBlessItems(source.FashionGodBlessItems),
                JewelryCasketItems = TPlayObject.NormalizeScriptJewelryCasketItems(source.JewelryCasketItems),
                FashionJewelryCasketItems = TPlayObject.NormalizeScriptJewelryCasketItems(source.FashionJewelryCasketItems),
                ExtendedEquipItems = TPlayObject.NormalizeScriptExtendedEquipItems(source.ExtendedEquipItems),
                BagItems = CloneFixedItems(source.BagItems, TLimitedHeroData.LegacyHeroBagCapacity),
                StorageItems = CloneFixedItems(source.StorageItems, 50),
                Magic = CloneFixedMagics(source.Magic),
                nLegacyHeroBagSize = source.nLegacyHeroBagSize,
                nLegacyHeroBagCapacity = source.nLegacyHeroBagCapacity,
                nLegacyHeroUseItemSlotCount = source.nLegacyHeroUseItemSlotCount,
                nLegacyHeroMagicCapacity = source.nLegacyHeroMagicCapacity,
                nLegacyHeroMakeIndexOffset = source.nLegacyHeroMakeIndexOffset,
                nLegacyHeroSaveMakeIndexOffset = source.nLegacyHeroSaveMakeIndexOffset,
                RuntimeState = CloneRuntimeState(source.RuntimeState),
                nPKPoint = source.nPKPoint,
                nLoyalPoint = source.nLoyalPoint,
                nScriptSuckDamage = source.nScriptSuckDamage,
                nScriptSuckDamageRate = source.nScriptSuckDamageRate,
                nScriptSuckDamageSuccessRate = source.nScriptSuckDamageSuccessRate,
                sScriptCommandState = source.sScriptCommandState ?? string.Empty,
                UpdatedUtcTicks = source.UpdatedUtcTicks
            });
        }

        private static TLimitedHeroData Normalize(TLimitedHeroData snapshot)
        {
            if (snapshot == null)
            {
                return null;
            }

            snapshot.Slot = snapshot.Slot < 0 ? DefaultSlot : snapshot.Slot;
            snapshot.sHeroName ??= string.Empty;
            snapshot.sMapName ??= string.Empty;
            snapshot.sScriptCommandState ??= string.Empty;
            if (!string.IsNullOrWhiteSpace(snapshot.sScriptCommandState))
            {
                snapshot.sScriptCommandState = ScriptCommandStateCodec.Encode(
                    ScriptCommandStateCodec.Decode(snapshot.sScriptCommandState));
            }
            snapshot.btJob = NormalizeJob(snapshot.btJob);
            if (snapshot.nPKPoint < 0)
            {
                snapshot.nPKPoint = 0;
            }
            snapshot.nLoyalPoint = NormalizeHeroLoyalPoint(snapshot.nLoyalPoint);
            snapshot.nScriptSuckDamage = NormalizeScriptSuckDamage(snapshot.nScriptSuckDamage);
            snapshot.nScriptSuckDamageRate = NormalizeScriptSuckDamageRate(snapshot.nScriptSuckDamageRate);
            snapshot.nScriptSuckDamageSuccessRate = NormalizeScriptSuckDamageSuccessRate(snapshot.nScriptSuckDamageSuccessRate);

            snapshot.Abil = CloneAbility(snapshot.Abil);
            snapshot.WAbil = CloneAbility(snapshot.WAbil ?? snapshot.Abil);
            snapshot.HumItems = CloneFixedItems(snapshot.HumItems, TLimitedHeroData.LegacyHeroUseItemSlotCount);
            snapshot.GodBlessItems = TPlayObject.NormalizeScriptGodBlessItems(snapshot.GodBlessItems);
            snapshot.FashionGodBlessItems = TPlayObject.NormalizeScriptGodBlessItems(snapshot.FashionGodBlessItems);
            snapshot.JewelryCasketItems = TPlayObject.NormalizeScriptJewelryCasketItems(snapshot.JewelryCasketItems);
            snapshot.FashionJewelryCasketItems = TPlayObject.NormalizeScriptJewelryCasketItems(snapshot.FashionJewelryCasketItems);
            snapshot.ExtendedEquipItems = TPlayObject.NormalizeScriptExtendedEquipItems(snapshot.ExtendedEquipItems);
            snapshot.BagItems = CloneFixedItems(snapshot.BagItems, TLimitedHeroData.LegacyHeroBagCapacity);
            snapshot.StorageItems = CloneFixedItems(snapshot.StorageItems, 50);
            snapshot.Magic = CloneFixedMagics(snapshot.Magic);
            snapshot.nLegacyHeroBagSize = NormalizePositive(
                snapshot.nLegacyHeroBagSize,
                TLimitedHeroData.LegacyHeroClientBagSize);
            snapshot.nLegacyHeroBagCapacity = NormalizePositive(
                snapshot.nLegacyHeroBagCapacity,
                TLimitedHeroData.LegacyHeroBagCapacity);
            snapshot.nLegacyHeroUseItemSlotCount = NormalizePositive(
                snapshot.nLegacyHeroUseItemSlotCount,
                TLimitedHeroData.LegacyHeroUseItemSlotCount);
            snapshot.nLegacyHeroMagicCapacity = NormalizePositive(
                snapshot.nLegacyHeroMagicCapacity,
                TLimitedHeroData.LegacyHeroMagicCapacity);
            snapshot.nLegacyHeroMakeIndexOffset = NormalizePositive(
                snapshot.nLegacyHeroMakeIndexOffset,
                TLimitedHeroData.HERO_MIIDX_OFFSET);
            snapshot.nLegacyHeroSaveMakeIndexOffset = NormalizePositive(
                snapshot.nLegacyHeroSaveMakeIndexOffset,
                TLimitedHeroData.SAVE_MIIDX_OFFSET);
            snapshot.RuntimeState = NormalizeRuntimeState(snapshot.RuntimeState);
            if (snapshot.UpdatedUtcTicks <= 0)
            {
                snapshot.UpdatedUtcTicks = DateTime.UtcNow.Ticks;
            }

            return snapshot;
        }

        private static int NormalizeHeroLoyalPoint(int value)
        {
            return value <= 0 ? 0 : value > M2Share.MAXHEROLOYALPOINT ? M2Share.MAXHEROLOYALPOINT : value;
        }

        private static int NormalizeScriptSuckDamage(int value)
        {
            return value <= 0 ? 0 : value > ScriptSuckDamageMax ? ScriptSuckDamageMax : value;
        }

        private static int NormalizeScriptSuckDamageRate(int value)
        {
            return value <= 0 ? 0 : value > 1000 ? 1000 : value;
        }

        private static int NormalizeScriptSuckDamageSuccessRate(int value)
        {
            return value <= 0 ? 0 : value > 100 ? 100 : value;
        }

        private static int NormalizePositive(int value, int fallback)
        {
            return value > 0 ? value : fallback;
        }

        private static TLimitedHeroRuntimeState CaptureRuntimeState(TPlayObject owner, TPlayObject hero, bool sealedState)
        {
            var ownerTarget = owner?.m_TargetCret;
            var heroTarget = hero?.m_TargetCret;
            return NormalizeRuntimeState(new TLimitedHeroRuntimeState
            {
                boOnlineAtSave = !sealedState && hero != null,
                nOwnerTargetId = ownerTarget?.ObjectId ?? 0,
                wOwnerTargetX = ownerTarget?.m_nCurrX ?? owner?.m_nTargetX ?? 0,
                wOwnerTargetY = ownerTarget?.m_nCurrY ?? owner?.m_nTargetY ?? 0,
                nHeroTargetId = heroTarget?.ObjectId ?? 0,
                wHeroTargetX = heroTarget?.m_nCurrX ?? hero?.m_nTargetX ?? 0,
                wHeroTargetY = heroTarget?.m_nCurrY ?? hero?.m_nTargetY ?? 0,
                dwHeroTargetFocusTick = hero?.m_dwTargetFocusTick ?? 0,
                HeroStatusTimeArr = CloneStatusTimeArr(hero?.m_wStatusTimeArr),
                boHeroHideMode = hero?.m_boHideMode ?? false,
                boHeroTransparent = hero?.m_boTransparent ?? false,
                boHeroMagicShield = hero?.m_boAbilMagBubbleDefence ?? false,
                boGuardPointActive = owner?.m_boLimitedHeroGuardPointActive ?? false,
                wGuardX = owner?.m_nLimitedHeroGuardX ?? 0,
                wGuardY = owner?.m_nLimitedHeroGuardY ?? 0,
                boProtectionHpEnabled = owner?.m_boLimitedHeroProtectionHpEnabled ?? true,
                boProtectionMpEnabled = owner?.m_boLimitedHeroProtectionMpEnabled ?? true,
                boProtectionSpecialEnabled = owner?.m_boLimitedHeroProtectionSpecialEnabled ?? true,
                boProtectionSpecialOnMpLow = owner?.m_boLimitedHeroProtectionSpecialOnMpLow ?? true,
                nProtectionHpPercent = owner?.m_nLimitedHeroProtectionHpPercent ?? 88,
                nProtectionMpPercent = owner?.m_nLimitedHeroProtectionMpPercent ?? 88,
                nProtectionSpecialPercent = owner?.m_nLimitedHeroProtectionSpecialPercent ?? 88,
                nProtectionHpInterval = owner?.m_nLimitedHeroProtectionHpInterval ?? 4000,
                nProtectionMpInterval = owner?.m_nLimitedHeroProtectionMpInterval ?? 4000,
                nProtectionSpecialInterval = owner?.m_nLimitedHeroProtectionSpecialInterval ?? 1000,
                nAiMoveCount = owner?.m_nLimitedHeroAiMoveCount ?? 0,
                nAiAttackCount = owner?.m_nLimitedHeroAiAttackCount ?? 0,
                nAiLastTargetId = owner?.m_nLimitedHeroAiLastTargetId ?? 0,
                nAiLastDamage = owner?.m_nLimitedHeroAiLastDamage ?? 0,
                nAiSpellCount = owner?.m_nLimitedHeroAiSpellCount ?? 0,
                nAiLastSpellId = owner?.m_nLimitedHeroAiLastSpellId ?? 0,
                nAiLastSpellTargetId = owner?.m_nLimitedHeroAiLastSpellTargetId ?? 0,
                nAiLastSpellMpCost = owner?.m_nLimitedHeroAiLastSpellMpCost ?? 0,
                dwAiSpellTick = owner?.m_dwLimitedHeroAiSpellTick ?? 0,
                dwAiFireWallTick = owner?.m_dwLimitedHeroAiFireWallTick ?? 0,
                dwAiWizardKillUndeadTick = owner?.m_dwLimitedHeroAiWizardKillUndeadTick ?? 0,
                dwAiWarriorPowerHitTick = owner?.m_dwLimitedHeroAiWarriorPowerHitTick ?? 0,
                dwAiWarriorGroupDeDingTick = owner?.m_dwLimitedHeroAiWarriorGroupDeDingTick ?? 0,
                nAiSlaveTargetCount = owner?.m_nLimitedHeroAiSlaveTargetCount ?? 0,
                nAiLastSlaveTargetId = owner?.m_nLimitedHeroAiLastSlaveTargetId ?? 0,
                dwAiSlaveTargetTick = owner?.m_dwLimitedHeroAiSlaveTargetTick ?? 0,
                nAiRecallCount = owner?.m_nLimitedHeroAiRecallCount ?? 0,
                nAiLastRecallCount = owner?.m_nLimitedHeroAiLastRecallCount ?? 0,
                nAiLastRecalledSlaveId = owner?.m_nLimitedHeroAiLastRecalledSlaveId ?? 0,
                nAiRecallTargetCount = owner?.m_nLimitedHeroAiRecallTargetCount ?? 0,
                nAiRecallFollowCount = owner?.m_nLimitedHeroAiRecallFollowCount ?? 0,
                nAiRecallGuardCount = owner?.m_nLimitedHeroAiRecallGuardCount ?? 0,
                dwAiRecallTick = owner?.m_dwLimitedHeroAiRecallTick ?? 0,
                nAiSupplyCount = owner?.m_nLimitedHeroAiSupplyCount ?? 0,
                nAiLastSupplyMakeIndex = owner?.m_nLimitedHeroAiLastSupplyMakeIndex ?? 0,
                nAiLastSupplyStdMode = owner?.m_nLimitedHeroAiLastSupplyStdMode ?? 0,
                nAiLastSupplyType = owner?.m_nLimitedHeroAiLastSupplyType ?? 0,
                dwAiSupplyTick = owner?.m_dwLimitedHeroAiSupplyTick ?? 0,
                dwAiSpecialSupplyTick = owner?.m_dwLimitedHeroAiSpecialSupplyTick ?? 0,
                nAiPickupCount = owner?.m_nLimitedHeroAiPickupCount ?? 0,
                nAiLastPickupMakeIndex = owner?.m_nLimitedHeroAiLastPickupMakeIndex ?? 0,
                wAiLastPickupX = owner?.m_nLimitedHeroAiLastPickupX ?? 0,
                wAiLastPickupY = owner?.m_nLimitedHeroAiLastPickupY ?? 0,
                nAiPickupFilterSkipCount = owner?.m_nLimitedHeroAiPickupFilterSkipCount ?? 0,
                nAiLastPickupFilterMakeIndex = owner?.m_nLimitedHeroAiLastPickupFilterMakeIndex ?? 0,
                nAiPathMoveCount = owner?.m_nLimitedHeroAiPathMoveCount ?? 0,
                wAiLastPathTargetX = owner?.m_nLimitedHeroAiLastPathTargetX ?? 0,
                wAiLastPathTargetY = owner?.m_nLimitedHeroAiLastPathTargetY ?? 0,
                dwAiPickupTick = owner?.m_dwLimitedHeroAiPickupTick ?? 0,
                dwAiTick = owner?.m_dwLimitedHeroAiTick ?? 0,
                boJointAttackQueued = owner?.m_boLimitedHeroJointAttackQueued ?? false,
                boJointAttackExecuted = owner?.m_boLimitedHeroJointAttackExecuted ?? false,
                nJointAttackMagicId = owner?.m_nLimitedHeroJointAttackMagicId ?? 0,
                nJointAttackTargetId = owner?.m_nLimitedHeroJointAttackTargetId ?? 0,
                nJointAttackDamage = owner?.m_nLimitedHeroJointAttackDamage ?? 0,
                dwJointAttackTick = owner?.m_dwLimitedHeroJointAttackTick ?? 0,
                dwJointAttackExecutedTick = owner?.m_dwLimitedHeroJointAttackExecutedTick ?? 0,
                dwJointAttackLastSuccessTick = owner?.m_dwLimitedHeroJointAttackLastSuccessTick ?? 0,
                dwJointAttackCooldownUntilTick = owner?.m_dwLimitedHeroJointAttackCooldownUntilTick ?? 0,
                nJointAttackLockedTargetId = owner?.m_nLimitedHeroJointAttackLockedTargetId ?? 0,
                wJointAttackLockedTargetX = owner?.m_nLimitedHeroJointAttackLockedTargetX ?? 0,
                wJointAttackLockedTargetY = owner?.m_nLimitedHeroJointAttackLockedTargetY ?? 0,
                nJointAttackDuraMessageCount = owner?.m_nLimitedHeroJointAttackDuraMessageCount ?? 0,
                nJointAttackPowerMessageCount = owner?.m_nLimitedHeroJointAttackPowerMessageCount ?? 0,
                nJointAttackSpellMessageCount = owner?.m_nLimitedHeroJointAttackSpellMessageCount ?? 0,
                nJointAttackLastDuraMessageDura = owner?.m_nLimitedHeroJointAttackLastDuraMessageDura ?? 0,
                nJointAttackLastDuraMessageMax = owner?.m_nLimitedHeroJointAttackLastDuraMessageMax ?? 0,
                nJointAttackLastPowerMessageEnergy = owner?.m_nLimitedHeroJointAttackLastPowerMessageEnergy ?? 0,
                nJointAttackLastPowerMessageMax = owner?.m_nLimitedHeroJointAttackLastPowerMessageMax ?? 0,
                nJointAttackLastSpellMessageHeroId = owner?.m_nLimitedHeroJointAttackLastSpellMessageHeroId ?? 0,
                nJointAttackLastSpellMessageMagicId = owner?.m_nLimitedHeroJointAttackLastSpellMessageMagicId ?? 0,
                wJointAttackLastSpellMessageTargetX = owner?.m_nLimitedHeroJointAttackLastSpellMessageTargetX ?? 0,
                wJointAttackLastSpellMessageTargetY = owner?.m_nLimitedHeroJointAttackLastSpellMessageTargetY ?? 0,
                nJointAttackFailCount = owner?.m_nLimitedHeroJointAttackFailCount ?? 0,
                nJointAttackCooldownRejectCount = owner?.m_nLimitedHeroJointAttackCooldownRejectCount ?? 0,
                nJointAttackLastFailMagicId = owner?.m_nLimitedHeroJointAttackLastFailMagicId ?? 0,
                nJointAttackLastFailTargetId = owner?.m_nLimitedHeroJointAttackLastFailTargetId ?? 0,
                dwJointAttackLastFailTick = owner?.m_dwLimitedHeroJointAttackLastFailTick ?? 0,
                sJointAttackLastFailReason = owner?.m_sLimitedHeroJointAttackLastFailReason ?? string.Empty,
                nAngryRecoverIntervalReduction = owner?.m_nLimitedHeroAngryRecoverIntervalReduction ?? 0,
                dwAngryRecoverReductionExpireTick = owner?.m_dwLimitedHeroAngryRecoverReductionExpireTick ?? 0,
                dwAngryRecoverTick = owner?.m_dwLimitedHeroAngryRecoverTick ?? 0
            });
        }

        private static TLimitedHeroRuntimeState CloneRuntimeState(TLimitedHeroRuntimeState source)
        {
            if (source == null)
            {
                return NormalizeRuntimeState(null);
            }

            return NormalizeRuntimeState(new TLimitedHeroRuntimeState
            {
                boOnlineAtSave = source.boOnlineAtSave,
                nOwnerTargetId = source.nOwnerTargetId,
                wOwnerTargetX = source.wOwnerTargetX,
                wOwnerTargetY = source.wOwnerTargetY,
                nHeroTargetId = source.nHeroTargetId,
                wHeroTargetX = source.wHeroTargetX,
                wHeroTargetY = source.wHeroTargetY,
                dwHeroTargetFocusTick = source.dwHeroTargetFocusTick,
                HeroStatusTimeArr = CloneStatusTimeArr(source.HeroStatusTimeArr),
                boHeroHideMode = source.boHeroHideMode,
                boHeroTransparent = source.boHeroTransparent,
                boHeroMagicShield = source.boHeroMagicShield,
                boGuardPointActive = source.boGuardPointActive,
                wGuardX = source.wGuardX,
                wGuardY = source.wGuardY,
                boProtectionHpEnabled = source.boProtectionHpEnabled,
                boProtectionMpEnabled = source.boProtectionMpEnabled,
                boProtectionSpecialEnabled = source.boProtectionSpecialEnabled,
                boProtectionSpecialOnMpLow = source.boProtectionSpecialOnMpLow,
                nProtectionHpPercent = source.nProtectionHpPercent,
                nProtectionMpPercent = source.nProtectionMpPercent,
                nProtectionSpecialPercent = source.nProtectionSpecialPercent,
                nProtectionHpInterval = source.nProtectionHpInterval,
                nProtectionMpInterval = source.nProtectionMpInterval,
                nProtectionSpecialInterval = source.nProtectionSpecialInterval,
                nAiMoveCount = source.nAiMoveCount,
                nAiAttackCount = source.nAiAttackCount,
                nAiLastTargetId = source.nAiLastTargetId,
                nAiLastDamage = source.nAiLastDamage,
                nAiSpellCount = source.nAiSpellCount,
                nAiLastSpellId = source.nAiLastSpellId,
                nAiLastSpellTargetId = source.nAiLastSpellTargetId,
                nAiLastSpellMpCost = source.nAiLastSpellMpCost,
                dwAiSpellTick = source.dwAiSpellTick,
                dwAiFireWallTick = source.dwAiFireWallTick,
                dwAiWizardKillUndeadTick = source.dwAiWizardKillUndeadTick,
                dwAiWarriorPowerHitTick = source.dwAiWarriorPowerHitTick,
                dwAiWarriorGroupDeDingTick = source.dwAiWarriorGroupDeDingTick,
                nAiSlaveTargetCount = source.nAiSlaveTargetCount,
                nAiLastSlaveTargetId = source.nAiLastSlaveTargetId,
                dwAiSlaveTargetTick = source.dwAiSlaveTargetTick,
                nAiRecallCount = source.nAiRecallCount,
                nAiLastRecallCount = source.nAiLastRecallCount,
                nAiLastRecalledSlaveId = source.nAiLastRecalledSlaveId,
                nAiRecallTargetCount = source.nAiRecallTargetCount,
                nAiRecallFollowCount = source.nAiRecallFollowCount,
                nAiRecallGuardCount = source.nAiRecallGuardCount,
                dwAiRecallTick = source.dwAiRecallTick,
                nAiSupplyCount = source.nAiSupplyCount,
                nAiLastSupplyMakeIndex = source.nAiLastSupplyMakeIndex,
                nAiLastSupplyStdMode = source.nAiLastSupplyStdMode,
                nAiLastSupplyType = source.nAiLastSupplyType,
                dwAiSupplyTick = source.dwAiSupplyTick,
                dwAiSpecialSupplyTick = source.dwAiSpecialSupplyTick,
                nAiPickupCount = source.nAiPickupCount,
                nAiLastPickupMakeIndex = source.nAiLastPickupMakeIndex,
                wAiLastPickupX = source.wAiLastPickupX,
                wAiLastPickupY = source.wAiLastPickupY,
                nAiPickupFilterSkipCount = source.nAiPickupFilterSkipCount,
                nAiLastPickupFilterMakeIndex = source.nAiLastPickupFilterMakeIndex,
                nAiPathMoveCount = source.nAiPathMoveCount,
                wAiLastPathTargetX = source.wAiLastPathTargetX,
                wAiLastPathTargetY = source.wAiLastPathTargetY,
                dwAiPickupTick = source.dwAiPickupTick,
                dwAiTick = source.dwAiTick,
                boJointAttackQueued = source.boJointAttackQueued,
                boJointAttackExecuted = source.boJointAttackExecuted,
                nJointAttackMagicId = source.nJointAttackMagicId,
                nJointAttackTargetId = source.nJointAttackTargetId,
                nJointAttackDamage = source.nJointAttackDamage,
                dwJointAttackTick = source.dwJointAttackTick,
                dwJointAttackExecutedTick = source.dwJointAttackExecutedTick,
                dwJointAttackLastSuccessTick = source.dwJointAttackLastSuccessTick,
                dwJointAttackCooldownUntilTick = source.dwJointAttackCooldownUntilTick,
                nJointAttackLockedTargetId = source.nJointAttackLockedTargetId,
                wJointAttackLockedTargetX = source.wJointAttackLockedTargetX,
                wJointAttackLockedTargetY = source.wJointAttackLockedTargetY,
                nJointAttackDuraMessageCount = source.nJointAttackDuraMessageCount,
                nJointAttackPowerMessageCount = source.nJointAttackPowerMessageCount,
                nJointAttackSpellMessageCount = source.nJointAttackSpellMessageCount,
                nJointAttackLastDuraMessageDura = source.nJointAttackLastDuraMessageDura,
                nJointAttackLastDuraMessageMax = source.nJointAttackLastDuraMessageMax,
                nJointAttackLastPowerMessageEnergy = source.nJointAttackLastPowerMessageEnergy,
                nJointAttackLastPowerMessageMax = source.nJointAttackLastPowerMessageMax,
                nJointAttackLastSpellMessageHeroId = source.nJointAttackLastSpellMessageHeroId,
                nJointAttackLastSpellMessageMagicId = source.nJointAttackLastSpellMessageMagicId,
                wJointAttackLastSpellMessageTargetX = source.wJointAttackLastSpellMessageTargetX,
                wJointAttackLastSpellMessageTargetY = source.wJointAttackLastSpellMessageTargetY,
                nJointAttackFailCount = source.nJointAttackFailCount,
                nJointAttackCooldownRejectCount = source.nJointAttackCooldownRejectCount,
                nJointAttackLastFailMagicId = source.nJointAttackLastFailMagicId,
                nJointAttackLastFailTargetId = source.nJointAttackLastFailTargetId,
                dwJointAttackLastFailTick = source.dwJointAttackLastFailTick,
                sJointAttackLastFailReason = source.sJointAttackLastFailReason ?? string.Empty,
                nAngryRecoverIntervalReduction = source.nAngryRecoverIntervalReduction,
                dwAngryRecoverReductionExpireTick = source.dwAngryRecoverReductionExpireTick,
                dwAngryRecoverTick = source.dwAngryRecoverTick
            });
        }

        private static TLimitedHeroRuntimeState NormalizeRuntimeState(TLimitedHeroRuntimeState state)
        {
            state ??= new TLimitedHeroRuntimeState();
            state.HeroStatusTimeArr = CloneStatusTimeArr(state.HeroStatusTimeArr);
            state.sJointAttackLastFailReason ??= string.Empty;
            state.nProtectionHpPercent = NormalizePositive(state.nProtectionHpPercent, 88);
            state.nProtectionMpPercent = NormalizePositive(state.nProtectionMpPercent, 88);
            state.nProtectionSpecialPercent = NormalizePositive(state.nProtectionSpecialPercent, 88);
            state.nProtectionHpInterval = NormalizePositive(state.nProtectionHpInterval, 4000);
            state.nProtectionMpInterval = NormalizePositive(state.nProtectionMpInterval, 4000);
            state.nProtectionSpecialInterval = NormalizePositive(state.nProtectionSpecialInterval, 1000);
            state.nAngryRecoverIntervalReduction = Math.Max(0, state.nAngryRecoverIntervalReduction);
            if (state.nAngryRecoverIntervalReduction == 0)
            {
                state.dwAngryRecoverReductionExpireTick = 0;
            }
            return state;
        }

        private static ushort[] CloneStatusTimeArr(ushort[] source)
        {
            var result = new ushort[RuntimeStatusSlotCount];
            if (source == null)
            {
                return result;
            }

            for (var i = 0; i < source.Length && i < result.Length; i++)
            {
                result[i] = source[i];
            }

            return result;
        }

        private static void ApplyRuntimeState(TPlayObject owner, TPlayObject hero, TLimitedHeroRuntimeState state)
        {
            if (owner == null || hero == null || state == null)
            {
                return;
            }

            var normalized = NormalizeRuntimeState(CloneRuntimeState(state));
            ApplyRuntimeStateToOwner(owner, normalized);
            if (!normalized.boOnlineAtSave)
            {
                return;
            }

            var heroTarget = ResolveRuntimeTarget(hero, normalized.nHeroTargetId);
            hero.m_TargetCret = heroTarget;
            hero.m_nTargetX = heroTarget != null && normalized.wHeroTargetX == 0
                ? heroTarget.m_nCurrX
                : normalized.wHeroTargetX;
            hero.m_nTargetY = heroTarget != null && normalized.wHeroTargetY == 0
                ? heroTarget.m_nCurrY
                : normalized.wHeroTargetY;
            hero.m_dwTargetFocusTick = normalized.dwHeroTargetFocusTick;
            hero.m_wStatusTimeArr = CloneStatusTimeArr(normalized.HeroStatusTimeArr);
            hero.ResetBuffSchedulerTracking();
            hero.m_boHideMode = normalized.boHeroHideMode;
            hero.m_boTransparent = normalized.boHeroTransparent;
            hero.m_boAbilMagBubbleDefence = normalized.boHeroMagicShield;
        }

        private static void ApplyRuntimeStateToOwner(TPlayObject owner, TLimitedHeroRuntimeState state)
        {
            if (owner == null || state == null)
            {
                return;
            }

            var normalized = NormalizeRuntimeState(CloneRuntimeState(state));
            owner.m_boLimitedHeroGuardPointActive = normalized.boGuardPointActive;
            owner.m_nLimitedHeroGuardX = normalized.wGuardX;
            owner.m_nLimitedHeroGuardY = normalized.wGuardY;
            owner.m_boLimitedHeroProtectionHpEnabled = normalized.boProtectionHpEnabled;
            owner.m_boLimitedHeroProtectionMpEnabled = normalized.boProtectionMpEnabled;
            owner.m_boLimitedHeroProtectionSpecialEnabled = normalized.boProtectionSpecialEnabled;
            owner.m_boLimitedHeroProtectionSpecialOnMpLow = normalized.boProtectionSpecialOnMpLow;
            owner.m_nLimitedHeroProtectionHpPercent = normalized.nProtectionHpPercent;
            owner.m_nLimitedHeroProtectionMpPercent = normalized.nProtectionMpPercent;
            owner.m_nLimitedHeroProtectionSpecialPercent = normalized.nProtectionSpecialPercent;
            owner.m_nLimitedHeroProtectionHpInterval = normalized.nProtectionHpInterval;
            owner.m_nLimitedHeroProtectionMpInterval = normalized.nProtectionMpInterval;
            owner.m_nLimitedHeroProtectionSpecialInterval = normalized.nProtectionSpecialInterval;

            if (normalized.boOnlineAtSave)
            {
                var ownerTarget = ResolveRuntimeTarget(owner, normalized.nOwnerTargetId);
                owner.m_TargetCret = ownerTarget;
                owner.m_nTargetX = ownerTarget != null && normalized.wOwnerTargetX == 0
                    ? ownerTarget.m_nCurrX
                    : normalized.wOwnerTargetX;
                owner.m_nTargetY = ownerTarget != null && normalized.wOwnerTargetY == 0
                    ? ownerTarget.m_nCurrY
                    : normalized.wOwnerTargetY;
            }

            owner.m_nLimitedHeroAiMoveCount = normalized.nAiMoveCount;
            owner.m_nLimitedHeroAiAttackCount = normalized.nAiAttackCount;
            owner.m_nLimitedHeroAiLastTargetId = normalized.nAiLastTargetId;
            owner.m_nLimitedHeroAiLastDamage = normalized.nAiLastDamage;
            owner.m_nLimitedHeroAiSpellCount = normalized.nAiSpellCount;
            owner.m_nLimitedHeroAiLastSpellId = normalized.nAiLastSpellId;
            owner.m_nLimitedHeroAiLastSpellTargetId = normalized.nAiLastSpellTargetId;
            owner.m_nLimitedHeroAiLastSpellMpCost = normalized.nAiLastSpellMpCost;
            owner.m_dwLimitedHeroAiSpellTick = normalized.dwAiSpellTick;
            owner.m_dwLimitedHeroAiFireWallTick = normalized.dwAiFireWallTick;
            owner.m_dwLimitedHeroAiWizardKillUndeadTick = normalized.dwAiWizardKillUndeadTick;
            owner.m_dwLimitedHeroAiWarriorPowerHitTick = normalized.dwAiWarriorPowerHitTick;
            owner.m_dwLimitedHeroAiWarriorGroupDeDingTick = normalized.dwAiWarriorGroupDeDingTick;
            owner.m_nLimitedHeroAiSlaveTargetCount = normalized.nAiSlaveTargetCount;
            owner.m_nLimitedHeroAiLastSlaveTargetId = normalized.nAiLastSlaveTargetId;
            owner.m_dwLimitedHeroAiSlaveTargetTick = normalized.dwAiSlaveTargetTick;
            owner.m_nLimitedHeroAiRecallCount = normalized.nAiRecallCount;
            owner.m_nLimitedHeroAiLastRecallCount = normalized.nAiLastRecallCount;
            owner.m_nLimitedHeroAiLastRecalledSlaveId = normalized.nAiLastRecalledSlaveId;
            owner.m_nLimitedHeroAiRecallTargetCount = normalized.nAiRecallTargetCount;
            owner.m_nLimitedHeroAiRecallFollowCount = normalized.nAiRecallFollowCount;
            owner.m_nLimitedHeroAiRecallGuardCount = normalized.nAiRecallGuardCount;
            owner.m_dwLimitedHeroAiRecallTick = normalized.dwAiRecallTick;
            owner.m_nLimitedHeroAiSupplyCount = normalized.nAiSupplyCount;
            owner.m_nLimitedHeroAiLastSupplyMakeIndex = normalized.nAiLastSupplyMakeIndex;
            owner.m_nLimitedHeroAiLastSupplyStdMode = normalized.nAiLastSupplyStdMode;
            owner.m_nLimitedHeroAiLastSupplyType = normalized.nAiLastSupplyType;
            owner.m_dwLimitedHeroAiSupplyTick = normalized.dwAiSupplyTick;
            owner.m_dwLimitedHeroAiSpecialSupplyTick = normalized.dwAiSpecialSupplyTick;
            owner.m_nLimitedHeroAiPickupCount = normalized.nAiPickupCount;
            owner.m_nLimitedHeroAiLastPickupMakeIndex = normalized.nAiLastPickupMakeIndex;
            owner.m_nLimitedHeroAiLastPickupX = normalized.wAiLastPickupX;
            owner.m_nLimitedHeroAiLastPickupY = normalized.wAiLastPickupY;
            owner.m_nLimitedHeroAiPickupFilterSkipCount = normalized.nAiPickupFilterSkipCount;
            owner.m_nLimitedHeroAiLastPickupFilterMakeIndex = normalized.nAiLastPickupFilterMakeIndex;
            owner.m_nLimitedHeroAiPathMoveCount = normalized.nAiPathMoveCount;
            owner.m_nLimitedHeroAiLastPathTargetX = normalized.wAiLastPathTargetX;
            owner.m_nLimitedHeroAiLastPathTargetY = normalized.wAiLastPathTargetY;
            owner.m_dwLimitedHeroAiPickupTick = normalized.dwAiPickupTick;
            owner.m_dwLimitedHeroAiTick = normalized.dwAiTick;
            owner.m_boLimitedHeroJointAttackQueued = normalized.boJointAttackQueued;
            owner.m_boLimitedHeroJointAttackExecuted = normalized.boJointAttackExecuted;
            owner.m_nLimitedHeroJointAttackMagicId = normalized.nJointAttackMagicId;
            owner.m_nLimitedHeroJointAttackTargetId = normalized.nJointAttackTargetId;
            owner.m_nLimitedHeroJointAttackDamage = normalized.nJointAttackDamage;
            owner.m_dwLimitedHeroJointAttackTick = normalized.dwJointAttackTick;
            owner.m_dwLimitedHeroJointAttackExecutedTick = normalized.dwJointAttackExecutedTick;
            owner.m_dwLimitedHeroJointAttackLastSuccessTick = normalized.dwJointAttackLastSuccessTick;
            owner.m_dwLimitedHeroJointAttackCooldownUntilTick = normalized.dwJointAttackCooldownUntilTick;
            owner.m_nLimitedHeroJointAttackLockedTargetId = normalized.nJointAttackLockedTargetId;
            owner.m_nLimitedHeroJointAttackLockedTargetX = normalized.wJointAttackLockedTargetX;
            owner.m_nLimitedHeroJointAttackLockedTargetY = normalized.wJointAttackLockedTargetY;
            owner.m_nLimitedHeroJointAttackDuraMessageCount = normalized.nJointAttackDuraMessageCount;
            owner.m_nLimitedHeroJointAttackPowerMessageCount = normalized.nJointAttackPowerMessageCount;
            owner.m_nLimitedHeroJointAttackSpellMessageCount = normalized.nJointAttackSpellMessageCount;
            owner.m_nLimitedHeroJointAttackLastDuraMessageDura = normalized.nJointAttackLastDuraMessageDura;
            owner.m_nLimitedHeroJointAttackLastDuraMessageMax = normalized.nJointAttackLastDuraMessageMax;
            owner.m_nLimitedHeroJointAttackLastPowerMessageEnergy = normalized.nJointAttackLastPowerMessageEnergy;
            owner.m_nLimitedHeroJointAttackLastPowerMessageMax = normalized.nJointAttackLastPowerMessageMax;
            owner.m_nLimitedHeroJointAttackLastSpellMessageHeroId = normalized.nJointAttackLastSpellMessageHeroId;
            owner.m_nLimitedHeroJointAttackLastSpellMessageMagicId = normalized.nJointAttackLastSpellMessageMagicId;
            owner.m_nLimitedHeroJointAttackLastSpellMessageTargetX = normalized.wJointAttackLastSpellMessageTargetX;
            owner.m_nLimitedHeroJointAttackLastSpellMessageTargetY = normalized.wJointAttackLastSpellMessageTargetY;
            owner.m_nLimitedHeroJointAttackFailCount = normalized.nJointAttackFailCount;
            owner.m_nLimitedHeroJointAttackCooldownRejectCount = normalized.nJointAttackCooldownRejectCount;
            owner.m_nLimitedHeroJointAttackLastFailMagicId = normalized.nJointAttackLastFailMagicId;
            owner.m_nLimitedHeroJointAttackLastFailTargetId = normalized.nJointAttackLastFailTargetId;
            owner.m_dwLimitedHeroJointAttackLastFailTick = normalized.dwJointAttackLastFailTick;
            owner.m_sLimitedHeroJointAttackLastFailReason = normalized.sJointAttackLastFailReason;
            owner.m_nLimitedHeroAngryRecoverIntervalReduction = normalized.nAngryRecoverIntervalReduction;
            owner.m_dwLimitedHeroAngryRecoverReductionExpireTick = normalized.dwAngryRecoverReductionExpireTick;
            owner.m_dwLimitedHeroAngryRecoverTick = normalized.dwAngryRecoverTick;
        }

        private static TBaseObject ResolveRuntimeTarget(TPlayObject actor, int targetId)
        {
            if (actor == null || targetId <= 0 || M2Share.ObjectManager == null)
            {
                return null;
            }

            var target = M2Share.ObjectManager.Get(targetId);
            if (target == null
                || ReferenceEquals(target, actor)
                || target.m_boDeath
                || target.m_boGhost)
            {
                return null;
            }

            if (actor.m_PEnvir != null && target.m_PEnvir != actor.m_PEnvir)
            {
                return null;
            }

            return target;
        }

        private static bool IsUsable(TLimitedHeroData snapshot)
        {
            return snapshot != null && !string.IsNullOrWhiteSpace(snapshot.sHeroName);
        }

        private static string BuildDefaultHeroName(TPlayObject owner)
        {
            var ownerName = string.IsNullOrWhiteSpace(owner?.m_sCharName) ? "玩家" : owner.m_sCharName.Trim();
            var name = ownerName + "英雄";
            return name.Length <= 14 ? name : name.Substring(0, 14);
        }

        private static byte NormalizeJob(byte job)
        {
            return job == M2Share.jWizard || job == M2Share.jTaos || job == M2Share.jWarr
                ? job
                : (byte)M2Share.jWarr;
        }

        private static TAbility CloneAbility(TAbility source)
        {
            source ??= new TAbility();
            return new TAbility
            {
                Level = source.Level,
                AC = source.AC,
                MAC = source.MAC,
                DC = source.DC,
                MC = source.MC,
                SC = source.SC,
                HP = source.HP,
                MP = source.MP,
                MaxHP = source.MaxHP,
                MaxMP = source.MaxMP,
                Exp = source.Exp,
                MaxExp = source.MaxExp,
                Weight = source.Weight,
                MaxWeight = source.MaxWeight,
                WearWeight = source.WearWeight,
                MaxWearWeight = source.MaxWearWeight,
                HandWeight = source.HandWeight,
                MaxHandWeight = source.MaxHandWeight
            };
        }

        private static TUserItem[] CloneUseItems(TUserItem[] source)
        {
            return CloneFixedItems(source, TLimitedHeroData.LegacyHeroUseItemSlotCount);
        }

        private static TUserItem[] CloneItems(IList<TUserItem> source, int length)
        {
            var result = CreateEmptyItems(length);
            if (source == null)
            {
                return result;
            }

            for (var i = 0; i < source.Count && i < result.Length; i++)
            {
                result[i] = CloneItem(source[i]);
            }

            return result;
        }

        private static IEnumerable<TUserItem> CloneEnumerableItems(IEnumerable<TUserItem> source)
        {
            foreach (var item in source ?? Array.Empty<TUserItem>())
            {
                if (item == null || item.wIndex <= 0 || item.MakeIndex <= 0)
                {
                    continue;
                }

                yield return CloneItem(item);
            }
        }

        private static TUserItem[] CloneFixedItems(TUserItem[] source, int length)
        {
            var result = CreateEmptyItems(length);
            if (source == null)
            {
                return result;
            }

            for (var i = 0; i < source.Length && i < result.Length; i++)
            {
                result[i] = CloneItem(source[i]);
            }

            return result;
        }

        private static TUserItem[] CreateEmptyItems(int length)
        {
            var result = new TUserItem[length];
            for (var i = 0; i < result.Length; i++)
            {
                result[i] = new TUserItem();
            }

            return result;
        }

        private static TUserItem CloneItem(TUserItem source)
        {
            return new TUserItem(source);
        }

        private static TMagicRcd[] CloneMagics(IList<TUserMagic> source)
        {
            var result = CreateEmptyMagics(TLimitedHeroData.LegacyHeroMagicCapacity);
            if (source == null)
            {
                return result;
            }

            for (var i = 0; i < source.Count && i < result.Length; i++)
            {
                var magic = source[i];
                if (magic == null)
                {
                    continue;
                }

                result[i].wMagIdx = magic.wMagIdx;
                result[i].btLevel = magic.btLevel;
                result[i].btStrengthenLevel = magic.btStrengthenLevel;
                result[i].btKey = magic.btKey;
                result[i].nTranPoint = magic.nTranPoint;
            }

            return result;
        }

        private static TMagicRcd[] CloneFixedMagics(TMagicRcd[] source)
        {
            var result = CreateEmptyMagics(TLimitedHeroData.LegacyHeroMagicCapacity);
            if (source == null)
            {
                return result;
            }

            for (var i = 0; i < source.Length && i < result.Length; i++)
            {
                result[i] = CloneMagic(source[i]);
            }

            return result;
        }

        private static TMagicRcd[] CreateEmptyMagics(int length)
        {
            var result = new TMagicRcd[length];
            for (var i = 0; i < result.Length; i++)
            {
                result[i] = new TMagicRcd();
            }

            return result;
        }

        private static TMagicRcd CloneMagic(TMagicRcd source)
        {
            return source == null
                ? new TMagicRcd()
                : new TMagicRcd
                {
                    wMagIdx = source.wMagIdx,
                    btLevel = source.btLevel,
                    btStrengthenLevel = source.btStrengthenLevel,
                    btKey = source.btKey,
                    nTranPoint = source.nTranPoint
                };
        }
    }
}
