# M11 共享 Robot.Core 权威化与旧路径退役验证

- 日期：2026-07-14
- 候选工作树基线：`4422203945d76871aa6903d2e8de72cebc3a92cd`
- 配置：Release，Windows 10.0.26200，Intel i9-9900，16 逻辑处理器，.NET 8.0.28，Workstation GC
- 设计：`docs/Architecture/ADR/ADR-0096-m11-authoritative-robot-core-retirement.md`

## 结构前后对照

对照使用同一候选工作树的父提交和当前源码，不把测试存在当作生产迁移完成。

| 指标 | M11 前 | M11 后 | 结果 |
| --- | ---: | ---: | --- |
| 退役生产符号引用 | 30 | 0 | rollout、兼容指标、旧世界输入和无预算回退均移除 |
| `src/GameSvr/RobotPlay` C# 行数 | 9,174 | 6,610 | 删除 2,564 行重复/无调用高层实现 |
| 进程内高层决策源 | 共享 Core + 旧 `Run` | 仅共享 Core | 双决策消除 |
| Core 运行模式 | Disabled / Shadow / Active | Authoritative | 无运行时双写回退 |
| AI 线程世界写路径 | 有界 Inputs + 直接执行回退 | 仅有界 Inputs | 单写者边界固定 |
| 调度策略 | 有预算 + 无预算扫描回退 | 仅有界预算 | 不再全量旧扫描 |

删除的独立文件为 `RobotCoreRollout.cs`、`RobotPlayObject.ActThink.cs`、`RobotPlayObject.DoThink.cs` 和 `RobotPlayObject.AutoAvoid.cs`。旧 `Thinking`、主动拾取搜索、守护/跟随/巡逻选择和追击选择方法也已从 partial 类删除。

## 同参数 Robot 阶梯

命令与 M10 保持一致：

```powershell
dotnet run --project .\Performance\LoadTests\Performance.LoadTests.csproj -c Release --no-restore -- --robot-staircase --robot-counts 1000,5000,10000 --decisions-per-robot 2 --decision-interval-ms 50 --action-rate-per-second 100000 --timeout-seconds 180 --output .\Performance\Results\m11-robot-staircase-20260714.json
```

| Robot | M10 decisions/s | M11 decisions/s | 变化 | M10 P99 ms | M11 P99 ms | 变化 |
| ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| 1,000 | 9,865.7 | 10,101.1 | +2.39% | 0.0059 | 0.0021 | -64.41% |
| 5,000 | 9,855.4 | 10,501.3 | +6.55% | 0.0024 | 0.0019 | -20.83% |
| 10,000 | 9,544.7 | 9,806.6 | +2.74% | 0.0019 | 0.0018 | -5.26% |

三档 `TargetReached=true`、`Passed=true`，单调度 Timer；峰值队列分别为 999/1,000、4,999/5,000、9,999/10,000，未越硬容量；退出后队列深度和活动会话均为 0。专项门禁要求吞吐不低于对应 M10 档的 90%，P99 不高于 M10 的 120% 或 0.01 ms，两项均通过。

原始证据：

| 文件 | SHA-256 |
| --- | --- |
| `tests/Performance/Results/m11-robot-staircase-20260714.json` | `94F99BF1813348932FC8431D6E8F5F267139DA7CEF6B02E5230D3F3C3A89135F` |
| `tests/Performance/Results/m11-robot-staircase-20260714.csv` | `212A8A941D4497B0BFA82FCE202CC327905BBDF8B7ADF6AFCB2711A0EAFE7F51` |

两份文件均为 UTF-8 无 BOM、仅 LF。JSON 的 `SourceRevision` 记录候选工作树编译基线 `1.0.0+4422203945d76871aa6903d2e8de72cebc3a92cd`。

## 专项与回归

- M11 权威路径专项：8/8 通过。
- Robot.Core：128/128 通过。
- GameSvr.Simulation：135/135 通过。
- GameSvr.ScriptCompatibility：2,044/2,044 通过。
- `LyoMir2.sln` Release：0 warning / 0 error。

## 限制与回滚

阶梯使用真实 RobotRuntime/Fleet 和统一行为，不创建 10,000 条真实 Socket，也不覆盖完整 GameSvr 世界、网络、数据库或脚本负载。它只用于与 M10 同机同参数回归比较。

运行时 Disabled/Shadow、AI 线程直写和无预算扫描已经删除，不能作为局部回滚。需要回退时停止服务、整体回退 M11 提交，并归档/移除可能包含 `RobotBehaviorState.Directive` 的 `CSharpRuntimeState/robot-core` 瞬态 checkpoint；角色、账户和经济持久化格式未修改。怪物/战斗/Buff/视野等 ECS 故障回退不属于本次删除范围。
