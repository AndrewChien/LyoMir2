# 脚本 ECS 命令边界验证报告（2026-07-13）

## 范围

本报告验证动态 C# 脚本不能直接持有或写入 ECS 世界、实体和组件，而是通过严格有界的标量命令门面提交怪物 Authority ECS 热状态变更。验证目标是边界正确性、容量上界、顺序、生命周期和兼容回滚，不是在固定性能机上证明吞吐提升。

## 实现边界

- `ScriptContext.EcsCommands` 是脚本唯一公开入口，九类 API 只暴露标量。
- 内部命令保存 generation 化 `EntityId`、单调序号和纯值载荷，不保存组件或领域对象引用。
- 预分配环形缓冲为严格有界 MPSC/FIFO，由世界线程唯一消费。
- Authority 哈希对照完成后在 Tick 末限量回放，下一 Tick hydrate 到旧怪物对象。
- fallback 与提交互斥，降级原子关闭并清空待处理命令。
- Roslyn 语义门禁用 `LYOSCRIPT001` 拒绝 `GameSvr.Simulation` / `DefaultEcs` 的直接静态引用。

当前边界只覆盖已进入 Authority 的怪物 ECS 热状态。Position 不允许跨图；Target 只支持清空或仍存活的怪物 ECS 目标，不支持玩家目标。旧脚本仍可使用尚未 ECS 化的玩家和领域对象兼容 API；本实现不是恶意脚本反射沙箱。

## 配置与有界性

默认配置：

```ini
[ScriptEcsCommands]
Enabled=true
Capacity=4096
MaxPerWorldTick=1024
```

容量和单 Tick 回放预算均在启动配置中钳制为正数。队列满、停止、非 Authority、Feature Flag 关闭、Host 已降级或提交源怪物不存在时同步拒绝，不分配无界溢出队列。待处理数量通过固定指标 `lyomir2.script.ecs_commands.remaining` 暴露，其余 submitted/rejected/applied/invalid/stale 指标同样不使用实体 ID 作为标签。

## 并发与存储证据

`ConcurrentProducersNeverExceedCapacityOrLoseAcceptedCommands` 使用容量 128 的缓冲，让 256 个生产者并发竞争：

- 恰好 128 个提交成功，硬容量从未被突破；
- 接受序号连续为 1..128；
- 世界线程回放全部 128 条已接受命令；
- 无丢失、重复或额外接受；
- 未接受项同步返回失败。

反射与 `RuntimeHelpers.IsReferenceOrContainsReferences<T>()` 验证 `EntityId`、`MonsterScriptCommandData` 及内部命令结构均不含托管引用。Clear 后序号不回退；destroy + slot reuse 后旧 generation 只计 stale，不修改复用槽位的新实体。

## 语义与兼容证据

九类命令均由真实世界回放验证。非法速度、生命上限、命中/敏捷、思考间隔、冷却、负目标和未知 Kind 均整条拒绝，组件快照无部分修改；Position 同步空间索引，Target 只接受存活怪物实体，生命增量用宽位计算后钳制。

动态编译验证表明：

- `context.EcsCommands.ChangeMonsterHealth(...)` 可正常编译；
- 普通/alias using 和 `global::GameSvr.Simulation.EntityId` 均得到 `LYOSCRIPT001`；
- 两份生产 C# 脚本目录未发现 ECS 世界、实体或组件直接引用；
- Disabled/Shadow、队列满、移除实体、fallback 和 Dispose 均安全拒绝或丢弃，不改变旧玩法对象。

## 专项与固定验证

专项测试：

- `MonsterScriptCommandBufferTests`：8/8；
- `ScriptEcsCommandBoundaryTests`：11/11；
- ECS 边界 + 启动兼容 + 缓存/查找组合：22/22；
- GameSvr.Simulation.Tests 全量：126/126。

首轮固定验证：

- Robot.Core.Tests：112/112；
- GameSvr.Simulation.Tests：126/126；
- GameSvr.ScriptCompatibilityTests：1,908/1,908；
- `LyoMir2.sln` Release：0 warning / 0 error。

文档接线后的第二轮固定验证再次通过：Robot.Core.Tests 112/112、GameSvr.Simulation.Tests 126/126、GameSvr.ScriptCompatibilityTests 1,908/1,908，`LyoMir2.sln` Release 0 warning / 0 error。

## 结论与限制

本项建立了可回滚、可观测、严格有界的脚本→ECS 单向命令边界，并以 generation、防部分写入、全局 FIFO、单 Tick budget 和降级清空证明脚本不能经公开接口直接持有组件引用。由于没有固定性能机吞吐/延迟基线，本报告不宣称产生确定的性能提升；收益主要是恢复单写者所有权、控制最坏积压和消除组件引用逃逸。

后续仍需扩展脚本兼容测试与旧引擎对照回放。本项也不代表所有 `TPlayObject`/领域对象引用、玩家 ECS 状态、跨地图移动或玩家 Target 已经迁移。
