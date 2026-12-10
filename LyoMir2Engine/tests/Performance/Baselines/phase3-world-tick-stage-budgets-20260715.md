# Phase 3 世界 Tick 阶段累计预算验证报告

- 日期：2026-07-15
- 对照基线提交：`073d6db1`（Phase 3 世界 Tick 阶段拆分）
- 配置：Release，Windows 11 10.0.26200.8875，Intel Core i9-9900（8C/16T），.NET 8.0.28，X64 RyuJIT，Concurrent Workstation GC
- 设计：`docs/Architecture/ADR/ADR-0114-phase3-world-tick-stage-budgets.md`
- 原始基准输出：`tests/Performance/Results/phase3-world-tick-stage-budget-benchmark-20260715.txt`

## 完成范围

- 生产 Tick 的 16 个保序 scope 全部接入同一个 `WorldTickStageBudgetTracker`，按十类阶段在 Tick 末累计验收。
- 默认十阶段预算总和为 20 ms，并允许按阶段微秒级环境变量覆盖。
- 连续超预算默认 5 Tick 后形成持续违约，按阶段独立 5 秒冷却输出告警；恢复到预算内立即清零连续计数。
- 发布预算上限、利用率、单 Tick 超限和持续违约四类指标；阶段 tag 固定为十个低基数值。
- `LYOMIR2_WORLD_STAGE_BUDGETS=0/false/off` 可关闭累计判断和告警，不改变世界逻辑或恢复网络线程直写。
- 无队列、后台线程、Timer、池化租约或新对象图所有权。

## 累计与持续违约门禁

`Phase3WorldTickStageBudgetTests` 使用 1 ms Combat 预算，把同一 Tick 的两个 0.6 ms 分段累计为 1.2 ms；第一个违约 Tick 不告警，连续第二个违约 Tick才形成事件。随后一个 0.4 ms Tick 会清零连续计数，再次连续两次违约才生成第二个事件。

指标测试通过 `MeterListener` 验证十个预算上限全部发布、Combat 利用率为 150%、单 Tick 超限和持续违约 Counter 各增加一次。源码契约同时锁定 16 个生产 scope 都传入 Tracker，并检查预算总开关、Inputs 预算和持续阈值环境变量。

## 遥测成本

BenchmarkDotNet 使用 InProcessEmitToolchain、10 次预热、15 次测量，每次 invocation 执行 64 个模拟 Tick，结果按每 Tick 折算：

| 方法 | Scope/Tick | Mean | 99.9% CI | StdDev | Allocated |
| --- | ---: | ---: | ---: | ---: | ---: |
| `LegacyOwnerStageTelemetry` | 9 | 414.943 ns | 354.961～474.924 ns | 56.107 ns | 0 B |
| `LegacyPlusSystemStageTelemetry` | 25 | 1.275 us | 1.164～1.386 us | 0.104 us | 0 B |
| `SystemStageTelemetryWithCumulativeBudgets` | 25 + Tick 汇总 | 1.263 us | 1.114～1.412 us | 0.139 us | 0 B |

预算组与无预算的新阶段组 99.9% 区间重叠，差值约 -12.2 ns 属于测量噪声，不能宣称更快。最终门禁结论是预算累计未产生可分辨的附加成本，并保持 0 B。开发中发现 `Enum.GetValues` 会造成每 Tick 64 B，最终实现已改为固定十槽索引循环后再采集本报告数据。

## 复现命令

```powershell
dotnet test .\GameSvr.ScriptCompatibilityTests\GameSvr.ScriptCompatibilityTests.csproj `
  -c Release --no-build `
  --filter 'FullyQualifiedName~Phase3WorldTickStageBudgetTests|FullyQualifiedName~Phase3WorldTickStageTests'

dotnet run --project .\Performance\Benchmarks\Performance.Benchmarks.csproj `
  -c Release --no-build -- `
  --filter '*Phase3WorldTickStageBenchmarks*' `
  --inProcess --iterationCount 15 --warmupCount 10

dotnet build .\LyoMir2.sln -c Release --no-restore
```

## 完整验证

- 阶段预算与阶段拆分专项：5/5 通过。
- Robot.Core：128/128 通过。
- GameSvr.Simulation：135/135 通过。
- GameSvr.ScriptCompatibility：2,249/2,249 通过。
- `LyoMir2.sln` Release：0 warning / 0 error。
- C#、Markdown、`.gitignore`、UTF-8/BOM/U+FFFD/CRCRLF、`git diff --check` 与禁改目录审计：通过。

## 未完成边界

本项只关闭“每阶段设置预算与指标，禁止单个系统长期吞掉整个 Tick”。地图分片、单写者 Worker、跨图事务和全局服务解耦仍未完成，不在本报告中提前勾选；整服吞吐、CPU、GC 和 P99 最终目标也继续保持未完成。