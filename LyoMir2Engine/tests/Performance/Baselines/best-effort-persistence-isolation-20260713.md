# 非关键持久化隔离验证（2026-07-13）

## 目标

验证慢审计、排行或其他 best-effort 写入不会占用角色/账户关键持久化执行线程，并确认审计积压具有硬上限。

## 执行拓扑

| Lane | 线程 | 域 | 唤醒/轮询 |
|---|---|---|---|
| Critical | GameSvr-CriticalPersistence | Character、Account | 原 FrontEngine 200 ms 周期 |
| BestEffort | GameSvr-BestEffortPersistence | Item、Guild、WorldState、Audit、Ranking | 独立 AutoResetEvent + 200 ms 兜底 |

Audit 默认容量 8,192，Ranking 默认容量 512；兼容审计保留列表最多 8,192 条。所有容量均为硬上限，入队使用即时成功/拒绝，不等待空位。

## 故障注入

`SlowAuditWriteCannotBlockCriticalAccountWorker`：

1. 向 Audit 域提交一个等待释放信号、最长阻塞 5 秒的委托；
2. 启动独立 best-effort worker 并等待审计委托进入执行；
3. 在审计仍阻塞时向 Account 域提交关键写；
4. 由 critical 处理入口执行账户写；
5. 账户写完成、Account 深度为 0，Audit 仍为 in-flight，且两个执行线程 ID 不同；
6. 释放审计并确认 Audit 深度最终归零。

该场景直接证明慢非关键委托不能占用关键 lane，而不仅是检查队列名称。

## 审计生产路径

现有战斗、交易、物品、城堡和登录路径继续调用 `AddGameDataLog` / `AddLogonCostLog`，但两者现在只尝试进入 Audit 有界队列。队列拒绝时累计计数并采样输出：

`[AUDIT-BACKPRESSURE] stream=... rejected=... reason=...`

当前 `ScriptRankingService` 是只读数据库快照，没有排行写生产者；新增 Ranking 独立有界域和 `TryEnqueueRankingWrite` 作为后续写入的唯一合规入口，不虚构迁移数量。

## 首轮固定验证

```text
Robot.Core.Tests                   112/112
GameSvr.Simulation.Tests          118/118
GameSvr.ScriptCompatibilityTests  1,848/1,848
LyoMir2.sln Release               0 warning, 0 error
```

## 结论

角色/账户关键写与审计、排行等非关键写已具有独立执行资源和独立有界队列。慢非关键写可造成自身积压或明确拒绝，但不能再串行占住角色关键持久化 worker。

## 文档后二轮固定验证

```text
Robot.Core.Tests                   112/112
GameSvr.Simulation.Tests          118/118
GameSvr.ScriptCompatibilityTests  1,848/1,848
LyoMir2.sln Release               0 warning, 0 error
```
