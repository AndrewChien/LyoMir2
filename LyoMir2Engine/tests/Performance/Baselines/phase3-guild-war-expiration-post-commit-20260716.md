# Phase 3 行会战争过期 PostCommit 验证报告

- 日期：2026-07-16
- 对照基线提交：`c8a5da00`（Phase 3 行会备份两阶段 Writer）
- 配置：Release，目标框架 .NET 8，Windows
- 设计：`docs/Architecture/ADR/ADR-0146-phase3-guild-war-expiration-post-commit-dispatch.md`

## 完成范围

- 新增全局有界 PostCommit 单消费者，生命周期、失败隔离、背压和停服排空由 `GlobalDomainRuntimeService` 管理。
- 周期战争过期 Writer 返回过期对手、职位和关系快照，不执行消息、玩家刷新或文件保存。
- 管理器维护在 Writer 内只投递提交后动作；PostCommit 使用提交时职位快照广播/刷新，并在行会持久化门内保存最新状态。
- 新增 10 项 `lyomir2.global.post_commit.*` 指标，无新增 Monitor `lock`。

## 可复现行为

- 同时存在一场过期战争和一场有效战争时，提交只删除过期项；返回集合拒绝 `Clear`，删除前快照仍保留两场战争，发布快照只保留有效项。
- 真实 `AssociationManager.Run` 在全局 Writer 线程提交过期，PostCommit 的 `thread_id` 与 Writer 不同，分服文件在 PostCommit 排空后不再包含过期对手。
- 人工阻塞第一个 PostCommit 动作期间，全局 Writer 仍同步返回线程 ID；后续动作故意失败后第三个动作继续执行，最终 `drained=3`、`failed=1`、`pending=0`。
- headless 输出包含 `post-commit dispatch` 并以退出码 0 完成。

本批不提供吞吐数据。战争过期是低频控制面路径，本批证据证明不受控外调不再占用唯一状态 Writer，并验证有界队列和生命周期语义，不用于宣称整服吞吐提升。

## 验证结果

- 战争过期 PostCommit 专项：4/4 通过；
- 关系/状态 Writer、PostCommit 与锁架构组合：11/11 通过；
- `--validate-global-domain-runtime-and-exit`：退出码 0；
- GameSvr.ScriptCompatibility：2,363/2,363 通过；
- Robot.Core：128/128 通过；
- GameSvr.Simulation：153/153 通过；
- `LyoMir2.sln` Release：0 warning / 0 error。

## 风险

- 文件/玩家副作用失败不会回滚战争状态，错误通过日志和指标暴露。
- PostCommit 饱和会让投递者等待容量；这属于有界背压而不是静默丢失。持续饱和必须通过 pending/backpressure 指标告警并扩容或修复慢副作用。
- 本批没有把手工取消战争的跨双方关系操作升级为单条跨行会事务；该路径已经分别使用固定 Writer 命令，仍保留第二侧独立提交语义。

## 未完成边界

职位 Core 最终私有化、沙巴克即时状态和市场跨资产事务仍未完成，根 TODO 第 144 项保持未勾选。
