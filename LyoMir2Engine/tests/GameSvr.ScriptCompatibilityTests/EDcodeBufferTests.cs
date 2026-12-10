using System.Text;
using SystemModule;

namespace GameSvr.ScriptCompatibilityTests;

public sealed class EDcodeBufferTests
{
    static EDcodeBufferTests()
    {
        Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
    }

    public static TheoryData<int> BufferLengths => new()
    {
        0, 1, 2, 3, 4, 5, 11, 12, 13, 31, 128, 9999, 10000, 16384, 49151
    };

    [Theory]
    [MemberData(nameof(BufferLengths))]
    public void EncodeAndDecodeRemainBinaryCompatible(int length)
    {
        byte[] source = CreateBytes(length);
        byte[] expected = LegacyEncode(source, length);

        byte[] actual = EDcode.EncodeBuffer(source);
        Assert.Equal(expected, actual);
        Assert.Equal(expected.Length, Misc.GetEncodeLength(length));

        byte[] spanEncoded = new byte[expected.Length];
        int encodedLength = Misc.EncodeBuf(source.AsSpan(), spanEncoded.AsSpan());
        Assert.Equal(expected.Length, encodedLength);
        Assert.Equal(expected, spanEncoded);

        int decodedLength = -1;
        byte[] decoded = Misc.DecodeBuf(actual, actual.Length, ref decodedLength);
        Assert.Equal(source.Length, decodedLength);
        Assert.Equal(source, decoded);

        byte[] spanDecoded = new byte[source.Length];
        int spanDecodedLength = Misc.DecodeBuf(actual.AsSpan(), spanDecoded.AsSpan());
        Assert.Equal(source.Length, spanDecodedLength);
        Assert.Equal(source, spanDecoded);
    }

    [Theory]
    [InlineData("")]
    [InlineData("Mir2 protocol text")]
    [InlineData("????????")]
    public void StringEncodingRoundTripsWithGb2312(string value)
    {
        byte[] source = Encoding.GetEncoding("gb2312").GetBytes(value);
        string expected = Encoding.GetEncoding("gb2312").GetString(LegacyEncode(source, source.Length));

        string encoded = EDcode.EncodeString(value);

        Assert.Equal(expected, encoded);
        Assert.Equal(value, EDcode.DeCodeString(encoded));
        Assert.Equal(source, EDcode.DecodeBuffer(encoded));
    }

    [Fact]
    public void PrefixAndBoundaryBehaviorRemainCompatible()
    {
        byte[] source = CreateBytes(32);
        byte[] expectedPrefix = LegacyEncode(source, 13);
        string expected = Encoding.GetEncoding("gb2312").GetString(expectedPrefix);

        Assert.Equal(expected, EDcode.EncodeBuffer(source, 13));
        byte[] maximumBinaryPayload = CreateBytes(49151);
        Assert.Equal(maximumBinaryPayload, EDcode.DecodeBuff(EDcode.EncodeBuffer(maximumBinaryPayload)));
        Assert.Equal(ushort.MaxValue, EDcode.EncodeBuffer(maximumBinaryPayload).Length);
        Assert.Empty(EDcode.EncodeBuffer(new byte[49152]));
        Assert.Equal(string.Empty, EDcode.EncodeBuffer(source, 10000));
    }

    [Fact]
    public void DefaultItemExtensionArraysAreOmittedAndRestoredByTheConstructor()
    {
        byte[] payload = ProtoBufDecoder.Serialize(new TUserItem());

        Assert.NotNull(payload);
        Assert.True(payload.Length < 32, $"默认空物品不应产生大体积正文，实际 {payload.Length} 字节。");
        TUserItem restored = ProtoBufDecoder.DeSerialize<TUserItem>(payload);
        Assert.NotNull(restored);
        Assert.Equal(14, restored.btValue.Length);
        Assert.Equal(TUserItem.ItemAddByteCount, restored.ItemAddBytes.Length);
        Assert.Equal(TUserItem.ItemAddIntCount, restored.ItemAddInts.Length);
        Assert.Equal(TUserItem.ItemAddTextCount, restored.ItemAddTexts.Length);
        Assert.Equal(TUserItem.ScriptNewItemValueCount, restored.ScriptNewItemValues.Length);
        Assert.Equal(TUserItem.CustomItemAbilityStorageCount, restored.CustomItemAbilities.Length);
        Assert.Equal(TUserItem.CustomItemProgressBarStorageCount, restored.CustomItemProgressBarValues.Length);
    }

    [Fact]
    public void NonDefaultItemExtensionArraysRoundTripWithoutLoss()
    {
        var item = new TUserItem();
        item.btValue[^1] = 1;
        item.ItemAddBytes[^1] = 2;
        item.ItemAddInts[^1] = 3;
        item.ItemAddTexts[^1] = "扩展";
        item.ScriptNewItemValues[^1] = 4;
        item.ScriptNewItemValueTimes[^1] = 5;
        item.CustomItemAbilities[^1] = 6;
        item.CustomItemProgressBarTypes[^1] = 7;
        item.CustomItemProgressBarValues[^1] = 8;

        byte[] payload = ProtoBufDecoder.Serialize(item);
        TUserItem restored = ProtoBufDecoder.DeSerialize<TUserItem>(payload);

        Assert.Equal(item.btValue, restored.btValue);
        Assert.Equal(item.ItemAddBytes, restored.ItemAddBytes);
        Assert.Equal(item.ItemAddInts, restored.ItemAddInts);
        Assert.Equal(item.ItemAddTexts, restored.ItemAddTexts);
        Assert.Equal(item.ScriptNewItemValues, restored.ScriptNewItemValues);
        Assert.Equal(item.ScriptNewItemValueTimes, restored.ScriptNewItemValueTimes);
        Assert.Equal(item.CustomItemAbilities, restored.CustomItemAbilities);
        Assert.Equal(item.CustomItemProgressBarTypes, restored.CustomItemProgressBarTypes);
        Assert.Equal(item.CustomItemProgressBarValues, restored.CustomItemProgressBarValues);
    }

    [Fact]
    public void InitializedCharacterSaveFitsTheInternalDatabaseFrame()
    {
        var human = new THumDataInfo();
        human.Data.Initialization();
        FillEmptySlots(human.Data.HumItems);
        FillEmptySlots(human.Data.BagItems);
        FillEmptySlots(human.Data.StorageItems);
        FillEmptySlots(human.Data.Magic);
        var packet = new SaveHumDataPacket
        {
            sAccount = "codex_account",
            sCharName = "codex_character",
            HumDataInfo = human
        };

        byte[] payload = ProtoBufDecoder.Serialize(packet);
        byte[] encoded = EDcode.EncodeBuffer(payload);
        SaveHumDataPacket restored = ProtoBufDecoder.DeSerialize<SaveHumDataPacket>(EDcode.DecodeBuff(encoded));

        Assert.InRange(payload.Length, 1, 49151);
        Assert.InRange(encoded.Length, 1, ushort.MaxValue);
        Assert.Equal(packet.sAccount, restored.sAccount);
        Assert.Equal(packet.sCharName, restored.sCharName);
        Assert.Equal(human.Data.HumItems.Length, restored.HumDataInfo.Data.HumItems.Length);
        Assert.Equal(human.Data.BagItems.Length, restored.HumDataInfo.Data.BagItems.Length);
        Assert.Equal(human.Data.StorageItems.Length, restored.HumDataInfo.Data.StorageItems.Length);
    }

    [Fact]
    public void EncodeMessageOnlyEncodesTwelveByteHeader()
    {
        byte[] source = CreateBytes(24);
        byte[] expected = LegacyEncode(source, 12);
        byte[] destination = new byte[expected.Length];

        int written = EDcode.EncodeMessage(source, ref destination);

        Assert.Equal(expected.Length, written);
        Assert.Equal(expected, destination);
    }

    [Fact]
    public void ProtocolTextAbovePooledCapacityIsRejectedBeforeEncoding()
    {
        string oversized = new('A', 64 * 1024 + 1);

        Assert.Throws<ArgumentOutOfRangeException>(() => EDcode.EncodeString(oversized));
        Assert.Throws<ArgumentOutOfRangeException>(() => EDcode.DeCodeString(oversized));
        Assert.Throws<ArgumentOutOfRangeException>(() => EDcode.DecodeBuffer(oversized));
    }

    private static byte[] CreateBytes(int length)
    {
        var random = new Random(0x4D495232 + length);
        var result = new byte[length];
        random.NextBytes(result);
        return result;
    }

    private static void FillEmptySlots<T>(T[] values) where T : class, new()
    {
        for (var i = 0; i < values.Length; i++)
        {
            values[i] ??= new T();
        }
    }

    private static byte[] LegacyEncode(byte[] source, int length)
    {
        const byte seed = 0xAC;
        const byte baseValue = 0x3C;
        byte[] destination = new byte[length * 2];
        int no = 2;
        byte remainder = 0;
        int destinationPosition = 0;

        for (int i = 0; i < length; i++)
        {
            byte value = (byte)(source[i] ^ seed);
            if (no == 6)
            {
                destination[destinationPosition++] = (byte)((value & 0x3F) + baseValue);
                remainder = (byte)(remainder | ((value >> 2) & 0x30));
                destination[destinationPosition++] = (byte)(remainder + baseValue);
                remainder = 0;
            }
            else
            {
                byte temp = (byte)(value >> 2);
                destination[destinationPosition++] = (byte)(((temp & 0x3C) | (value & 0x3)) + baseValue);
                remainder = (byte)((remainder << 2) | (temp & 0x3));
            }
            no = no % 6 + 2;
        }

        if (no != 2)
        {
            destination[destinationPosition++] = (byte)(remainder + baseValue);
        }

        return destination[..destinationPosition];
    }
}
