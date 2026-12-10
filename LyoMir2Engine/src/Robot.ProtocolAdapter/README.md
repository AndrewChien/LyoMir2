# Robot.ProtocolAdapter

协议适配层不拥有行为规则，只复用每个机器人的 `RobotRuntime`：

1. `ProtocolRobotDecisionAdapter` 把协议感知交给 `Robot.Core` 的唯一 `RobotDecisionPipeline`；
2. 该共享管线生成与进程内适配器完全相同的 `RobotCoreDecisionResult` 和高层 `RobotCommand`，协议适配器不再自行映射；
3. `ProtocolRobotCommandEncoder` 先执行共享 `RobotCommandSemantics` 形状校验，再只负责协议可实现性检查和真实 Mir2 客户端负载编码。

当前编码器完整覆盖七类统一命令：

- `Move`：朝高层目的地发送一个真实 `CM_WALK` 步长，避免把远端寻路目标伪装成单步客户端坐标；
- `Attack`：按自身坐标与可见目标方向发送 `CM_HIT`；
- `CastSkill`：按目标坐标、技能 ID 与拆分后的目标运行时 ID 发送 `CM_SPELL`；
- `PickUp`：按当前坐标发送 `CM_PICKUP`；
- `UseItem` / `ReturnToTown`：由背包槽映射真实物品运行时 ID 后发送 `CM_EAT`，回城额外验证 `TownReturn` 能力；
- `Interact`：发送真实目标运行时 ID 的 `CM_CLICKNPC`。

适配器直接引用 `SystemModule` 的 `ClientPacket`、`Grobal2` 与 `EDcode`，但不依赖 GameSvr、RobotSvr、地图、Actor 或旧客户端世界。无效目标、槽位、坐标或回城物品会被拒绝，不伪造协议字段。