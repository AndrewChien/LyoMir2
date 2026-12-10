using System.Text.Json;

namespace Performance.LoadTests.Scenarios;

internal sealed class LoginPersistenceScenario : LoadScenarioBase
{
    public override string Id => "S4";

    public override string Name => "登录与存档往返";

    public override int DefaultActors => 1_000;

    public override int DefaultTicks => 50;

    protected override (long Operations, ulong StateHash) Execute(ScenarioRunOptions options, ScenarioMetricsCollector metrics)
    {
        AccountState[] accounts = new AccountState[options.Actors];
        for (int i = 0; i < accounts.Length; i++)
        {
            accounts[i] = new AccountState(
                100_000 + i,
                $"LoadPlayer{i:D6}",
                20 + (i % 45),
                50_000L + (i * 127L),
                [1000 + (i % 100), 2000 + (i % 50), 3000 + (i % 25)]);
        }

        byte[] payloadBuffer = new byte[256];

        long operations = 0;
        ulong hash = StateHasher.Start;
        for (int tick = 0; tick < options.Ticks; tick++)
        {
            long tickStarted = ScenarioMetricsCollector.GetTimestamp();
            long databaseStarted = ScenarioMetricsCollector.GetTimestamp();
            metrics.ObserveQueueDepth(accounts.Length);
            for (int i = 0; i < accounts.Length; i++)
            {
                AccountState state = accounts[i];
                state.Experience += tick + 1;
                int payloadLength = WritePayload(payloadBuffer, state);
                long restoredExperience = ValidateAndReadPayload(
                    payloadBuffer.AsSpan(0, payloadLength), state);
                state.Experience = restoredExperience;
                hash = StateHasher.Add(hash, payloadLength);
                hash = StateHasher.Add(hash, restoredExperience);
                operations += 2;
            }
            metrics.RecordDatabaseLatency(databaseStarted);
            metrics.RecordTick(tickStarted);
        }

        return (operations, hash);
    }

    private static int WritePayload(Span<byte> destination, AccountState state)
    {
        int offset = 0;
        WriteLiteral(destination, ref offset, "{\"Id\":"u8);
        WriteInt32(destination, ref offset, state.Id);
        WriteLiteral(destination, ref offset, ",\"Name\":\""u8);
        foreach (char character in state.Name)
        {
            if (character > 0x7f)
            {
                throw new InvalidDataException("固定负载账号名必须为 ASCII。");
            }
            destination[offset++] = (byte)character;
        }

        WriteLiteral(destination, ref offset, "\",\"Level\":"u8);
        WriteInt32(destination, ref offset, state.Level);
        WriteLiteral(destination, ref offset, ",\"Experience\":"u8);
        WriteInt64(destination, ref offset, state.Experience);
        WriteLiteral(destination, ref offset, ",\"Inventory\":["u8);
        for (int i = 0; i < state.Inventory.Length; i++)
        {
            if (i != 0)
            {
                destination[offset++] = (byte)',';
            }
            WriteInt32(destination, ref offset, state.Inventory[i]);
        }
        WriteLiteral(destination, ref offset, "]}"u8);
        return offset;
    }

    private static long ValidateAndReadPayload(ReadOnlySpan<byte> payload, AccountState expected)
    {
        int offset = 0;
        ExpectLiteral(payload, ref offset, "{\"Id\":"u8);
        if (ReadInt32(payload, ref offset, (byte)',') != expected.Id)
        {
            throw new InvalidDataException("存档 Id 往返不一致。");
        }

        ExpectLiteral(payload, ref offset, "\"Name\":\""u8);
        int nameEnd = payload[offset..].IndexOf((byte)'\"');
        if (nameEnd != expected.Name.Length)
        {
            throw new InvalidDataException("存档名称往返不一致。");
        }
        for (int i = 0; i < nameEnd; i++)
        {
            if (payload[offset + i] != expected.Name[i])
            {
                throw new InvalidDataException("存档名称往返不一致。");
            }
        }
        offset += nameEnd + 1;

        ExpectLiteral(payload, ref offset, ",\"Level\":"u8);
        if (ReadInt32(payload, ref offset, (byte)',') != expected.Level)
        {
            throw new InvalidDataException("存档等级往返不一致。");
        }

        ExpectLiteral(payload, ref offset, "\"Experience\":"u8);
        long experience = ReadInt64(payload, ref offset, (byte)',');
        ExpectLiteral(payload, ref offset, "\"Inventory\":["u8);
        for (int i = 0; i < expected.Inventory.Length; i++)
        {
            byte delimiter = i + 1 == expected.Inventory.Length ? (byte)']' : (byte)',';
            if (ReadInt32(payload, ref offset, delimiter) != expected.Inventory[i])
            {
                throw new InvalidDataException("存档背包往返不一致。");
            }
        }

        if (offset != payload.Length - 1 || payload[offset] != (byte)'}')
        {
            throw new InvalidDataException("存档载荷包含尾随数据。");
        }

        return experience;
    }

    private static void WriteLiteral(Span<byte> destination, ref int offset, ReadOnlySpan<byte> literal)
    {
        literal.CopyTo(destination[offset..]);
        offset += literal.Length;
    }

    private static void WriteInt32(Span<byte> destination, ref int offset, int value)
    {
        if (!System.Buffers.Text.Utf8Formatter.TryFormat(value, destination[offset..], out int written))
        {
            throw new InvalidDataException("存档 int 写入空间不足。");
        }
        offset += written;
    }

    private static void WriteInt64(Span<byte> destination, ref int offset, long value)
    {
        if (!System.Buffers.Text.Utf8Formatter.TryFormat(value, destination[offset..], out int written))
        {
            throw new InvalidDataException("存档 long 写入空间不足。");
        }
        offset += written;
    }

    private static void ExpectLiteral(ReadOnlySpan<byte> payload, ref int offset, ReadOnlySpan<byte> literal)
    {
        if (!payload[offset..].StartsWith(literal))
        {
            throw new InvalidDataException("存档 schema 不匹配。");
        }
        offset += literal.Length;
    }

    private static int ReadInt32(ReadOnlySpan<byte> payload, ref int offset, byte delimiter)
    {
        ReadOnlySpan<byte> valueBytes = ReadValueBytes(payload, ref offset, delimiter);
        if (!System.Buffers.Text.Utf8Parser.TryParse(valueBytes, out int value, out int consumed) ||
            consumed != valueBytes.Length)
        {
            throw new InvalidDataException("存档 int 解析失败。");
        }
        return value;
    }

    private static long ReadInt64(ReadOnlySpan<byte> payload, ref int offset, byte delimiter)
    {
        ReadOnlySpan<byte> valueBytes = ReadValueBytes(payload, ref offset, delimiter);
        if (!System.Buffers.Text.Utf8Parser.TryParse(valueBytes, out long value, out int consumed) ||
            consumed != valueBytes.Length)
        {
            throw new InvalidDataException("存档 long 解析失败。");
        }
        return value;
    }

    private static ReadOnlySpan<byte> ReadValueBytes(ReadOnlySpan<byte> payload, ref int offset, byte delimiter)
    {
        int length = payload[offset..].IndexOf(delimiter);
        if (length <= 0)
        {
            throw new InvalidDataException("存档数值分隔符缺失。");
        }
        ReadOnlySpan<byte> value = payload.Slice(offset, length);
        offset += length + 1;
        return value;
    }

    private sealed class AccountState
    {
        public AccountState(int id, string name, int level, long experience, int[] inventory)
        {
            Id = id;
            Name = name;
            Level = level;
            Experience = experience;
            Inventory = inventory;
        }

        public int Id { get; }

        public string Name { get; }

        public int Level { get; }

        public long Experience { get; set; }

        public int[] Inventory { get; }
    }
}
