# GameSvr 服务与分片运维指标暴露验证（2026-07-14）

## 验证范围

验证生产 GameSvr 指标能够通过本地管理 Host 和 AdminWeb 受权 API 暴露，字段覆盖吞吐、Tick、实体、消息、GC、线程、队列、数据库和地图分片；同时确保新增累计记录不把精确队列值改成最终一致值、不产生热路径逐事件分配，分片标签状态有硬上限。

## 字段与权威来源

| 区块 | 关键字段 | 权威来源 |
| --- | --- | --- |
| Service | PID、uptime、CPU、working/private bytes、threads、cores | 当前 `Process` 与 `Environment` |
| Throughput | Tick、输入/输出、网络消息/字节、DB、shard work 每秒 | 两次原子累计快照差值 / `WindowSeconds` |
| Tick | total、last/max duration、catch-up、skipped | `MeasureTick` 与固定调度器 |
| Entities | 玩家/AI、地图、怪物、刷怪点、商人、NPC、魔法事件 | `UserEngine`、`MapManager` |
| Messages | 世界与网络累计、拒绝、字节、日志丢弃 | `GameServerMetrics` 生产入口 |
| GC | heap/committed/fragmented/allocated/load、Gen0/1/2、pause、pinned/finalization | `GC` / `GCMemoryInfo` |
| Queues | world in/out、network send/receive、DB、log、shard | 原有单值 `Volatile`/`Interlocked` |
| Database | provider、saves/failures、queue、last/max duration | `CommonDB` 保存路径与配置 |
| Shards | 开关、worker、assigned、capacity、queue、totals、durations、items | `MapShardWorkerPool` 与有界 registry |

## 边界与容量

- 累计快照：23 个逻辑累计值，固定 8 分片；无 ThreadLocal、无动态扩容。
- 精确占用：队列深度/字节保留单值原子，不使用 `StripedLongCounterSet`。
- 分片明细：最多 256 个唯一 shard ID；超限不创建状态并累计拒绝。
- 本地端点：`GET /metrics/snapshot`，仅 loopback + GameAdmin Bearer。
- 管理端点：`GET /api/admin/observability/metrics`，要求 PageAccess，并沿用统一 503/上游错误响应。
- 快照数组、进程枚举和 JSON 只发生在管理请求，不由世界 Tick 主动生成。

## 专项结果

`GameServerMetricsExposureTests`：4/4 通过。

覆盖结果：

1. 实际记录 Tick、world input/output、network、DB、shard 后，各累计差值至少等于输入；
2. world/network/DB/shard 精确队列快照等于最后发布值；
3. Tick、DB、shard 最近/最大耗时非负且最大值不小于最近值；
4. shard 明细包含稳定 ID、worker 和工作量；300 个唯一 ID 后明细仍不超过 256 且拒绝累计增长；
5. 两次管理采样产生正 Tick/网络/DB 吞吐，进程线程和 GC 数据有效；
6. 九个 DTO 区块均按 Web JSON 命名序列化；
7. 两级路由、loopback/Bearer 和 PageAccess 源码契约存在；
8. 预热 2,048 次后，100,000 次 Tick + 输入 + 网络接收 + 网络批发送记录的当前线程分配为 0 B。

完整 `GameSvr.ScriptCompatibilityTests`：1,970/1,970 通过。既有 `ShardedCounterMigrationTests` 继续证明精确占用字段未迁入分片累计器。

## 复核命令

```powershell
dotnet test .\GameSvr.ScriptCompatibilityTests\GameSvr.ScriptCompatibilityTests.csproj -c Release --no-restore --nologo --filter FullyQualifiedName~GameServerMetricsExposureTests
dotnet test .\GameSvr.ScriptCompatibilityTests\GameSvr.ScriptCompatibilityTests.csproj -c Release --no-restore --nologo
dotnet build .\LyoMir2.sln -c Release --nologo
```

## 风险与结论边界

- 当前暴露的是 GameSvr 服务及其世界/网络/DB/地图分片边界，不把 AdminWeb 请求窗口速率当作计费或游戏正确性数据。
- `StripedLongCounterSet.Read` 是最终一致聚合，适合遥测累计和速率；容量余额和队列占用必须继续读取单值原子。
- last/max duration 用于即时排障，不等同 P99/P99.9。告警、持续积压判定和直方图将在下一任务单独实施。
- 本项只交付数据面，管理后台可视化仍保持未完成。

当前证据证明指标契约、生产接线、容量边界、安全路由和热路径分配门禁成立，可关闭 Phase 10 第一项；不能据此关闭告警、管理视图或过载策略。
