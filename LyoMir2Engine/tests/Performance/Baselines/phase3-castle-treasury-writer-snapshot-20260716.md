# Phase 3 沙巴克金库 Writer 与快照验证报告

- 日期：2026-07-16
- 对照基线提交：`5396eaf7`（Phase 3 行会职位 Core 私有化）
- 配置：Release，目标框架 .NET 8，Windows
- 设计：`docs/Architecture/ADR/ADR-0148-phase3-castle-treasury-writer-snapshot.md`

## 完成范围

- 沙巴克金库总额和当日收入从公开字段迁入 `TUserCastle` 私有 Core，并一次发布不可变快照。
- 配置加载、税收、GM 调整、脚本/NPC 扣费和玩家存取款进入固定 `castle` Writer 命令。
- 维修/雇佣采用先预扣、Writer 外执行副作用、拒绝或异常退款的提交协议。
- 配置保存消费同一快照并显式写零，生产与测试旧字段引用为零。

## 可复现行为

- 初始 1,000 金币并发执行 64 次 10 金币借记后余额为 360；再并发 64 次时恰好 36 次成功，最终余额为 0，没有超支或丢更新。
- 借记前快照仍保持 1,000/100，新快照为 0/100；后续 GM 增加 50 只改变新快照。
- 40 金币副作用在调用线程阻塞时，Writer 仍能同步提交增加 10；回调线程 ID 与 Writer 不同。
- 返回 false 和抛出异常的 20 金币副作用都恢复原余额，异常对象继续传播。
- headless 不读取正式 `Server.conf`，输出包含 `castle treasury snapshots` 并以退出码 0 完成。

本批不提供吞吐提升数据。金库属于低频控制面，本批证据用于证明状态所有权、守恒、补偿和 Writer 隔离，不用于宣称整服 Tick 性能提升。

## 验证结果

- 沙巴克金库专项：3/3 通过；
- 城堡/TXT/锁架构组合：9/9 通过；
- `--validate-global-domain-runtime-and-exit`：退出码 0；
- GameSvr.ScriptCompatibility：2,366/2,366 通过；
- Robot.Core：128/128 通过；
- GameSvr.Simulation：153/153 通过；
- `LyoMir2.sln` Release：0 warning / 0 error。

## 风险

- 门墙和守卫仍是旧世界对象；回调内部若在部分创建后抛错，退款不等于回滚对象图。
- 玩家存取款使用内存补偿，不是跨 src/GameSvr/DBSvr 的持久化原子事务。
- 全局 Writer 饱和或停止会明确拒绝同步命令；调用方异常不会静默旁路回字段写入。

## 未完成边界

沙巴克归属、战争列表、门墙对象图和市场跨资产事务仍未完成，根 TODO 第 144 项保持未勾选。
