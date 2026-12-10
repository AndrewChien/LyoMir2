# Phase 3 世界 Tick 保序阶段拆分验证报告

- 日期：2026-07-15
- 对照基线提交：`56df62ca`（Phase 2 网关网络压力门禁）
- 配置：Release，Windows 11 10.0.26200.8655，Intel Core i9-9900（8C/16T），.NET 8.0.28，X64 RyuJIT，Concurrent Workstation GC
- 设计：`docs/Architecture/ADR/ADR-0113-phase3-world-tick-stage-split.md`

## 完成范围

| 阶段 | 当前生产职责 |
| --- | --- |
| Inputs | 脚本重载完成项、世界输入、AI 运行态快照 |
| Movement | 玩家对象兼容 Facade、玩家 ECS 投影 |
| Ai | 怪物对象兼容 Facade、AI 调度、怪物 ECS 影子 |
| Combat | 玩家、怪物、商人、NPC 各自产生后的四次有序 drain |
| Buff | 对象运行前推进紧凑 Buff 调度器 |
| Scripts | 商人、NPC、任务、事件、延迟脚本 |
| StructuralChanges | Tick 前 ECS 水合与刷怪预算、Tick 后世界对象结构变化 |
| InterestManagement | 可见性网格维护、地图门 |
| Outputs | 有界世界输出 drain |
| Snapshots | 输出后提交两类 ECS Authority，形成下一 Tick 权威状态 |

新阶段使用十个固定 Histogram 名，不引入实体、地图、角色或脚本动态 tag。旧九类 `world.system.*` 指标继续记录，现有采集兼容不变。

## 保序门禁

`Phase3WorldTickStageTests` 实际构造 `UserEngine` 并执行一个空世界 Tick。`MeterListener` 只监听新阶段，精确取得 16 个 scope：结构准备、Buff、输入、移动、玩家战斗、AI、怪物战斗、三段脚本及两次穿插战斗、结构提交、兴趣管理、输出、快照。十个枚举值全部存在。

第二个契约测试按源码出现顺序固定 26 个生产调用，从刷怪预算/ECS 水合到四次 Combat drain、脚本、可见性、输出和两类 Authority 提交；这能阻止后续“整理代码”时静默改变 Buff、战斗或提交顺序。同时断言旧 Humans/Monsters/Merchants/Npcs scope 及旧 instrument 仍存在。

## 遥测成本

BenchmarkDotNet 使用 InProcessEmitToolchain、10 次预热、15 次测量，每次 invocation 执行 64 个模拟 Tick，表格已按 `OperationsPerInvoke=64` 折算为每 Tick：

| 方法 | Scope/Tick | Mean | 99.9% CI | StdDev | Allocated |
| --- | ---: | ---: | ---: | ---: | ---: |
| `LegacyOwnerStageTelemetry` | 9 | 334.258 ns | 329.469～339.046 ns | 4.245 ns | 0 B |
| `LegacyPlusSystemStageTelemetry` | 25 | 1.087 us | 0.946～1.228 us | 0.132 us | 0 B |

新增 16 个 scope 的差值约 752.4 ns/Tick，分配不变。旧组有 1 个高值离群点被 BDN 移除；新组 MValue 2.67，结果只用于遥测固定成本和 0 B 验证，不用于宣称世界模拟性能提升。

## 复现命令

```powershell
dotnet test .\GameSvr.ScriptCompatibilityTests\GameSvr.ScriptCompatibilityTests.csproj `
  -c Release --no-restore `
  --filter 'FullyQualifiedName~Phase3WorldTickStageTests'

dotnet run --project .\Performance\Benchmarks\Performance.Benchmarks.csproj `
  -c Release --no-build -- `
  --filter '*Phase3WorldTickStageBenchmarks*' `
  --inProcess --warmupCount 10 --iterationCount 15
```

## 未完成边界

- `Movement` 和 `Ai` 仍包裹旧对象兼容 Facade；本项建立可测调度边界，不虚构内部所有逻辑已按纯 ECS System 拆开。
- 新 Histogram 记录每个分段；下一项才实现每 Tick 的阶段累计预算、告警和长期吞占防护。
- 地图/副本分片、单写者、固定 Worker、跨图和全局服务仍按后续条目独立验收。

因此本项只关闭“将 Tick 拆成输入、移动、AI、战斗、Buff、脚本、结构变更、兴趣管理、输出、快照阶段”。

## 完整验证

- 阶段专项：2/2 通过。
- Buff、战斗、可见性、世界命令缓冲受影响组合：49/49 通过。
- Phase 2 压力清单历史契约修复组合：4/4 通过。
- Robot.Core：128/128 通过。
- GameSvr.Simulation：135/135 通过。
- GameSvr.ScriptCompatibility：2,246/2,246 通过。中间一轮对象池零分配断言受并行进程噪声影响记录 4,808 B；与阶段专项组合重跑为 0 B，随后完整第三轮全过。
- `LyoMir2.sln` Release：0 warning / 0 error。
- 生产调用顺序、旧指标兼容、十类新指标、UTF-8/BOM/U+FFFD/CRCRLF、Markdown、`git diff --check` 与禁改目录审计：通过。
