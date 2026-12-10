# Phase 3 市场卖家动作 Writer 验证报告

- 日期：2026-07-16
- 对照基线提交：`16151f6a`（Phase 3 沙巴克防御布局与运行态快照）
- 配置：Release，目标框架 .NET 8，Windows
- 设计：`docs/Architecture/ADR/ADR-0153-phase3-market-seller-actions-writer.md`

## 完成范围

- 新增指定买家取消、卖家撤单预约/提交/取消和卖家收益预约/提交/取消 API，全部复用既有 Market Writer。
- 玩家撤单、指定买家取消和上线领取收益改读稳定快照并调用领域 API，不再直接写本批对应状态或按陈旧索引删除。
- 卖家动作以 listing ID、revision、reservation ID、卖家名和预约前状态共同校验；取消恢复旧状态、价格和买家名并推进 revision。
- journal 克隆补齐 listing/revision 和预约恢复元数据，同时保持物品及 `btValue` 深复制。
- 锁分类清单同步为 409 个站点、99 个锁组；rank 98 市场锁组由 18 个站点增至 23 个，“必要”类别为 182 个站点。

## 可复现行为

- 指定买家取消使用错误 revision 或错误卖家均返回 false；精确身份提交后状态为 `N=3`、revision 从 1 增至 2，旧 revision 重试被拒绝。
- `N=3` 的卖家挂单预约后变为处理中 `N=4`；取消恢复买家名、价格和状态，再次预约后旧令牌不能提交，新令牌只删除该 listing。
- 64 个并发调用者同时预约 `N=1` 的卖家收益时恰好一个成功；成功令牌提交为 `N=2`、revision 为 3，预约字段清空，重复提交失败。
- journal 克隆保持 `ListingId=77`、`Revision=12` 及五项预约元数据；源与克隆的物品数组、物品实例和 `btValue` 数组均不是同一引用。
- headless 通过正式 Market Writer 提交指定买家取消、收益领取和撤单，并在一次故障命令后继续工作、停服排空。

本批目标是所有权和身份正确性，不宣称吞吐提升。新增 5 个 rank 98 短临界区，但所有文件、数据库、玩家、脚本和日志副作用均在锁外；没有新增队列、线程、Timer 或无限重试。真实市场吞吐和锁竞争应由后续整服负载门禁评估。

## 验证结果

- 市场与锁清单组合专项：21/21 通过，其中市场验收 20 项、锁清单 1 项；
- `--validate-global-domain-runtime-and-exit`：退出码 0，输出包含 `dedicated global and market writers with seller-action reservations`；
- GameSvr.ScriptCompatibility：2,384/2,384 通过；
- Robot.Core：128/128 通过；
- GameSvr.Simulation：153/153 通过；
- `LyoMir2.sln` Release：0 warning / 0 error。

## 风险

- 卖家撤单的资产返还与挂单删除不是同一 durable 事务；崩溃可能保留已返还的挂单。
- 卖家收益的挂单完成与脚本/货币发放不是同一 durable 事务；崩溃可能留下 `N=2` 但收益未发放。
- 当前取消只是进程内补偿，无法替代 WAL、outbox、数据库幂等表或重启重放。
- journal 克隆身份修复确保快照不丢字段，但不等于跨资产提交已原子化。

## 未完成边界

后续必须以固定事务 ID 覆盖买家扣款、卖家收益、买家物品、撤单返还和挂单状态，先 durable 记录意图，再由 DBSvr 或等价持久化边界幂等应用并确认，逐个崩溃点重放，且只有全部确认后清理事务记录。Phase 4、模块边界和最终验收也仍有未完成项，根 TODO 第 144 项保持未勾选。
