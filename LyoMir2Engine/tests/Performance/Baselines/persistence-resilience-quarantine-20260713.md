# 数据库退避熔断与永久错误隔离验证（2026-07-13）

## 目的

验证 DBSvr 与 LoginSvr 保存路径均已完成 transient-only 指数退避、Closed/Open/HalfOpen 单探针熔断，以及不可重试错误的有界隔离和明确告警。本报告记录功能与故障注入结果，不把本地 SQLite 自检包装为生产 MySQL 性能结论。

## 覆盖范围

- DBSvr：Character、HumRecord 保存域。
- LoginSvr：Account 保存域及账号 journal 恢复调用路径。
- transient 分类：SQLite locked/busy/timeout，MySQL deadlock、lock wait timeout、连接中断等既有分类。
- 隔离容量：每个服务进程 256 条故障元数据。
- 业务 payload：继续由既有 Character/Account journal 保留；隔离队列本身不承诺跨进程持久化。

## 故障注入结果

| 场景 | 期望 | 结果 |
|---|---|---|
| 连续三次 transient 后成功 | 延迟 10/20/40 ms，第四次成功 | 通过 |
| transient 达阈值 | 进入 Open | 通过 |
| Open 冷却期调用 | 保存委托不执行并计入拒绝 | 通过 |
| 冷却到期并发探测 | 只允许一个 HalfOpen 探针 | 通过 |
| HalfOpen 成功 | Closed、清零 transient 失败 | 通过 |
| HalfOpen transient 失败 | 立即重新 Open | 通过 |
| 永久 SQL 错误 | 不重试、隔离、告警、原异常抛出 | 通过 |
| 相同永久错误两次 | depth=1、occurrences=2、coalesced=1 | 通过 |
| 超过 256 个不同错误 | depth=capacity、evicted 增长 | 通过 |
| 永久错误后正常调用 | 不被熔断，可正常执行 | 通过 |
| 真实 SQLite table locked | 首次失败，释放锁后重试写入 | 通过 |

## 运行命令

```powershell
dotnet run --project .\DBMigrator\DBMigrator.csproj -c Release -- --validate-db-resilience-and-exit --db-type Sqlite --temp-dir .\artifacts\db-resilience-quarantine
dotnet run --project .\LoginSvr\LoginSvr.csproj -c Release -- --validate-db-resilience-and-exit --temp-dir .\artifacts\login-db-resilience-quarantine
```

两端均返回退出码 0。DBSvr 日志可直接观察 `[SAVE-QUARANTINE]` 的 sequence、occurrences、depth/capacity 和 evicted；LoginSvr 通过其日志队列执行同一告警路径。

## 首轮固定验证

```text
Robot.Core.Tests                   112/112
GameSvr.Simulation.Tests          118/118
GameSvr.ScriptCompatibilityTests  1,843/1,843
LyoMir2.sln Release               0 warning, 0 error
```

## 自动门禁

`PersistenceResilienceSourceTests` 防止以下回退：

- 任一服务删除 transient 分类或指数退避；
- 删除 HalfOpen、单探针标志或拒绝/恢复指标；
- 永久错误不再调用共享隔离队列或不输出 `[SAVE-QUARANTINE]`；
- 隔离队列失去硬容量、最旧淘汰、同错误合并或可观测指标。

## 结论

本项实现的是保存故障控制面：临时错误有限重试并熔断，恢复只单探针；永久错误立即隔离告警且不污染 transient 熔断。崩溃丢失窗口、关键交易更强持久化仍属于下一独立待办，尚未在本报告中宣称完成。
