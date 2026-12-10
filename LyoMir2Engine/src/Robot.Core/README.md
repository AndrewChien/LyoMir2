# Robot.Core

`Robot.Core` 是进程内假人与协议机器人共用的纯 C# 决策内核。它只接收只读观察快照，更新显式黑板，并返回不含宿主对象引用的行为意图。

`RobotPrioritySelector` 以稳定优先级行为树执行节点，`RobotBehaviorStateMachine` 将 `Recover/Combat/Loot/Wander/Idle` 状态、进入 Tick、转换次数和决策序号写入显式黑板。相同状态连续执行不会产生伪转换。

`IRobotPerception` 是宿主向核心提供感知的唯一契约：Tick、自身、地图能力、可见角色/地面物、技能、背包物品和任务均使用宿主无关摘要 DTO。同步视图的缓冲在单次决策期间必须稳定；跨边界保存使用 `RobotPerceptionSnapshot.Capture` 获取独立副本。

`IRobotCommandSink` 是核心输出高层意图的唯一边界，支持移动、攻击、施法、拾取、使用物品、交互和回城。`RobotDecisionPipeline` 统一完成行为决策与 `RobotDecisionCommandMapper` 映射，并返回唯一 `RobotCoreDecisionResult`；两个适配器只能投影或传输该结果，不能再次解释。`RobotCommandSemantics` 定义七类命令中 Tick、序号、目标、坐标、技能和槽位的宿主无关形状，GameSvr 队列与协议编码器均先执行同一形状校验，再进行各自世界/协议可实现性检查。宿主可通过 `RobotDirective` 投影定点、跟随和紧急回城事实，标准行为按紧急回城、用药、战斗、拾取、directive、游走的固定顺序决策。`TrySubmit` 返回 `false` 时表示畸形命令或宿主队列背压，核心不直接执行世界、输入或网络副作用。

`IRobotClock`、`IRobotRandom` 与 `IRobotBlackboardStore` 将逻辑时间、随机源和运行态存储从宿主中剥离。`ManualRobotClock` 仅单调推进逻辑 Tick；`XorShiftRobotRandom` 使用调用方显式持有的状态并可注入行为；`RobotBlackboardSnapshot` 带模式版本且仅保存值副本。保存检查点后，以相同 Tick 和观察序列恢复即可重放相同决策与黑板结果。

`RobotIdentity` 与 `RobotConfiguration` 是所有宿主共用的唯一身份和配置格式；`RobotRuntime` 统一拥有行为、黑板、生命周期与检查点，强制逻辑 Tick 单调，并通过 `IRobotRuntimeStore` 保存带配置和模式版本的完整运行态。两个适配器现在只持有同一个 Runtime，不再各自维护行为、随机种子或黑板字段；配置不一致的快照会在启动时拒绝恢复。

`DualAdapterConsistencyTests` 使用两个独立后备内存分别构造 GameSvr 与协议轻量世界的完整感知快照，并在 13 帧标准场景逐值比较 `RobotCoreDecisionResult`、统一命令、状态、黑板和完整 Runtime 快照。该门禁覆盖用药冷却、追击/攻击、接近/拾取、游走/Idle、定点 directive、紧急回城、稳定目标选择、目标保持与切换；协议单步移动等传输差异由各自边界测试负责，不改变高层一致性判定。

首个行为切片按固定优先级执行：

1. 低生命且药品冷却完成时使用生命药品；
2. 保持仍有效的既有目标，否则以距离和稳定 ID 选择目标；
3. 近距离攻击，远距离追击；
4. 无战斗目标时拾取或接近地面物；
5. 无任务时使用黑板内确定性随机状态游走。

`Robot.GameSvrAdapter` 通过 `GameSvrRobotPerceptionSnapshot` 提供世界投影，并通过 `GameSvrRobotCommandSink` 把命令交给宿主有界输入队列。GameSvr 宿主将真人客户端包与机器人命令放入同一个 `WorldCommandBuffer`，共享容量、单调序号、每 Tick Drain 预算和停止/背压语义；Shadow 模式不提交，Active 模式也只入队，七类世界副作用统一在世界线程输入阶段执行。当前 GameSvr 尚无统一结构化任务投影，因此 `Tasks` 明确为空而不伪造任务状态。

`Robot.Core.csproj` 在编译前拒绝项目引用、包引用、WinForms 和 WPF；契约测试进一步审计程序集引用、公开 API 与源码，阻止宿主对象、旧客户端场景/地图、注册表、绘图或 Socket 依赖回流。

宿主负责把自身状态、可见角色和地面物转换为 `RobotObservation`，并把 `RobotDecision` 翻译为本地调用或线协议命令。核心不得引用 `GameSvr`、`RobotSvr`、Socket、UI、Timer 或全局静态状态。设计与回滚见 `docs/Architecture/ADR/ADR-0024-robot-core-behavior-kernel.md`、`docs/Architecture/ADR/ADR-0025-gamesvr-robot-input-adapter.md`、`docs/Architecture/ADR/ADR-0029-robot-adapter-semantic-contract.md` 与 `docs/Architecture/ADR/ADR-0030-dual-adapter-scenario-consistency.md`。
