```

BenchmarkDotNet v0.15.8, Windows 11 (10.0.26200.8655/25H2/2025Update/HudsonValley2)
Intel Core i9-9900 CPU 3.10GHz, 1 CPU, 16 logical and 8 physical cores
.NET SDK 11.0.100-preview.5.26302.115
  [Host] : .NET 8.0.28 (8.0.28, 8.0.2826.26413), X64 RyuJIT x86-64-v3

Job=ShortRun  Toolchain=InProcessEmitToolchain  IterationCount=3  
LaunchCount=1  WarmupCount=3  

```
| Method                            | Mean      | Error     | StdDev   | Median     | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|---------------------------------- |----------:|----------:|---------:|-----------:|------:|--------:|-------:|----------:|------------:|
| LegacyReuseOwnedLogicalFrame      |  1.601 ns | 27.570 ns | 1.511 ns |  0.7751 ns |  1.63 |    1.73 |      - |         - |          NA |
| LengthPrefixedOwnedTransportFrame | 30.449 ns | 54.122 ns | 2.967 ns | 31.6042 ns | 30.98 |   16.83 | 0.0363 |     304 B |          NA |
