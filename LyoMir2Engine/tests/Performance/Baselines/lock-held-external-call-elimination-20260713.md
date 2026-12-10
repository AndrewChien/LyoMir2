# 持锁外部调用消除验证报告（2026-07-13）

## 结论

Phase 9“持锁期间禁止脚本、日志 IO、数据库 IO、网络发送和外部回调”已完成生产迁移与自动化门禁。Roslyn 对当前可修改生产锁体执行目标调用扫描，结果为 0 违规；并发专项与首轮固定回归均通过。

本报告证明的是锁内目标外调已按当前扫描口径消除，且关键顺序、容量、重入、异常、随机读取和两阶段重验证语义没有在测试中回归。当前没有真实固定负载下的 contention、吞吐、P99/P99.9 数据，因此不把锁数量下降描述为已证明的性能增益，也不提前关闭 Phase 9 阶段门禁。

## 实施范围

### 有界串行执行器

`SystemModule.Common.BoundedSerialExecutor` 与 `Robot.Core` 内部实现用有界 FIFO 队列串行访问非线程安全外部资源：

- 容量包含正在执行项；
- 单执行器最大 active 为 1；
- 同执行器 drain 线程重入立即执行；
- 调用方同步获得结果；
- 原异常对象通过 `ExceptionDispatchInfo` 传播；
- 不持有 `Monitor` 或 `SemaphoreSlim` 执行外部操作。

这保留了原同步边界并将过载变为显式拒绝，代价是慢外部资源仍会使提交者等待。

### 快照与两阶段重验证

日志、脚本钩子、订阅者和注册表在锁内复制稳定快照，锁外执行外部逻辑。`MirLog records.ToArray()` 会产生批次数组分配；在没有分配热点证据前，不以池化复杂度换回锁内 sink 调用。

`PersistenceWriteQueues` 先锁内选候选，锁外执行 `canSupersede`，再锁内按身份和在途状态重验证。序列号锁外保留、锁内按序插入，所以并发下可不连续但队列顺序单调。

### 偏移随机读取

WZL/WZX、WIL/WIX 与 DATA 读取改用 `RandomAccess.Read` 显式偏移，不再共享 `FileStream.Position`。压缩缓存 miss 在锁外读取和压缩，锁内 double-check 发布；允许并发重复计算，不允许持锁 IO。

## 静态门禁口径

`LockExternalCallGuardTests` 扫描生产 `LockStatementSyntax`，检查文件/目录 IO、日志、数据库、网络发送、Dispose/Close、委托、脚本编译/加载/卸载、journal 计数和已知外部资源创建形态。排除：

- 测试和负载工程；
- `bin`、`obj`、`.git`；
- `00-LyoCrystalServer禁止修改`、`01-OpenMir2-C禁止修改`；
- `src/GameSvr/ScriptSystem/ReferenceOpenMir2`。

当前结果：

```text
LockExternalCallGuardTests：1/1 通过
目标锁内外调：0 违规
```

该门禁无法证明所有动态调用链都无外部副作用；新增 API 或别名形态需要扩展规则。

## 迁移后锁基线

| 分类 | 分组数 | 站点数 | 占分组 | 占站点 |
| --- | ---: | ---: | ---: | ---: |
| 必要 | 38 | 141 | 40.0% | 38.8% |
| 所有权消除 | 17 | 97 | 17.9% | 26.7% |
| 快照替代 | 26 | 69 | 27.4% | 19.0% |
| 可分片 | 14 | 56 | 14.7% | 15.4% |
| 合计 | 95 | 363 | 100.0% | 100.0% |

清单覆盖 75 个生产文件。`LockClassificationInventoryTests` 重新扫描并核对 Manifest/CSV，专项 1/1 通过。

## 并发专项

| 专项 | 结果 | 覆盖语义 |
| --- | --- | --- |
| SystemModule BoundedSerialExecutor | 4/4 通过 | FIFO、单 active、硬容量、重入、原异常对象 |
| Robot.Core BoundedSerialExecutor | 4/4 通过 | FIFO、单 active、硬容量、重入、原异常对象 |
| ImageResourceRandomAccessTests | 通过 | 24 worker 并发 raw/compressed 随机读取，无共享游标串扰 |
| JSON 原子并发读写 | 通过 | 16 worker Save/TryLoad，最终 JSON/快照一致，无 `.tmp` 残留 |
| Persistence 两阶段重验证 | 通过 | 锁外谓词期间候选可完成，不替换已消失对象 |
| 锁内外调门禁 | 1/1 通过 | 目标调用 0 违规 |
| 锁分类清单 | 1/1 通过 | 363 站点/95 组完整一致 |

## 固定验证

文档更新前首轮：

```text
Robot.Core.Tests：117/117 通过
GameSvr.Simulation.Tests：127/127 通过
GameSvr.ScriptCompatibilityTests：1,936/1,936 通过
LyoMir2.sln Release：0 warning / 0 error
```

文档更新后第二轮：

```text
Robot.Core.Tests：117/117 通过
GameSvr.Simulation.Tests：127/127 通过
GameSvr.ScriptCompatibilityTests：1,936/1,936 通过
LyoMir2.sln Release：0 warning / 0 error
```

两轮固定验证结果一致；额外以 `--no-build` 复核脚本兼容测试仍为 1,936/1,936。

## 已知权衡与后续

- 串行执行器容量与各调用点过载策略需在真实压力下继续调优；
- 快照数组和并发缓存 miss 重复计算需要用分配/CPU 剖析决定是否优化；
- 本次没有固定性能机锁竞争与尾延迟对照，Phase 9“锁竞争显著下降”仍未完成；
- 统一锁顺序、长持锁诊断、全局静态状态收口和高频计数分片仍是后续独立待办；
- 后续修改锁体、调用别名或外部 API 时，必须同时运行外调门禁与锁分类清单门禁。
