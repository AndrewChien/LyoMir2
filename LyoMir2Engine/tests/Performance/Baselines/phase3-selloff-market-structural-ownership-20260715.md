# Phase 3 寄售市场结构所有权迁移验证报告

- 日期：2026-07-15
- 对照基线提交：`73ab299f`（Phase 3 排行快照与沙巴克持久化拆分）
- 配置：Release，目标框架 .NET 8，Windows
- 设计：`docs/Architecture/ADR/ADR-0123-phase3-selloff-market-structural-ownership.md`

## 完成范围

- 将寄售列表的唯一结构所有者迁入 `GlobalDomainRuntimeService.Market`，生产代码统一通过 `M2Share.SellOffMarket` 访问。
- 旧 `M2Share.sSellOffItemList` 由公开静态字段降为兼容属性，保留既有测试替换和恢复全局列表的行为。
- 所有结构操作受同一分类锁保护；枚举和 `Snapshot()` 使用数组快照，不暴露可被并发修改的内部 `List<TDealOffInfo>`。
- 锁分类清单更新为 394 处/98 组；必要锁为 172 处/41 组。
- 数据库全链验证中修复角色正文静默空编码、默认物品固定数组膨胀、AI 停服保存验收过期、DBSvr 连接表竞态和断连 token 提前回池。

## 数据与专项验证

- 修复前完整 `SaveHumDataPacket` protobuf：67,693 B；旧编码结果：90,258 B，超过旧二进制静默拒绝阈值。
- 修复后完整 `SaveHumDataPacket` protobuf：4,096 B；EDcode 后：5,462 B。
- EDcode、默认物品形状、非零扩展字段和完整角色帧：27/27 通过。
- 市场结构、锁分类和既有寄售兼容：21/21 通过。
- Socket 断连生命周期：1/1 通过。
- 临时隔离发布布局 `--validate-db-pending-drain-and-exit`：退出码 0，耗时 102.5 秒。

## 完整验证

- GameSvr.ScriptCompatibility：2,290/2,290 通过。
- Robot.Core：128/128 通过。
- GameSvr.Simulation：140/140 通过。
- `LyoMir2.sln` Release：0 warning / 0 error。

## 未完成边界

本批没有实现 listing ID/revision、预约/提交/取消状态机、专用 Writer 命令化或跨玩家资产原子结算；行会/沙巴克即时写也仍存在。因此根待办保持 `[ ]`，不得将结构线程安全解释为完整市场事务迁移。
