# M5 地面物/效果与怪物移动 AI 权威验收（2026-07-14）

## 范围

验收上线顺序 M5：地面物和魔法效果从 Shadow 切到可回滚的跨 Tick ECS Authority；组合复核怪物移动热状态、AI 执行机会与通用寻路的既有 Authority 生产路径。

不验收战斗、Buff、视野，也不把召唤物、Buff/DoT、投射物等尚未迁移实体计入完成。

## Authority 时序

| 阶段 | 地面物/效果行为 |
| --- | --- |
| 启动 | `Disabled` 不创建宿主；`Shadow` 只对照；`Authority` 安装同一有界突变入口 |
| Inputs 前 | 全量预检 generation、类型、位置、不可变字段和所有者 ID，然后原子水合 Facade |
| Tick 内 | 旧拾取、脚本、事件与协议继续操作兼容 Facade，保持调用顺序和即时可见性 |
| Outputs 后 | 消费有界突变、同步变化字段、批量应用结构命令并比较完整稳定哈希 |
| 失败 | 在部分水合前或提交分歧后永久降级 Shadow；旧地图逻辑继续运行 |

## 状态与容量

- `GroundItemComponent` 新增实际 `PickupMode`，连同外观、数量、拾取时限、flags 和 owner ID 进入稳定哈希；
- `MagicEffectComponent` 覆盖效果参数、伤害、时钟、owner ID 和可见/激活/关闭状态；
- 实体、结构命令、突变队列和单 Tick消费量继续由四个既有环境变量提供硬上限；
- Authority 累计水合和降级分别由 `lyomir2.world.objects.ecs_authority.hydrated`、`fallbacks` 暴露；
- 32 个真实地面物的 Authority 水合/提交预热后，100 Tick 当前线程分配为 0 B。

## 怪物组合门禁

| 责任 | 权威路径 | 独立回滚 |
| --- | --- | --- |
| 移动/AI 热状态 | `LYOMIR_ECS_MONSTER_MODE=Authority` | Shadow / Disabled |
| AI 执行机会 | `LYOMIR_MONSTER_AI_SCHEDULER_MODE=Authority` | Shadow / Disabled |
| 通用寻路首步 | `LYOMIR_MONSTER_PATHFINDING_MODE=Authority` | Shadow / Disabled |

三条路径继续使用已有真实生产测试验证，不以源码存在代替行为门禁。

## 专项结果

| 专项 | 结果 |
| --- | ---: |
| HighVolume 组件/runner | 7/7 通过 |
| 地面物/效果 Authority + 怪物移动/AI 生产兼容 | 24/24 通过 |
| M5 专项合计 | 31/31 通过 |

## 完整门禁

| 门禁 | 结果 |
| --- | ---: |
| Robot.Core 完整回归 | 123/123 通过 |
| GameSvr.Simulation 完整回归 | 135/135 通过 |
| ScriptCompatibility 完整回归 | 2,037/2,037 通过 |
| 全解决方案 Release 构建 | 0 warning / 0 error |
