# Phase 3 行会职位 Core 所有权验证报告

- 日期：2026-07-15
- 对照基线提交：`722686a1`（Phase 3 行会职位领域命令）
- 配置：Release，目标框架 .NET 8，Windows
- 设计：`docs/Architecture/ADR/ADR-0140-phase3-guild-roster-core-ownership.md`

## 完成范围

- 可变职位 Core 字段从 `public` 降为 `internal`，外部程序集只能使用快照和领域方法。
- 加载、指定文件加载、备份解散和客户端职位编辑统一进入全局 Writer。
- Writer 线程重入时直接执行 Core，保持管理器批量加载和脚本同步返回语义。
- 反射与源码门禁固定字段可见性和四个命令入口。

## 可复现行为

- `Association.m_RankList` 反射结果为 `IsAssembly=true`、`IsPublic=false`。
- 活动 `GameSvr` 排除权威类和冻结参考目录后，外部 `.m_RankList` 引用为 0。
- `load-guild`、`load-guild-file`、`backup-guild` 和 `update-rank` 均通过 `ExecuteGuildStateWrite`。
- GameSvr.ScriptCompatibility 2,345 项覆盖行会解析、加载、职位、会长、解散和改名链且全部通过。

本批不提供吞吐数据，也不声称同步文件操作适合长期占用 Writer。收益仅是所有状态写先受同一有界单写者约束；副作用拆分后的延迟和吞吐才有比较意义。

## 验证结果

- 行会职位领域命令专项：2/2 通过；
- GameSvr.ScriptCompatibility：2,345/2,345 通过；
- `--validate-global-domain-runtime-and-exit`：退出码 0；
- Robot.Core：128/128 通过；
- GameSvr.Simulation：153/153 通过；
- `LyoMir2.sln` Release：0 warning / 0 error。

## 回滚与风险

- 状态 Writer 可由 `LYOMIR2_GLOBAL_STATE_WRITER_MODE=Disabled` 回滚；可变字段不会重新公开。
- 文件慢或玩家回调阻塞会占用全局 Writer，这是下一批必须消除的已知风险。
- 友元测试仍可直接设置内部字段用于旧解析契约，源码门禁负责禁止活动生产回流。

## 未完成边界

加载/备份/职位编辑两阶段拆分、版本化持久化快照、其余行会集合、沙巴克和市场事务仍未完成，根 TODO 第 144 项保持未勾选。
