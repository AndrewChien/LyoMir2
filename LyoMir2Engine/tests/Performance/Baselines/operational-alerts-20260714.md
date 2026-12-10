# GameSvr 有界运维告警验证（2026-07-14）

## 验证范围

验证 Tick P99/P99.9、关键队列持续积压、GC 长暂停、地图分片过载和数据库保存队列告警具有固定内存、稳定 DTO、可配置门槛、持续状态与恢复日志；同时证明新增延迟记录不在 Tick/DB/分片热路径逐次分配。

## 固定容量与窗口

| 信号 | 保留时间 | 样本容量 | 记录入口 |
| --- | ---: | ---: | --- |
| 世界 Tick | 60 秒 | 4,096 | `MeasureTick().Dispose()` |
| DB 保存 | 60 秒 | 4,096 | `MeasureDatabaseSave().Dispose()` |
| 分片 Tick | 60 秒 | 8,192 | `RecordMapShardTick` |
| GC pause segment | 300 秒 | 512 | 100ms `GCMemoryInfo.Index` 轮询 |

记录槽位是构造期分配的固定数组。写入以全局原子序号覆盖旧槽位，快照从 `ArrayPool<long>` 租用缓冲并对有效驻留值排序。不存在 `List<double>`、`ConcurrentQueue` 或动态扩容；P50/P95/P99/P99.9 为驻留样本的 nearest-rank 精确值。

## 默认规则

| ID | 默认门槛 | 最小样本/持续时间 | 严重级别 |
| --- | --- | --- | --- |
| `tick_latency_p99` | > 20ms | 100 样本 | Warning |
| `tick_latency_p999` | > 40ms | 1,000 样本 | Critical |
| `sustained_queue_backlog` | 最大非持久化关键队列 >= 256 | 15 秒 | Warning |
| `gc_long_pause` | 5 分钟驻留最大暂停 > 200ms | 1 样本 | Critical |
| `shard_overload` | 队列 >= 75% 或 Tick P99 > 20ms | 10 秒 / 100 样本 | Critical |
| `database_queue` | 保存队列 >= 256 | 10 秒 | Critical |

分片拒绝/等待超时/停机超时和 DB 保存失败按两次完整快照的累计差值判定，新增事件立即 Firing。持续规则清除后恢复 Normal。后台监控只在状态转移时记录结构化告警和恢复日志，不按轮询周期重复刷屏。

## 配置项

```text
LYOMIR2_ALERT_POLL_INTERVAL_MS
LYOMIR2_ALERT_GC_POLL_INTERVAL_MS
LYOMIR2_ALERT_TICK_P99_MS
LYOMIR2_ALERT_TICK_P999_MS
LYOMIR2_ALERT_TICK_P99_MIN_SAMPLES
LYOMIR2_ALERT_TICK_P999_MIN_SAMPLES
LYOMIR2_ALERT_BACKLOG_DEPTH
LYOMIR2_ALERT_BACKLOG_SECONDS
LYOMIR2_ALERT_GC_PAUSE_MS
LYOMIR2_ALERT_SHARD_QUEUE_PERCENT
LYOMIR2_ALERT_SHARD_P99_MS
LYOMIR2_ALERT_SHARD_P99_MIN_SAMPLES
LYOMIR2_ALERT_SHARD_SECONDS
LYOMIR2_ALERT_DB_QUEUE_DEPTH
LYOMIR2_ALERT_DB_QUEUE_SECONDS
```

所有值必须为正数；浮点值使用 invariant culture，非法值回退默认值。当前为进程启动期配置，不声称支持热更新。

## 专项结果

`GameServerMetricsExposureTests`：7/7 通过。

1. 容量 8 的窗口写入 1..10ms 后驻留 3..10ms，P50=6ms、P95/P99/P99.9/Max=10ms；超过 10 秒后驻留数为 0；
2. 3 条合成样本使 Tick P99/P99.9 和 GC 长暂停立即 Firing；
3. 关键队列、分片和 DB 首次越界为 Pending，手动单调时钟推进 2 秒后 Firing，清除条件后全部恢复；
4. 新分片失败和 2 次 DB 保存失败立即 Firing，单位和值分别为 events/1 和 events/2；
5. 固定窗口预热后 100,000 次记录当前线程分配为 0 B；
6. 随后 8 worker 各写 10,000 次，驻留数不超过 256、累计样本不少于 182,048，P99 保持合法；
7. DTO JSON 含 `alerts`/`p999Milliseconds`，两级 API 鉴权和后台监控注册源码门禁通过。

完整回归：

- `Robot.Core.Tests`：123/123；
- `GameSvr.Simulation.Tests`：134/134；
- `GameSvr.ScriptCompatibilityTests`：1,973/1,973；
- `dotnet build .\LyoMir2.sln -c Release --nologo`：0 warning / 0 error。

## 复核命令

```powershell
dotnet test .\GameSvr.ScriptCompatibilityTests\GameSvr.ScriptCompatibilityTests.csproj -c Release --no-restore --filter FullyQualifiedName~GameServerMetricsExposureTests --nologo
dotnet test .\Robot.Core.Tests\Robot.Core.Tests.csproj -c Release --no-restore --nologo
dotnet test .\GameSvr.Simulation.Tests\GameSvr.Simulation.Tests.csproj -c Release --no-restore --nologo
dotnet test .\GameSvr.ScriptCompatibilityTests\GameSvr.ScriptCompatibilityTests.csproj -c Release --no-restore --nologo
dotnet build .\LyoMir2.sln -c Release --nologo
```

## 结论边界

- 精确分位数只针对固定容量内仍驻留且未过期的样本；高频覆盖时不宣称完整 60 秒历史。
- 100ms GC 轮询可能跨过多次 GC；`PauseObservationMissedCollections` 显式累计 index 缺口，零遗漏分析应使用 EventPipe/ETW。
- 默认阈值来自现有 20ms Tick 预算和队列硬容量的保守起点，未在固定满载性能机上宣称已校准最终 SLO。
- 本项只设置告警数据面和转移日志，不包含管理后台可视化、动态降级控制或四级过载策略。
