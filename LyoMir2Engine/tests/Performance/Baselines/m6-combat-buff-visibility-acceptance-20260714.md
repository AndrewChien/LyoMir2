# M6 战斗、Buff、视野权威与玩家领域边界验收（2026-07-14）

## 范围

组合验收战斗数据/死亡领域事件、Buff 时间轮、视野差量三类 Authority，以及玩家复杂状态继续由对象领域拥有的边界。

## 生产门禁

| 责任 | Authority | 安全边界 | 回滚 |
| --- | --- | --- | --- |
| Hit/Damage/Death | `LYOMIR_COMBAT_PIPELINE_MODE` | generation、sequence、三队列硬容量、drain 预算 | Shadow / Disabled |
| 死亡副作用 | `LYOMIR_COMBAT_EVENTS_MODE` | 完整事件预留、Active+Pending 容量、固定八阶段 | Shadow / Disabled |
| Buff/绿毒 | `LYOMIR_BUFF_SCHEDULER_MODE` | 固定 Entry/owner/桶/due 容量，整体降级 | Shadow / Disabled |
| actor/item/event 视野 | `LYOMIR_VISIBILITY_GRID_MODE` | generation、差量容量、有界重同步、单次回退 | Shadow / Disabled |

所有模式默认关闭；Shadow 不重放随机、脚本、掉落或网络副作用。

## 玩家边界

- ECS 投影严格限制为七类无托管引用热组件；
- 背包、仓库、装备、交易、邮件/包裹、任务、行会、经济、会话与脚本上下文均为 `KeepDomainOwned`；
- 领域集合保持原引用，投影 API 不暴露 DefaultEcs/Chunk/EntitySet 或 by-ref 组件；
- 玩家 Buff 和详细视野仍为 Deferred，不因服务器侧 M6 Authority 自动迁入玩家 ECS。

## 专项结果

| 专项 | 结果 |
| --- | ---: |
| Simulation 内核与玩家策略 | 42/42 通过 |
| 战斗/Buff/视野生产兼容与 M6 组合验收 | 43/43 通过 |
| M6 专项合计 | 85/85 通过 |

## 完整门禁

| 门禁 | 结果 |
| --- | ---: |
| Robot.Core 完整回归 | 123/123 通过 |
| GameSvr.Simulation 完整回归 | 135/135 通过 |
| ScriptCompatibility 完整回归 | 2,042/2,042 通过 |
| 全解决方案 Release 构建 | 0 warning / 0 error |
