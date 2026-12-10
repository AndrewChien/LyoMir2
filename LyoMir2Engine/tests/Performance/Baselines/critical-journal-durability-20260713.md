# 关键交易强持久化与崩溃丢失窗口验证（2026-07-13）

## 目标

验证账号、非幂等金币和寄售快照采用显式 WriteThrough + Flush(true) 强持久化路径，并给出可审计的应用层崩溃丢失窗口；同时保证世界线程不重新承担磁盘 IO。

## 策略矩阵

| 数据域 | 模式 | journal 与数据库顺序 | 可接受窗口 |
|---|---|---|---|
| LoginSvr 账号 | CriticalTransaction | journal fsync 成功后写数据库 | 成功确认后 0 条 |
| GameSvr 寄售快照 | CriticalTransaction | journal fsync 成功后写数据库 | 成功确认后 0 个快照 |
| GameSvr 非幂等离线金币 | CriticalTransaction | 世界线程入队；worker 先 fsync 后写数据库 | enqueue-to-fsync-start 1,000 ms，超限告警 |
| GameSvr 角色聚合快照 | BufferedSnapshot | worker 原子写 journal 后保存 | 非关键、可合并，不冒充同步交易 |

## 实现观测

`DurableJournalFile` 记录 writes、criticalWrites、bytes、flushMilliseconds、failures；关键 journal 输出：

```text
[JOURNAL-DURABILITY] kind=Account durability=CriticalTransaction bytes=1154 flushMs=0 totalMs=2 id=...
[JOURNAL-DURABILITY] kind=GoldChange durability=CriticalTransaction bytes=211 flushMs=1 totalMs=3 id=...
[JOURNAL-DURABILITY] kind=SellOffSnapshot durability=CriticalTransaction bytes=3349 flushMs=0 totalMs=2 id=...
```

本机 NVMe/缓存环境中的 0 ms 只是 Stopwatch 毫秒分辨率结果，不代表没有执行 `Flush(true)`，也不作为生产延迟承诺。

## 自动验证

`DurableJournalFileTests` 覆盖：

- WriteThrough 关键写及原子覆盖；
- BufferedSnapshot 指标隔离；
- 失败计数和临时文件清理；
- 三类关键域、角色快照模式和金币 worker 顺序源码门禁；
- 1,000 ms 最大可接受窗口与 `[JOURNAL-DURABILITY-SLO]` 超限告警门禁。

LoginSvr 运行时命令：

```powershell
dotnet run --project .\LoginSvr\LoginSvr.csproj -c Release -- --validate-db-pending-drain-and-exit
```

结果为账号 journal 幂等恢复、停服拒绝、未确认 journal 阻止误报成功全部通过，并实际输出五次 CriticalTransaction durability 日志。

GameSvr 的完整 pending-drain 综合场景在本机继续运行到金币与寄售强 journal 均成功落盘，但随后命中该综合场景原有的「普通在线玩家 pending 数量」环境断言；该失败发生在强 journal 验证之后，固定三组测试与本项新增实际文件 IO 测试均通过，因此本报告不把该综合命令虚假写成全通过。

## 首轮固定验证

```text
Robot.Core.Tests                   112/112
GameSvr.Simulation.Tests          118/118
GameSvr.ScriptCompatibilityTests  1,847/1,847
LyoMir2.sln Release               0 warning, 0 error
```

## 文档后二轮固定验证

```text
Robot.Core.Tests                   112/112
GameSvr.Simulation.Tests          118/118
GameSvr.ScriptCompatibilityTests  1,847/1,847
LyoMir2.sln Release               0 warning, 0 error
```

## 结论

关键账号、离线金币和寄售数据已经具备显式同步落盘路径及失败可见性；角色高频快照保持非阻塞架构。对于非幂等金币，强 journal 解决的是「未落盘即访问数据库」和进程崩溃后无证据的问题，不宣称已经实现可自动重放的 exactly-once 账本。
