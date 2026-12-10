# 脚本执行预算验证报告（2026-07-13）

## 范围

本报告验证 Phase 8「设置单次指令数、单 Tick 总耗时、递归深度和事件队列预算」的功能边界、严格容量、同步顺序和回滚语义。它不是固定性能机上的吞吐基线，不包含可延迟事件分批执行。

## 默认配置

| 配置 | 默认值 | 语义 |
|---|---:|---|
| `ScriptBudgets.Enabled` | `true` | 统一 Feature Flag；关闭后恢复旧同步调度 |
| `MaxInstructionsPerInvocation` | 4,096 | 顶层调用与其嵌套 C#/TXT 链共享 |
| `MaxWorldTickMilliseconds` | 8 ms | 世界 Tick 内顶层脚本同步耗时累计，不重复统计嵌套层 |
| `MaxRecursionDepth` | 32 | C# Hook/事件/NPC 页面、Legacy 条件/动作和 TXT 标签统一深度 |
| `EventQueueCapacity` | 1,024 | 同时在途或由后续延迟队列保留的事件槽硬上限 |
| `MaxEventsPerWorldTick` | 256 | 单 Tick 脚本事件接纳硬上限 |

所有整数配置最小钳制为 1；不存在负数或 0 造成的无界模式。完整回滚使用 `Enabled=false`。

## 指令计数边界

- 每次 C# Hook、事件、NPC 页面、Legacy 条件/动作或 TXT 页面调度消耗一个单位。
- TXT 每条条件和动作在执行前再消耗一个单位；循环回跳会重新计数。
- 嵌套调用共享根上下文，因此不能通过 C#↔TXT 互相跳转重置计数。
- 达到上限后的下一边界返回失败；TXT 不进入 else 分支，也不发送预算中止后的部分对话。
- 测试配置为 4 时，根调度与后续三个边界通过，第五个边界拒绝；`InstructionLimitRejected=1`，`MaxObservedInstructionsPerInvocation=4`。

## Tick 脚本耗时边界

计时只累计顶层同步脚本区间；C# 或 TXT 嵌套层位于根区间内，不再次累加。当前根调用在每个合作式边界使用实时已运行时间，因此长 TXT 循环可在下一条件/动作停止。

1 ms 定向测试让根调用等待 15 ms：等待后的下一指令边界失败，同一世界 Tick 的后续根调度也失败；Tick 结束后 `WorldTicksObserved=1`，最大脚本耗时不小于 1 ms。

单个已进入 C# 委托无法安全抢占。若委托本身超过预算，它会运行到返回，随后该 Tick 的后续脚本调度被拒绝。此限制已写入 ADR 和配置说明。

## 统一递归边界

递归 `OnPlayerLogin` Hook 的处理器再次调用自身。配置 `MaxRecursionDepth=2` 时：

| 项目 | 结果 |
|---|---:|
| 实际处理器调用 | 2 |
| 第三层调度 | 拒绝 |
| `RecursionDepthLimitRejected` | 1/次顶层调用 |
| `MaxObservedRecursionDepth` | 2 |
| 下一次独立调用 | 深度正确恢复，再执行 2 层 |

旧的按触发器深度字段和 `nScriptGotoCountLimit` 未删除，兼容测试继续通过。

## 事件接纳预算与顺序

容量测试配置 `EventQueueCapacity=1`：第一个槽成功，持有期间第二个槽立即失败，释放后 `CurrentEventQueueDepth=0`，最大深度为 1。

单 Tick 测试配置 `MaxEventsPerWorldTick=1`：第一个 `Events/Budget` 处理器同步执行并按 `1, 2` 顺序写入记录；第二个事件返回 `Handled` 且不调用处理器。结果：

- `EventQueueCapacityRejected=1`；
- `EventTickLimitRejected=1`；
- 处理顺序仍为旧同步顺序；
- 没有创建后台线程、Timer 或无界集合。

当前事件槽是同步在途/未来排队项共用的容量所有权。延迟事件入队、分类和每 Tick 分批 Drain 仍由下一 TODO 完成。

## 指标

`ScriptExecutionBudget.Snapshot()` 暴露：

- `InstructionLimitRejected`
- `WorldTickTimeLimitRejected`
- `RecursionDepthLimitRejected`
- `EventQueueCapacityRejected`
- `EventTickLimitRejected`
- `WorldTicksObserved`
- `MaxObservedInstructionsPerInvocation`
- `MaxObservedRecursionDepth`
- `MaxObservedEventQueueDepth` / `CurrentEventQueueDepth`
- `MaxObservedScriptMillisecondsPerWorldTick`

指标使用固定原子计数和最大值，不按调用保存样本，不引入无界 Key 或事件集合。

## 专项与固定验证

| 验证 | 首轮结果 | 二轮结果 |
|---|---:|---:|
| `ScriptExecutionBudgetTests` | 6/6 | 6/6（包含于兼容测试） |
| `Robot.Core.Tests` | 112/112 | 112/112 |
| `GameSvr.Simulation.Tests` | 118/118 | 118/118 |
| `GameSvr.ScriptCompatibilityTests` | 1,875/1,875 | 1,875/1,875 |
| `dotnet build .\LyoMir2.sln -c Release --nologo` | 0 warning / 0 error | 0 warning / 0 error |

`.NET 11 preview` 的 `NETSDK1057` 是当前 SDK 环境提示，不是项目警告。

## 结论与限制

本项完成的是确定性安全边界，不是性能提升声明。当前没有在同一固定 Windows 性能机上采集变更前后的 CPU、分配、吞吐或 Tick P99，因此不填写改善百分比。

预算达到前已经完成的领域修改不会自动回滚；脚本预算不是业务事务。单个 C# 委托不可抢占，真正延迟事件队列尚未实现。下一项继续保持未勾选，直到可延迟事件完成有界分类、分批执行、关键同步白名单和顺序兼容验证。
