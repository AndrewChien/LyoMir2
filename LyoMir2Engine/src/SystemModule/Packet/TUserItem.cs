using ProtoBuf;
using System.ComponentModel;
using System.IO;

namespace SystemModule
{
    [ProtoContract]
    public class TUserItem : Packets
    {
        public const int ItemAddByteCount = 20;
        public const int ItemAddIntCount = 10;
        public const int ItemAddTextCount = 2;
        public const int ScriptNewItemValueCount = 26;
        public const int CustomItemValueCount = 10;
        public const int CustomItemAbilityFieldCount = 5;
        public const int CustomItemAbilityBindAttributeFieldIndex = 1;
        public const int CustomItemAbilityPercentFlagFieldIndex = 3;
        public const int CustomItemAbilityStorageCount = CustomItemValueCount * CustomItemAbilityFieldCount;
        public const int CustomItemProgressBarCount = 3;
        public const int CustomItemProgressBarStorageCount = CustomItemValueCount * CustomItemProgressBarCount;

        /// <summary>
        /// 唯一ID
        /// </summary>
        [ProtoMember(1)]
        public int MakeIndex;
        /// <summary>
        /// 物品ID
        /// </summary>
        [ProtoMember(2)]
        public ushort wIndex;
        /// <summary>
        /// 当前持久值
        /// </summary>
        [ProtoMember(3)]
        public ushort Dura;
        /// <summary>
        /// 最大持久值
        /// </summary>
        [ProtoMember(4)]
        public ushort DuraMax;
        [ProtoMember(5, OverwriteList = true)]
        public byte[] btValue;
        [ProtoMember(6)]
        public byte ColorR;
        [ProtoMember(7)]
        public byte ColorG;
        [ProtoMember(8)]
        public byte ColorB;
        [ProtoMember(9)]
        public byte WeaponAtomType;
        [ProtoMember(10)]
        public byte WeaponAtomPower;
        [ProtoMember(11)]
        public byte WeaponMagicType;
        [ProtoMember(12)]
        public int InsuranceCount;
        [ProtoMember(13, OverwriteList = true)]
        public byte[] ItemAddBytes;
        [ProtoMember(14, OverwriteList = true)]
        public int[] ItemAddInts;
        [ProtoMember(15, OverwriteList = true)]
        public string[] ItemAddTexts;
        /// <summary>
        /// UTC到期时间Ticks，0表示非限时物品
        /// </summary>
        [ProtoMember(16)]
        public long ExpireTimeUtcTicks;
        /// <summary>
        /// 脚本覆盖的物品内观/Items.WIL 图片索引，-1 表示使用标准物品表。
        /// </summary>
        [ProtoMember(17)]
        [DefaultValue(-1)]
        public int ScriptLooks = -1;
        /// <summary>
        /// 脚本覆盖的装备外观 Shape，-1 表示使用标准物品表。
        /// </summary>
        [ProtoMember(18)]
        [DefaultValue(-1)]
        public int ScriptShape = -1;
        /// <summary>
        /// 脚本覆盖的装备发光特效编号，-1 表示不覆盖。
        /// </summary>
        [ProtoMember(19)]
        [DefaultValue(-1)]
        public int ScriptEffect = -1;
        [ProtoMember(20)]
        [DefaultValue(-1)]
        public int ScriptItemSourceType = -1;
        [ProtoMember(21)]
        public string ScriptItemSourceMapNo = string.Empty;
        [ProtoMember(22)]
        public string ScriptItemSourceMonsterName = string.Empty;
        [ProtoMember(23)]
        public string ScriptItemSourceKillerName = string.Empty;
        [ProtoMember(24)]
        public string ScriptItemSourceDate = string.Empty;
        [ProtoMember(25)]
        public string ScriptItemSourceTime = string.Empty;
        [ProtoMember(26, OverwriteList = true)]
        public int[] ScriptNewItemValues;
        [ProtoMember(27, OverwriteList = true)]
        public int[] ScriptNewItemValueTimes;
        [ProtoMember(28, OverwriteList = true)]
        public byte[] CustomItemAbilities;
        [ProtoMember(29, OverwriteList = true)]
        public byte[] CustomItemProgressBarTypes;
        [ProtoMember(30, OverwriteList = true)]
        public int[] CustomItemProgressBarValues;
        [ProtoMember(31)]
        public string CustomItemText = string.Empty;
        [ProtoMember(32)]
        public byte CustomItemTextColor;

        public TUserItem()
        {
            btValue = new byte[14];
            ItemAddBytes = new byte[ItemAddByteCount];
            ItemAddInts = new int[ItemAddIntCount];
            ItemAddTexts = CreateEmptyItemAddTexts();
            ScriptNewItemValues = new int[ScriptNewItemValueCount];
            ScriptNewItemValueTimes = new int[ScriptNewItemValueCount];
            CustomItemAbilities = new byte[CustomItemAbilityStorageCount];
            CustomItemProgressBarTypes = new byte[CustomItemProgressBarStorageCount];
            CustomItemProgressBarValues = new int[CustomItemProgressBarStorageCount];
        }

        public TUserItem(TUserItem userItem)
        {
            btValue = new byte[14];
            ItemAddBytes = new byte[ItemAddByteCount];
            ItemAddInts = new int[ItemAddIntCount];
            ItemAddTexts = CreateEmptyItemAddTexts();
            ScriptNewItemValues = new int[ScriptNewItemValueCount];
            ScriptNewItemValueTimes = new int[ScriptNewItemValueCount];
            CustomItemAbilities = new byte[CustomItemAbilityStorageCount];
            CustomItemProgressBarTypes = new byte[CustomItemProgressBarStorageCount];
            CustomItemProgressBarValues = new int[CustomItemProgressBarStorageCount];
            if (userItem == null)
            {
                return;
            }

            this.MakeIndex = userItem.MakeIndex;
            this.wIndex = userItem.wIndex;
            this.Dura = userItem.Dura;
            this.DuraMax = userItem.DuraMax;
            this.btValue = userItem.btValue == null ? new byte[14] : (byte[])userItem.btValue.Clone();
            this.ColorR = userItem.ColorR;
            this.ColorG = userItem.ColorG;
            this.ColorB = userItem.ColorB;
            this.WeaponAtomType = userItem.WeaponAtomType;
            this.WeaponAtomPower = userItem.WeaponAtomPower;
            this.WeaponMagicType = userItem.WeaponMagicType;
            this.InsuranceCount = userItem.InsuranceCount;
            this.ItemAddBytes = CloneItemAddBytes(userItem.ItemAddBytes);
            this.ItemAddInts = CloneItemAddInts(userItem.ItemAddInts);
            this.ItemAddTexts = CloneItemAddTexts(userItem.ItemAddTexts);
            this.ExpireTimeUtcTicks = userItem.ExpireTimeUtcTicks;
            this.ScriptLooks = userItem.ScriptLooks;
            this.ScriptShape = userItem.ScriptShape;
            this.ScriptEffect = userItem.ScriptEffect;
            this.ScriptItemSourceType = userItem.ScriptItemSourceType;
            this.ScriptItemSourceMapNo = userItem.ScriptItemSourceMapNo ?? string.Empty;
            this.ScriptItemSourceMonsterName = userItem.ScriptItemSourceMonsterName ?? string.Empty;
            this.ScriptItemSourceKillerName = userItem.ScriptItemSourceKillerName ?? string.Empty;
            this.ScriptItemSourceDate = userItem.ScriptItemSourceDate ?? string.Empty;
            this.ScriptItemSourceTime = userItem.ScriptItemSourceTime ?? string.Empty;
            this.ScriptNewItemValues = CloneScriptNewItemValues(userItem.ScriptNewItemValues);
            this.ScriptNewItemValueTimes = CloneScriptNewItemValues(userItem.ScriptNewItemValueTimes);
            this.CustomItemAbilities = CloneCustomItemAbilities(userItem.CustomItemAbilities);
            this.CustomItemProgressBarTypes = CloneCustomItemProgressBarTypes(userItem.CustomItemProgressBarTypes);
            this.CustomItemProgressBarValues = CloneCustomItemProgressBarValues(userItem.CustomItemProgressBarValues);
            this.CustomItemText = userItem.CustomItemText ?? string.Empty;
            this.CustomItemTextColor = userItem.CustomItemTextColor;
        }

        public bool ShouldSerializebtValue() => ContainsNonZero(btValue);

        public bool ShouldSerializeItemAddBytes() => ContainsNonZero(ItemAddBytes);

        public bool ShouldSerializeItemAddInts() => ContainsNonZero(ItemAddInts);

        public bool ShouldSerializeItemAddTexts() => ContainsNonEmpty(ItemAddTexts);

        public bool ShouldSerializeScriptNewItemValues() => ContainsNonZero(ScriptNewItemValues);

        public bool ShouldSerializeScriptNewItemValueTimes() => ContainsNonZero(ScriptNewItemValueTimes);

        public bool ShouldSerializeCustomItemAbilities() => ContainsNonZero(CustomItemAbilities);

        public bool ShouldSerializeCustomItemProgressBarTypes() => ContainsNonZero(CustomItemProgressBarTypes);

        public bool ShouldSerializeCustomItemProgressBarValues() => ContainsNonZero(CustomItemProgressBarValues);

        private static bool ContainsNonZero(byte[] values)
        {
            if (values == null)
            {
                return false;
            }

            for (var i = 0; i < values.Length; i++)
            {
                if (values[i] != 0)
                {
                    return true;
                }
            }

            return false;
        }

        private static bool ContainsNonZero(int[] values)
        {
            if (values == null)
            {
                return false;
            }

            for (var i = 0; i < values.Length; i++)
            {
                if (values[i] != 0)
                {
                    return true;
                }
            }

            return false;
        }

        private static bool ContainsNonEmpty(string[] values)
        {
            if (values == null)
            {
                return false;
            }

            for (var i = 0; i < values.Length; i++)
            {
                if (!string.IsNullOrEmpty(values[i]))
                {
                    return true;
                }
            }

            return false;
        }

        private static byte[] CloneItemAddBytes(byte[] source)
        {
            var result = new byte[ItemAddByteCount];
            if (source != null)
            {
                System.Array.Copy(source, result, System.Math.Min(source.Length, result.Length));
            }

            return result;
        }

        private static int[] CloneItemAddInts(int[] source)
        {
            var result = new int[ItemAddIntCount];
            if (source != null)
            {
                System.Array.Copy(source, result, System.Math.Min(source.Length, result.Length));
            }

            return result;
        }

        private static string[] CreateEmptyItemAddTexts()
        {
            var result = new string[ItemAddTextCount];
            for (var i = 0; i < result.Length; i++)
            {
                result[i] = string.Empty;
            }

            return result;
        }

        private static string[] CloneItemAddTexts(string[] source)
        {
            var result = CreateEmptyItemAddTexts();
            if (source != null)
            {
                var count = System.Math.Min(source.Length, result.Length);
                for (var i = 0; i < count; i++)
                {
                    result[i] = source[i] ?? string.Empty;
                }
            }

            return result;
        }

        private static int[] CloneScriptNewItemValues(int[] source)
        {
            var result = new int[ScriptNewItemValueCount];
            if (source != null)
            {
                System.Array.Copy(source, result, System.Math.Min(source.Length, result.Length));
            }

            return result;
        }

        private static byte[] CloneCustomItemAbilities(byte[] source)
        {
            var result = new byte[CustomItemAbilityStorageCount];
            if (source != null)
            {
                System.Array.Copy(source, result, System.Math.Min(source.Length, result.Length));
            }

            return result;
        }

        private static byte[] CloneCustomItemProgressBarTypes(byte[] source)
        {
            var result = new byte[CustomItemProgressBarStorageCount];
            if (source != null)
            {
                System.Array.Copy(source, result, System.Math.Min(source.Length, result.Length));
            }

            return result;
        }

        private static int[] CloneCustomItemProgressBarValues(int[] source)
        {
            var result = new int[CustomItemProgressBarStorageCount];
            if (source != null)
            {
                System.Array.Copy(source, result, System.Math.Min(source.Length, result.Length));
            }

            return result;
        }

        protected override void ReadPacket(BinaryReader reader)
        {
            this.MakeIndex = reader.ReadInt32();
            this.wIndex = reader.ReadUInt16();
            this.Dura = reader.ReadUInt16();
            this.DuraMax = reader.ReadUInt16();
            this.btValue = reader.ReadBytes(14);
        }

        protected override void WritePacket(BinaryWriter writer)
        {
            writer.Write(MakeIndex);
            writer.Write(wIndex);
            writer.Write(Dura);
            writer.Write(DuraMax);
            writer.Write(btValue);
        }
    }
}
