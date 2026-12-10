```

BenchmarkDotNet v0.15.8, Windows 11 (10.0.26200.8875/25H2/2025Update/HudsonValley2)
Intel Core i9-9900 CPU 3.10GHz, 1 CPU, 16 logical and 8 physical cores
.NET SDK 11.0.100-preview.5.26302.115
  [Host]    : .NET 8.0.28 (8.0.28, 8.0.2826.26413), X64 RyuJIT x86-64-v3
  MediumRun : .NET 8.0.28 (8.0.28, 8.0.2826.26413), X64 RyuJIT x86-64-v3

Job=MediumRun  IterationCount=15  LaunchCount=2
WarmupCount=10

```
| Method                                   | Mean        | Error       | StdDev     | Ratio | RatioSD | Gen0    | Gen1   | Allocated | Alloc Ratio |
|----------------------------------------- |------------:|------------:|-----------:|------:|--------:|--------:|-------:|----------:|------------:|
| PooledBorrowedStateMachine               |    715.6 ns |    70.92 ns |   101.7 ns |  0.03 |    0.01 |       - |      - |         - |        0.00 |
| LegacyOwnedDatagramAndExactFragmentMerge | 23,078.0 ns | 4,276.13 ns | 6,267.9 ns |  1.07 |    0.41 | 20.5383 | 0.7324 |  171816 B |        1.00 |
