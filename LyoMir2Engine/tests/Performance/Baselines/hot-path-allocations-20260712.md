# 热路径集合与日志分配基线（2026-07-12）

- 配置：Release / BenchmarkDotNet ShortRun（1 launch、3 warmup、3 iteration）
- OS：Windows 11 10.0.26200.8655
- CPU：Intel Core i9-9900，8C/16T
- Runtime：.NET 8.0.28，X64 RyuJIT，Concurrent Workstation GC
- 单次操作：1024 次集合判断或 1024 条日志记录入队并出队

| 基准 | Mean | Allocated | Gen0 |
|---|---:|---:|---:|
| LegacyArrayListMagicMembership | 239.699 µs | 262,144 B | 31.2500 |
| DirectMagicMembership | 591.139 ns | 0 B | 0 |
| LegacyClassLogQueue | 23.971 µs | 32,768 B | 3.9063 |
| StructLogQueue | 20.132 µs | 0 B | 0 |

结论：已确认的 AI/怪物/装备集合判断移除临时数组、`ArrayList` 与装箱后达到零分配；日志记录由 class 改为 readonly struct 后消除每条记录对象分配。日志真实输出还受控制台 I/O 支配，因此通过有界队列和批量写减少唤醒与写调用，并以指标监控过载。
