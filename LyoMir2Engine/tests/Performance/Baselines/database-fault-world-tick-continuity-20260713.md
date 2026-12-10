# 数据库故障下世界 Tick 连续性验证（2026-07-13）

## 目标

验证数据库慢调用或断开失败不会把等待传播到世界 Tick，并确认持久化写入、角色加载请求及 persistence→world 交接都具有可观测硬上限。

## 有界边界

| 边界 | 默认硬容量 | 满载行为 | 关键指标/告警 |
|---|---:|---|---|
| Account | 1,024 | 即时拒绝，不等待 | depth、in-flight、high-watermark、rejected |
| Character | 1,000 | 安全条件下聚合，否则即时拒绝 | 同上 |
| Item | 4,096 | 即时拒绝 | 同上 |
| Guild | 512 | 即时拒绝 | 同上 |
| WorldState | 512 | 即时拒绝 | 同上 |
| Audit | 8,192 | best-effort 即时拒绝 | `[AUDIT-BACKPRESSURE]` |
| Ranking | 512 | best-effort 即时拒绝 | 域队列指标 |
| 角色加载请求 | 1,024 | 关闭本次登录连接 | `[DB-LOAD-BACKPRESSURE]` |
| 已加载角色结果交接 | 1,024 | FrontEngine 返回失败并关闭用户 | `[DB-HANDOFF-BACKPRESSURE]` |
| 金币完成通知交接 | 1,024 | 丢弃本次世界通知并告警 | `[DB-HANDOFF-BACKPRESSURE]` |

所有入口都采用即时成功/拒绝语义，不等待空位，也不允许列表自动形成无界 backlog。

## 慢数据库与断开故障注入

`SlowOrDisconnectedPersistenceCannotStopWorldTicksAndBacklogIsBounded` 使用 Account 容量 3、加载请求容量 2：

1. critical worker 租约第一个 Account 委托并等待释放信号，模拟数据库调用长期变慢；
2. 阻塞期间再接受两个返回 `false` 的委托，模拟数据库断开后的明确失败；
3. 第 4 个 Account 写因硬容量 3 即时拒绝；
4. 数据库信号仍未释放时，另一任务连续执行真实 `UserEngine.ProcessWorldTick` 5 次并在 2 秒保护窗口内完成；
5. 观测 Account capacity=3、depth=3、in-flight=1、high-watermark=3、rejected-capacity=1；
6. 两个加载请求被接受，第 3 个因容量 2 拒绝；取消已接受请求后 pending=0、completed=2。

测试没有用伪计数替代 Tick：执行路径包含实际 Inputs、Humans、Monsters、Merchants、Npcs、Events、Outputs 等世界阶段。模拟断开委托尚排在慢调用之后，因此该时点验证的是“失败 backlog 有界且世界线程不等待”，不是宣称两个失败委托已经完成。

## 停服与交接锁验证

- `LoadRequestsRejectImmediatelyAfterPersistenceStopsAccepting`：保留既有 pending 后停止接收，新请求即时拒绝，观测 accepting=false、rejected-stopped=1；删除原请求后 pending 回到 0。
- `PersistenceToWorldHandoffsHaveHardCapacityAndReleaseTheirLock`：角色结果和金币通知各填满 1,024 条，第 1,025 条触发拒绝；随后从另一任务取得指标，验证 `sub_4AE514` 的 `try/finally` 已释放锁。

金币通知满载时数据库操作可能已经成功。测试只证明通知内存队列有界及锁可释放，不宣称数据库回滚、自动补偿或 exactly-once。

## 固定验证结果

首轮（文档更新前）：

- `dotnet test .\Robot.Core.Tests\Robot.Core.Tests.csproj -c Release --nologo`：112/112；
- `dotnet test .\GameSvr.Simulation.Tests\GameSvr.Simulation.Tests.csproj -c Release --nologo`：118/118；
- `dotnet test .\GameSvr.ScriptCompatibilityTests\GameSvr.ScriptCompatibilityTests.csproj -c Release --nologo`：1,851/1,851；
- `dotnet build .\LyoMir2.sln -c Release --nologo`：0 warning / 0 error。

## 结论与限制

数据库慢调用被限制在 persistence worker，断开失败记录只能占用各域硬容量，登录请求与 world 交接也不再存在无界列表。故障注入期间 5 个真实世界 Tick 在慢数据库信号释放前完成，因此本项的连续性和有界积压验收通过。

本报告不是固定 CPU、磁盘和数据库服务器上的性能基线，不提供吞吐提升百分比。生产容量仍需依据高水位、拒绝率和恢复时间调优，但硬上限与即时拒绝语义必须保留。
