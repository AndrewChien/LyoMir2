# Phase 3 生产寄售购买预约接入验证报告

- 日期：2026-07-15
- 对照基线提交：`f139b5dc`（寄售 listing 状态机持久化）
- 配置：Release，目标框架 .NET 8，Windows
- 设计：`docs/Architecture/ADR/ADR-0127-phase3-selloff-production-reservation-wiring.md`

## 完成范围

- `ClientBuySellOffItme` 从直接状态字节写入迁到 Snapshot + Reserve + Commit/Cancel。
- 同一 listing 的生产购买请求以 listing ID、revision 和 reservation ID 做唯一提交校验，陈旧或并发请求不能重复扣款和发物品。
- 佣金取消、非法费用、费用加法溢出、余额不足和提交前异常均释放预约；已扣款但提交失败时按原货币类型退款。
- 在线卖家提交为状态 2，离线/挂机卖家提交为状态 1；旧脚本触发、交易记录、物品发放和持久化行为保持兼容。
- 源码门禁禁止生产购买方法重新直接写状态 0/1/2/4。

## 验证结果

- 寄售、个人商店、拍卖、脚本拒绝/代结算与多货币专项：29/29 通过。
- 临时隔离三服务布局 `--validate-db-pending-drain-and-exit`：退出码 0，耗时 109.2 秒。
- 全链确认 SQLite 购买前重载、买家扣款、卖家到账、买家物品、最终状态 2、当前交易记录保留、DB 快照和 journal 均正确。
- GameSvr.ScriptCompatibility：2,307/2,307 通过。
- Robot.Core：128/128 通过。
- GameSvr.Simulation：140/140 通过。
- `LyoMir2.sln` Release：0 warning / 0 error。

## 未完成边界

提交后的卖家脚本/资产、买家背包或地图掉落、listing 和数据库尚无统一事务日志及逆操作；本批只完成生产预约接入，不等同于跨玩家原子结算。市场专用 Writer、行会/沙巴克即时写也仍未完成，根待办必须保持 `[ ]`。
