using System.Buffers;
using BenchmarkDotNet.Attributes;
using BenchmarkDotNet.Order;
using SystemModule.Common;

namespace Performance.Benchmarks;

[MemoryDiagnoser]
[Orderer(SummaryOrderPolicy.FastestToSlowest)]
public class PooledBufferBenchmarks
{
    private const int BufferLength = 4 * 1024;
    private const int BuffersPerOperation = 32;

    [GlobalSetup]
    public void Setup()
    {
        byte[] buffer = PooledByteBuffer.Rent(
            ArrayPool<byte>.Shared,
            BufferLength,
            BufferLength,
            nameof(BufferLength));
        PooledByteBuffer.ClearAndReturn(ArrayPool<byte>.Shared, buffer, BufferLength);
    }

    [Benchmark(Baseline = true)]
    public int LegacyAllocateTemporaryBuffers()
    {
        int checksum = 0;
        for (int index = 0; index < BuffersPerOperation; index++)
        {
            var buffer = new byte[BufferLength];
            buffer[0] = (byte)index;
            buffer[^1] = (byte)(index + 1);
            checksum += buffer[0] + buffer[^1];
        }
        return checksum;
    }

    [Benchmark]
    public int PooledTemporaryBuffers()
    {
        int checksum = 0;
        for (int index = 0; index < BuffersPerOperation; index++)
        {
            byte[] buffer = PooledByteBuffer.Rent(
                ArrayPool<byte>.Shared,
                BufferLength,
                BufferLength,
                nameof(BufferLength));
            try
            {
                buffer[0] = (byte)index;
                buffer[BufferLength - 1] = (byte)(index + 1);
                checksum += buffer[0] + buffer[BufferLength - 1];
            }
            finally
            {
                PooledByteBuffer.ClearAndReturn(ArrayPool<byte>.Shared, buffer, BufferLength);
            }
        }
        return checksum;
    }
}
