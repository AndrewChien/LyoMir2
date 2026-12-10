# Robot.GameSvrAdapter 项目职责验收

- 日期：2026-07-16
- 当前证据基线：`57660e367dd90b55e9f04a96ab855858bd7b4dec`
- ADR：`docs/Architecture/ADR/ADR-0169-robot-gamesvr-adapter-project-boundary.md`
- 边界清单：`docs/Architecture/Inventories/RobotGameSvrAdapterBoundary.json`
- 原始阶梯：`tests/Performance/Results/robot-gamesvr-adapter-project-boundary-20260716.json`、`.csv`

## 验收结论

Robot.GameSvrAdapter 现在是 GameSvr 进程内假人的唯一宿主适配层，并且只引用 Robot.Core。它负责把 GameSvr 借出的只读世界事实包装为 `IRobotPerception`、调用共享 `RobotDecisionPipeline`、校验统一命令并传播有界队列背压，同时提供显式宿主选择和 decision/accepted/rejected 指标；程序集不拥有 GameSvr 对象、世界副作用、Socket、数据库、后台线程或第二份行为配置。

生产链已经真实闭合：`RobotPlayObject.Run` 在思考周期构造感知并调用 adapter，Sink 经 `UserEngine.EnqueueRobotCommand` 把命令写入与真人输入共享的硬容量 `WorldCommandBuffer`，世界线程只在 `WorldStage.Inputs` drain 时调用 `ApplySharedRobotCoreCommand`。M11 删除的 rollout、三个旧思考/躲避文件、AI 线程直写和无预算扫描保持物理退役，没有可绕过该适配层的第二条高层决策路径。

## 项目与行为证据

- 项目 XML 只有 `src/Robot.Core/Robot.Core.csproj` 一个引用且无包引用，GameSvr 显式引用 adapter；
- 项目源码不引用 GameSvr、RobotSvr、SystemModule、Socket、Channel 或数据库驱动，`GameSvrRobotDecisionAdapter` 只调用共享 Pipeline；
- `GameSvrRobotCommandSink` 先执行 `RobotCommandSemantics.IsWellFormed`，再把 `IGameSvrRobotInputQueue.TryEnqueue` 的接受或拒绝原样返回；
- 生产入口构造共享 Runtime、adapter 和 Sink，命令依次经过 GameSvr 输入适配、硬容量 Channel、Inputs drain 和世界命令执行器；
- 未配置和未知 `LYOMIR_ROBOT_HOST_MODE` 均保持 InProcess，只有显式 protocol/robotsvr/external 才在恢复/创建前退出 GameSvr 进程内宿主；
- 指标独立累计 decision、accepted 和 rejected；既有适配器语义、双宿主一致性、宿主管理面和 WorldCommandBuffer 测试继续覆盖行为、背压、顺序、容量和停止。

## 同参数阶梯

本轮与 M11 使用同一台 Intel Core i9-9900、Windows 10.0.26200、.NET 8.0.28、Release/Workstation GC，以及相同的 1,000/5,000/10,000 robots、每机器人 2 个目标决策、50 ms 决策间隔、100,000 actions/s 和 180 s 超时参数。

```powershell
dotnet run --project .\Performance\LoadTests\Performance.LoadTests.csproj -c Release --no-restore -- --robot-staircase --robot-counts 1000,5000,10000 --decisions-per-robot 2 --decision-interval-ms 50 --action-rate-per-second 100000 --timeout-seconds 180 --output .\Performance\Results\robot-gamesvr-adapter-project-boundary-20260716.json
```

| Robots | M11 decisions/s | 当前 decisions/s | M11 P99 | 当前 P99 | 当前峰值队列/容量 | 退出后队列/会话 |
| ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| 1,000 | 10,101.1 | 16,027.3 | 0.0021 ms | 0.0009 ms | 678/1,000 | 0/0 |
| 5,000 | 10,501.3 | 62,947.7 | 0.0019 ms | 0.0010 ms | 4,999/5,000 | 0/0 |
| 10,000 | 9,806.6 | 68,715.8 | 0.0018 ms | 0.0009 ms | 9,999/10,000 | 0/0 |

三档 `TargetReached=true`、`Passed=true`，每档恰好一个调度 Timer，无 Gen0/Gen1/Gen2，活动会话和队列均在退出后归零。5,000/10,000 档在达到目标前后的同一调度批次继续处理已经入队的值，因此处理数可高于目标数；验收以目标到达、峰值不越容量和最终清空为准。

当前结果包含 M11 之后的 Fleet 可复用状态、值类型队列和有界突发令牌桶等调度优化。本次 Robot.GameSvrAdapter 项只增加项目级验收证据并修正文档变量名，没有修改生产算法，因此不把跨日期吞吐或延迟差异归因于本项，也不外推 10,000 条真实 Socket、完整 GameSvr 世界、网络、脚本或数据库容量，更不替代 24 小时长稳和真实故障演练。

原始证据：

| 文件 | SHA-256 |
| --- | --- |
| `tests/Performance/Results/robot-gamesvr-adapter-project-boundary-20260716.json` | `AC34CAA6E81659DC2CAD06D11E7F3828ACA061E29ACF569C94B65EB622F74ED6` |
| `tests/Performance/Results/robot-gamesvr-adapter-project-boundary-20260716.csv` | `3ABCC0BC63156C4C483D1C18C7C02ABA5B4BA1A0D9A90C52372C9CBD6836DF50` |

## 验证状态

- 项目边界专项：2/2 通过；
- `Robot.Core.Tests`：130/130 通过；
- `GameSvr.Simulation.Tests`：161/161 通过；
- `GameSvr.ScriptCompatibilityTests`：2440/2440 通过；
- `dotnet build .\LyoMir2.sln -c Release --no-restore --nologo`：0 warning / 0 error；
- UTF-8、U+FFFD、JSON、Markdown 和 C# 编译检查通过。

## 风险与回滚

部署层可设置 `LYOMIR_ROBOT_HOST_MODE=protocol`，使 GameSvr 在恢复或创建进程内假人之前退出并由外部 RobotSvr 承担协议宿主；设为 `inprocess` 或移除变量恢复生产默认。未知值不会静默切走进程内宿主，而是记录告警并回退 InProcess。

M11 已删除同进程 Disabled/Shadow 和旧 AI 线程直写，不能以恢复第二套行为做局部回滚。若适配层或共享命令契约需要代码回退，应停止服务并整体回退匹配的 Robot.GameSvrAdapter、Robot.Core 与 GameSvr 接线；若 Robot.Core checkpoint schema 同时变化，还需归档对应瞬态 checkpoint。角色、账户和经济持久化格式不受本项目边界验收影响。
