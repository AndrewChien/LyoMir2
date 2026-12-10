using System.Collections.Frozen;
using System.Text;
using BenchmarkDotNet.Attributes;
using BenchmarkDotNet.Order;
using SystemModule;

namespace Performance.Benchmarks;

[MemoryDiagnoser]
[Orderer(SummaryOrderPolicy.FastestToSlowest)]
public class Phase1EncodingCacheBenchmarks
{
    private const int ReadsPerOperation = 16_384;

    [GlobalSetup]
    public void Setup()
    {
        _ = LegacyProtocolEncoding.Gb2312;
    }

    [Benchmark(Baseline = true)]
    public int LegacyEncodingLookup()
    {
        int checksum = 0;
        for (var index = 0; index < ReadsPerOperation; index++)
        {
            checksum += Encoding.GetEncoding("gb2312").CodePage;
        }
        return checksum;
    }

    [Benchmark]
    public int CachedEncodingRead()
    {
        int checksum = 0;
        for (var index = 0; index < ReadsPerOperation; index++)
        {
            checksum += LegacyProtocolEncoding.Gb2312.CodePage;
        }
        return checksum;
    }
}

[MemoryDiagnoser]
[Orderer(SummaryOrderPolicy.FastestToSlowest)]
public class Phase1TickSnapshotBenchmarks
{
    private const int ReadsPerOperation = 65_536;

    private int _tickCount;

    [GlobalSetup]
    public void Setup()
    {
        _tickCount = HUtil32.GetTickCount();
    }

    [Benchmark(Baseline = true)]
    public long LegacyClockRead()
    {
        long checksum = 0;
        for (var index = 0; index < ReadsPerOperation; index++)
        {
            checksum += HUtil32.GetTickCount();
        }
        return checksum;
    }

    [Benchmark]
    public long TickSnapshotRead()
    {
        long checksum = 0;
        int currentTick = _tickCount;
        for (var index = 0; index < ReadsPerOperation; index++)
        {
            checksum += currentTick;
        }
        return checksum;
    }
}

[MemoryDiagnoser]
[Orderer(SummaryOrderPolicy.FastestToSlowest)]
public class Phase1MagicMetadataBenchmarks
{
    private const int MetadataCount = 1_024;
    private const int QueriesPerOperation = 1_024;
    private const string TargetName = "Magic_1023";

    private TMagic[] _metadata = null!;
    private FrozenDictionary<ushort, TMagic> _byId = null!;
    private FrozenDictionary<string, TMagic> _byName = null!;

    [GlobalSetup]
    public void Setup()
    {
        _metadata = new TMagic[MetadataCount];
        for (var index = 0; index < _metadata.Length; index++)
        {
            _metadata[index] = new TMagic
            {
                wMagicID = (ushort)index,
                sMagicName = $"Magic_{index:D4}"
            };
        }
        _byId = _metadata.ToFrozenDictionary(static magic => magic.wMagicID);
        _byName = _metadata.ToFrozenDictionary(
            static magic => magic.sMagicName,
            StringComparer.OrdinalIgnoreCase);
    }

    [Benchmark(Baseline = true)]
    public int LegacyLinearMetadataQueries()
    {
        int checksum = 0;
        for (var query = 0; query < QueriesPerOperation; query++)
        {
            for (var index = 0; index < _metadata.Length; index++)
            {
                TMagic magic = _metadata[index];
                if (magic.wMagicID == MetadataCount - 1)
                {
                    checksum += magic.wMagicID;
                    break;
                }
            }
            for (var index = 0; index < _metadata.Length; index++)
            {
                TMagic magic = _metadata[index];
                if (magic.sMagicName.Equals(TargetName, StringComparison.OrdinalIgnoreCase))
                {
                    checksum += magic.wMagicID;
                    break;
                }
            }
        }
        return checksum;
    }

    [Benchmark]
    public int FrozenMetadataQueries()
    {
        int checksum = 0;
        for (var query = 0; query < QueriesPerOperation; query++)
        {
            _byId.TryGetValue((ushort)(MetadataCount - 1), out TMagic? byId);
            _byName.TryGetValue(TargetName, out TMagic? byName);
            checksum += byId!.wMagicID + byName!.wMagicID;
        }
        return checksum;
    }
}
