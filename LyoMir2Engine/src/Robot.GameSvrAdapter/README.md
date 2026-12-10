# Robot.GameSvrAdapter

进程内假人适配层只保存每个假人的 `RobotRuntime`，把 GameSvr 生成的只读快照交给 `Robot.Core` 的 `RobotDecisionPipeline`，再把其唯一 `RobotCoreDecisionResult.Command` 原样写入与真人共享的世界输入队列。适配层不再执行自己的决策映射；`GameSvrRobotDecisionResult` 只是共享结果的兼容视图。队列边界先用 `RobotCommandSemantics` 拒绝畸形高层命令，世界线程只负责本地可实现性和副作用。这里不得复制目标选择、补血、拾取或游走规则，也不得引用 Socket、`RobotSvr` 或完整客户端世界。

## 生产宿主默认值

`RobotHostingPolicy` 是 GameSvr 自动恢复和创建假人之前的宿主选择门禁：

- 未设置 `LYOMIR_ROBOT_HOST_MODE` 时默认 `InProcess`，生产大规模假人直接留在 GameSvr 进程内；
- `inprocess`、`in-process`、`gamesvr`、`local` 显式选择进程内适配器；
- 只有 `protocol`、`robotsvr`、`external` 才显式选择外部协议宿主，此时 GameSvr 不恢复、不创建进程内假人；
- 未知值不会误切到协议模式，而是记录警告并安全回退到进程内适配器。

宿主选择只决定假人位于 GameSvr 还是外部协议进程。进程内假人固定由共享 Core 权威决策，命令必须进入有界世界输入队列；M11 已删除 Disabled/Shadow 灰度和旧 AI 线程直写世界的回退路径。
