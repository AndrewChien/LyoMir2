# 角色持久化批量 SQL 验证（2026-07-13）

## 目的

验证 Phase 7 的角色聚合保存已经真实采用多行 SQL、显式事务、prepared 命令与参数复用，并记录批大小和耗时；本报告是功能与结构基线，不将单机 SQLite 数字包装为 MySQL 生产性能结论。

## 实现范围

- 集合批量表：`TBL_ITEM`、`TBL_Storages`、`TBL_CHARACTER_MAGIC`、`TBL_LIMITED_HERO`。
- 默认批大小：16 行。
- 命令策略：按实际批行数缓存 SQL 形状；首次绑定后 `Prepare()`，后续相同形状只更新参数值。
- 事务策略：角色主表与全部子表共享一次显式事务，成功 commit，异常 rollback。
- 连接策略：MySQL 使用 `DatabaseConfig.NormalizeMySqlConnectionString` 的 Pooling/Min/Max 配置；保存连接由 `using` 释放并归还 MySqlConnector pool。

## 运行时场景

命令：

```powershell
dotnet run --project .\DBMigrator\DBMigrator.csproj -c Release -- `
  --validate-play-data-roundtrip-and-exit `
  --db-type Sqlite `
  --temp-dir .\artifacts\play-data-batch-validation
```

环境：

- Windows / PowerShell；
- Release；
- .NET SDK `11.0.100-preview.5.26302.115`；
- SQLite 临时数据库；
- 执行日期：2026-07-13。

每个角色快照填充：

- 角色装备 + 背包合计 40 行；
- 仓库 40 行；
- 技能 32 行；
- 受限英雄 1 行。

40 行按 `16 + 16 + 8` 拆分，32 行按 `16 + 16` 拆分，能够真实经过同 SQL 形状的第二批参数复用路径。

## 观测结果

新增与更新的结构指标一致：

| 指标 | 结果 |
|---|---:|
| 批量总行数 | 113 |
| 批命令数 | 9 |
| 最大批大小 | 16 |
| prepared 命令数 | 6 |
| 参数复用次数 | 3 |
| `TBL_ITEM` | 40 行 / 3 命令 / max 16 |
| `TBL_Storages` | 40 行 / 3 命令 / max 16 |
| `TBL_CHARACTER_MAGIC` | 32 行 / 2 命令 / max 16 |
| `TBL_LIMITED_HERO` | 1 行 / 1 命令 / max 1 |
| 事务结果 | committed=true |

本轮样例日志中：

- InsertCharacter：批量 SQL 4 ms，事务 232 ms；
- UpdateCharacter：批量 SQL 3 ms，事务 19 ms；
- 第二个 InsertCharacter：批量 SQL 3 ms，事务 18 ms。

首次事务包含临时库首次写入成本，以上耗时只用于证明指标可采集且事务耗时覆盖批量 SQL，不作为吞吐基线或优化百分比。

## 数据一致性

运行时回归在新增和更新后重新读取整个角色聚合，逐字段检查：

- 角色主表与 RGB 外观；
- 能力和奖励属性；
- 装备、背包、仓库及全部扩展物品字段；
- 技能；
- 状态、任务、每日任务和脚本命令状态；
- 受限英雄快照；
- 快速索引、查询摘要、按 ID/名称删除标记。

结果全部通过，说明 multi-row INSERT 未改变原聚合语义。

## 自动门禁

`PersistenceSqlBatchingSourceTests` 防止以下实现回退：

- 四张集合表绕过 `SqlBatchInsertExecutor`；
- 删除 `BeginTransaction`、`Commit` 或 `Rollback`；
- 删除 `Prepare()`、同批行数命令缓存或参数值复用；
- 删除批大小、SQL/事务耗时、pooling 和分表摘要字段；
- MySQL 保存不再使用规范化连接串或不再由外层释放连接。

## 首轮固定验证

```text
Robot.Core.Tests                   112/112
GameSvr.Simulation.Tests          118/118
GameSvr.ScriptCompatibilityTests  1,840/1,840
LyoMir2.sln Release               0 warning, 0 error
```

## 结论与限制

本项已满足批量 SQL、显式事务、参数复用、连接池接入和批大小/耗时观测要求。尚未在固定 MySQL 性能机测量吞吐或 P99，因此不声明具体性能提升。指数退避、熔断、不可重试隔离和关键交易持久化仍由后续 TODO 独立完成。
