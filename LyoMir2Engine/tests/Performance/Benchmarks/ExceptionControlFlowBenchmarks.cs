using BenchmarkDotNet.Attributes;
using BenchmarkDotNet.Order;

namespace Performance.Benchmarks;

[MemoryDiagnoser]
[Orderer(SummaryOrderPolicy.FastestToSlowest)]
public class ExceptionControlFlowBenchmarks
{
    private const int OperationsPerInvoke = 1_024;

    [Benchmark(Baseline = true)]
    public int ExceptionAsControlFlow()
    {
        int rejected = 0;
        for (var index = 0; index < OperationsPerInvoke; index++)
        {
            try
            {
                _ = DivideOrThrow(100, index & 1);
            }
            catch (InvalidOperationException)
            {
                rejected++;
            }
        }
        return rejected;
    }

    [Benchmark]
    public int StatusReturnControlFlow()
    {
        int rejected = 0;
        for (var index = 0; index < OperationsPerInvoke; index++)
        {
            if (!TryDivide(100, index & 1, out _))
            {
                rejected++;
            }
        }
        return rejected;
    }

    private static int DivideOrThrow(int left, int right)
    {
        if (right == 0)
        {
            throw new InvalidOperationException("Division by zero.");
        }
        return left / right;
    }

    private static bool TryDivide(int left, int right, out int value)
    {
        if (right == 0)
        {
            value = 0;
            return false;
        }

        value = left / right;
        return true;
    }
}
