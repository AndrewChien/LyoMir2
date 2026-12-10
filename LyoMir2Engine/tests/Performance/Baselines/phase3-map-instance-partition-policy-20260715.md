# Phase 3 地图/实例优先分片与区域评估验证报告

- 日期：2026-07-15
- 对照基线提交：`9c4a962a`（Phase 3 世界 Tick 阶段预算）
- 配置：Release，Windows 11 10.0.26200.8875，Intel Core i9-9900（8C/16T），.NET 8.0.28，X64 RyuJIT，Concurrent Workstation GC
- 设计：`docs/Architecture/ADR/ADR-0115-phase3-map-instance-partition-policy.md`
- 地图审计：`tests/Performance/Results/map-partition-audit-20260715.json`
- 原始基准：`tests/Performance/Results/phase3-map-shard-partition-policy-benchmark-20260715.txt`

## 完成范围

- `MapShardWorkItem.ForMap` 不再直接使用裸地图名，统一使用缓存 `MapShardDescriptor`。
- 普通地图与同模板副本通过 server/map/instance 三元组区分，权威身份继续使用地图对象引用。
- 描述符发布后禁止修改实例 ID；稳态读取无锁、0 B。
- 区域分片必须先满足超大地图几何阈值，再满足持续实体数或地图 Tick P99；未满足时明确记录等待原因。
- 即使成为区域候选，缺少 Transform、MovementIntent、CollisionOccupancy、TargetGeneration、VisibilityState、SourceTick、Sequence 幽灵边界契约时也固定 `RegionExecutionReady=false`。
- 新增可发布的 `--map-partition-audit`，只读地图头部并输出 JSON，不创建世界对象图或后台线程。

## 当前地图数据结论

从当前部署目录读取 572 张 `.map`：

| 排名 | 地图 | 尺寸 | 格数 | 默认状态 | 128 格区域 |
| ---: | --- | ---: | ---: | --- | ---: |
| 1 | `3.map` | 1000×800 | 800,000 | 等待持续负载证据 | 8×7 |
| 2 | `5.map` | 800×800 | 640,000 | 等待持续负载证据 | 7×7 |
| 3 | `0.map` | 700×700 | 490,000 | 地图/实例单分片 | 1×1 |
| 4～5 | `1.map`、`2.map` | 600×600 | 360,000 | 地图/实例单分片 | 1×1 |

默认 524,288 格阈值下只有 2/572（0.35%）进入几何评估，没有真实持续实体数或逐地图 Tick P99 输入，因此区域候选 0、可执行区域分片 0。结论是继续以地图/实例为首选粒度，不为绝大多数地图承担幽灵同步成本。

## 功能门禁

`Phase3MapShardPartitionPolicyTests` 覆盖：

1. 默认/环境变量阈值和边界校验；
2. 普通地图、同模板不同实例的稳定且互异 ShardId；
3. 生产 `MapShardWorkItem.ForMap` 使用实例描述符，发布后实例 ID 不可变；
4. 普通地图即使负载高也不进入区域评估；
5. 1000×800 超大地图先等待持续负载，达到阈值后仍因幽灵边界契约阻断；
6. 合成地图文件验证审计命令只读 4 B 头部、跳过坏文件并正确输出候选与 GhostRequirements。

既有 MapShardWorkerPool/M3 验收继续验证两地图并行、同图单写、固定 Worker、有界队列、异常恢复和 Feature Flag 回滚。

## 性能结果

BenchmarkDotNet 每次 invocation 处理 64 张地图，表格按单图折算：

| 方法 | Mean | 99.9% CI | StdDev | Allocated |
| --- | ---: | ---: | ---: | ---: |
| `LegacyMapNameIdentity` | 0.659 ns | 0.554～0.764 ns | 0.093 ns | 0 B |
| `CachedMapOrInstanceDescriptor` | 1.206 ns | 1.091～1.320 ns | 0.101 ns | 0 B |
| `PartitionAndRegionEvaluation` | 32.264 ns | 26.120～38.408 ns | 5.446 ns | 0 B |

缓存描述符固定增加约 0.547 ns/图且不分配；区域评估不是每实体/Tick 热循环，完整成本约 32 ns/图。基线极短且三组 99.9% 区间和离群点，报告不把比例解释为整服性能回退。

## 复现命令

```powershell
dotnet run --project .\Performance\LoadTests\Performance.LoadTests.csproj `
  -c Release --no-build -- `
  --map-partition-audit `
  --map-dir 'G:\DotnetGames\LyoMir2\Build\Mir200\Map' `
  --output .\Performance\Results\map-partition-audit-20260715.json

dotnet run --project .\Performance\Benchmarks\Performance.Benchmarks.csproj `
  -c Release --no-build -- `
  --filter '*Phase3MapShardPartitionPolicyBenchmarks*' `
  --inProcess --iterationCount 15 --warmupCount 10
```

## 完整验证

- 地图分区策略、Worker PoC 与 M3 专项：14/14 通过。
- Robot.Core：128/128 通过。
- GameSvr.Simulation：135/135 通过。
- GameSvr.ScriptCompatibility：2,254/2,254 通过。
- `LyoMir2.sln` Release：0 warning / 0 error。
- 地图审计 JSON、Markdown、C#、UTF-8/BOM/U+FFFD/CRCRLF、`git diff --check` 与禁改目录审计：通过。

## 未完成边界

本项只关闭“优先按地图/副本分片；超大地图再评估区域分片及边界幽灵数据”。完整世界单写者、固定 Worker 扩大迁移、工作窃取、跨分片消息、跨图接管和全局服务仍未完成，不提前勾选。