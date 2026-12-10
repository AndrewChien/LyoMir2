# Phase 3 寄售 listing 状态机验证报告

- 日期：2026-07-15
- 对照基线提交：`45a0a882`（Phase 3 多地图综合阶段门禁）
- 配置：Release，目标框架 .NET 8，Windows
- 设计：`docs/Architecture/ADR/ADR-0126-phase3-selloff-listing-state-machine.md`

## 完成范围

- 为寄售挂单增加稳定 `ListingId` 与单调 `Revision`，加载旧数据、批量替换和兼容视图恢复时统一分配并去重。
- 建立预约、提交、取消状态机；并发购买只允许一个预约者成功，错误、陈旧、重复令牌均拒绝。
- 在原 `UseItems` 列中引入版本 1 envelope，持久化挂单身份、revision、预约恢复元数据和物品；旧 JSON 物品数组保持兼容。
- 重启时把中断状态 4 恢复到预约前状态，清理预约字段并推进 revision，保证旧令牌无法跨重启提交。
- 四个状态迁移均使用显式诊断锁，不在锁内执行委托或外部调用；生产锁清单为 398 处/98 组，必要锁 176 处。

## 正确性验证

- 64 路并发预约同一 listing：成功 1，失败 63。
- 初始 revision 为 1；预约、提交或取消各推进一次；重启恢复额外推进一次。
- 版本化载荷可恢复 listing/revision、预约前价格/买家和物品；旧数组仍可由 `DeserializeUserItems` 读取。
- 寄售状态机、锁分类和锁内外调专项：12/12 通过。
- 临时隔离三服务布局 `--validate-db-pending-drain-and-exit`：退出码 0，耗时 146.4 秒；覆盖真实 SQLite `TBL_GOLDSALES`、snapshot journal、重载、在线买卖链和旧物品反序列化入口。

## 完整验证

- GameSvr.ScriptCompatibility：2,306/2,306 通过。
- Robot.Core：128/128 通过。
- GameSvr.Simulation：140/140 通过。
- `LyoMir2.sln` Release：0 warning / 0 error。

## 未完成边界

本批没有把 `TPlayObject.ClientBuySellOffItme` 接入 reservation API，也没有实现买家货币、卖家入账、买家物品与 listing 的跨玩家原子结算或专用 Writer 命令化。行会/沙巴克即时写仍未全部迁移，根待办必须保持 `[ ]`。
