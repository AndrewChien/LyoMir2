```

BenchmarkDotNet v0.15.8, Windows 11 (10.0.26200.8655/25H2/2025Update/HudsonValley2)
Intel Core i9-9900 CPU 3.10GHz, 1 CPU, 16 logical and 8 physical cores
.NET SDK 11.0.100-preview.5.26302.115
  [Host]   : .NET 8.0.28 (8.0.28, 8.0.2826.26413), X64 RyuJIT x86-64-v3
  ShortRun : .NET 8.0.28 (8.0.28, 8.0.2826.26413), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                       | Mean      | Error      | StdDev    | Ratio | RatioSD | Gen0   | Gen1   | Allocated | Alloc Ratio |
|----------------------------- |----------:|-----------:|----------:|------:|--------:|-------:|-------:|----------:|------------:|
| BorrowedSpanDirectParse      |  10.12 ns |   7.291 ns |  0.400 ns |  0.03 |    0.00 | 0.0057 |      - |      48 B |        0.01 |
| LegacyCallbackCloneThenParse | 304.72 ns | 720.874 ns | 39.514 ns |  1.01 |    0.17 | 0.4983 | 0.0076 |    4168 B |        1.00 |
