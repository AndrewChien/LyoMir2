# 目标地图分片生产验收报告

- 日期：2026-07-16
- 设计：`docs/Architecture/ADR/ADR-0165-target-map-shard-production.md`
- 边界清单：`docs/Architecture/Inventories/TargetMapShardProductionBoundary.json`
- 运维：`docs/Architecture/MapShardProductionRunbook.md`
- 原始基准：`tests/Performance/Results/target-map-shard-production-benchmark-20260716.txt`、`.csv`、`.md`

## 生产迁移范围

生产 `Authority` 模式将已就绪玩家、旧怪物扫描、Monster AI Authority due 批次、单图刷怪、商人、任务 NPC 和地图门按真实 `Envirnoment` 分组，交给固定 Worker 与地图写租约执行。玩家登录/登出、阶段屏障、全局刷怪选择、AI 调度器提交、全局任务/事件、持久化交接、输出和快照继续由协调线程负责。

跨图 `SpaceMove`、跨图刷怪、商人注册和魔法事件注册不在 Worker 递归修改目标地图或全局列表，而是提交下一 Tick Inputs 吸收的有界世界领域命令。普通地图事件使用容量 65,536 的并发注册队列，由单消费者按全局序号归并；队列满时事件关闭并移出注册表。

## 行为验收

- 两张独立地图上的真实玩家、怪物、商人和任务 NPC override `Run` 均在不同 `MapShardWorker-*` 线程并发执行，且各自持有正确地图写租约。
- Monster AI `Authority` 的两张地图 due 批次同样进入各自 Worker，不退回协调线程串行执行。
- 同一地图跨 64 个并发 Tick 的最大写者数始终为 1；同 Tick 重复地图在入队前拒绝。
- 真实玩家在 Worker 中发起跨图时，源/目标地图均不立即变化且只产生 1 条领域命令；协调阶段消费后源格移除、目标格加入、积压归零。
- `Disabled` 通过真实玩家阶段执行旧串行 `Run`，调用线程为协调线程，Worker 数和分片归属均为 0。
- 事件并发注册按全局注册顺序的逆序执行，保持旧的新事件优先语义；小容量测试严格拒绝第 `capacity+1` 个事件。
- Worker 队列满载显式抛出含“队列已满”的失败；释放阻塞工作后已排队工作只执行 1 次，`Dispose` 后 live worker 和队列深度均为 0。
- 相同根种子与地图分片的随机序列一致，不同地图序列不同；共享脚本预算跨 Worker 只累计一份耗时和事件上限。

## 同配置性能数据

BenchmarkDotNet v0.15.8，Windows 11 10.0.26200.8875，Intel Core i9-9900（8C/16T），.NET 8.0.28，X64 RyuJIT，Concurrent Workstation GC，Release，InProcess，8 次预热、12 次测量。

两条路径复用同一批 4 张地图、每图 8,192 个真实 `AnimalObject` 子类和完全相同的工作；每个 `Run` 执行 128 次整数混合。串行逐图执行，Authority 使用 4 个固定 Worker、稳定亲和、地图写租约、Tick 汇合和现有指标。

| 路径 | Mean | 99.9% CI | StdDev | Ratio | Allocated/Tick |
| --- | ---: | ---: | ---: | ---: | ---: |
| `LegacySerialFourMapActors` | 7.607 ms | 7.237～7.978 ms | 0.2895 ms | 1.00 | 0 B |
| `AuthorityFourWorkersFourMapActors` | 2.128 ms | 1.687～2.568 ms | 0.3439 ms | 0.28 | 2,042 B |

代表性 CPU 负载下 Authority 均值下降约 72.0%。分片数据 MValue 为 2.5，99.9% 区间宽于串行；这反映线程唤醒、调度和同机噪声，不能隐藏。新路径也新增约 2 KiB/Tick 调度分配。该结果证明多张独立繁忙地图可利用多核，不证明单热点地图可扩展，也不外推真实在线整服吞吐、GC 或 P99。

## 有界性、指标与回滚

- 固定 Worker 数不随地图增长；每 Worker 队列、世界领域命令、事件注册和每 Tick drain 都有硬上限。
- 队列拒绝、Tick 超时、写租约违约、Worker active/停止超时和世界命令拒绝均有指标或错误日志。
- `LYOMIR2_MAP_SHARD_MODE=Disabled` 是完整旧对象阶段回滚；专项验证实际执行旧路径且不创建 Worker。
- 单热点地图保持单写，使用阶段预算、地图活动降频、全局过载保护和显式回滚，不引入未经证明的同图多写。

## 限制

本轮是可重复 headless 行为验收和同机代表性基准，不是 24 小时生产长稳，也没有建立真实 Socket 客户端、真实数据库故障或重启恢复环境。上述最终验收项继续保持未勾选；本报告不会用进程内测试代替它们。

## 全量验收

2026-07-16 在同一 Release 工作树执行：

- `Robot.Core.Tests`：128/128 通过；
- `GameSvr.Simulation.Tests`：153/153 通过；
- `GameSvr.ScriptCompatibilityTests`：2435/2435 通过；
- `dotnet build .\LyoMir2.sln -c Release --no-restore --nologo`：0 warning / 0 error。

新增四个生产锁站点均接入规范 `LockDiagnostics` 包装；锁分类清单同步为 416 个站点、101 个组，锁分类与锁内外调专项 2/2 通过。

## 复现命令

```powershell
dotnet test .\Robot.Core.Tests\Robot.Core.Tests.csproj `
  -c Release --no-restore --nologo

dotnet test .\GameSvr.Simulation.Tests\GameSvr.Simulation.Tests.csproj `
  -c Release --no-restore --nologo

dotnet test .\GameSvr.ScriptCompatibilityTests\GameSvr.ScriptCompatibilityTests.csproj `
  -c Release --no-restore --nologo

dotnet build .\LyoMir2.sln -c Release --no-restore --nologo

dotnet test .\GameSvr.ScriptCompatibilityTests\GameSvr.ScriptCompatibilityTests.csproj `
  -c Release --no-restore --nologo `
  --filter "FullyQualifiedName~TargetArchitectureMapShardProductionAcceptanceTests|FullyQualifiedName~TargetArchitectureMapShardEventBoundaryTests|FullyQualifiedName~MapShardWorkerPoolTests|FullyQualifiedName~RandomStreamProductionTests|FullyQualifiedName~ScriptExecutionBudgetTests"

dotnet run --project .\Performance\Benchmarks\Performance.Benchmarks.csproj `
  -c Release --no-build -- `
  --filter '*TargetMapShardProductionBenchmarks*' `
  --inProcess --iterationCount 12 --warmupCount 8
```
