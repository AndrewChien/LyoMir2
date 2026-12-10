# M7 GameSvr 进程内 Robot.Core 验收（2026-07-14）

## 范围

验收 GameSvr 进程内假人通过共享感知、Runtime、行为、统一命令和有界世界输入运行；不验收 M8 的 RobotSvr 协议适配器定位或 M11 的旧重复逻辑删除。

## 生产链

```text
RobotPlayObject.Run
  -> GameSvrRobotPerceptionSnapshot
  -> GameSvrRobotDecisionAdapter / RobotRuntime
  -> RobotCoreDecisionResult / RobotCommand
  -> GameSvrRobotCommandSink
  -> WorldCommandBuffer (bounded, sequenced)
  -> WorldStage.Inputs
  -> RobotPlayObject.ApplySharedRobotCoreCommand
```

## 门禁

| 边界 | 结论 |
| --- | --- |
| 默认宿主 | InProcess；协议宿主必须显式选择 |
| rollout | Disabled / Shadow / Active 可进程内原子切换 |
| 感知 | Tick、自身、地图、角色、地面物、技能、背包、任务摘要 |
| 决策副作用 | Shadow 无；Active 只提交 Sink |
| 输入队列 | 与真人共享有界 Channel、sequence、预算、停止和背压 |
| 世界执行 | 只在 Inputs 单写者阶段应用统一命令 |
| 核心依赖 | 无 src/GameSvr/RobotSvr/Socket/UI/客户端世界依赖 |
| 运行态 | 每机器人独立身份、随机、黑板、生命周期与检查点 |

## 专项结果

| 专项 | 结果 |
| --- | ---: |
| Robot.Core 与 GameSvr 适配器 | 41/41 通过 |
| GameSvr 共享核心、世界输入与 M7 接线 | 69/69 通过 |
| M7 专项合计 | 110/110 通过 |

## 完整门禁

| 门禁 | 结果 |
| --- | ---: |
| Robot.Core 完整回归 | 123/123 通过 |
| GameSvr.Simulation 完整回归 | 135/135 通过 |
| ScriptCompatibility 完整回归 | 2,047/2,047 通过 |
| 全解决方案 Release 构建 | 0 warning / 0 error |
