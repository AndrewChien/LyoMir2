# 脚本运行时可观测性验证（2026-07-13）

## 目标

验证 GameSvr 的 C# 脚本处理器和 TXT NPC 页面可以按逻辑 Key 统计调用次数、总耗时、P99、当前线程分配和异常数，同时保持指标样本内存有界、关闭时可回滚。

## 覆盖入口

| 类型 | 生产入口 | 异常语义 |
|---|---|---|
| C# 条件 | `ScriptEngine.InvokeConditionHandler` | 计数后维持原结果回退 |
| C# 动作 | `ScriptEngine.InvokeActionHandler` | 计数后维持原结果回退 |
| C# Hook | `ScriptManager.TryInvokeHook` | 计数后返回 Continue |
| C# 事件 | `ScriptManager.TryHandleScriptEvent` | 计数后返回 Handled |
| C# NPC 页面 | `ScriptManager.TryRenderNpcPage` | 计数后返回错误对话 |
| TXT NPC 页面 | `NormNpc.GotoLableCore` | 计数后继续向外抛出 |

所有入口只在找到并准备执行真实脚本处理器后开始观测；`finally` 确保正常返回、异常和 TXT 扩展跳转提前返回都恰好记录一次。

## 指标模型

| 字段 | 含义 |
|---|---|
| `count` | 调用次数 |
| `exceptionCount` / `exceptionRate` | 抛出到入口捕获边界的异常次数与比例 |
| `totalMilliseconds` / `averageMilliseconds` | 调用观测总耗时与平均耗时 |
| `p99Milliseconds` | 96 桶有界直方图的 99% 分位桶上界近似值 |
| `maxMilliseconds` | 最大实测耗时 |
| `totalAllocatedBytes` / `averageAllocatedBytes` | 当前同步执行线程的分配差值总量与平均值 |
| `lastAtUtc` | 最近一次记录时间 |

快照同时包含各 Key 条目与 `summary`。summary 会叠加嵌套入口的观测区间，因此只表示“脚本调用观测总量”，不表示进程唯一 CPU 时间或唯一分配字节。

## 有界与灰度

- `ScriptMetrics.Enabled=false` 为默认值；关闭时不读取当前线程分配计数，不更新指标。
- 每个 Key 固定 96 个 `long` 延迟桶，不保存单次调用样本。
- `ScriptMetrics.MaxKeys` 默认 2,000；已有 Key 无锁命中，仅新 Key 首次准入进入短临界区，超过上限的新 Key 统一归并到单一 `overflow` 条目，并发首次出现也不能突破正常 Key 上限。
- P99 有限桶从约 1 微秒开始按 1.25 倍增长，最终 overflow 桶使用最大实测耗时。
- 自动快照仍由 `ScriptMetrics.AutoDumpSeconds` 控制，输出 `Logs/Scripts/runtime-metrics-latest.json`。

## 定向结果

`ScriptRuntimeMetricsTests` 共 5 项，Release 下 5/5 通过：

1. 三次同 Key 调用：count=3，exceptionCount=1，exceptionRate=1/3，总耗时 6,000 ms，平均 2,000 ms，最大 3,000 ms，总分配 600 B，平均 200 B；条目与 summary 一致。
2. 负耗时和负分配归零，调用和异常仍保留。
3. `MaxKeys=1` 时额外两个 Key 都进入同一个 overflow；总调用 3、总异常 1、总分配 60 B。
4. `MaxKeys=8` 下并发提交 128 个不同新 Key，快照严格保留 8 个正常 Key 和一个 overflow，overflow 聚合 120 次调用。
5. JSON 字段与六个生产入口的分配/异常接线通过源码门禁。

## 固定验证

首轮结果：

| 验证 | 结果 |
|---|---:|
| `Robot.Core.Tests` | 112/112 |
| `GameSvr.Simulation.Tests` | 118/118 |
| `GameSvr.ScriptCompatibilityTests` | 1,856/1,856 |
| `dotnet build .\LyoMir2.sln -c Release --nologo` | 0 warning / 0 error |

首轮最初发现 `Robot.Core.Tests` 的 GB2312 provider 注册依赖测试类执行顺序；新增程序集级 `ModuleInitializer` 后，该项目独立运行稳定通过 112/112，再重新执行完整首轮验证通过。此修复只稳定测试进程编码初始化，不改变生产协议语义。

## 结论与限制

本项已具备调用数、总耗时、P99、分配和异常数的有界观测能力，且通过 Feature Flag 可关闭。当前没有在固定 Windows 性能机上执行启用前后的吞吐对照，因此不声明指标开销百分比或吞吐提升；上线应从小比例实例启用并观察 Tick、CPU、分配、GC 和指标 Key 数量。

本报告不代表脚本预算、递归限制、延迟事件分批、变量索引或 ECS 命令隔离已经完成，后续 TODO 继续保持未勾选。
