# 假人 CPU/内存线性门禁验证（2026-07-16）

## 正式配置

```powershell
dotnet run --project .\Performance\LoadTests\Performance.LoadTests.csproj `
  -c Release --no-build -- `
  --robot-linearity-gate `
  --decisions-per-robot 20 `
  --decision-interval-ms 50 `
  --action-rate-per-second 100000 `
  --timeout-seconds 180 `
  --output .\Performance\Baselines\robot-linearity-gate-20260716.json
```

平台为 Windows x64、Intel i9-9900、16 逻辑处理器、.NET 8.0.28、Release JIT。CPU 和内存的 1,000/5,000/10,000 三档均使用独立子进程；CPU 进程先完整预热 64 会话 Fleet，内存进程强制回收后保留真实 `RobotRuntime + ProtocolRobotFleetScheduler` 会话根。

## 固定门槛

| 指标 | 门槛 |
|---|---:|
| 每档 CPU 有效信号 | >= 30ms |
| 相对 1,000 档的单位决策 CPU 最大增长 | <= 1.35x |
| 托管内存过原点最大相对偏差 | <= 15% |
| 私有内存仿射最大相对偏差 | <= 35% |
| Fleet Timer | 每档恰好 1 |
| 预热后峰值线程增量 | 每档 <= 8 |
| 三档线程增量 spread | <= 4 |
| 内存工作者线程增量绝对值 | <= 2 |
| 队列/会话 | 不越界、最终排空、会话全部释放 |

CPU 的对称过原点拟合偏差保留为诊断字段；硬门禁使用单位成本上界，因此允许限速、批处理或缓存带来的次线性 CPU，不允许规模扩大后单位成本超过 1.35 倍。

## 正式结果

| 假人数 | 已处理决策 | CPU ms | 进程内分配 | 线程 before/peak/after | Timer | 峰值队列 | 最终队列 | 停服后会话 |
|---:|---:|---:|---:|---:|---:|---:|---:|---:|
| 1,000 | 20,000 | 203.13 | 415,640 B | 13/14/14 | 1 | 999 | 0 | 0 |
| 5,000 | 104,571 | 625.00 | 1,453,120 B | 13/15/15 | 1 | 4,999 | 0 | 0 |
| 10,000 | 208,883 | 2,109.37 | 4,838,432 B | 14/15/15 | 1 | 9,999 | 0 | 0 |

- CPU 过原点斜率：0.009279 ms/decision；
- CPU 对称拟合最大偏差：35.59%（诊断值，不是增长上界）；
- 单位决策 CPU 最大增长：1.000x，通过 1.35x 上界；
- 线程增量：1/2/1，spread=1；
- 三档目标决策、单 Timer、有界队列和会话释放全部通过。

## 内存结果

| 假人数 | 托管保留增量 | 私有内存增量 | 内存工作者线程增量 |
|---:|---:|---:|---:|
| 1,000 | 1,169,144 B | 3,268,608 B | 0 |
| 5,000 | 5,766,808 B | 12,038,144 B | 0 |
| 10,000 | 11,541,608 B | 16,809,984 B | 0 |

- 托管内存斜率：1,154.12 B/session，最大偏差 1.30%，通过 15%；
- 私有内存固定截距：2,801,328 B；
- 私有内存斜率：1,482.05 B/session，最大偏差 23.69%，通过 35%；
- 三个独立内存工作者线程增量均为 0。

## 源码结构证据

源码审计覆盖 45 个活动运行时 C# 文件：

- 每会话 `new Thread` / `new Timer`：0；
- Fleet `PeriodicTimer`：1；
- 进程级遥测 `PeriodicTimer`：1，明确不随假人数增长；
- 未登记 `PeriodicTimer`：0；
- `Robot.Core`/`RobotSvr` 权威世界类型引用：0；
- `RobotObservation` 保持 `ReadOnlyMemory` 局部观察契约。

## 同机优化前后

首次硬门禁用相同正式参数测得 10,000 档分配 63,072,984 B、CPU 5,718.75ms、线程 8/18；它暴露出每决策 `TaskCompletionSource`/引用队列项和 10 微秒 `Task.Delay` 限速问题。改为可复用会话状态、值类型队列项和 10ms 有界突发令牌桶后，10,000 档分别降至 4,838,432 B、2,109.37ms、14/15；调度/限速专项仍保持通过。

正式 JSON 为 UTF-8 无 BOM、LF-only，并包含所有原始档位、门槛、环境、源码审计和失败数组。本报告是短时 logic-headless 线性门禁，不替代最终 24 小时真实网络/数据库整服长稳。

固定复核结果：线性门禁专项 6/6、GameSvr.Simulation.Tests 153/153、Robot.Core.Tests 128/128、GameSvr.ScriptCompatibilityTests 2,412/2,412；`LyoMir2.sln` Release 编译 0 warning / 0 error。有限工作负载取消用例把测试决策周期由 250ms 缩短为 50ms，避免 1 秒总时长在机器调度延迟下只剩不到一个决策周期；生产时长、登录准入和取消语义未改变。
