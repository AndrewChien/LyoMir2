# Phase 3 有界分片间命令与事件验证报告

- 日期：2026-07-15
- 对照基线提交：`dd248832`（Phase 3 地图分片工作窃取评估）
- 配置：Release，Windows 11 10.0.26200.8875，Intel Core i9-9900（8C/16T），.NET 8.0.28，X64 RyuJIT，Concurrent Workstation GC
- 设计：`docs/Architecture/ADR/ADR-0119-phase3-bounded-shard-messages.md`
- 原始基准：`tests/Performance/Results/phase3-shard-message-bus-benchmark-20260715.txt`

## 完成范围

- 新增通用 `ShardMessageHeader`，固定包含命令/事件类型、来源分片、目标分片、来源 Tick、目标 `EntityId(index + generation)` 和路由顺序号。
- 新增结构体 payload 的 `ShardMessage<TPayload>`，不允许跨边界携带地图/ECS 可变对象。
- 新增预注册 `ShardMessageBus<TPayload>`：最大目标、每目标来源、每目标容量均固定；目标使用预分配环形数组。
- 每 source-target 路由成功消息从 sequence 1 连续递增；未注册、满队列或序号耗尽明确拒绝。
- 目标 Tick 可限制最大消费数；未来 Tick 延迟，陈旧 generation 丢弃，单目标并发消费者立即失败。
- 处理器在收件箱锁外执行，避免业务回调造成递归锁和长临界区。
- 跨图请求通过 `ToMessageHeader` 接入同一元数据契约，序号改为必须大于 0。

## 正确性门禁

`ShardMessageBusTests` 共 5 项：

1. command/event 都携带来源 Tick、目标分片、完整 generation 和连续 sequence；
2. 陈旧 generation 不交付，未来 Tick 保留到目标 Tick；
3. 目标数、路由数和收件箱容量硬上限生效，满载拒绝且不分配序号；
4. 8 个并发生产者发布 400 条同路由消息，消费序号严格为 1～400；
5. 同一目标同一时刻只允许一个逻辑消费者。

跨图协调器既有 8/8 回归继续验证成功、失败回滚、幂等和来源顺序。

## 性能结果

BenchmarkDotNet 每次执行 64 条消息，按单消息折算：

| 方法 | Mean | 99.9% CI | StdDev | Allocated |
| --- | ---: | ---: | ---: | ---: |
| `LegacyConstructMetadataOnly` | 0.302 ns | 0.257～0.348 ns | 0.041 ns | 0 B |
| `PublishAndDrainBoundedRoute` | 503.347 ns | 484.433～522.261 ns | 17.692 ns | 0 B |

完整发布/消费路径约 0.5 us/消息且稳态 0 B。它包含两次注册表查找、锁诊断、队列操作、序号、Tick/generation 校验和处理器调用；基线接近测量下限，比例不外推为整服性能。

## 容量与可观测状态

`ShardMessageBusMetrics` 暴露：

- 注册目标/路由数；
- 当前 pending 与总容量；
- published/rejected/delivered/stale/deferred 累计值。

指标快照是低频操作并允许分配；发布/消费热路径不读取快照。

## 复现命令

```powershell
dotnet test .\GameSvr.Simulation.Tests\GameSvr.Simulation.Tests.csproj `
  -c Release --no-restore `
  --filter 'FullyQualifiedName~ShardMessageBusTests'

dotnet test .\GameSvr.ScriptCompatibilityTests\GameSvr.ScriptCompatibilityTests.csproj `
  -c Release --no-restore `
  --filter 'FullyQualifiedName~CrossMapTransferCoordinatorTests'

dotnet run --project .\Performance\Benchmarks\Performance.Benchmarks.csproj `
  -c Release --no-build -- `
  --filter '*Phase3ShardMessageBusBenchmarks*' `
  --inProcess --iterationCount 15 --warmupCount 10
```

## 完整验证

- 分片消息专项：5/5 通过。
- 跨图协调回归：8/8 通过。
- Robot.Core：128/128 通过。
- GameSvr.Simulation：140/140 通过。
- GameSvr.ScriptCompatibility：2,267/2,267 通过。
- `LyoMir2.sln` Release：0 warning / 0 error。
- Markdown、JSON、CSV、C#、项目文件、UTF-8/BOM/U+FFFD/CRCRLF、`git diff --check` 与禁改目录：通过。

## 未完成边界

本项关闭“分片间交互使用包含来源 Tick、目标、实体 generation、顺序号的命令/事件”的基础设施与现有跨图元数据接入。完整旧世界尚未全部改为该总线；跨图五阶段生产接管、全局服务分离和过载降级继续保持未完成。