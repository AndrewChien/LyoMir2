```

BenchmarkDotNet v0.15.8, Windows 11 (10.0.26200.8655/25H2/2025Update/HudsonValley2)
Intel Core i9-9900 CPU 3.10GHz, 1 CPU, 16 logical and 8 physical cores
.NET SDK 11.0.100-preview.5.26302.115
  [Host]   : .NET 8.0.28 (8.0.28, 8.0.2826.26413), X64 RyuJIT x86-64-v3
  ShortRun : .NET 8.0.28 (8.0.28, 8.0.2826.26413), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                  | Mean         | Error         | StdDev      | Ratio | RatioSD | Gen0    | Allocated | Alloc Ratio |
|------------------------ |-------------:|--------------:|------------:|------:|--------:|--------:|----------:|------------:|
| StatusReturnControlFlow |     1.168 μs |     0.3648 μs |   0.0200 μs | 0.000 |    0.00 |       - |         - |        0.00 |
| ExceptionAsControlFlow  | 2,600.876 μs | 2,212.0852 μs | 121.2519 μs | 1.001 |    0.06 | 11.7188 |  114688 B |        1.00 |
