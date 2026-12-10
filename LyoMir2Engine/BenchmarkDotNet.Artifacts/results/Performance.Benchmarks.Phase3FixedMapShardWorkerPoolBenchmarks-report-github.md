```

BenchmarkDotNet v0.15.8, Windows 11 (10.0.26200.8875/25H2/2025Update/HudsonValley2)
Intel Core i9-9900 CPU 3.10GHz, 1 CPU, 16 logical and 8 physical cores
.NET SDK 11.0.100-preview.5.26302.115
  [Host] : .NET 8.0.28 (8.0.28, 8.0.2826.26413), X64 RyuJIT x86-64-v3

Toolchain=InProcessEmitToolchain  IterationCount=15  WarmupCount=10  

```
| Method                             | Mean         | Error      | StdDev     | Ratio  | RatioSD | Gen0   | Gen1   | Allocated | Alloc Ratio |
|----------------------------------- |-------------:|-----------:|-----------:|-------:|--------:|-------:|-------:|----------:|------------:|
| LegacySequentialDescriptorBoundary |     1.913 ns |  0.3408 ns |  0.3188 ns |   1.03 |    0.23 |      - |      - |         - |          NA |
| FixedFourWorkersDispatch512Shards  |   957.079 ns | 20.3693 ns | 19.0534 ns | 513.18 |   81.65 | 0.0181 | 0.0010 |     150 B |          NA |
| FixedFourWorkersDispatch64Shards   | 1,037.887 ns | 17.1846 ns | 15.2337 ns | 556.50 |   88.26 | 0.0191 |      - |     158 B |          NA |
