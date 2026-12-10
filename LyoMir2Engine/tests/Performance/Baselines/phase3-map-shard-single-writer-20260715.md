# Phase 3 地图分片单写者验证报告

- 日期：2026-07-15
- 对照基线提交：`bb35b5a9`（Phase 3 地图/实例优先分片策略）
- 配置：Release，Windows 11 10.0.26200.8875，Intel Core i9-9900（8C/16T），.NET 8.0.28，X64 RyuJIT，Concurrent Workstation GC
- 设计：`docs/Architecture/ADR/ADR-0116-phase3-map-shard-single-writer.md`
- 原始基准：`tests/Performance/Results/phase3-map-shard-write-ownership-benchmark-20260715.txt`

## 完成范围

- `MapShardWorkerPool` 执行地图工作时，以地图对象为权威身份获取并释放 `MapShardWriteScope`。
- 外层租约通过原子比较交换发布唯一写线程；同一线程支持嵌套，异常路径由 `using` 确保释放。
- Worker 持有租约期间，其他线程调用地图写入口会增加违约指标并立即抛错，异常包含分片、操作、Worker 和来源 Tick。
- 地图对象、门、事件、格子和物品等 16 个 `Envirnoment` 共享可变入口已接入守卫；`UsrEngn`、`ScriptApi` 的直接门状态写入也已接入。
- 地图域保持无 `lock`、`Monitor`、`ReaderWriterLock`；Worker 分配表的低频跨分片锁不属于地图内部模拟。
- 无活动租约时仍兼容旧串行世界写入，因此不声称完整玩家/怪物/NPC/脚本世界已经迁入地图 Worker。

## 正确性门禁

`Phase3MapShardWriteOwnershipTests` 与既有 Worker/M3 测试验证：

1. 活动租约拒绝池外并发修改，诊断字段可定位分片、入口和 Tick；
2. 同拥有线程嵌套租约，最终释放后其他线程可访问；
3. 工作异常不泄漏所有权，下一 Tick 可恢复；
4. 租约和违约指标可观测且不产生线程 ID 高基数标签；
5. 关键生产写入口均有守卫，地图域无锁约束持续生效；
6. 同一 Tick 重复分片提交、稳定 Worker 归属、双图并行、有界队列和 Feature Flag 回滚没有回归。

专项筛选共 14/14 通过。

## 性能结果

BenchmarkDotNet 每个 invocation 执行 64 次，结果按单次操作折算：

| 方法 | Mean | 99.9% CI | StdDev | Allocated |
| --- | ---: | ---: | ---: | ---: |
| `LegacyDescriptorBoundary` | 0.556 ns | 0.530～0.582 ns | 0.024 ns | 0 B |
| `SingleWriterLeaseBoundary` | 13.611 ns | 11.856～15.367 ns | 1.642 ns | 0 B |
| `SingleWriterLeaseWithSixteenGuards` | 38.196 ns | 34.313～42.079 ns | 3.442 ns | 0 B |

单租约进入/退出增加约 13 ns；同一租约内连续 16 次守卫总成本约 38 ns。所有组均为 0 B。租约组的多峰值 `3.5`，BenchmarkDotNet 报告双峰分布；因此这里只确认数量级和零分配，不把比例解释为整服性能变化。

## 指标

| 指标 | 类型 | 标签 | 用途 |
| --- | --- | --- | --- |
| `lyomir2.world.shards.write_leases` | Counter | `shard` | 验证地图工作确实进入单写者边界 |
| `lyomir2.world.shards.write_ownership.violations` | Counter | `shard`、`operation` | 定位池外或错误线程并发写 |

线程 ID 只出现在异常诊断，不进入指标标签。

## 复现命令

```powershell
dotnet test .\GameSvr.ScriptCompatibilityTests\GameSvr.ScriptCompatibilityTests.csproj `
  -c Release --no-restore `
  --filter "FullyQualifiedName~Phase3MapShardWriteOwnershipTests|FullyQualifiedName~MapShardWorkerPoolTests|FullyQualifiedName~M3MapShardPocAcceptanceTests"

dotnet run --project .\Performance\Benchmarks\Performance.Benchmarks.csproj `
  -c Release --no-build -- `
  --filter '*Phase3MapShardWriteOwnershipBenchmarks*' `
  --inProcess --iterationCount 15 --warmupCount 10
```

## 完整验证

- 地图单写者、Worker PoC 与 M3 专项：14/14 通过。
- Robot.Core：128/128 通过。
- GameSvr.Simulation：135/135 通过。
- GameSvr.ScriptCompatibility：2,259/2,259 通过。
- `LyoMir2.sln` Release：0 warning / 0 error。
- Markdown、C#、UTF-8/BOM/U+FFFD/CRCRLF、`git diff --check` 与禁改目录：通过。

## 未完成边界

本项只关闭“每分片只允许一个逻辑写者，消除分片内绝大多数锁”：对进入 Worker 池的所有逻辑分片保持单 Worker 串行执行，对地图分片额外建立域对象级硬写租约。旧串行世界阶段仍是明确兼容边界；完整世界迁移、固定 Worker 扩大覆盖、工作窃取、跨分片消息、跨图事务和全局服务分离继续保持未完成。