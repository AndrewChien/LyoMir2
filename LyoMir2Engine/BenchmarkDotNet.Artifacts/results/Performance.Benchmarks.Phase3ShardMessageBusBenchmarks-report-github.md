```

BenchmarkDotNet v0.15.8, Windows 11 (10.0.26200.8875/25H2/2025Update/HudsonValley2)
Intel Core i9-9900 CPU 3.10GHz, 1 CPU, 16 logical and 8 physical cores
.NET SDK 11.0.100-preview.5.26302.115
  [Host] : .NET 8.0.28 (8.0.28, 8.0.2826.26413), X64 RyuJIT x86-64-v3

Toolchain=InProcessEmitToolchain  IterationCount=15  WarmupCount=10  

```
| Method                      | Mean        | Error      | StdDev     | Ratio    | RatioSD | Allocated | Alloc Ratio |
|---------------------------- |------------:|-----------:|-----------:|---------:|--------:|----------:|------------:|
| LegacyConstructMetadataOnly |   0.3024 ns |  0.0457 ns |  0.0405 ns |     1.02 |    0.18 |         - |          NA |
| PublishAndDrainBoundedRoute | 503.3472 ns | 18.9140 ns | 17.6922 ns | 1,691.61 |  220.54 |         - |          NA |
