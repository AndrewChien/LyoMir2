using System.Collections;
using BenchmarkDotNet.Attributes;
using BenchmarkDotNet.Order;

namespace Performance.Benchmarks;

[MemoryDiagnoser]
[Orderer(SummaryOrderPolicy.FastestToSlowest)]
public class CompactCollectionBenchmarks
{
    private const int ReadsPerOperation = 16_384;

    private ArrayList _legacyMessages = null!;
    private string[] _compactMessages = null!;

    [GlobalSetup]
    public void Setup()
    {
        _compactMessages = Enumerable.Range(0, 10)
            .Select(index => $"Robot message {index}")
            .ToArray();
        _legacyMessages = new ArrayList(_compactMessages);
    }

    [Benchmark(Baseline = true)]
    public int LegacyArrayListMessageRead()
    {
        var checksum = 0;
        int count = _legacyMessages.Count;
        for (var index = 0; index < ReadsPerOperation; index++)
        {
            checksum += ((string)_legacyMessages[index % count]!).Length;
        }
        return checksum;
    }

    [Benchmark]
    public int CompactArrayMessageRead()
    {
        var checksum = 0;
        string[] messages = _compactMessages;
        for (var index = 0; index < ReadsPerOperation; index++)
        {
            checksum += messages[index % messages.Length].Length;
        }
        return checksum;
    }
}
