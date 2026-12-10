using System;
using System.Collections.Generic;
using SystemModule;

namespace GameSvr
{
    public class GoodItem
    {
        public GoodType ItemType = 0;
        public string Name;
        public byte StdMode = 0;
        public byte Shape = 0;
        public int UseItemShape = -1;
        public byte Weight = 0;
        public byte AniCount = 0;
        public short Source = 0;
        public byte Reserved = 0;
        public byte NeedIdentify = 0;
        public ushort Looks = 0;
        public ushort DuraMax = 0;
        public ushort Ac = 0;
        public ushort Ac2 = 0;
        public ushort Mac = 0;
        public ushort Mac2 = 0;
        public ushort Dc = 0;
        public ushort Dc2 = 0;
        public ushort Mc = 0;
        public ushort Mc2 = 0;
        public ushort Sc = 0;
        public ushort Sc2 = 0;
        public int Need = 0;
        public int NeedLevel = 0;
        public int Price = 0;
        public int Stock = 0;
        public int Mx = 0;
        public int Attach = 0;
        public int Attach1 = 0;
        public int Heart = 0;
        public int Heart2 = 0;
        public int Tc = 0;
        public int Tc2 = 0;
        public int Job = 0;
        public int Color = 0;
        public int Nh = 0;
        public int Main = 0;
        public int InsuranceCurrency = 0;
        public int InsuranceGold = 0;
        public bool Light = false;
        public int ReferenceItemType = -1;
        public int ReferenceRequiredType = ReferenceRequiredTypeUnavailable;
        public int ReferenceRequiredAmount = 0;
        public int RequiredClass = 31;
        public int RequiredGender = 3;
        public int BindMode = 0;
        public int UniqueMode = 0;
        public int RandomStatsId = 255;
        public int Slots = 0;
        public int StackSize = 1;
        public int ReferenceLight = 0;
        public int ReferenceEffect = 0;
        public bool StartItem = false;
        public bool ClassBased = false;
        public bool LevelBased = false;
        public bool CanMine = false;
        public bool CanFastRun = false;
        public bool CanAwakening = false;
        public bool ShowGroupPickup = false;
        public bool GlobalDropNotify = false;
        internal RandomItemStatTemplate RandomStatTemplate;
        private readonly Dictionary<int, int> _extendedStats = new();
        private readonly Dictionary<string, int> _databaseNumericFields = new(StringComparer.OrdinalIgnoreCase);

        public const int BindDontDeathDrop = 1;
        public const int BindDontDrop = 2;
        public const int BindDontSell = 4;
        public const int BindDontStore = 8;
        public const int BindDontTrade = 16;
        public const int BindDontRepair = 32;
        public const int BindDontUpgrade = 64;
        public const int BindDestroyOnDrop = 128;
        public const int BindBreakOnDeath = 256;
        public const int BindBindOnEquip = 512;
        public const int BindNoSpecialRepair = 1024;
        public const int BindNoWeddingRing = 2048;
        public const int BindUnableToRent = 4096;
        public const int BindUnableToDisassemble = 8192;
        public const int BindNoMail = 16384;
        public const int BindNoHero = unchecked((int)0x8000);

        public const int UniqueParalize = 1;
        public const int UniqueTeleport = 2;
        public const int UniqueClearRing = 4;
        public const int UniqueProtection = 8;
        public const int UniqueRevival = 16;
        public const int UniqueMuscle = 32;
        public const int UniqueFlame = 64;
        public const int UniqueHealing = 128;
        public const int UniqueProbe = 256;
        public const int UniqueSkill = 512;
        public const int UniqueNoDuraLoss = 1024;
        public const int UniqueBlink = 2048;

        public const int ReferenceRequiredTypeUnavailable = -1;
        public const int ReferenceRequiredTypeLevel = 0;

        private const int AccessoryAccuracyValueIndex = 11;
        private const int AccessoryAgilityValueIndex = 12;
        private const int RequiredClassWarrior = 1;
        private const int RequiredClassWizard = 2;
        private const int RequiredClassTaoist = 4;
        private const int RequiredClassAssassin = 8;
        private const int RequiredClassArcher = 16;
        private const int RequiredClassAll = 31;

        public IReadOnlyDictionary<int, int> ExtendedStats => _extendedStats;

        public IReadOnlyDictionary<string, int> DatabaseNumericFields => _databaseNumericFields;

        public bool HasExtendedStats => _extendedStats.Count > 0;

        public int GetUseItemShape()
        {
            return UseItemShape >= 0 ? UseItemShape : Shape;
        }

        public bool HasBindFlag(int flag)
        {
            return flag != 0 && (BindMode & flag) != 0;
        }

        public bool HasUniqueFlag(int flag)
        {
            return flag != 0 && (UniqueMode & flag) != 0;
        }

        internal bool HandleReferenceRandomStats(TUserItem userItem)
        {
            if (RandomStatsId == 255)
            {
                return false;
            }

            if (userItem == null || RandomStatTemplate == null || RandomStatTemplate.IsEmpty)
            {
                return true;
            }

            if (!RandomStatTemplate.IsRuntimeCompatible)
            {
                return true;
            }

            ApplyMaxDuraRandomStat(userItem, RandomStatTemplate.MaxDura);
            switch (ItemType)
            {
                case GoodType.ITEM_WEAPON:
                    ApplyRandomStat(userItem.btValue, 0, RandomStatTemplate.MaxDc);
                    ApplyRandomStat(userItem.btValue, 1, RandomStatTemplate.MaxMc);
                    ApplyRandomStat(userItem.btValue, 2, RandomStatTemplate.MaxSc);
                    ApplyRandomStat(userItem.btValue, 5, RandomStatTemplate.Accuracy);
                    ApplyRandomStat(userItem.btValue, 7, RandomStatTemplate.Strong);
                    ApplyRandomStat(userItem.btValue, 6, RandomStatTemplate.AttackSpeed);
                    break;
                case GoodType.ITEM_ARMOR:
                case GoodType.ITEM_ACCESSORY:
                    ApplyRandomStat(userItem.btValue, 0, RandomStatTemplate.MaxAc);
                    ApplyRandomStat(userItem.btValue, 1, RandomStatTemplate.MaxMac);
                    ApplyRandomStat(userItem.btValue, 2, RandomStatTemplate.MaxDc);
                    ApplyRandomStat(userItem.btValue, 3, RandomStatTemplate.MaxMc);
                    ApplyRandomStat(userItem.btValue, 4, RandomStatTemplate.MaxSc);
                    ApplyRandomStat(userItem.btValue, AccessoryAccuracyValueIndex, RandomStatTemplate.Accuracy);
                    ApplyRandomStat(userItem.btValue, AccessoryAgilityValueIndex, RandomStatTemplate.Agility);
                    break;
            }

            return true;
        }

        public void SetExtendedStat(int stat, int value)
        {
            if (value == 0)
            {
                _extendedStats.Remove(stat);
                return;
            }

            _extendedStats[stat] = value;
        }

        public void SetDatabaseNumericField(string fieldName, int value)
        {
            var normalizedFieldName = NormalizeDatabaseFieldName(fieldName);
            if (normalizedFieldName.Length == 0)
            {
                return;
            }

            _databaseNumericFields[normalizedFieldName] = value;
        }

        public bool TryGetDatabaseNumericField(string fieldName, out int value)
        {
            return _databaseNumericFields.TryGetValue(NormalizeDatabaseFieldName(fieldName), out value);
        }

        private static string NormalizeDatabaseFieldName(string fieldName)
        {
            return (fieldName ?? string.Empty)
                .Trim()
                .Replace("_", string.Empty, StringComparison.Ordinal)
                .Replace("-", string.Empty, StringComparison.Ordinal)
                .Replace(".", string.Empty, StringComparison.Ordinal)
                .ToUpperInvariant();
        }

        public bool IsClassAllowed(byte job)
        {
            if (RequiredClass <= 0 || RequiredClass == RequiredClassAll)
            {
                return true;
            }

            var flag = GetRequiredClassFlag(job);
            return flag != 0 && (RequiredClass & flag) != 0;
        }

        public static bool CanRepresentRequiredClassMask(int requiredClass)
        {
            return requiredClass >= 0 && (requiredClass & ~RequiredClassAll) == 0;
        }

        public static int GetRequiredClassFlag(byte job)
        {
            return job switch
            {
                M2Share.jWarr => RequiredClassWarrior,
                M2Share.jWizard => RequiredClassWizard,
                M2Share.jTaos => RequiredClassTaoist,
                3 => RequiredClassAssassin,
                4 => RequiredClassArcher,
                _ => 0
            };
        }

        public bool IsGenderAllowed(PlayGender gender)
        {
            if (RequiredGender <= 0 || RequiredGender == 3)
            {
                return true;
            }

            var flag = gender == PlayGender.WoMan ? 2 : 1;
            return (RequiredGender & flag) != 0;
        }

        private int GetRandomRange(int nCount, int nRate)
        {
            var result = 0;
            for (var i = 0; i < nCount; i++)
            {
                if (M2Share.RandomNumber.Random(nRate) == 0)
                {
                    result++;
                }
            }
            return result;
        }

        private void ApplyMaxDuraRandomStat(TUserItem userItem, RandomStatRoll roll)
        {
            if (!ShouldApplyRandomStat(roll))
            {
                return;
            }

            var value = GetRandomRange(roll.MaxStat, roll.StatChance) * 1000;
            if (value <= 0)
            {
                return;
            }

            userItem.DuraMax = AddUShort(userItem.DuraMax, value);
            userItem.Dura = AddUShort(userItem.Dura, value);
        }

        private void ApplyRandomStat(byte[] values, int index, RandomStatRoll roll)
        {
            if (values == null || index < 0 || index >= values.Length || !ShouldApplyRandomStat(roll))
            {
                return;
            }

            var value = GetRandomRange(roll.MaxStat - 1, roll.StatChance) + 1;
            values[index] = AddByte(values[index], value);
        }

        private static bool ShouldApplyRandomStat(RandomStatRoll roll)
        {
            return roll.IsActive && M2Share.RandomNumber.Random(roll.Chance) == 0;
        }

        public void GetStandardItem(ref TStdItem stdItem)
        {
            stdItem = new TStdItem();
            stdItem.Name = M2Share.FilterShowName(Name);
            stdItem.StdMode = StdMode;
            stdItem.Shape = Shape;
            stdItem.Weight = Weight;
            stdItem.AniCount = AniCount;
            stdItem.reserved = Reserved;
            stdItem.Source = (sbyte)Source;
            stdItem.NeedIdentify = NeedIdentify;
            stdItem.Looks = Looks;
            stdItem.DuraMax = DuraMax;
            stdItem.Need = Need;
            stdItem.NeedLevel = NeedLevel;
            stdItem.Price = (uint)Price;
        }

        public ushort GetItemLooks(TUserItem userItem)
        {
            return userItem?.ScriptLooks >= 0
                ? (ushort)ClampVisualValue(userItem.ScriptLooks, ushort.MaxValue)
                : Looks;
        }

        public byte GetItemShape(TUserItem userItem)
        {
            return userItem?.ScriptShape >= 0
                ? (byte)ClampVisualValue(userItem.ScriptShape, byte.MaxValue)
                : Shape;
        }

        public ushort GetItemEffect(TUserItem userItem)
        {
            return userItem?.ScriptEffect >= 0
                ? (ushort)ClampVisualValue(userItem.ScriptEffect, ushort.MaxValue)
                : (ushort)0;
        }

        public void GetItemAddValue(TUserItem userItem, ref TStdItem stdItem)
        {
            switch (ItemType)
            {
                case GoodType.ITEM_WEAPON:
                    stdItem.DC = HUtil32.MakeLong(Dc, Dc2 + userItem.btValue[0]);
                    stdItem.MC = HUtil32.MakeLong(Mc, Mc2 + userItem.btValue[1]);
                    stdItem.SC = HUtil32.MakeLong(Sc, Sc2 + userItem.btValue[2]);
                    stdItem.AC = HUtil32.MakeLong(Ac + userItem.btValue[3], Ac2 + userItem.btValue[5]);
                    stdItem.MAC = HUtil32.MakeLong(Mac + userItem.btValue[4], Mac2 + userItem.btValue[6]);
                    if (userItem.btValue[7] - 1 < 10)
                    {
                        stdItem.Source = (sbyte)userItem.btValue[7];
                    }
                    if (userItem.btValue[10] != 0)
                    {
                        stdItem.reserved = (byte)(stdItem.reserved | 1);
                    }
                    break;
                case GoodType.ITEM_ARMOR:
                    stdItem.AC = HUtil32.MakeLong(Ac, Ac2 + userItem.btValue[0]);
                    stdItem.MAC = HUtil32.MakeLong(Mac, Mac2 + userItem.btValue[1]);
                    stdItem.DC = HUtil32.MakeLong(Dc, Dc2 + userItem.btValue[2]);
                    stdItem.MC = HUtil32.MakeLong(Mc, Mc2 + userItem.btValue[3]);
                    stdItem.SC = HUtil32.MakeLong(Sc, Sc2 + userItem.btValue[4]);
                    break;
                case GoodType.ITEM_ACCESSORY:
                    stdItem.AC = HUtil32.MakeLong(Ac, Ac2 + userItem.btValue[0]);
                    stdItem.MAC = HUtil32.MakeLong(Mac, Mac2 + userItem.btValue[1]);
                    stdItem.DC = HUtil32.MakeLong(Dc, Dc2 + userItem.btValue[2]);
                    stdItem.MC = HUtil32.MakeLong(Mc, Mc2 + userItem.btValue[3]);
                    stdItem.SC = HUtil32.MakeLong(Sc, Sc2 + userItem.btValue[4]);
                    if (userItem.btValue[5] > 0)
                    {
                        stdItem.Need = userItem.btValue[5];
                    }
                    if (userItem.btValue[6] > 0)
                    {
                        stdItem.NeedLevel = userItem.btValue[6];
                    }
                    break;
                case GoodType.ITEM_LEECHDOM:
                    stdItem.AC = HUtil32.MakeLong(Ac, Ac2);
                    stdItem.MAC = HUtil32.MakeLong(Mac, Mac2);
                    stdItem.DC = HUtil32.MakeLong(Dc, Dc2);
                    stdItem.MC = HUtil32.MakeLong(Mc, Mc2);
                    stdItem.SC = HUtil32.MakeLong(Sc, Sc2);
                    break;
                default:
                    stdItem.AC = 0;
                    stdItem.MAC = 0;
                    stdItem.DC = 0;
                    stdItem.MC = 0;
                    stdItem.SC = 0;
                    stdItem.Source = 0;
                    stdItem.reserved = 0;
                    break;
            }

            ApplyUserItemVisualOverrides(userItem, ref stdItem);
        }

        private void ApplyUserItemVisualOverrides(TUserItem userItem, ref TStdItem stdItem)
        {
            if (userItem == null || stdItem == null)
            {
                return;
            }

            if (userItem.ScriptLooks >= 0)
            {
                stdItem.Looks = GetItemLooks(userItem);
            }

            if (userItem.ScriptShape >= 0)
            {
                stdItem.Shape = GetItemShape(userItem);
            }

            if (userItem.ScriptEffect >= 0)
            {
                stdItem.Effect = GetItemEffect(userItem);
            }
        }

        private static int ClampVisualValue(int value, int maxValue)
        {
            if (value < 0)
            {
                return 0;
            }

            return value > maxValue ? maxValue : value;
        }

        public void ApplyUserItemInstanceParameters(TUserItem userItem, ref TAddAbility addAbility)
        {
            if (userItem?.btValue == null)
            {
                return;
            }

            switch (ItemType)
            {
                case GoodType.ITEM_WEAPON:
                    addAbility.wDC = AddHighWord(addAbility.wDC, GetItemValue(userItem, 0));
                    addAbility.wMC = AddHighWord(addAbility.wMC, GetItemValue(userItem, 1));
                    addAbility.wSC = AddHighWord(addAbility.wSC, GetItemValue(userItem, 2));
                    addAbility.btLuck = AddByte(addAbility.btLuck, GetItemValue(userItem, 3));
                    addAbility.btUnLuck = AddByte(addAbility.btUnLuck, GetItemValue(userItem, 4));
                    addAbility.wHitPoint = AddUShort(addAbility.wHitPoint, GetItemValue(userItem, 5));
                    addAbility.nHitSpeed = AddUShort(addAbility.nHitSpeed, GetItemValue(userItem, 6));
                    addAbility.btWeaponStrong = AddByte(addAbility.btWeaponStrong, GetItemValue(userItem, 7));
                    break;
                case GoodType.ITEM_ARMOR:
                case GoodType.ITEM_ACCESSORY:
                    addAbility.wAC = AddHighWord(addAbility.wAC, GetItemValue(userItem, 0));
                    addAbility.wMAC = AddHighWord(addAbility.wMAC, GetItemValue(userItem, 1));
                    addAbility.wDC = AddHighWord(addAbility.wDC, GetItemValue(userItem, 2));
                    addAbility.wMC = AddHighWord(addAbility.wMC, GetItemValue(userItem, 3));
                    addAbility.wSC = AddHighWord(addAbility.wSC, GetItemValue(userItem, 4));
                    addAbility.wHitPoint = AddUShort(addAbility.wHitPoint, GetItemValue(userItem, AccessoryAccuracyValueIndex));
                    addAbility.wSpeedPoint = AddUShort(addAbility.wSpeedPoint, GetItemValue(userItem, AccessoryAgilityValueIndex));
                    break;
            }
        }

        public void RandomUpgradeItem(TUserItem userItem)
        {
            int nUpgrade;
            int nIncp;
            int nVal;
            switch (ItemType)
            {
                case GoodType.ITEM_WEAPON:
                    nUpgrade = GetRandomRange(M2Share.g_Config.nWeaponDCAddValueMaxLimit, M2Share.g_Config.nWeaponDCAddValueRate);
                    if (M2Share.RandomNumber.Random(15) == 0)
                    {
                        userItem.btValue[0] = (byte)(nUpgrade + 1);
                    }
                    nUpgrade = GetRandomRange(12, 15);
                    if (M2Share.RandomNumber.Random(20) == 0)
                    {
                        nIncp = (nUpgrade + 1) / 3;
                        if (nIncp > 0)
                        {
                            if (M2Share.RandomNumber.Random(3) != 0)
                            {
                                userItem.btValue[6] = (byte)nIncp;
                            }
                            else
                            {
                                userItem.btValue[6] = (byte)(nIncp + 10);
                            }
                        }
                    }
                    nUpgrade = GetRandomRange(12, 15);
                    if (M2Share.RandomNumber.Random(15) == 0)
                    {
                        userItem.btValue[1] = (byte)(nUpgrade + 1);
                    }
                    nUpgrade = GetRandomRange(12, 15);
                    if (M2Share.RandomNumber.Random(15) == 0)
                    {
                        userItem.btValue[2] = (byte)(nUpgrade + 1);
                    }
                    nUpgrade = GetRandomRange(12, 15);
                    if (M2Share.RandomNumber.Random(24) == 0)
                    {
                        userItem.btValue[5] = (byte)(nUpgrade / 2 + 1);
                    }
                    nUpgrade = GetRandomRange(12, 12);
                    if (M2Share.RandomNumber.Random(3) < 2)
                    {
                        nVal = (nUpgrade + 1) * 2000;
                        userItem.DuraMax = (byte)HUtil32._MIN(65000, userItem.DuraMax + nVal);
                        userItem.Dura = (byte)HUtil32._MIN(65000, userItem.Dura + nVal);
                    }
                    nUpgrade = GetRandomRange(12, 15);
                    if (M2Share.RandomNumber.Random(10) == 0)
                    {
                        userItem.btValue[7] = (byte)(nUpgrade / 2 + 1);
                    }
                    break;
                case GoodType.ITEM_ARMOR:
                    nUpgrade = GetRandomRange(6, 15);
                    if (M2Share.RandomNumber.Random(30) == 0)
                    {
                        userItem.btValue[0] = (byte)(nUpgrade + 1);
                    }
                    nUpgrade = GetRandomRange(6, 15);
                    if (M2Share.RandomNumber.Random(30) == 0)
                    {
                        userItem.btValue[1] = (byte)(nUpgrade + 1);
                    }
                    nUpgrade = GetRandomRange(M2Share.g_Config.nDressDCAddValueMaxLimit, M2Share.g_Config.nDressDCAddValueRate);
                    if (M2Share.RandomNumber.Random(M2Share.g_Config.nDressDCAddRate) == 0)
                    {
                        userItem.btValue[2] = (byte)(nUpgrade + 1);
                    }
                    nUpgrade = GetRandomRange(M2Share.g_Config.nDressMCAddValueMaxLimit, M2Share.g_Config.nDressMCAddValueRate);
                    if (M2Share.RandomNumber.Random(M2Share.g_Config.nDressMCAddRate) == 0)
                    {
                        userItem.btValue[3] = (byte)(nUpgrade + 1);
                    }
                    nUpgrade = GetRandomRange(M2Share.g_Config.nDressSCAddValueMaxLimit, M2Share.g_Config.nDressSCAddValueRate);
                    if (M2Share.RandomNumber.Random(M2Share.g_Config.nDressSCAddRate) == 0)
                    {
                        userItem.btValue[4] = (byte)(nUpgrade + 1);
                    }
                    nUpgrade = GetRandomRange(6, 10);
                    if (M2Share.RandomNumber.Random(8) < 6)
                    {
                        nVal = (nUpgrade + 1) * 2000;
                        userItem.DuraMax = (byte)HUtil32._MIN(65000, userItem.DuraMax + nVal);
                        userItem.Dura = (byte)HUtil32._MIN(65000, userItem.Dura + nVal);
                    }
                    break;
                case GoodType.ITEM_ACCESSORY:
                    switch (StdMode)
                    {
                        case 20:
                        case 21:
                        case 24:
                            nUpgrade = GetRandomRange(6, 30);
                            if (M2Share.RandomNumber.Random(60) == 0)
                            {
                                userItem.btValue[0] = (byte)(nUpgrade + 1);
                            }
                            nUpgrade = GetRandomRange(6, 30);
                            if (M2Share.RandomNumber.Random(60) == 0)
                            {
                                userItem.btValue[1] = (byte)(nUpgrade + 1);
                            }
                            nUpgrade = GetRandomRange(M2Share.g_Config.nNeckLace202124DCAddValueMaxLimit, M2Share.g_Config.nNeckLace202124DCAddValueRate);
                            if (M2Share.RandomNumber.Random(M2Share.g_Config.nNeckLace202124DCAddRate) == 0)
                            {
                                userItem.btValue[2] = (byte)(nUpgrade + 1);
                            }
                            nUpgrade = GetRandomRange(M2Share.g_Config.nNeckLace202124MCAddValueMaxLimit, M2Share.g_Config.nNeckLace202124MCAddValueRate);
                            if (M2Share.RandomNumber.Random(M2Share.g_Config.nNeckLace202124MCAddRate) == 0)
                            {
                                userItem.btValue[3] = (byte)(nUpgrade + 1);
                            }
                            nUpgrade = GetRandomRange(M2Share.g_Config.nNeckLace202124SCAddValueMaxLimit, M2Share.g_Config.nNeckLace202124SCAddValueRate);
                            if (M2Share.RandomNumber.Random(M2Share.g_Config.nNeckLace202124SCAddRate) == 0)
                            {
                                userItem.btValue[4] = (byte)(nUpgrade + 1);
                            }
                            nUpgrade = GetRandomRange(6, 12);
                            if (M2Share.RandomNumber.Random(20) < 15)
                            {
                                nVal = (nUpgrade + 1) * 1000;
                                userItem.DuraMax = (byte)HUtil32._MIN(65000, userItem.DuraMax + nVal);
                                userItem.Dura = (byte)HUtil32._MIN(65000, userItem.Dura + nVal);
                            }
                            break;
                        case 26:
                            nUpgrade = GetRandomRange(6, 20);
                            if (M2Share.RandomNumber.Random(20) == 0)
                            {
                                userItem.btValue[0] = (byte)(nUpgrade + 1);
                            }
                            nUpgrade = GetRandomRange(6, 20);
                            if (M2Share.RandomNumber.Random(20) == 0)
                            {
                                userItem.btValue[1] = (byte)(nUpgrade + 1);
                            }
                            nUpgrade = GetRandomRange(M2Share.g_Config.nArmRing26DCAddValueMaxLimit, M2Share.g_Config.nArmRing26DCAddValueRate);
                            if (M2Share.RandomNumber.Random(M2Share.g_Config.nArmRing26DCAddRate) == 0)
                            {
                                userItem.btValue[2] = (byte)(nUpgrade + 1);
                            }
                            nUpgrade = GetRandomRange(M2Share.g_Config.nArmRing26MCAddValueMaxLimit, M2Share.g_Config.nArmRing26MCAddValueRate);
                            if (M2Share.RandomNumber.Random(M2Share.g_Config.nArmRing26MCAddRate) == 0)
                            {
                                userItem.btValue[3] = (byte)(nUpgrade + 1);
                            }
                            nUpgrade = GetRandomRange(M2Share.g_Config.nArmRing26SCAddValueMaxLimit, M2Share.g_Config.nArmRing26SCAddValueRate);
                            if (M2Share.RandomNumber.Random(M2Share.g_Config.nArmRing26SCAddRate) == 0)
                            {
                                userItem.btValue[4] = (byte)(nUpgrade + 1);
                            }
                            nUpgrade = GetRandomRange(6, 12);
                            if (M2Share.RandomNumber.Random(20) < 15)
                            {
                                nVal = (nUpgrade + 1) * 1000;
                                userItem.DuraMax = (byte)HUtil32._MIN(65000, userItem.DuraMax + nVal);
                                userItem.Dura = (byte)HUtil32._MIN(65000, userItem.Dura + nVal);
                            }
                            break;
                        case 19:
                            nUpgrade = GetRandomRange(6, 20);
                            if (M2Share.RandomNumber.Random(40) == 0)
                            {
                                userItem.btValue[0] = (byte)(nUpgrade + 1);
                            }
                            nUpgrade = GetRandomRange(6, 20);
                            if (M2Share.RandomNumber.Random(40) == 0)
                            {
                                userItem.btValue[1] = (byte)(nUpgrade + 1);
                            }
                            nUpgrade = GetRandomRange(M2Share.g_Config.nNeckLace19DCAddValueMaxLimit, M2Share.g_Config.nNeckLace19DCAddValueRate);
                            if (M2Share.RandomNumber.Random(M2Share.g_Config.nNeckLace19DCAddRate) == 0)
                            {
                                userItem.btValue[2] = (byte)(nUpgrade + 1);
                            }
                            nUpgrade = GetRandomRange(M2Share.g_Config.nNeckLace19MCAddValueMaxLimit, M2Share.g_Config.nNeckLace19MCAddValueRate);
                            if (M2Share.RandomNumber.Random(M2Share.g_Config.nNeckLace19MCAddRate) == 0)
                            {
                                userItem.btValue[3] = (byte)(nUpgrade + 1);
                            }
                            nUpgrade = GetRandomRange(M2Share.g_Config.nNeckLace19SCAddValueMaxLimit, M2Share.g_Config.nNeckLace19SCAddValueRate);
                            if (M2Share.RandomNumber.Random(M2Share.g_Config.nNeckLace19SCAddRate) == 0)
                            {
                                userItem.btValue[4] = (byte)(nUpgrade + 1);
                            }
                            nUpgrade = GetRandomRange(6, 10);
                            if (M2Share.RandomNumber.Random(4) < 3)
                            {
                                nVal = (nUpgrade + 1) * 1000;
                                userItem.DuraMax = (byte)HUtil32._MIN(65000, userItem.DuraMax + nVal);
                                userItem.Dura = (byte)HUtil32._MIN(65000, userItem.Dura + nVal);
                            }
                            break;
                        case 22:
                            nUpgrade = GetRandomRange(M2Share.g_Config.nRing22DCAddValueMaxLimit, M2Share.g_Config.nRing22DCAddValueRate);
                            if (M2Share.RandomNumber.Random(M2Share.g_Config.nRing22DCAddRate) == 0)
                            {
                                userItem.btValue[2] = (byte)(nUpgrade + 1);
                            }
                            nUpgrade = GetRandomRange(M2Share.g_Config.nRing22MCAddValueMaxLimit, M2Share.g_Config.nRing22MCAddValueRate);
                            if (M2Share.RandomNumber.Random(M2Share.g_Config.nRing22MCAddRate) == 0)
                            {
                                userItem.btValue[3] = (byte)(nUpgrade + 1);
                            }
                            nUpgrade = GetRandomRange(M2Share.g_Config.nRing22SCAddValueMaxLimit, M2Share.g_Config.nRing22SCAddValueRate);
                            if (M2Share.RandomNumber.Random(M2Share.g_Config.nRing22SCAddRate) == 0)
                            {
                                userItem.btValue[4] = (byte)(nUpgrade + 1);
                            }
                            nUpgrade = GetRandomRange(6, 12);
                            if (M2Share.RandomNumber.Random(4) < 3)
                            {
                                nVal = (nUpgrade + 1) * 1000;
                                userItem.DuraMax = (byte)HUtil32._MIN(65000, userItem.DuraMax + nVal);
                                userItem.Dura = (byte)HUtil32._MIN(65000, userItem.Dura + nVal);
                            }
                            break;
                        case 23:
                            nUpgrade = GetRandomRange(6, 20);
                            if (M2Share.RandomNumber.Random(40) == 0)
                            {
                                userItem.btValue[0] = (byte)(nUpgrade + 1);
                            }
                            nUpgrade = GetRandomRange(6, 20);
                            if (M2Share.RandomNumber.Random(40) == 0)
                            {
                                userItem.btValue[1] = (byte)(nUpgrade + 1);
                            }
                            nUpgrade = GetRandomRange(M2Share.g_Config.nRing23DCAddValueMaxLimit, M2Share.g_Config.nRing23DCAddValueRate);
                            if (M2Share.RandomNumber.Random(M2Share.g_Config.nRing23DCAddRate) == 0)
                            {
                                userItem.btValue[2] = (byte)(nUpgrade + 1);
                            }
                            nUpgrade = GetRandomRange(M2Share.g_Config.nRing23MCAddValueMaxLimit, M2Share.g_Config.nRing23MCAddValueRate);
                            if (M2Share.RandomNumber.Random(M2Share.g_Config.nRing23MCAddRate) == 0)
                            {
                                userItem.btValue[3] = (byte)(nUpgrade + 1);
                            }
                            nUpgrade = GetRandomRange(M2Share.g_Config.nRing23SCAddValueMaxLimit, M2Share.g_Config.nRing23SCAddValueRate);
                            if (M2Share.RandomNumber.Random(M2Share.g_Config.nRing23SCAddRate) == 0)
                            {
                                userItem.btValue[4] = (byte)(nUpgrade + 1);
                            }
                            nUpgrade = GetRandomRange(6, 12);
                            if (M2Share.RandomNumber.Random(4) < 3)
                            {
                                nVal = (nUpgrade + 1) * 1000;
                                userItem.DuraMax = (byte)HUtil32._MIN(65000, userItem.DuraMax + nVal);
                                userItem.Dura = (byte)HUtil32._MIN(65000, userItem.Dura + nVal);
                            }
                            break;
                        case 15:
                            nUpgrade = GetRandomRange(6, 20);
                            if (M2Share.RandomNumber.Random(40) == 0)
                            {
                                userItem.btValue[0] = (byte)(nUpgrade + 1);
                            }
                            nUpgrade = GetRandomRange(6, 20);
                            if (M2Share.RandomNumber.Random(30) == 0)
                            {
                                userItem.btValue[1] = (byte)(nUpgrade + 1);
                            }
                            nUpgrade = GetRandomRange(M2Share.g_Config.nHelMetDCAddValueMaxLimit, M2Share.g_Config.nHelMetDCAddValueRate);
                            if (M2Share.RandomNumber.Random(M2Share.g_Config.nHelMetDCAddRate) == 0)
                            {
                                userItem.btValue[2] = (byte)(nUpgrade + 1);
                            }
                            nUpgrade = GetRandomRange(M2Share.g_Config.nHelMetMCAddValueMaxLimit, M2Share.g_Config.nHelMetMCAddValueRate);
                            if (M2Share.RandomNumber.Random(M2Share.g_Config.nHelMetMCAddRate) == 0)
                            {
                                userItem.btValue[3] = (byte)(nUpgrade + 1);
                            }
                            nUpgrade = GetRandomRange(M2Share.g_Config.nHelMetSCAddValueMaxLimit, M2Share.g_Config.nHelMetSCAddValueRate);
                            if (M2Share.RandomNumber.Random(M2Share.g_Config.nHelMetSCAddRate) == 0)
                            {
                                userItem.btValue[4] = (byte)(nUpgrade + 1);
                            }
                            nUpgrade = GetRandomRange(6, 12);
                            if (M2Share.RandomNumber.Random(4) < 3)
                            {
                                nVal = (nUpgrade + 1) * 1000;
                                userItem.DuraMax = (byte)HUtil32._MIN(65000, userItem.DuraMax + nVal);
                                userItem.Dura = (byte)HUtil32._MIN(65000, userItem.Dura + nVal);
                            }
                            break;
                    }
                    break;
            }
        }

        public void RandomUpgradeUnknownItem(TUserItem userItem)
        {
            switch (ItemType)
            {
                case GoodType.ITEM_WEAPON:
                    break;
                case GoodType.ITEM_ARMOR:
                    break;
                case GoodType.ITEM_ACCESSORY:
                    int nUpgrade;
                    int nRandPoint;
                    int nVal;
                    switch (StdMode)
                    {
                        case 15:
                            nRandPoint = GetRandomRange(M2Share.g_Config.nUnknowHelMetACAddValueMaxLimit, M2Share.g_Config.nUnknowHelMetACAddRate);
                            if (nRandPoint > 0)
                            {
                                userItem.btValue[0] = (byte)nRandPoint;
                            }
                            nUpgrade = nRandPoint;
                            nRandPoint = GetRandomRange(M2Share.g_Config.nUnknowHelMetMACAddValueMaxLimit, M2Share.g_Config.nUnknowHelMetMACAddRate);
                            if (nRandPoint > 0)
                            {
                                userItem.btValue[1] = (byte)nRandPoint;
                            }
                            nUpgrade += nRandPoint;
                            nRandPoint = GetRandomRange(M2Share.g_Config.nUnknowHelMetDCAddValueMaxLimit, M2Share.g_Config.nUnknowHelMetDCAddRate);
                            if (nRandPoint > 0)
                            {
                                userItem.btValue[2] = (byte)nRandPoint;
                            }
                            nUpgrade += nRandPoint;
                            nRandPoint = GetRandomRange(M2Share.g_Config.nUnknowHelMetMCAddValueMaxLimit, M2Share.g_Config.nUnknowHelMetMCAddRate);
                            if (nRandPoint > 0)
                            {
                                userItem.btValue[3] = (byte)nRandPoint;
                            }
                            nUpgrade += nRandPoint;
                            nRandPoint = GetRandomRange(M2Share.g_Config.nUnknowHelMetSCAddValueMaxLimit, M2Share.g_Config.nUnknowHelMetSCAddRate);
                            if (nRandPoint > 0)
                            {
                                userItem.btValue[4] = (byte)nRandPoint;
                            }
                            nUpgrade += nRandPoint;
                            nRandPoint = GetRandomRange(6, 30);
                            if (nRandPoint > 0)
                            {
                                nVal = (nRandPoint + 1) * 1000;
                                userItem.DuraMax = (byte)HUtil32._MIN(65000, userItem.DuraMax + nVal);
                                userItem.Dura = (byte)HUtil32._MIN(65000, userItem.Dura + nVal);
                            }
                            if (M2Share.RandomNumber.Random(30) == 0)
                            {
                                userItem.btValue[7] = 1;
                            }
                            userItem.btValue[8] = 1;
                            if (nUpgrade >= 3)
                            {
                                if (userItem.btValue[0] >= 5)
                                {
                                    userItem.btValue[5] = 1;
                                    userItem.btValue[6] = (byte)(userItem.btValue[0] * 3 + 25);
                                    return;
                                }
                                if (userItem.btValue[2] >= 2)
                                {
                                    userItem.btValue[5] = 1;
                                    userItem.btValue[6] = (byte)(userItem.btValue[2] * 4 + 35);
                                    return;
                                }
                                if (userItem.btValue[3] >= 2)
                                {
                                    userItem.btValue[5] = 2;
                                    userItem.btValue[6] = (byte)(userItem.btValue[3] * 2 + 18);
                                    return;
                                }
                                if (userItem.btValue[4] >= 2)
                                {
                                    userItem.btValue[5] = 3;
                                    userItem.btValue[6] = (byte)(userItem.btValue[4] * 2 + 18);
                                    return;
                                }
                                userItem.btValue[6] = (byte)(nUpgrade * 2 + 18);
                            }
                            break;
                        case 22:
                        case 23:
                            nRandPoint = GetRandomRange(M2Share.g_Config.nUnknowRingACAddValueMaxLimit, M2Share.g_Config.nUnknowRingACAddRate);
                            if (nRandPoint > 0)
                            {
                                userItem.btValue[0] = (byte)nRandPoint;
                            }
                            nUpgrade = nRandPoint;
                            nRandPoint = GetRandomRange(M2Share.g_Config.nUnknowRingMACAddValueMaxLimit, M2Share.g_Config.nUnknowRingMACAddRate);
                            if (nRandPoint > 0)
                            {
                                userItem.btValue[1] = (byte)nRandPoint;
                            }
                            nUpgrade += nRandPoint; // 以上二项为增加项，增加防，及魔防
                            nRandPoint = GetRandomRange(M2Share.g_Config.nUnknowRingDCAddValueMaxLimit, M2Share.g_Config.nUnknowRingDCAddRate);
                            if (nRandPoint > 0)
                            {
                                userItem.btValue[2] = (byte)nRandPoint;
                            }
                            nUpgrade += nRandPoint;
                            nRandPoint = GetRandomRange(M2Share.g_Config.nUnknowRingMCAddValueMaxLimit, M2Share.g_Config.nUnknowRingMCAddRate);
                            if (nRandPoint > 0)
                            {
                                userItem.btValue[3] = (byte)nRandPoint;
                            }
                            nUpgrade += nRandPoint;
                            nRandPoint = GetRandomRange(M2Share.g_Config.nUnknowRingSCAddValueMaxLimit, M2Share.g_Config.nUnknowRingSCAddRate);
                            if (nRandPoint > 0)
                            {
                                userItem.btValue[4] = (byte)nRandPoint;
                            }
                            nUpgrade += nRandPoint;
                            nRandPoint = GetRandomRange(6, 30);
                            if (nRandPoint > 0)
                            {
                                nVal = (nRandPoint + 1) * 1000;
                                userItem.DuraMax = (byte)HUtil32._MIN(65000, userItem.DuraMax + nVal);
                                userItem.Dura = (byte)HUtil32._MIN(65000, userItem.Dura + nVal);
                            }
                            if (M2Share.RandomNumber.Random(30) == 0)
                            {
                                userItem.btValue[7] = 1;
                            }
                            userItem.btValue[8] = 1;
                            if (nUpgrade >= 3)
                            {
                                if (userItem.btValue[2] >= 3)
                                {
                                    userItem.btValue[5] = 1;
                                    userItem.btValue[6] = (byte)(userItem.btValue[2] * 3 + 25);
                                    return;
                                }
                                if (userItem.btValue[3] >= 3)
                                {
                                    userItem.btValue[5] = 2;
                                    userItem.btValue[6] = (byte)(userItem.btValue[3] * 2 + 18);
                                    return;
                                }
                                if (userItem.btValue[4] >= 3)
                                {
                                    userItem.btValue[5] = 3;
                                    userItem.btValue[6] = (byte)(userItem.btValue[4] * 2 + 18);
                                    return;
                                }
                                userItem.btValue[6] = (byte)(nUpgrade * 2 + 18);
                            }
                            break;
                        case 24:
                        case 26:
                            nRandPoint = GetRandomRange(M2Share.g_Config.nUnknowNecklaceACAddValueMaxLimit, M2Share.g_Config.nUnknowNecklaceACAddRate);
                            if (nRandPoint > 0)
                            {
                                userItem.btValue[0] = (byte)nRandPoint;
                            }
                            nUpgrade = nRandPoint;
                            nRandPoint = GetRandomRange(M2Share.g_Config.nUnknowNecklaceMACAddValueMaxLimit, M2Share.g_Config.nUnknowNecklaceMACAddRate);
                            if (nRandPoint > 0)
                            {
                                userItem.btValue[1] = (byte)nRandPoint;
                            }
                            nUpgrade += nRandPoint;
                            nRandPoint = GetRandomRange(M2Share.g_Config.nUnknowNecklaceDCAddValueMaxLimit, M2Share.g_Config.nUnknowNecklaceDCAddRate);
                            if (nRandPoint > 0)
                            {
                                userItem.btValue[2] = (byte)nRandPoint;
                            }
                            nUpgrade += nRandPoint;
                            nRandPoint = GetRandomRange(M2Share.g_Config.nUnknowNecklaceMCAddValueMaxLimit, M2Share.g_Config.nUnknowNecklaceMCAddRate);
                            if (nRandPoint > 0)
                            {
                                userItem.btValue[3] = (byte)nRandPoint;
                            }
                            nUpgrade += nRandPoint;
                            nRandPoint = GetRandomRange(M2Share.g_Config.nUnknowNecklaceSCAddValueMaxLimit, M2Share.g_Config.nUnknowNecklaceSCAddRate);
                            if (nRandPoint > 0)
                            {
                                userItem.btValue[4] = (byte)nRandPoint;
                            }
                            nUpgrade += nRandPoint;
                            nRandPoint = GetRandomRange(6, 30);
                            if (nRandPoint > 0)
                            {
                                nVal = (nRandPoint + 1) * 1000;
                                userItem.DuraMax = (byte)HUtil32._MIN(65000, userItem.DuraMax + nVal);
                                userItem.Dura = (byte)HUtil32._MIN(65000, userItem.Dura + nVal);
                            }
                            if (M2Share.RandomNumber.Random(30) == 0)
                            {
                                userItem.btValue[7] = 1;
                            }
                            userItem.btValue[8] = 1;
                            if (nUpgrade >= 2)
                            {
                                if (userItem.btValue[0] >= 3)
                                {
                                    userItem.btValue[5] = 1;
                                    userItem.btValue[6] = (byte)(userItem.btValue[0] * 3 + 25);
                                    return;
                                }
                                if (userItem.btValue[2] >= 2)
                                {
                                    userItem.btValue[5] = 1;
                                    userItem.btValue[6] = (byte)(userItem.btValue[2] * 3 + 30);
                                    return;
                                }
                                if (userItem.btValue[3] >= 2)
                                {
                                    userItem.btValue[5] = 2;
                                    userItem.btValue[6] = (byte)(userItem.btValue[3] * 2 + 20);
                                    return;
                                }
                                if (userItem.btValue[4] >= 2)
                                {
                                    userItem.btValue[5] = 3;
                                    userItem.btValue[6] = (byte)(userItem.btValue[4] * 2 + 20);
                                    return;
                                }
                                userItem.btValue[6] = (byte)(nUpgrade * 2 + 18);
                            }
                            break;
                    }
                    break;
            }
        }

        public void ApplyItemParameters(ref TAddAbility addAbility)
        {
            switch (ItemType)
            {
                case GoodType.ITEM_WEAPON:
                    addAbility.wHitPoint += Ac2;
                    if (Mac2 > 10)
                    {
                        addAbility.nHitSpeed += (ushort)(Mac2 - 10);
                    }
                    else
                    {
                        addAbility.nHitSpeed -= Mac2;
                    }
                    addAbility.btLuck += (byte)Ac;
                    addAbility.btUnLuck += (byte)Mac;
                    break;
                case GoodType.ITEM_ARMOR:
                    addAbility.wAC = HUtil32.MakeLong(HUtil32.LoWord(addAbility.wAC) + Ac, HUtil32.HiWord(addAbility.wAC) + Ac2);
                    addAbility.wMAC = HUtil32.MakeLong(HUtil32.LoWord(addAbility.wMAC) + Mac, HUtil32.HiWord(addAbility.wMAC) + Mac2);
                    addAbility.btLuck += HUtil32.LoByte(Source);
                    addAbility.btUnLuck += HUtil32.HiByte(Source);
                    break;
                case GoodType.ITEM_ACCESSORY:
                    switch (StdMode)
                    {
                        case 19:
                            addAbility.wAntiMagic += Ac2;
                            addAbility.btUnLuck += (byte)Mac;
                            addAbility.btLuck += (byte)Mac2;
                            break;
                        case 53: // 新加物品属性
                            if (M2Share.g_Config.boAddUserItemNewValue)
                            {
                                addAbility.wAntiMagic += Ac2;
                                addAbility.btUnLuck += (byte)Mac;
                                addAbility.btLuck += (byte)Mac2;
                            }
                            else
                            {
                                addAbility.wAC = HUtil32.MakeLong(HUtil32.LoWord(addAbility.wAC) + Ac, HUtil32.HiWord(addAbility.wAC) + Ac2);
                                addAbility.wMAC = HUtil32.MakeLong(HUtil32.LoWord(addAbility.wMAC) + Mac, HUtil32.HiWord(addAbility.wMAC) + Mac2);
                            }
                            break;
                        case 63:
                            addAbility.wHP += Ac;
                            addAbility.wMP += Ac2;
                            addAbility.btUnLuck += (byte)Mac;
                            addAbility.btLuck += (byte)Mac2;
                            break;
                        case 20:
                        case 24:
                            addAbility.wHitPoint += Ac2;
                            addAbility.wSpeedPoint += Mac2;
                            break;
                        case 52:// 原本与 20,24 一个属性，现在分开单独进行设置
                            if (M2Share.g_Config.boAddUserItemNewValue)
                            {
                                addAbility.wHitPoint += Ac2;
                                addAbility.wSpeedPoint += Mac2;
                            }
                            else
                            {
                                addAbility.wAC = HUtil32.MakeLong(HUtil32.LoWord(addAbility.wAC) + Ac, HUtil32.HiWord(addAbility.wAC) + Ac2);
                                addAbility.wMAC = HUtil32.MakeLong(HUtil32.LoWord(addAbility.wMAC) + Mac, HUtil32.HiWord(addAbility.wMAC) + Mac2);
                            }
                            break;
                        case 62:
                            addAbility.HandWeight += Ac2;
                            addAbility.Weight += Mac;
                            addAbility.WearWeight += Mac2;
                            break;
                        case 21:
                            addAbility.wHealthRecover += Ac2;
                            addAbility.wSpellRecover += Mac2;
                            addAbility.nHitSpeed += Ac;
                            addAbility.nHitSpeed -= Mac;
                            break;
                        case 54:
                            if (M2Share.g_Config.boAddUserItemNewValue)
                            {
                                addAbility.wHealthRecover += Ac2;
                                addAbility.wSpellRecover += Mac2;
                                addAbility.nHitSpeed += Ac;
                                addAbility.nHitSpeed -= Mac;
                            }
                            else
                            {
                                addAbility.wAC = HUtil32.MakeLong(HUtil32.LoWord(addAbility.wAC) + Ac, HUtil32.HiWord(addAbility.wAC) + Ac2);
                                addAbility.wMAC = HUtil32.MakeLong(HUtil32.LoWord(addAbility.wMAC) + Mac, HUtil32.HiWord(addAbility.wMAC) + Mac2);
                            }
                            break;
                        case 64:
                            addAbility.wHealthRecover += Ac2;
                            addAbility.wSpellRecover += Mac2;
                            addAbility.nHitSpeed += Ac;
                            addAbility.nHitSpeed -= Mac;
                            break;
                        case 23:
                            addAbility.wAntiPoison += Ac2;
                            addAbility.wPoisonRecover += Mac2;
                            addAbility.nHitSpeed += Ac;
                            addAbility.nHitSpeed -= Mac;
                            break;
                    }
                    break;
            }
            addAbility.wDC = HUtil32.MakeLong(HUtil32.LoWord(addAbility.wDC) + Dc, HUtil32.HiWord(addAbility.wDC) + Dc2);
            addAbility.wMC = HUtil32.MakeLong(HUtil32.LoWord(addAbility.wMC) + Mc, HUtil32.HiWord(addAbility.wMC) + Mc2);
            addAbility.wSC = HUtil32.MakeLong(HUtil32.LoWord(addAbility.wSC) + Sc, HUtil32.HiWord(addAbility.wSC) + Sc2);
            ApplyExtendedStats(ref addAbility);
        }

        private void ApplyExtendedStats(ref TAddAbility addAbility)
        {
            if (_extendedStats.Count == 0)
            {
                return;
            }

            foreach (var stat in _extendedStats)
            {
                switch (stat.Key)
                {
                    case 10:
                        addAbility.wHitPoint = AddUShort(addAbility.wHitPoint, stat.Value);
                        break;
                    case 11:
                        addAbility.wSpeedPoint = AddUShort(addAbility.wSpeedPoint, stat.Value);
                        break;
                    case 12:
                        addAbility.wHP = AddUShort(addAbility.wHP, stat.Value);
                        break;
                    case 13:
                        addAbility.wMP = AddUShort(addAbility.wMP, stat.Value);
                        break;
                    case 14:
                        addAbility.nHitSpeed = AddUShort(addAbility.nHitSpeed, stat.Value);
                        break;
                    case 15:
                        addAbility.btLuck = AddByte(addAbility.btLuck, stat.Value);
                        break;
                    case 16:
                        addAbility.Weight = AddUShort(addAbility.Weight, stat.Value);
                        break;
                    case 17:
                        addAbility.HandWeight = AddUShort(addAbility.HandWeight, stat.Value);
                        break;
                    case 18:
                        addAbility.WearWeight = AddUShort(addAbility.WearWeight, stat.Value);
                        break;
                    case 19:
                        addAbility.wReflect = AddUShort(addAbility.wReflect, stat.Value);
                        break;
                    case 20:
                        addAbility.btWeaponStrong = AddByte(addAbility.btWeaponStrong, stat.Value);
                        break;
                    case 21:
                        addAbility.btUndead = AddByte(addAbility.btUndead, stat.Value);
                        break;
                    case 22:
                        addAbility.wFreezingRate = AddUShort(addAbility.wFreezingRate, stat.Value);
                        break;
                    case 23:
                        addAbility.wPoisonAttackRate = AddUShort(addAbility.wPoisonAttackRate, stat.Value);
                        break;
                    case 30:
                        addAbility.wAntiMagic = AddUShort(addAbility.wAntiMagic, stat.Value);
                        break;
                    case 31:
                        addAbility.wAntiPoison = AddUShort(addAbility.wAntiPoison, stat.Value);
                        break;
                    case 32:
                        addAbility.wHealthRecover = AddUShort(addAbility.wHealthRecover, stat.Value);
                        break;
                    case 33:
                        addAbility.wSpellRecover = AddUShort(addAbility.wSpellRecover, stat.Value);
                        break;
                    case 34:
                        addAbility.wPoisonRecover = AddUShort(addAbility.wPoisonRecover, stat.Value);
                        break;
                    case 35:
                        addAbility.wCriticalRate = AddUShort(addAbility.wCriticalRate, stat.Value);
                        break;
                    case 36:
                        addAbility.wCriticalDamage = AddUShort(addAbility.wCriticalDamage, stat.Value);
                        break;
                    case 40:
                        addAbility.wMaxACRatePercent = AddUShort(addAbility.wMaxACRatePercent, stat.Value);
                        break;
                    case 41:
                        addAbility.wMaxMACRatePercent = AddUShort(addAbility.wMaxMACRatePercent, stat.Value);
                        break;
                    case 42:
                        addAbility.wMaxDCRatePercent = AddUShort(addAbility.wMaxDCRatePercent, stat.Value);
                        break;
                    case 43:
                        addAbility.wMaxMCRatePercent = AddUShort(addAbility.wMaxMCRatePercent, stat.Value);
                        break;
                    case 44:
                        addAbility.wMaxSCRatePercent = AddUShort(addAbility.wMaxSCRatePercent, stat.Value);
                        break;
                    case 45:
                        addAbility.wAttackSpeedRatePercent = AddUShort(addAbility.wAttackSpeedRatePercent, stat.Value);
                        break;
                    case 46:
                        addAbility.wHPRatePercent = AddUShort(addAbility.wHPRatePercent, stat.Value);
                        break;
                    case 47:
                        addAbility.wMPRatePercent = AddUShort(addAbility.wMPRatePercent, stat.Value);
                        break;
                    case 48:
                        addAbility.wHPDrainRatePercent = AddUShort(addAbility.wHPDrainRatePercent, stat.Value);
                        break;
                    case 100:
                        addAbility.wExpRatePercent = AddUShort(addAbility.wExpRatePercent, stat.Value);
                        break;
                    case 101:
                        addAbility.wItemDropRatePercent = AddUShort(addAbility.wItemDropRatePercent, stat.Value);
                        break;
                    case 102:
                        addAbility.wGoldDropRatePercent = AddUShort(addAbility.wGoldDropRatePercent, stat.Value);
                        break;
                    case 107:
                        addAbility.wSkillGainRatePercent = AddUShort(addAbility.wSkillGainRatePercent, stat.Value);
                        break;
                    case 108:
                        addAbility.wAttackBonus = AddUShort(addAbility.wAttackBonus, stat.Value);
                        break;
                }
            }
        }

        private static ushort AddUShort(ushort current, int delta)
        {
            var value = current + delta;
            if (value <= 0)
            {
                return 0;
            }

            return value >= ushort.MaxValue ? ushort.MaxValue : (ushort)value;
        }

        private static byte AddByte(byte current, int delta)
        {
            var value = current + delta;
            if (value <= 0)
            {
                return 0;
            }

            return value >= byte.MaxValue ? byte.MaxValue : (byte)value;
        }

        private static int GetItemValue(TUserItem userItem, int index)
        {
            return userItem?.btValue != null && index >= 0 && index < userItem.btValue.Length
                ? userItem.btValue[index]
                : 0;
        }

        private static int AddHighWord(int current, int delta)
        {
            if (delta == 0)
            {
                return current;
            }

            var high = AddUShort((ushort)HUtil32.HiWord(current), delta);
            return HUtil32.MakeLong(HUtil32.LoWord(current), high);
        }
    }

    public enum GoodType : byte
    {
        /// <summary>
        /// 武器
        /// </summary>
        ITEM_WEAPON = 0,
        /// <summary>
        /// 装备
        /// </summary>
        ITEM_ARMOR = 1,
        /// <summary>
        /// 辅助物品
        /// </summary>
        ITEM_ACCESSORY = 2,
        /// <summary>
        /// 其它物品
        /// </summary>
        ITEM_ETC = 3,
        /// <summary>
        /// 药水
        /// </summary>
        ITEM_LEECHDOM = 4,
        /// <summary>
        /// 金币
        /// </summary>
        ITEM_GOLD = 10
    }
}
