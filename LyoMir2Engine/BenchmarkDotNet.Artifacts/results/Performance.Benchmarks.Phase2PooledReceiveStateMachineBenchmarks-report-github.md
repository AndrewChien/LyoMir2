```

BenchmarkDotNet v0.15.8, Windows 11 (10.0.26200.8655/25H2/2025Update/HudsonValley2)
Intel Core i9-9900 CPU 3.10GHz, 1 CPU, 16 logical and 8 physical cores
.NET SDK 11.0.100-preview.5.26302.115
  [Host]    : .NET 8.0.28 (8.0.28, 8.0.2826.26413), X64 RyuJIT x86-64-v3
  MediumRun : .NET 8.0.28 (8.0.28, 8.0.2826.26413), X64 RyuJIT x86-64-v3

Job=MediumRun  IterationCount=15  LaunchCount=2  
WarmupCount=10  

```
| Method                                   | Mean        | Error       | StdDev      | Ratio | RatioSD | Gen0    | Gen1   | Allocated | Alloc Ratio |
|----------------------------------------- |------------:|------------:|------------:|------:|--------:|--------:|-------:|----------:|------------:|
| PooledBorrowedStateMachine               |    678.9 ns |    62.32 ns |    89.38 ns |  0.03 |    0.01 |       - |      - |         - |        0.00 |
| LegacyOwnedDatagramAndExactFragmentMerge | 24,815.7 ns | 3,195.38 ns | 4,782.70 ns |  1.04 |    0.31 | 20.5383 | 0.7324 |  171816 B |        1.00 |
