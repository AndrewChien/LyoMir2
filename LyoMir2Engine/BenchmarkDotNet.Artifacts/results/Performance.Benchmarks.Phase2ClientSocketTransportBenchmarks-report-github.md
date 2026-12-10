```

BenchmarkDotNet v0.15.8, Windows 11 (10.0.26200.8655/25H2/2025Update/HudsonValley2)
Intel Core i9-9900 CPU 3.10GHz, 1 CPU, 16 logical and 8 physical cores
.NET SDK 11.0.100-preview.5.26302.115
  [Host] : .NET 8.0.28 (8.0.28, 8.0.2826.26413), X64 RyuJIT x86-64-v3

Job=MediumRun  Toolchain=InProcessEmitToolchain  IterationCount=15  
LaunchCount=2  WarmupCount=10  

```
| Method                        | Mean     | Error    | StdDev   | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|------------------------------ |---------:|---------:|---------:|------:|--------:|-------:|----------:|------------:|
| SocketAsyncEventArgsRoundTrip | 81.08 μs | 4.901 μs | 7.029 μs |  0.82 |    0.11 |      - |     736 B |        0.61 |
| LegacyApmRoundTrip            | 99.80 μs | 6.284 μs | 9.406 μs |  1.01 |    0.14 | 0.1221 |    1215 B |        1.00 |
