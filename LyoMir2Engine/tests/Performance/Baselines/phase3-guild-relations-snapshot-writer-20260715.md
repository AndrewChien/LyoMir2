# Phase 3 行会关系快照 Writer 验证报告

- 日期：2026-07-15
- 对照基线提交：`6c99ea07`（Phase 3 行会职位 Core 所有权）
- 配置：Release，目标框架 .NET 8，Windows
- 设计：`docs/Architecture/ADR/ADR-0141-phase3-guild-relations-snapshot-writer.md`

## 完成范围

- 公告、联盟、战争和会战成员从公开可变集合迁入 `Association` 私有 Core。
- 新增四集合关系快照和不可变战争值快照，写后通过 `Volatile` 原子发布。
- 公告、联盟、战争、Mirror 同步、过期维护和会战成员结构写统一进入全局 Writer。
- 玩家 UI、战斗关系、登录提示与文件保存只消费稳定快照。
- 双向开战失败使用反向领域命令补偿，不再修改返回的可变战争权威。

## 可复现行为

- 32 个并发战争目标全部提交且每目标仅一个记录；战争值更新后旧快照仍保留原开始 Tick 与持续时间。
- 32 个并发会战成员全部发布；公告、联盟、战争和会战成员集合转换为 `IList<T>` 后仍拒绝 `Add/Clear`。
- 重复联盟新增/删除明确返回失败；战争过期命令按 Tick 删除并发布新快照。
- `AssociationManager`、Mirror、玩家和 Actor 活动源码不再引用旧关系字段。
- 保存路径捕获一次 `GuildRelationsSnapshot` 和 `GuildRosterSnapshot` 后生成完整行会文件。

本批不提供吞吐数据。关系更新是低频领域写，当前证据只证明单写者、快照隔离和兼容行为；不能据此推断整服 Tick、CPU 或 GC 改善。

## 验证结果

- 行会关系 Writer 专项：2/2 通过；
- 行会关系/数值/职位与战争脚本组合专项：10/10 通过；
- GameSvr.ScriptCompatibility：2,347/2,347 通过；
- `--validate-global-domain-runtime-and-exit`：退出码 0；
- Robot.Core：128/128 通过；
- GameSvr.Simulation：153/153 通过；
- `LyoMir2.sln` Release：0 warning / 0 error。

## 回滚与风险

- 状态 Writer 可由 `LYOMIR2_GLOBAL_STATE_WRITER_MODE=Disabled` 回滚；私有关系 Core 不重新公开。
- 快照包含 `Association` 身份引用，但不暴露目标行会内部状态；调用方需要目标状态时必须读取目标自己的快照。
- 周期过期后的广播和保存仍在全局维护 Writer 上执行，慢磁盘或玩家回调仍可能延长该 Writer 的维护轮次。

## 未完成边界

行会动态变量、加载/备份/职位编辑副作用拆分、沙巴克即时状态和市场跨资产事务仍未完成，根 TODO 第 144 项保持未勾选。
