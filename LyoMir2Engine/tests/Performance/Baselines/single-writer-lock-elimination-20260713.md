# 单写者消锁验证报告（2026-07-13）

## 范围

本轮不做“把 `lock` 批量替换成 Concurrent 集合”的机械改造，而是只迁移已有明确 owner 的两组生产状态：

| 组件 | 原锁 | 删除站点 | 单写 owner | 跨线程读取/交接 |
| --- | --- | ---: | --- | --- |
| `BoundedPathfindingService` | `_processSync` | 1 | 后台路径 worker；测试仅在 worker 未启动时同步驱动 | 请求/结果继续通过有界环形队列与必要 `_queueSync` 交接 |
| `RobotDecisionBudgetScheduler` | `_sync` | 2 | AI 调度线程 | 12 字段 seqlock 一致快照；机器人 Tick 仍通过有界 world command buffer 提交 |

合计删除 2 个分类组、3 个生产 `lock` 站点。当前 Roslyn 清单为 430 处/123 组，其中“所有权消除”剩余 103 处/19 组。

## 正确性边界

### 路径 worker

- `WorkerLoopAsync` 是生产批处理唯一调用者。
- `ProcessBatchForTests` 检测到已创建 worker 时抛出异常，避免测试入口成为第二写者。
- `_processActive` 只做不等待的重入/并发误用断言；它不提供多写者排队语义。
- A* 工作数组、批数组和缓存均由批处理 owner 写入。
- `_queueSync` 未删除，因为请求生产者、路径 worker 和结果消费者仍是事实上的跨线程参与者。

### 机器人预算

- 首次调度绑定 managed thread ID；外来线程写入立即失败。
- 同线程重入调度立即失败，避免回调递归破坏游标和预算。
- 快照读取不触碰写侧 HashSet、数组和游标。
- seqlock 读者验证发布前后 sequence，拒绝撕裂的多字段组合。
- 快照 holder 固定复用，没有每 Tick 创建 Concurrent 容器或快照对象。

## 专项验证

```text
BoundedPathfindingServiceTests：5/5 通过
RobotDecisionBudgetSchedulerTests：13/13 通过
锁分类 + 机器人预算组合：14/14 通过
```

覆盖：

- worker owner 存在时测试直驱拒绝；
- 无 worker 的确定性批处理、缓存、容量和调用线程零分配基线保持；
- 10,000 次并发快照读取期间持续由原 owner 推进 31 个世界 Tick；
- 外来写线程被拒绝；
- 当前锁清单 430 处/123 组与 CSV 一致。

## 首轮固定验证

```text
Robot.Core.Tests：112/112 通过
GameSvr.Simulation.Tests：127/127 通过
GameSvr.ScriptCompatibilityTests：1,929/1,929 通过
LyoMir2.sln Release：0 warning / 0 error
```

文档更新后第二轮相同验证再次得到 112/112、127/127、1,929/1,929，解决方案 Release 编译 0 warning、0 error。

## 不宣称的内容

- 未声称剩余 103 个“所有权消除”站点已经迁移；它们仍需逐个建立 owner 或命令交接。
- 未声称所有 430 个保留锁都不存在持锁 IO、顺序反转或长持锁问题；这是后续独立待办。
- 未采集固定性能机上的 contention/吞吐/P99 对照，因而不以本报告关闭 Phase 9 阶段门禁。
