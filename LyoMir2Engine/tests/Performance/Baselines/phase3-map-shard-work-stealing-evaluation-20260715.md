# Phase 3 地图分片工作窃取评估报告

- 日期：2026-07-15
- 对照基线提交：`c5fd733d`（Phase 3 固定地图分片 Worker 池）
- 配置：Release，Windows 11 10.0.26200.8875，Intel Core i9-9900（8C/16T），.NET 8.0.28，X64 RyuJIT，Concurrent Workstation GC
- 设计：`docs/Architecture/ADR/ADR-0118-phase3-map-shard-work-stealing-evaluation.md`
- 审计结果：`tests/Performance/Results/map-shard-work-stealing-audit-20260715.json`
- 原始基准：`tests/Performance/Results/phase3-map-shard-work-stealing-evaluation-benchmark-20260715.txt`

## 结论

已完成工作窃取的量化评估，但当前不启用生产工作窃取：

- 固定稳定亲和性仍是默认且唯一生产路径；
- 只有持续窗口同时满足工作量、独立分片数、Worker 倾斜和非单热点门槛时，才产生 `CandidateForCanary` 建议；
- 建议不会自动切换调度器；未来如需实现，必须另行提供默认关闭 Feature Flag、确定性回放和回滚；
- 同一分片单写者是不可放宽的安全边界。

## 评估门槛

| 门槛 | 默认值 | 目的 |
| --- | ---: | --- |
| 最少工作项 | 256 | 排除短窗口噪声 |
| 最少总忙碌时间 | 1,000 ms | 排除无业务量窗口 |
| 每 Worker 最少独立分片 | 2 | 确认存在可移动工作 |
| 最大/平均 Worker 忙碌比 | 1.5 | 只处理显著倾斜 |
| 最大单分片忙碌占比 | ≤25% | 阻止把不可拆单热点误判为可窃取 |

## 可复现审计

`--map-shard-work-stealing-audit` 生成三个场景：

| 场景 | 结果 | 原因 |
| --- | --- | --- |
| `balanced` | `KeepStableAffinity` | Worker 负载比为 1，窃取没有收益 |
| `movable-skew` | `CandidateForCanary` | 多个独立分片集中在 Worker 0，负载比超过 1.5 且无单热点 |
| `single-hot-shard` | `KeepStableAffinity` | 单分片占总忙碌 70%，不能并发写 |

审计只输出建议，不改生产调度器。JSON 中明确记录安全边界和全部原始观测。

## 正确性门禁

`Phase3MapShardWorkStealingEvaluationTests` 覆盖：

1. 均衡窗口保持稳定亲和性；
2. 多独立分片倾斜成为灰度候选；
3. 单热点即使倾斜也拒绝工作窃取；
4. 样本不足时不建议调度器变更；
5. CLI 输出三类决策并确认生产池仍无 `TrySteal` 路径。

既有 `SameMapNeverHasMoreThanOneWriterAcrossConcurrentTicks` 继续以 8 个并发调用者、64 个 Tick 验证同一地图最大写者数为 1。

## 性能结果

64 个分片观测的 BenchmarkDotNet 结果：

| 方法 | Mean | 99.9% CI | StdDev | Allocated |
| --- | ---: | ---: | ---: | ---: |
| `LegacyMaximumWorkerLoadOnly` | 179.6 ns | 138.2～221.0 ns | 38.7 ns | 0 B |
| `EvaluateBalancedWindow` | 4.025 us | 3.100～4.951 us | 0.866 us | 4,744 B |
| `EvaluateSkewedWindow` | 4.112 us | 3.174～5.050 us | 0.878 us | 4,744 B |

完整评估约 4 us/窗口并分配 4,744 B，必须作为低频遥测/审计操作，禁止每 Tick 调用。基准分布区间较宽，只用于数量级与分配边界，不声称热路径收益。

## 复现命令

```powershell
dotnet run --project .\Performance\LoadTests\Performance.LoadTests.csproj `
  -c Release --no-build -- `
  --map-shard-work-stealing-audit `
  --output .\Performance\Results\map-shard-work-stealing-audit-20260715.json

dotnet run --project .\Performance\Benchmarks\Performance.Benchmarks.csproj `
  -c Release --no-build -- `
  --filter '*Phase3MapShardWorkStealingEvaluationBenchmarks*' `
  --inProcess --iterationCount 15 --warmupCount 10
```

## 完整验证

- 工作窃取评估、固定 Worker 与同图单写专项：13/13 通过。
- Robot.Core：128/128 通过。
- GameSvr.Simulation：135/135 通过。
- GameSvr.ScriptCompatibility：2,267/2,267 通过。
- `LyoMir2.sln` Release：0 warning / 0 error。
- JSON、Markdown、C#、UTF-8/BOM/U+FFFD/CRCRLF、`git diff --check` 与禁改目录：通过。

## 未完成边界

本项关闭的是“可评估工作窃取，但同一分片同一时刻绝不能被并发写入”：评估能力和门槛已完成，结论为当前保持稳定亲和性。生产工作窃取执行器并未实现、也未被伪装为已启用；跨分片命令、跨图事务和过载降级继续保持未完成。