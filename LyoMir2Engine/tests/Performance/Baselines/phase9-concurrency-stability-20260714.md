# Phase 9 并发与稳定性阶段门禁报告（2026-07-14）

## 目标与边界

本报告验证 Phase 9 已迁移的锁、单写者、串行外部操作、对象池和路径 worker 在固定并发压力下满足以下条件：锁竞争显著下降；负载在硬超时内持续推进；池容量与所有权最终闭合；跨线程误用被拒绝；状态和结果无撕裂、丢失、重复或损坏。

本报告不把并发专项外推为整服吞吐、CPU、Tick P99、GC 或容量结论，也不代替后续真实客户端长稳、网络故障和数据库恢复演练。

## 固定命令

```powershell
dotnet build .\Performance\LoadTests\Performance.LoadTests.csproj -c Release --nologo
dotnet run --project .\Performance\LoadTests\Performance.LoadTests.csproj -c Release --no-build -- --concurrency-gate --workers 4 --contention-iterations 100000 --pool-iterations 100000 --executor-iterations 5000 --trials 5 --timeout-seconds 120 --output .\Performance\Baselines\phase9-concurrency-gate-20260714.json
```

命令在任何检查失败时返回退出码 3。参数、环境、逐试次结果和失败原因均写入 JSON；本次顶层 `Passed=true`，所有 `FailedChecks` 为空。

## 环境

| 项目 | 值 |
| --- | --- |
| 机器 | `DESKTOP-CFPCBVO` |
| CPU | Intel Core i9-9900，16 逻辑核心，1 NUMA 节点 |
| 内存 | 约 63.91 GiB 可用上限 |
| Windows | Microsoft Windows 10.0.26200 x64 |
| .NET | .NET 8.0.28 x64 |
| GC | Workstation GC |
| 构建 | Release，动态代码可用 |

## 锁竞争对照

对照冻结 `dc481bc3` 之前机器人预算调度器的 `_sync` 同步形态；当前组调用真实 `RobotDecisionBudgetScheduler` 单写者和 seqlock 快照。每组一个 writer、三个 reader，各线程 100,000 次操作；相同固定调度工作量在旧版锁内、当前版锁外执行。五轮按奇偶顺序交替运行。

| 指标 | 旧 `_sync` 模型 | 当前生产单写者/seqlock | 结果 |
| --- | ---: | ---: | --- |
| 每轮操作数 | 400,000 | 400,000 | 相同 |
| Monitor 竞争中位数 | 321 | 0 | 下降 100% |
| 每百万操作竞争 | 802.5 | 0 | 通过最低信号与 80% 改善门槛 |
| 五轮最终状态哈希 | `10528988825857183130` | `10528988825857183130` | 全部一致 |
| 超时/撕裂/倒退/异常 | 0 | 0 | 通过 |

旧路径各轮竞争为 351、321、208、236、403；当前各轮为 1、0、0、0、1。命令以中位数判断并交替执行顺序，避免单轮调度噪声或始终让某一实现获得固定的冷启动/热机位置。

## 并发稳定性

| 边界 | 固定负载 | 验证结果 |
| --- | ---: | --- |
| `BoundedSerialExecutor` | 20,000 外层 + 77 重入 | 全部完成；最大并发 1；最终 Pending=0 |
| `SocketAsyncEventArgsPool` | 400,000 rent/return | 最终 2/2 可用；reset=400,002；无外来或重复归还 |
| `AoeTargetBatchPool` | 400,000 rent/return | 最终 2/2 可用；陈旧 generation lease 无法释放新租户 |
| `BoundedPathfindingService` | 4,000 请求 | 4,000 接受并消费；0 丢失、0 重复、0 损坏、0 积压 |
| 单写者边界 | 两类异线程误用 | 机器人预算 foreign writer 与后台路径批次直调均拒绝 |
| `LockDiagnostics.Full` | 816,190 次生产锁采集 | 0 顺序违规、0 超过 5 秒长持锁、0 记录残留 |

所有压力均在 120 秒硬超时内完成；实际最慢单项对象池压力为 540.888 ms。完成计数和最终容量均由结构化结果校验，不能仅因线程退出而通过。

## 回归验证

```text
Robot.Core.Tests：123/123 通过
GameSvr.Simulation.Tests：134/134 通过
GameSvr.ScriptCompatibilityTests：1,966/1,966 通过
```

上述回归覆盖 Robot 双适配器、确定性模拟、锁清单/顺序、对象池、动态脚本和协议兼容。全解决方案 Release 构建在文档更新后执行并作为同一 Git 快照的最终门禁。

## 风险、观测与回滚

- 并发专项证明已覆盖生产边界在固定负载下无破坏，不是对全部未来动态路径的形式化证明；运行环境继续保留 LockDiagnostics 和有界记录。
- `LYOMIR2_LOCK_DIAGNOSTICS=full` 可在故障采样时记录等待/持有时间，默认 `OrderOnly` 避免长期计时开销。
- 本报告生成时存在的机器人无预算回退已由 M11 删除；路径、脚本和其他 ECS Authority 路径仍保留各自独立故障边界。
- 对象池的硬容量、generation 和 pending receive 所有权是正确性修复，不允许只恢复旧 Push/Pop 实现；必要时整体回退相关提交。
- 负载工具仅增加内部友元可见性，不改变生产 API；移除工具引用即可回滚验证设施。

## 结论

锁竞争同机对照超过 80% 改善门槛，固定压力内无死锁/活锁超时、池泄漏、陈旧租约越权、路径结果破坏或异线程写入。结合 ADR-0068 至 ADR-0074 的静态和专项证据，Phase 9 阶段门禁通过；整服性能和故障恢复仍按后续阶段单独验收。
