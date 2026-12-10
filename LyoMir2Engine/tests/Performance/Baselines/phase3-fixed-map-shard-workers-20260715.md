# Phase 3 固定地图分片 Worker 池验证报告

- 日期：2026-07-15
- 对照基线提交：`09ef385b`（Phase 3 地图分片单写者）
- 配置：Release，Windows 11 10.0.26200.8875，Intel Core i9-9900（8C/16T），.NET 8.0.28，X64 RyuJIT，Concurrent Workstation GC
- 设计：`docs/Architecture/ADR/ADR-0117-phase3-fixed-map-shard-workers.md`
- 原始基准：`tests/Performance/Results/phase3-fixed-map-shard-workers-benchmark-20260715.txt`

## 完成范围

- Worker 数组和后台线程只按 `MapShardWorkerPoolOptions.WorkerCount` 在池构造时创建一次。
- 地图或副本只作为工作项和稳定归属进入固定 Worker，不创建每地图线程、Timer 或长期 Task。
- 每 Worker 使用单读有界 Channel；队列容量、Worker 数和 Tick 超时均有环境变量配置及边界校验。
- 同一分片稳定绑定 Worker，同一 Tick 重复分片在入队前拒绝，跨 Tick 并发调用仍保持同图单写。
- `Dispose` 完成写端并等待所有固定 Worker 停止；`LiveWorkerCount` 和 `lyomir2.world.shards.workers.active` 可直接验证生命周期平衡。
- 生产真实门地图批次继续在 Feature Flag 下使用该池；少于 2 张地图时保持串行，避免小批次纯调度成本。

## 正确性与容量门禁

新增 `Phase3FixedMapShardWorkerTests`：

1. 512 张地图、512 个稳定分片只复用 4 个配置 Worker；
2. 实际执行线程名称只有 `MapShardWorker-0..3`，线程数不会随地图增长；
3. 池停止后 `LiveWorkerCount` 回到 0；
4. `workers.active` 对 3 个 Worker 产生 3 次 `+1` 和 3 次 `-1`，标签仅为有限 Worker 索引；
5. 静态门禁确认线程只在配置 Worker 循环创建，生产 `ProcessMapDoor` 不创建线程。

连同既有 Worker、M3 和单写者回归，专项 17/17 通过。

## 性能结果

BenchmarkDotNet 使用预创建工作项和 4 个固定 Worker，结果按单分片折算：

| 方法 | Mean | 99.9% CI | StdDev | Allocated |
| --- | ---: | ---: | ---: | ---: |
| `LegacySequentialDescriptorBoundary` | 1.913 ns | 1.572～2.254 ns | 0.319 ns | 0 B |
| `FixedFourWorkersDispatch512Shards` | 957.079 ns | 936.709～977.448 ns | 19.053 ns | 150 B |
| `FixedFourWorkersDispatch64Shards` | 1.038 us | 1.021～1.055 us | 15.234 ns | 158 B |

该基准的工作项为空，测量的是纯分配、入队、线程唤醒、单写者租约、指标和 Tick 汇合成本。它用于确定“不要为小批次盲目并行”的边界，不用于声称业务吞吐提升。512 分片批次比 64 分片批次的单分片摊销低约 7.8%，但仍有约 150 B/分片托管分配，作为后续调度热路径优化基线保留。

## 指标与背压

| 指标 | 类型 | 标签 | 用途 |
| --- | --- | --- | --- |
| `lyomir2.world.shards.workers.active` | UpDownCounter | `worker` | 核对固定 Worker 启停平衡 |
| `lyomir2.world.shards.assigned` | Counter | `worker` | 观察分片到有限 Worker 的分布 |
| `lyomir2.world.shards.queue.depth` | Histogram | 无 | 观察有界队列压力 |
| `lyomir2.world.shards.work.rejected` | Counter | `shard` | 队列满时显式拒绝 |
| `lyomir2.world.shards.tick.timeouts` | Counter | 无 | Tick 汇合超时 |

## 复现命令

```powershell
dotnet test .\GameSvr.ScriptCompatibilityTests\GameSvr.ScriptCompatibilityTests.csproj `
  -c Release --no-restore `
  --filter "FullyQualifiedName~Phase3FixedMapShardWorkerTests|FullyQualifiedName~MapShardWorkerPoolTests|FullyQualifiedName~Phase3MapShardWriteOwnershipTests|FullyQualifiedName~M3MapShardPocAcceptanceTests"

dotnet run --project .\Performance\Benchmarks\Performance.Benchmarks.csproj `
  -c Release --no-build -- `
  --filter '*Phase3FixedMapShardWorkerPoolBenchmarks*' `
  --inProcess --iterationCount 15 --warmupCount 10
```

## 完整验证

- 固定 Worker、单写者、Worker PoC 与 M3 专项：17/17 通过。
- Robot.Core：128/128 通过。
- GameSvr.Simulation：135/135 通过。
- GameSvr.ScriptCompatibility：2,262/2,262 通过。
- `LyoMir2.sln` Release：0 warning / 0 error。
- Markdown、C#、UTF-8/BOM/U+FFFD/CRCRLF、`git diff --check` 与禁改目录：通过。

## 未完成边界

本项只关闭“固定数量 Worker 执行多个分片，不为每张地图创建永久线程”。生产门维护已真实使用固定池，但完整玩家、怪物、NPC、脚本世界仍未迁入；工作窃取、跨分片消息、跨图接管、全局状态服务化和过载降级继续保持未完成。