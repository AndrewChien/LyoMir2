# Phase 3 市场稳定快照与精确清理验证报告

- 日期：2026-07-16
- 对照基线提交：`f47308fe`（Phase 3 市场卖家动作 Writer）
- 配置：Release，目标框架 .NET 8，Windows
- 设计：`docs/Architecture/ADR/ADR-0154-phase3-market-stable-snapshots-exact-cleanup.md`

## 完成范围

- 完成交易记录新增 listing/revision/参与者角色/名称四重身份删除命令。
- 玩家历史清理、查询和交易中判断改为稳定数组快照。
- HeroM2 单物品下架与停止摆摊改为卖家撤单预约/提交/取消，不再按陈旧索引删除。
- NPC 寄售计数及两个查询面板、CommonDB 持久化候选统一使用单次市场快照。
- 锁清单同步为 410 个站点、99 个锁组；rank 98 市场锁组 24 个站点，“必要”类别 183 个站点。

## 可复现行为

- `N=2`、revision 7 的记录使用 revision 6 删除失败；买家名以 Seller 角色删除失败；相同买家名以 Buyer 角色和精确 revision 删除成功。
- HeroM2 两条生产方法均包含卖家预约和精确提交，且不包含 `SellOffMarket.RemoveAt`。
- `TPlayObject.Sale.cs`、`NormNpc.Action.cs`、`CommonDB.cs` 中市场 `Count/index/RemoveAt` 不稳定访问扫描结果为 0。
- headless 对完成记录先用陈旧 revision 验证拒绝，再用精确卖家身份删除，并继续完成撤单和 Writer 排空。

本批不宣称吞吐提升。读路径从多次短锁改为一次固定数组快照，代价是按当前挂单数分配一个引用数组；这是已有 `Snapshot()` 的明确一致性成本。没有新增队列、线程、Timer 或后台任务。

## 验证结果

- 市场与锁清单组合专项：22/22 通过，其中市场验收 21 项、锁清单 1 项；
- `--validate-global-domain-runtime-and-exit`：退出码 0，输出包含 `stable read snapshots and exact completed cleanup`；
- GameSvr.ScriptCompatibility：2,385/2,385 通过；
- Robot.Core：128/128 通过；
- GameSvr.Simulation：153/153 通过；
- `LyoMir2.sln` Release：0 warning / 0 error。

## 风险与未完成边界

- 快照数组中的挂单元素仍可变，当前保证是结构代次稳定和写操作身份校验，不是 immutable aggregate。
- HeroM2 和客户端撤单都仍存在“返还资产后删除挂单”的崩溃窗口。
- 市场购买、收益领取与撤单尚无跨玩家/跨资产 durable exactly-once；后续必须在世界内存变更前 fsync 固定事务记录，通过 Character 域顺序屏障提交 DBSvr，并由唯一事务表在同一数据库事务中应用角色绝对快照和市场快照。
- Phase 4、模块边界和最终验收仍有未完成项，根 TODO 第 144 项保持未勾选。
