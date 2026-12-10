# Phase 3 行会职位 Core 最终私有化验证报告

- 日期：2026-07-16
- 对照基线提交：`614f4308`（Phase 3 行会战争过期 PostCommit）
- 配置：Release，目标框架 .NET 8，Windows
- 设计：`docs/Architecture/ADR/ADR-0147-phase3-guild-roster-core-private-ownership.md`

## 完成范围

- `Association.m_RankList` 从程序集内部字段收窄为真正私有的职位 Core。
- 活动生产代码继续只通过领域命令写、深只读快照读，`Association.cs` 外部 `.m_RankList` 引用为零。
- 脚本兼容夹具从未初始化对象和直接字段注入迁移到 `GuildLoadCandidate`、固定验证命令与 `GuildRosterSnapshot`。
- 在线成员引用绑定增加固定内部验证命令，仍由全局状态 Writer 串行执行，不返回职位 Core。

## 可复现行为

- 反射读取 `m_RankList` 时 `IsPrivate=true` 且 `IsPublic=false`。
- 活动生产目录排除冻结参考实现后，`Association.cs` 外无 `.m_RankList`；脚本兼容测试除门禁字符串外也无直接访问。
- 行会移动、会长转移、职位编辑、加载和脚本成员计数场景均通过候选或领域命令准备数据，并通过快照读取职位和成员。
- 既有加载与职位 Writer 专项继续证明旧快照脱离、只读集合拒绝修改、并发命令整体提交。

本批没有引入运行时快路径，也不提供吞吐提升数据。收益是把已经完成的 Writer/快照所有权收口为编译期不可绕过的边界，而不是性能数字。

## 验证结果

- 职位私有化专项：2/2 通过；
- 行会职位/加载/备份/PostCommit/锁架构组合：19/19 通过；
- `--validate-global-domain-runtime-and-exit`：退出码 0；
- GameSvr.ScriptCompatibility：2,363/2,363 通过；
- Robot.Core：128/128 通过；
- GameSvr.Simulation：153/153 通过；
- `LyoMir2.sln` Release：0 warning / 0 error。

## 风险

- 固定验证入口为程序集内部 API，后续若生产代码开始调用应由源码门禁阻止并改用正式领域命令。
- 候选提交会执行真实领域不变量；未来新增不变量时，测试夹具必须显式提供合法状态，不能恢复无构造函数注入。
- 本批不改变职位文件格式、协议格式或玩家副作用顺序，相关兼容风险由既有全量脚本测试覆盖。

## 未完成边界

沙巴克即时状态和市场跨资产事务尚未完成，根 TODO 第 144 项保持未勾选。
