using System.Buffers.Binary;
using System.Collections;
using System.Collections.Concurrent;
using System.Text.Json;
using BenchmarkDotNet.Attributes;
using BenchmarkDotNet.Order;

namespace Performance.Benchmarks;

[MemoryDiagnoser]
[Orderer(SummaryOrderPolicy.FastestToSlowest)]
[GroupBenchmarksBy(BenchmarkDotNet.Configs.BenchmarkLogicalGroupRule.ByCategory)]
public class HotPathBenchmarks
{
    private const int EntityCount = 16_384;
    private const int MapWidth = 128;
    private const int MapHeight = 128;

    private EntityState[] _entities = null!;
    private BuffState[] _buffs = null!;
    private int[] _gridHeads = null!;
    private int[] _gridNext = null!;
    private int[] _pathQueue = null!;
    private int[] _pathVisited = null!;
    private int _pathStamp;
    private byte[] _packetBuffer = null!;
    private byte[] _broadcastBuffer = null!;
    private PlayerSnapshot _snapshot = null!;
    private readonly ConcurrentQueue<LegacyLogEntry> _legacyLogQueue = new();
    private readonly ConcurrentQueue<StructLogEntry> _structLogQueue = new();

    [GlobalSetup]
    public void Setup()
    {
        Random random = new(20260712);
        _entities = new EntityState[EntityCount];
        _buffs = new BuffState[EntityCount];
        _gridHeads = new int[MapWidth * MapHeight];
        _gridNext = new int[EntityCount];
        _pathQueue = new int[MapWidth * MapHeight];
        _pathVisited = new int[MapWidth * MapHeight];
        _packetBuffer = new byte[32];
        _broadcastBuffer = new byte[256 * 256];

        Array.Fill(_gridHeads, -1);
        for (int i = 0; i < EntityCount; i++)
        {
            int x = random.Next(MapWidth);
            int y = random.Next(MapHeight);
            _entities[i] = new EntityState
            {
                X = x,
                Y = y,
                Health = random.Next(500, 2_000),
                Attack = random.Next(20, 120),
                Defense = random.Next(5, 80),
                Target = (i + 1) % EntityCount,
                Active = (i & 7) != 0
            };
            _buffs[i] = new BuffState
            {
                RemainingTicks = random.Next(1, 200),
                Period = 5 + (i & 7),
                Magnitude = 1 + (i & 15)
            };

            int cell = y * MapWidth + x;
            _gridNext[i] = _gridHeads[cell];
            _gridHeads[cell] = i;
        }

        _snapshot = new PlayerSnapshot(
            10001,
            "性能测试角色",
            58,
            1_500_000,
            [1001, 1002, 1003, 1004, 1005],
            new Dictionary<string, int>
            {
                ["Attack"] = 125,
                ["Defense"] = 87,
                ["Magic"] = 64
            });
    }

    [Benchmark]
    [BenchmarkCategory("EntityTraversal")]
    public long TraverseActiveEntities()
    {
        long total = 0;
        ReadOnlySpan<EntityState> entities = _entities;
        for (int i = 0; i < entities.Length; i++)
        {
            ref readonly EntityState entity = ref entities[i];
            if (entity.Active)
            {
                total += entity.Health + entity.Attack;
            }
        }

        return total;
    }

    [Benchmark]
    [BenchmarkCategory("SpatialQuery")]
    public int QueryNearbyEntities()
    {
        const int centerX = 64;
        const int centerY = 64;
        const int radius = 12;
        int count = 0;
        int minX = centerX - radius;
        int maxX = centerX + radius;
        int minY = centerY - radius;
        int maxY = centerY + radius;

        for (int y = minY; y <= maxY; y++)
        {
            for (int x = minX; x <= maxX; x++)
            {
                for (int entityIndex = _gridHeads[y * MapWidth + x]; entityIndex >= 0; entityIndex = _gridNext[entityIndex])
                {
                    ref readonly EntityState entity = ref _entities[entityIndex];
                    int dx = entity.X - centerX;
                    int dy = entity.Y - centerY;
                    if ((dx * dx) + (dy * dy) <= radius * radius)
                    {
                        count++;
                    }
                }
            }
        }

        return count;
    }

    [Benchmark]
    [BenchmarkCategory("AI")]
    public int SelectAiActions()
    {
        int decisions = 0;
        for (int i = 0; i < _entities.Length; i++)
        {
            ref readonly EntityState actor = ref _entities[i];
            ref readonly EntityState target = ref _entities[actor.Target];
            int distance = Math.Abs(actor.X - target.X) + Math.Abs(actor.Y - target.Y);
            decisions += distance <= 1 ? 3 : distance <= 8 ? 2 : 1;
        }

        return decisions;
    }

    [Benchmark]
    [BenchmarkCategory("Pathfinding")]
    public int FindPathBreadthFirst()
    {
        const int start = 3 * MapWidth + 3;
        const int goal = 119 * MapWidth + 117;
        int stamp = ++_pathStamp;
        int head = 0;
        int tail = 0;
        _pathQueue[tail++] = start;
        _pathVisited[start] = stamp;

        while (head < tail)
        {
            int current = _pathQueue[head++];
            if (current == goal)
            {
                return head;
            }

            int x = current % MapWidth;
            int y = current / MapWidth;
            if (x > 0) Enqueue(current - 1, stamp, ref tail);
            if (x + 1 < MapWidth) Enqueue(current + 1, stamp, ref tail);
            if (y > 0) Enqueue(current - MapWidth, stamp, ref tail);
            if (y + 1 < MapHeight) Enqueue(current + MapWidth, stamp, ref tail);
        }

        return -1;
    }

    [Benchmark]
    [BenchmarkCategory("Combat")]
    public int ResolveCombatBatch()
    {
        int totalDamage = 0;
        for (int i = 0; i < _entities.Length; i += 2)
        {
            ref EntityState attacker = ref _entities[i];
            ref EntityState defender = ref _entities[i + 1];
            int damage = Math.Max(1, attacker.Attack - (defender.Defense >> 1));
            defender.Health = defender.Health > damage ? defender.Health - damage : 2_000;
            totalDamage += damage;
        }

        return totalDamage;
    }

    [Benchmark]
    [BenchmarkCategory("Buff")]
    public int TickBuffs()
    {
        int effectTotal = 0;
        for (int i = 0; i < _buffs.Length; i++)
        {
            ref BuffState buff = ref _buffs[i];
            int remaining = --buff.RemainingTicks;
            if (remaining <= 0)
            {
                buff.RemainingTicks = 200;
            }
            else if (remaining % buff.Period == 0)
            {
                effectTotal += buff.Magnitude;
            }
        }

        return effectTotal;
    }

    [Benchmark]
    [BenchmarkCategory("Packet")]
    public int EncodePacket()
    {
        Span<byte> packet = _packetBuffer;
        BinaryPrimitives.WriteInt32LittleEndian(packet, 0x4D32504B);
        BinaryPrimitives.WriteInt32LittleEndian(packet[4..], 10001);
        BinaryPrimitives.WriteInt16LittleEndian(packet[8..], 64);
        BinaryPrimitives.WriteInt16LittleEndian(packet[10..], 72);
        BinaryPrimitives.WriteInt32LittleEndian(packet[12..], Environment.TickCount);
        BinaryPrimitives.WriteInt32LittleEndian(packet[16..], 1_500);
        return BinaryPrimitives.ReadInt32LittleEndian(packet[16..]);
    }

    [Benchmark]
    [BenchmarkCategory("Broadcast")]
    public int BroadcastPacket()
    {
        ReadOnlySpan<byte> source = _packetBuffer;
        int offset = 0;
        for (int client = 0; client < 256; client++)
        {
            source.CopyTo(_broadcastBuffer.AsSpan(offset, source.Length));
            offset += 256;
        }

        return offset;
    }

    [Benchmark]
    [BenchmarkCategory("Serialization")]
    public byte[] SerializeSnapshot()
    {
        return JsonSerializer.SerializeToUtf8Bytes(_snapshot);
    }

    [Benchmark(Baseline = true)]
    [BenchmarkCategory("MagicMembership")]
    public int LegacyArrayListMagicMembership()
    {
        var matches = 0;
        for (var i = 0; i < 1_024; i++)
        {
            if (new ArrayList(new short[] { 60, 61, 62 }).Contains((short)(i & 63)))
            {
                matches++;
            }
        }

        return matches;
    }

    [Benchmark]
    [BenchmarkCategory("MagicMembership")]
    public int DirectMagicMembership()
    {
        var matches = 0;
        for (var i = 0; i < 1_024; i++)
        {
            var magicId = i & 63;
            if (magicId is 60 or 61 or 62)
            {
                matches++;
            }
        }

        return matches;
    }

    [Benchmark(Baseline = true)]
    [BenchmarkCategory("LogQueue")]
    public int LegacyClassLogQueue()
    {
        for (var i = 0; i < 1_024; i++)
        {
            _legacyLogQueue.Enqueue(new LegacyLogEntry("hot-log", i));
        }

        var count = 0;
        while (_legacyLogQueue.TryDequeue(out _))
        {
            count++;
        }

        return count;
    }

    [Benchmark]
    [BenchmarkCategory("LogQueue")]
    public int StructLogQueue()
    {
        for (var i = 0; i < 1_024; i++)
        {
            _structLogQueue.Enqueue(new StructLogEntry("hot-log", i));
        }

        var count = 0;
        while (_structLogQueue.TryDequeue(out _))
        {
            count++;
        }

        return count;
    }

    private void Enqueue(int cell, int stamp, ref int tail)
    {
        if (_pathVisited[cell] == stamp)
        {
            return;
        }

        _pathVisited[cell] = stamp;
        _pathQueue[tail++] = cell;
    }

    private struct EntityState
    {
        public int X;
        public int Y;
        public int Health;
        public int Attack;
        public int Defense;
        public int Target;
        public bool Active;
    }

    private struct BuffState
    {
        public int RemainingTicks;
        public int Period;
        public int Magnitude;
    }

    private sealed class LegacyLogEntry
    {
        public LegacyLogEntry(string message, int level)
        {
            Message = message;
            Level = level;
        }

        public string Message { get; }
        public int Level { get; }
    }

    private readonly struct StructLogEntry
    {
        public StructLogEntry(string message, int level)
        {
            Message = message;
            Level = level;
        }

        public string Message { get; }
        public int Level { get; }
    }

    private sealed record PlayerSnapshot(
        int Id,
        string Name,
        int Level,
        long Experience,
        int[] Inventory,
        Dictionary<string, int> Attributes);
}
