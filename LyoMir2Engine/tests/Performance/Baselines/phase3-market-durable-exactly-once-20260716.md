# Phase 3 市场资产 durable exactly-once 验证报告

- 日期：2026-07-16
- 对照基线提交：`f4fe9ff1`（Phase 3 市场稳定快照与精确清理）
- 配置：Release，目标框架 .NET 8，Windows，SQLite 与本机 MySQL 127.0.0.1
- 设计：`docs/Architecture/ADR/ADR-0155-phase3-market-durable-exactly-once.md`

## 完成范围

- 新增固定事务 ID、Intent/Prepared fsync WAL、Character 全局顺序屏障和启动重放。
- 新增共享 protobuf payload SHA-256 计算及 DBSvr 实际 hash 复算。
- 新增 DBSvr 跨一至两个角色、全部角色子表、整张市场和幂等事务表的单数据库事务。
- 新增 Schema v17 幂等表与 v18 MySQL InnoDB 强制迁移和验证。
- 普通购买/收益/撤单/指定取消/上架和 HeroM2 上架/下架/停摊全部接入 coordinator。
- HeroM2 批量上架改为一次 `AddRange` Writer 命令；队满拒绝时市场保持零部分写。
- 新增安全停写开关；关闭后拒绝新动作但继续重放已有 Prepared WAL。
- 锁清单更新为 412 个站点、99 个锁组；“必要”185 个，rank 28 为 13 个，rank 98 市场组为 25 个。

## 数据库验证

### SQLite

- 空库迁移：SchemaVersion 18，19 张表。
- 市场事务：同 packet 连续提交 64 次，买家金币 5,000 -> 4,000，卖家金币 100 -> 1,100。
- 物品 `MakeIndex=990001` 只保留一行，事务记录只保留一行，市场快照与 packet 一致。
- 篡改 hash 和同 ID 不同有效 payload hash 均拒绝。
- 第二角色不存在时，第一个角色更新、市场清空和事务记录全部回滚。

### MySQL

- 空库迁移：SchemaVersion 18，19 张表；8 张事务参与表均验证为 InnoDB。
- 与 SQLite 相同的 64 次幂等、资产结果、hash 冲突和不存在角色回滚场景全部通过。
- 临时数据库由验证器创建并在退出前清理。

首次故障注入曾发现本机 MySQL 默认建立非事务表：`Rollback()` 正常返回，但第一个角色金币仍由 4,000 变成 1。该结果否定了原“调用事务 API 即具备原子性”的假设。Schema v18 转换 InnoDB 后，同一故障场景完整回滚并通过，因而将 engine 检查保留为长期门禁。

## WAL 与异常验证

- Intent 与 Prepared 均使用 `CriticalTransaction` write-through + fsync。
- Intent-only 启动扫描删除；Prepared 保持原事务 ID、hash 和 payload。
- Prepared 写盘失败保持 `PendingPreparedJournal`，恢复目录后以同 packet 重试。
- 更早角色保存失败时市场事务不能越过；市场事务失败时后续角色保存不能越过。
- Prepared 成功确认后才删除 WAL；DBSvr 不可用时启动恢复失败并保留 WAL。
- validation bypass 只在显式 scope 生效，抑制 ExecutionContext 后不会流入后台任务。
- kill switch 拒绝新事务但仍重放 Prepared WAL。
- 撤单固定先提交市场删除，再返还资产；购买/上架固定在 Intent 后扣款，并只在 Prepared 成功后发送成功响应。
- 金刚石占位项恢复为货币，未知物品模板在市场提交前拒绝，避免静默丢资产。

## 门禁结果

- 市场 durable 专项：13/13；市场 Writer/状态机专项：22/22；两组合计 35/35。
- 锁清单专项：1/1，总量 412/99 与 CSV 一致。
- `--validate-global-domain-runtime-and-exit`：退出码 0。
- GameSvr.ScriptCompatibility：2,399/2,399。
- Robot.Core：128/128。
- GameSvr.Simulation：153/153。
- `LyoMir2.sln` Release：0 warning / 0 error。

## 性能与容量说明

本批不宣称吞吐提升。每次资产事务增加两次 critical WAL 刷盘、完整角色快照、整张市场快照序列化和一次 DBSvr 数据库事务，这是消除跨资产不一致的明确成本。市场 Writer 与 Character 队列均已有硬容量和背压；新增代码没有创建无界队列、永久线程或 Timer。后续若优化为增量市场行提交，必须在相同 provider、相同数据量和相同 durability 下对照，不能以关闭 fsync 或减少资产范围换取表面性能。

## 完成边界

本批完成根 TODO 第 144 项所要求的全局状态专用服务/分片边界。Phase 4 未完成项、模块拆分、全项目最终吞吐/CPU/分配目标、长稳和最终验收仍保持未勾选。外部脚本文件、外部数据库和第三方副作用不属于本地 exactly-once；参与者只有在调用契约传递事务 ID并自行幂等后才能纳入该保证。
