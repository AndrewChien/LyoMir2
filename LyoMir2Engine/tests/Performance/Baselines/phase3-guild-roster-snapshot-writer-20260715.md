# Phase 3 行会成员职位快照 Writer 验证报告

- 日期：2026-07-15
- 对照基线提交：`74c5abce`（Phase 3 行会注册表 Writer）
- 配置：Release，目标框架 .NET 8，Windows
- 设计：`docs/Architecture/ADR/ADR-0138-phase3-guild-roster-snapshot-writer.md`

## 完成范围

- 新增两层只读成员职位深快照，固定保存职位、成员名和在线玩家引用。
- 成员加入、退出、登录绑定和登出解绑由全局有界 Writer 串行提交，写后原子发布新快照。
- 行会内部查询/人数/会长/广播，以及行会召回、脚本目标、在线人数、客户端列表和删除检查迁到稳定快照。
- 状态提交与脚本前后回调、玩家显示/引用、跨服通知分阶段执行。
- 增加无正式配置的直接注入构造与 headless 成员压力场景。

## 可复现行为

- 128 个不同名称并发加入后成员数为 128；32 个相同名称提交成功数严格为 1。
- 删除 64 个唯一成员后当前成员数为 65，逐项查询结果与删除集合一致。
- 删除前快照继续报告 129 人，证明后续 Writer 提交不会原地修改已发布对象图。
- 对职位集合或成员集合强制转换为 `IList<T>` 后执行 `Clear` 均抛出 `NotSupportedException`。
- 测试结束 `Pending=0`，接纳命令数不少于 224；headless 场景完整排空并退出 0。

本批不声称吞吐提升。成员/职位属于低频复杂领域，深复制与同步排队增加写侧固定成本，收益是稳定无锁读、同名并发守恒和清晰的状态/世界副作用边界。完整全局领域迁移后仍需用真实行会脚本负载比较旧路径。

## 验证结果

- `Phase3GuildRosterWriterAcceptanceTests`：2/2 通过；
- 行会 Writer 组合专项：7/7 通过；
- `--validate-global-domain-runtime-and-exit`：退出码 0；
- GameSvr.ScriptCompatibility：2,343/2,343 通过；
- Robot.Core：128/128 通过；
- GameSvr.Simulation：153/153 通过；
- `LyoMir2.sln` Release：0 warning / 0 error。

## 回滚与风险

- `LYOMIR2_GLOBAL_STATE_WRITER_MODE=Disabled` 可回到旧调用线程提交，但不保证并发守恒。
- 快照持有 `TPlayObject` 引用，仅保证成员到玩家的关联在该版本稳定，不把玩家对象本身变为跨线程不可变。
- 文件保存尚未消费同一不可变持久化 DTO；并发后续提交可能与较慢保存交错，仍需独立有界持久化队列和版本拒绝。
- NPC 会长/职位变更与角色改名仍使用过渡发布入口，公开旧集合尚不能删除。

## 未完成边界

NPC 职位写、改名回滚、公告、联盟、战争、会战成员、动态变量、解散/备份和文件事务仍需迁移；沙巴克与市场事务也未闭环。根 TODO 第 144 项保持未勾选。
