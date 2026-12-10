# 脚本数据库世界 Tick 隔离验证（2026-07-16）

## 覆盖范围

本次补充 ADR-0059 未覆盖的世界间接调用链：通用 NPC SQL、账户资料变量、NPC 持久化邮件，以及在线物品/技能数据库重载。

## 固定容量

| 边界 | 默认上限 | 满载/停服行为 |
|---|---:|---|
| 脚本数据库待处理任务 | 1,024 条 | `TryEnqueue=false`，不等待 |
| 脚本数据库待处理负载 | 8 MiB | `TryEnqueue=false`，不等待 |
| 当前执行任务 | 1 条，单条最多 8 MiB | 独占专用后台线程 |
| persistence→world 完成交接 | 既有 `WorldDomainCommand` 硬容量 | 拒绝并计入 `CompletionRejected` |
| 账户资料缓存 | 8,192 项，TTL 5 分钟 | LRU 淘汰，未命中异步预取 |
| 单次邮件领取加载 | 64 封 | 后续批次由下一次请求继续 |
| 单条脚本 SQL 负载 | 64 KiB | 即时拒绝 |

后续总边界硬化（2026-07-16）：`completionRequiresWorld=false` 与 Worker 直调 completion 已删除；账户资料缓存发布也统一进入有界 `WorldDomainCommand`，详见 ADR-0164。

## 故障与恢复结果

`BlockedScriptDatabaseIsBoundedAndCannotStopWorldTicksThenRecovers`：

- 第一个数据库任务在专用工作线程等待故障信号；
- 两条待处理任务占用 256 B，达到测试容量 2；
- 额外条数和 513 B 超字节预算任务均即时拒绝；
- 故障信号未释放时，真实 `UserEngine.ProcessWorldTick` 完成 5/5 Tick；
- 释放后结果为 accepted=3、completed=2、failed=1、pending=0、in-flight=0、completion-rejected=0；
- 停服后的新任务即时拒绝。

`RealScriptSqliteWriteWaitsOnlyOnDatabaseWorkerWhileWorldAdvances`：

- SQLite 写事务持有真实数据库锁；
- 世界作用域中的 `ScriptSqlExecutor.ExecuteNonQuery` 返回已接受且 affectedRows=0；
- 数据库工作者保持 in-flight=1 时，世界完成 5/5 Tick；
- 释放锁后后台 INSERT 成功，独立连接查询到 1 条目标记录。

`DatabaseCommandHardGuardRejectsBeforeProviderExecutionInsideWorldTick`：

- 世界作用域直接进入 `GameDatabaseCommandUtil.ExecuteNonQuery(null)`；
- 在空参数/provider 解析前即抛出 `WorldDatabaseIoRejectedException`；
- `DatabaseIoRejected` 至少增加 1。

固定复核结果：专项 4/4、GameSvr.Simulation.Tests 153/153、Robot.Core.Tests 128/128、GameSvr.ScriptCompatibilityTests 2,406/2,406；`LyoMir2.sln` Release 编译 0 warning / 0 error。本报告不替代最终 24 小时真实网络/数据库长稳。
