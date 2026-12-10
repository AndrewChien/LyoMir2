# Robot.Core 项目职责验收

- 日期：2026-07-16
- 当前证据基线：`82a80ee2f1741856582f9b3efb3306e908280f69`
- ADR：`docs/Architecture/ADR/ADR-0168-robot-core-project-boundary.md`
- 边界清单：`docs/Architecture/Inventories/RobotCoreBoundary.json`
- 原始阶梯：`tests/Performance/Results/robot-core-project-boundary-20260716.json`、`.csv`

## 验收结论

Robot.Core 现在是 GameSvr 进程内假人与 RobotSvr 协议机器人的唯一高层决策内核，独立拥有标准行为/行为树、显式黑板与回放状态、身份/配置/运行时，以及感知、决策和命令接口。项目没有 ProjectReference 或 PackageReference，编译 Target、程序集依赖、公开 API 和源码测试共同阻止 GameSvr、RobotSvr、Socket、UI 或客户端世界类型回流。

GameSvr 的 `GameSvrRobotDecisionAdapter` 与 RobotSvr 的 `ProtocolRobotDecisionAdapter` 都只持有一个 `RobotRuntime`，并调用同一 `RobotDecisionPipeline`。GameSvr 只负责真实世界投影、有界输入和世界可实现性；RobotSvr 只负责服务器回包形成的局部感知、协议编码和会话生命周期。旧 GameSvr rollout/思考/躲避路径与 RobotSvr 地图、Actor、场景和怪物/战斗副本保持物理删除，没有第二份可执行权威行为或配置模型。

## 结构与行为证据

- 项目边界专项解析 Robot.Core 项目 XML 和机器清单，逐项验证行为、黑板、配置、决策契约四项职责；
- Robot.Core 程序集没有宿主、UI 或 Socket 引用，公开 API 只暴露核心与框架值契约；
- 两个生产入口分别构造 `GameSvrRobotDecisionAdapter(runtime)` 与 `ProtocolRobotDecisionAdapter(runtime)`；
- 13 帧、多个固定种子的双适配器场景覆盖全部 `RobotDecisionKind`，逐值比较核心结果、命令、状态、黑板和完整 Runtime 快照；
- 8 个关键旧权威路径不存在，RobotSvr 72 个旧客户端世界源文件继续由 SHA-256 退役清单冻结；
- 项目边界、依赖隔离、双适配器、语义契约和旧树退役组合专项 14/14 通过。

## 同参数阶梯

当前运行与 M11 使用同一台 Intel Core i9-9900、Windows 10.0.26200、.NET 8.0.28、Release/Workstation GC，以及相同的 1,000/5,000/10,000 robots、每机器人 2 个目标决策、50 ms 决策间隔、100,000 actions/s 和 180 s 超时参数。

| Robots | M11 decisions/s | 当前 decisions/s | M11 P99 | 当前 P99 | 当前峰值队列/容量 | 退出后队列/会话 |
| ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| 1,000 | 10,101.1 | 14,839.0 | 0.0021 ms | 0.0011 ms | 705/1,000 | 0/0 |
| 5,000 | 10,501.3 | 65,393.9 | 0.0019 ms | 0.0016 ms | 4,999/5,000 | 0/0 |
| 10,000 | 9,806.6 | 69,682.0 | 0.0018 ms | 0.0011 ms | 9,999/10,000 | 0/0 |

三档 `TargetReached=true`、`Passed=true`，每档恰好一个调度 Timer，无 Gen0/Gen1/Gen2，活动会话和队列均在退出后归零。当前 5,000/10,000 档会在达到目标前后的同一调度批次继续处理已入队值，因此 `ProcessedDecisions` 可高于 `TargetDecisions`；容量门禁使用峰值队列与最终清空判定，没有把超额处理伪装成额外目标。

当前结果包含 M11 之后的 Fleet 可复用状态和值类型队列、10 ms 有界突发令牌桶等调度优化。本次 Robot.Core 项目清单只增加验收证据，不改变行为或调度算法，因此不能把跨提交吞吐差异归因于本次变更，也不据此外推 10,000 条真实 Socket、完整 GameSvr 世界负载或在线 P99。

## 验证状态

- `Robot.Core.Tests`：130/130 通过；
- `GameSvr.Simulation.Tests`：161/161 通过；
- `GameSvr.ScriptCompatibilityTests`：2438/2438 通过；
- `dotnet build .\LyoMir2.sln -c Release --no-restore --nologo`：0 warning / 0 error；
- UTF-8、U+FFFD、JSON、Markdown 和 C# 编译检查通过。

## 回滚

生产默认继续使用 `LYOMIR_ROBOT_HOST_MODE=inprocess`；显式配置 `protocol` 时 GameSvr 不恢复或创建进程内假人，由外部 RobotSvr 承担协议宿主。M11 已删除同进程双决策，不能通过恢复旧 rollout 或旧 RobotSvr 世界副本回滚。若共享决策本身需要回退，必须整体回退 Robot.Core、两个适配器和匹配的 checkpoint schema；角色、账户和经济持久化格式不受本项目边界影响。
