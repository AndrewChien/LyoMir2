# M9 持久化流水线与全局服务解耦验收（2026-07-14）

## 范围

组合验收 Phase 7 已落地的世界快照、有界分域、顺序/合并、双 worker、批量事务、重试熔断、隔离、journal 和断库连续性，并验收首批八个脚本运行时服务根的只读上下文边界。

## 生产链

```text
World Tick
  -> CharacterSaveSnapshotFactory (detached snapshot)
  -> PersistenceWriteQueueSet (7 bounded domains)
  -> entity-key lease / safe coalescing
  -> CriticalPersistence | BestEffortPersistence
  -> durable journal / retry-circuit-quarantine
  -> DBSvr batched explicit transaction
```

## 边界

| 边界 | 结论 |
| --- | --- |
| 世界线程 | 只捕获快照和 TryEnqueue，不执行 DB/Socket/journal/File IO |
| 写入域 | Account、Character、Item、Guild、WorldState、Audit、Ranking 独立硬容量 |
| 顺序 | 同键单 in-flight、单调 sequence、重试不越过 |
| 合并 | 仅一秒窗口内完整身份与状态均安全的角色快照 |
| worker | Character/Account critical；其余 best-effort，物理线程隔离 |
| SQL | multi-row INSERT、prepared 参数复用、显式事务、连接池 |
| 故障 | transient-only 退避、HalfOpen 单探针、永久错误有界隔离 |
| 耐久 | 关键交易 fsync 原子 journal；角色为缓冲聚合快照 |
| 全局服务 | 八个旧可写根删除，单个只读 `GameRuntimeServices` singleton |

## 专项结果

| 专项 | 结果 |
| --- | ---: |
| M9 持久化与服务上下文组合 | 41/41 通过 |
| M9 专项合计 | 41/41 通过 |

## 完整门禁

| 门禁 | 结果 |
| --- | ---: |
| Robot.Core 完整回归 | 128/128 通过 |
| GameSvr.Simulation 完整回归 | 135/135 通过 |
| ScriptCompatibility 完整回归 | 2,053/2,053 通过 |
| 全解决方案 Release 构建 | 0 warning / 0 error |
