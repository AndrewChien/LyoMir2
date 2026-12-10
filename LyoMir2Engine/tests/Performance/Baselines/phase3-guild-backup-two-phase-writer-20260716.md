# Phase 3 行会备份解散两阶段 Writer 验证报告

- 日期：2026-07-16
- 对照基线提交：`c535b60d`（Phase 3 行会加载与持久化两阶段 Writer）
- 配置：Release，目标框架 .NET 8，Windows
- 设计：`docs/Architecture/ADR/ADR-0145-phase3-guild-backup-two-phase-writer.md`

## 完成范围

- 行会备份清空由单条全局 Writer 命令提交，并返回清空前后各三类只读快照。
- `.bak` 固定保存清空前职位/关系，主文件固定保存该次提交发布的空职位/关系。
- 备份、主文件和 INI 在同一实例持久化门内顺序执行，不与普通保存交错。
- 玩家解绑、职位刷新和显示名刷新移至提交与持久化之后，并保护已经改绑其他行会的玩家。
- 旧 `BackupGuildFileCore` 已删除，生产入口签名和管理器解散顺序保持兼容。

## 可复现行为

- 预置 1 个成员、1 条公告、1 个联盟、1 场战争、1 个会战成员和 1 个动态变量后，提交结果完整保留六类清空前数据，当前状态与三个清空后快照全部为空。
- 32 路并发清空全部成功串行提交，恰好 1 个结果携带原成员，其余结果观察到已清空状态；Writer Pending 最终为 0。
- 真实临时目录中的 `.bak` 包含 `+backup-disk-member` 与 `+backup-disk-notice`，清空主文件不再包含二者，INI 同步落盘。
- Writer Core 源码不包含 `SaveGuildFile`、`SaveGuildInfoFile`、`_persistenceGate`、`M2Share`、`RefRankInfo` 或 `RefShowName`。

本批不提供吞吐数据。行会解散属于低频控制面操作，证据目标是消除唯一全局 Writer 内的不受控 I/O/玩家调用并证明提交一致性，不用于宣称整服吞吐提升。

## 验证结果

- 行会备份专项：3/3 通过；
- 行会加载、注册表、备份与锁架构组合专项：10/10 通过；
- `--validate-global-domain-runtime-and-exit`：退出码 0；
- GameSvr.ScriptCompatibility：2,359/2,359 通过；
- Robot.Core：128/128 通过；
- GameSvr.Simulation：153/153 通过；
- `LyoMir2.sln` Release：0 warning / 0 error。

## 回滚与风险

- 状态 Writer 可由 `LYOMIR2_GLOBAL_STATE_WRITER_MODE=Disabled` 回滚；两阶段提交结果和 Writer 外持久化仍保留。
- 文件写失败不回滚内存清空，保持既有错误处理语义；提交后到落盘完成之间仍存在崩溃窗口。
- 本批没有引入跨 `.bak`、TXT、INI 和总表的磁盘事务，也没有把玩家对象纳入可回滚事务。

## 未完成边界

周期战争过期副作用、职位 Core 最终私有化、沙巴克即时状态和市场跨资产事务仍未完成，根 TODO 第 144 项保持未勾选。
