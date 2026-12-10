```

BenchmarkDotNet v0.15.8, Windows 11 (10.0.26200.8875/25H2/2025Update/HudsonValley2)
Intel Core i9-9900 CPU 3.10GHz, 1 CPU, 16 logical and 8 physical cores
.NET SDK 11.0.100-preview.5.26302.115
  [Host] : .NET 8.0.28 (8.0.28, 8.0.2826.26413), X64 RyuJIT x86-64-v3

Toolchain=InProcessEmitToolchain  IterationCount=15  WarmupCount=10  

```
| Method                        | Mean       | Error     | StdDev    | Ratio | RatioSD | Allocated | Alloc Ratio |
|------------------------------ |-----------:|----------:|----------:|------:|--------:|----------:|------------:|
| LegacyMapNameIdentity         |  0.6590 ns | 0.1051 ns | 0.0932 ns |  1.02 |    0.20 |         - |          NA |
| CachedMapOrInstanceDescriptor |  1.2056 ns | 0.1144 ns | 0.1014 ns |  1.86 |    0.30 |         - |          NA |
| PartitionAndRegionEvaluation  | 32.2641 ns | 6.1436 ns | 5.4462 ns | 49.89 |   10.75 |         - |          NA |
