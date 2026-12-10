# 锁顺序与长持锁诊断验证报告（2026-07-13）

## 结论

当前可修改生产源码中的 76 个文件、372 个 `lock` 站点已经全部接入统一诊断包装；95 个“路径 + 表达式”锁组拥有唯一 `orderRank` 1..95。不同对象必须严格递增获取，同一 `Monitor` 对象仍可重入，`Full` 模式能够在不把 `Monitor.Wait` 条件等待计入持锁时间的前提下记录有界长持锁事件。

本报告证明清单、包装形态、顺序检查和诊断语义已由专项与完整回归覆盖；它没有真实负载 contention、吞吐或 P99/P99.9 数据，因此不证明 Phase 9 最终性能门禁已经通过。

## 实施范围

| 项目 | 结果 |
| --- | ---: |
| 生产文件 | 76 |
| 生产 lock 站点 | 372/372 已包装 |
| 锁组 | 95/95 已分配唯一 rank |
| rank 范围 | 1..95，连续且无重复 |
| 原 `Monitor.Wait` 站点 | 4/4 迁移为 `Scope.Wait` |
| `LockDiagnostics` 实现 | `SystemModule`、`Robot.Core`、`LyoMicroServer.Shared` 3 份 |

机器清单位于 `docs/Architecture/Concurrency/lock-classification-v1.json`，`schemaVersion` 为 2；逐站点快照位于 `docs/Architecture/Concurrency/lock-sites-20260713.csv`，共 1 行标题和 372 行数据。

## 顺序模型

完整脚本兼容回归在初始路径等级上发现三条真实调用边：

| 外层锁 | rank | 内层锁 | rank |
| --- | ---: | --- | ---: |
| ScriptVariableLookupCache.CapacityGate | 49 | BoundedLruCache._gate | 50 |
| MonsterEcsShadowHost._scriptCommandGate | 63 | MonsterScriptCommandBuffer._sync | 64 |
| MonsterPathfindingBridge._sync | 65 | BoundedPathfindingService._queueSync | 66 |

最终清单以这些边进行稳定拓扑排序。运行时规则为：不同对象严格递增；降序与同 rank 不同对象在等待前抛出 `LockOrderViolationException`；同一对象重入允许，且重入较低 rank 不会降低线程当前最高 held-rank ceiling。

## 运行模式与回滚

| 模式 | 行为 | 主要开销 |
| --- | --- | --- |
| `Disabled` | 跳过顺序与计时；`Scope.Wait` 直接调用 `Monitor.Wait` | 最小包装分支 |
| `OrderOnly`（默认） | 维护线程栈并执行顺序/LIFO 检查 | 无每次获取计时数组 |
| `Full` | 顺序检查、等待计时、真实持锁计时、长持锁记录 | Stopwatch、计时数组、事件对象数组和记录 gate |

环境变量：

- `LYOMIR2_LOCK_DIAGNOSTICS=disabled|0|order-only|full|2`；
- `LYOMIR2_LOCK_LONG_HOLD_MS`，默认 50；
- `LYOMIR2_LOCK_DIAGNOSTIC_CAPACITY`，默认 256，范围 1..16384。

出现诊断成本或兼容性问题时，可先回滚至 `OrderOnly`，再降至 `Disabled`；无需撤销生产锁包装。`Configure` 和 `ClearRecords` 应作为启动或管理操作使用，不能把业务并发期间的统计连续性作为契约。

## `Monitor` 与跨程序集语义

包装继续由原 `lock`/`Monitor` 提供互斥、重入和异常释放。`Full` 模式只在 `MarkAcquired` 后累计真实持有片段，`Scope.Wait` 前暂停、重新获取后恢复，因此条件等待不计入 `holdMilliseconds`。记录在原 `Monitor` 退出后发布，不把记录队列操作放入被测临界区。

三份实现通过 `AppDomain` 共享只包含 BCL 类型的线程局部 `Stack<ValueTuple<...>>`、配置、计数、队列和 gate。每个程序集副本的 `OwnerToken` 用于区分看似相同的跨程序集 frame，保证 `MarkAcquired`/`Dispose` 必须由创建该作用域的实现按 LIFO 完成。

## 严格容量

长持锁记录队列由共享 `RecordsGate` 串行化 `Record`、`Trim`、`Snapshot` 和 `Clear`。专项以 24 个并发 writer 持续发布与快照，验证每次外部 `Snapshot` 均不超过配置容量。队列只保存最近样本；容量边界是严格的，但不保证无丢弃的完整 trace。

## 自动化门禁

`LockClassificationInventoryTests` 验证 372 个生产锁均使用规范 `Track -> lock(Target) -> MarkAcquired` 形态，目标、rank、诊断名、程序集副本与 Manifest 完全一致，并拒绝未包装嵌套 `lock`、锁内原始 `Monitor.Wait`、rank 重复或 CSV 漂移。`LockExternalCallGuardTests` 继续验证锁内脚本、日志/数据库/文件 IO、网络发送与外部回调为 0 违规。

对象池收口由 ADR-0074 删除读写池外层重复锁并显式分类池内短临界区，清单曾从本报告初次验收时的 363/95 滚动为 359/93；后续有界边界接线及 ADR-0110 每连接 FIFO 又滚动到当前 372/95。新增 `src/GameGate/SendQueue.cs :: state.SyncRoot` 为 rank 95 的必要组，7 个短临界区只保护 Queue/Running/Closed，Socket await 在锁外；顺序模型和前三条真实调用边不变。

## 验证记录

专项：

```text
GameSvr 锁清单、外调门禁与锁诊断专项：17/17 通过
`Robot.Core` `LockDiagnostics` 专项：5/5 通过
```

文档更新前首轮：

```text
Robot.Core.Tests：122/122 通过
GameSvr.Simulation.Tests：127/127 通过
GameSvr.ScriptCompatibilityTests：1,951/1,951 通过
LyoMir2.sln Release：0 warning / 0 error
```

文档更新后第二轮固定验证：

```text
Robot.Core.Tests：122/122 通过
GameSvr.Simulation.Tests：127/127 通过
GameSvr.ScriptCompatibilityTests：1,951/1,951 通过
LyoMir2.sln Release：0 warning / 0 error
```

两轮固定验证与专项均通过后关闭本待办。

## 限制与后续

- 静态包装门禁和完整测试不是对所有动态路径的形式化无死锁证明。
- 真实生产应在可控窗口启用 Full，采集长持锁名称、rank、等待和持有分布，并与 dump/trace 结合定位。
- 未采集固定负载 contention/P99 数据，不宣称锁竞争显著下降。
- Phase 9 最终“锁竞争显著下降，无死锁、活锁、池泄漏和跨线程状态破坏”门禁仍未完成。
- 下一步继续将 M2Share 式全局静态可变状态收口到明确服务或分片上下文。
