# 可延迟脚本事件分批验证报告（2026-07-13）

## 范围

本报告验证 Phase 8「可延迟脚本事件分批执行；关键同步事件维持旧顺序」的分类、容量、FIFO、单 Tick 批量、热重载引用安全、会话安全和回滚语义。它不是固定性能机上的吞吐基线，不包含高频变量整数 ID 或脚本 ECS 命令隔离。

## 生产事件审计

当前生产注册由两份内容一致的 `LegacyEventDefinitions.cs` 提供，共 18 个事件：

- 15 个当前无处理器的 Legacy 兼容事件；
- 3 个会发放经验、金币、属性点或物品的奖励事件。

全部显式标记 `.AsCriticalSynchronous()`。奖励和经济相关事件继续在原调用点立即执行；没有为了产生“异步迁移数量”而改变既有业务时序。新定义也默认关键同步，只有完成审计并显式 `.AsDeferred()` 后才进入延迟路径。

## 默认配置与硬边界

| 配置 | 默认值 | 语义 |
|---|---:|---|
| `ScriptEvents.DeferredEnabled` | `true` | 允许显式延迟定义入队；关闭后新调用恢复同步 |
| `ScriptEvents.MaxDeferredPerWorldTick` | 64 | 单世界 Tick 处理的延迟队首项上限，最小为 1 |
| `ScriptBudgets.EventQueueCapacity` | 1,024 | 同步在途与延迟 backlog 共用的全局容量硬上限 |
| `ScriptBudgets.MaxEventsPerWorldTick` | 256 | 脚本事件接纳上限，入队同样受控 |
| `ScriptBudgets.MaxWorldTickMilliseconds` | 8 ms | Drain 中处理器开始前的合作式脚本时间边界 |

延迟队列为全局严格 FIFO，使用单 Drain 原子门禁和 Tick 内累计处理槽。即使同一世界 Tick 重复调用 Drain，也不能超过 64 个处理尝试。不存在后台线程、Timer 或无界集合。

## 容量所有权与失败语义

每个成功入队项持有一个 `EventQueueScope`：

- 正常执行、玩家会话失效或处理器缺失时释放；
- `Stop()` 清理 backlog 时释放；
- 时间预算导致处理器尚未开始时，项返回队首并继续持有；
- 容量或 Tick 接纳预算拒绝时不入队，返回 `Handled`，避免另一脚本路径重复执行。

专项容量配置为 2 时，第三个事件被严格拒绝；停止后 `Pending=0` 且预算快照的当前队列深度回到 0。

## FIFO、批量与关键同步

关键同步测试在调用点立即得到 `1, 2`，Drain 不产生额外调用。延迟测试连续入队 `A, B, C`：首 Tick 上限 2 时只执行 `A, B`，下一 Tick执行 `C`，顺序不被重排。

时间预算已耗尽时，Drain 取出的队首不会被当作成功处理，也不会释放或放到队尾；它重新插入队首，下一 Tick 恢复后先执行该项。失效、缺失和预算暂停检查都消耗当前 Tick 的处理槽，防止异常 backlog 在单 Tick 内造成无界扫描。

## 热重载与会话安全

排队项不保存 `ScriptEventHandler` 或 `ScriptEventDefinition`，只保存玩家、入队 Session、事件 Key、Label 和容量作用域。Drain 从 `CurrentRegistry` 重新查找定义与处理器：

- Registry 热替换后执行新处理器；
- backlog 不会持有旧 collectible ALC 委托；
- 玩家离线或 Session 改变时丢弃，避免旧会话污染新会话；
- 事件或标签已删除时按缺失处理器丢弃。

快照可观测 `Pending`、高水位、入队、执行、拒绝、会话失效、处理器缺失和停止丢弃计数。

## 回滚验证

- `ScriptEvents.DeferredEnabled=false` 时，显式延迟定义恢复调用点同步执行；
- `ScriptBudgets.Enabled=false` 时也恢复同步，避免容量作用域被禁用后继续生成无界 backlog；
- 关闭开关前已有的有限 backlog 仍按批量 Drain，`Stop()` 可确定清空。

## 专项与固定验证

| 验证 | 首轮结果 | 二轮结果 |
|---|---:|---:|
| `DeferredScriptEventTests` | 9/9 | 9/9（包含于兼容测试） |
| `DeferredScriptEventTests` + `ScriptExecutionBudgetTests` | 14/14 | 14/14（包含于兼容测试） |
| `Robot.Core.Tests` | 112/112 | 112/112 |
| `GameSvr.Simulation.Tests` | 118/118 | 118/118 |
| `GameSvr.ScriptCompatibilityTests` | 1,884/1,884 | 1,884/1,884 |
| `dotnet build .\LyoMir2.sln -c Release --nologo` | 0 warning / 0 error | 0 warning / 0 error |

`.NET 11 preview` 的 `NETSDK1057` 是当前 SDK 环境提示，不是项目警告。

## 结论与限制

本项验证了延迟事件生产链路的确定性、有界性和兼容性。当前生产事件审计没有发现可安全跨 Tick 的候选，因此 18 个 Legacy 事件维持关键同步；合成 `.AsDeferred()` 事件覆盖了完整排队和 Drain 行为。

当前没有同一固定 Windows 性能机上的变更前后 CPU、分配、吞吐或 Tick P99 数据，因此不声明性能改善百分比。高频变量整数 ID、ECS 命令隔离和旧引擎对照回放仍未完成。
