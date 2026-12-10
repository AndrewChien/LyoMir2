```

BenchmarkDotNet v0.15.8, Windows 11 (10.0.26200.8875/25H2/2025Update/HudsonValley2)
Intel Core i9-9900 CPU 3.10GHz, 1 CPU, 16 logical and 8 physical cores
.NET SDK 11.0.100-preview.5.26302.115
  [Host]     : .NET 8.0.28 (8.0.28, 8.0.2826.26413), X64 RyuJIT x86-64-v3
  Job-YZJABG : .NET 8.0.28 (8.0.28, 8.0.2826.26413), X64 RyuJIT x86-64-v3

IterationCount=8  LaunchCount=1  WarmupCount=3  

```
| Method                | Mean     | Error    | StdDev   | Ratio | RatioSD | Allocated | Alloc Ratio |
|---------------------- |---------:|---------:|---------:|------:|--------:|----------:|------------:|
| TBaseObjectFacadeRead | 24.88 ns | 4.859 ns | 2.158 ns |  0.76 |    0.07 |         - |          NA |
| StableHandleRead      | 29.13 ns | 2.893 ns | 1.285 ns |  0.89 |    0.05 |         - |          NA |
| EntityIdRead          | 32.86 ns | 3.394 ns | 1.507 ns |  1.00 |    0.06 |         - |          NA |
