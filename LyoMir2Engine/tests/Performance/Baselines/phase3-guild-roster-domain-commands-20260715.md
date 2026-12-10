# Phase 3 行会职位领域命令验证报告

- 日期：2026-07-15
- 对照基线提交：`808dc32e`（Phase 3 行会成员职位快照 Writer）
- 配置：Release，目标框架 .NET 8，Windows
- 设计：`docs/Architecture/ADR/ADR-0139-phase3-guild-roster-domain-commands.md`

## 完成范围

- NPC 会长更换、成员转出自动补位和副会长移动改为固定 Writer 领域命令。
- 在线玩家解析、职位显示、跨服通知和文件保存移到状态提交之后。
- 在线角色改名及回滚改为正向/反向 Writer 命令，拒绝目标成员名冲突。
- 删除 NPC 中直接操作职位集合的静态辅助方法，在线刷新只读取深快照。
- 源码门禁固定活动生产代码在 `Association` 外不得引用 `.m_RankList`。

## 可复现行为

- 初始会长 `old-chief`、第二会长 `secondary-chief`、目标 `new-chief` 和普通成员提交后，会长列表严格为 `new-chief, secondary-chief`，`old-chief` 位于职位 99。
- `member -> renamed-member` 返回已重命名；`old-chief -> renamed-member` 返回目标冲突，两个查询结果一致。
- 转出 `new-chief` 后首位会长为 `secondary-chief`，Writer Pending 为 0。
- 无配置 headless 额外执行职位移动、重命名和会长替换，最终会长快照正确并完整停服。
- 活动 `GameSvr` 外部 `.m_RankList` 生产引用为 0。

本批不声称性能提升。目标是移除对象引用原地写和回滚覆盖风险；低频领域命令增加同步排队和快照复制成本，真实吞吐比较留待全局状态完整迁移后的统一负载门禁。

## 验证结果

- `Phase3GuildRosterCommandAcceptanceTests`：2/2 通过；
- 成员职位组合专项：4/4 通过；
- `--validate-global-domain-runtime-and-exit`：退出码 0；
- GameSvr.ScriptCompatibility：2,345/2,345 通过；
- Robot.Core：128/128 通过；
- GameSvr.Simulation：153/153 通过；
- `LyoMir2.sln` Release：0 warning / 0 error。

## 回滚与风险

- `LYOMIR2_GLOBAL_STATE_WRITER_MODE=Disabled` 可恢复调用线程执行，但不保证并发守恒。
- 跨多个行会的会长转移由多个独立命令组成，中途失败尚无统一事务日志；现有调用链保持同步且既有脚本测试覆盖，但后续需要版本化协调器。
- 文件保存失败后的改名可反向补偿内存状态，但文件写本身仍不是原子替换，也没有独立持久化队列版本门禁。
- `m_RankList` 仍为公开兼容字段，虽然活动生产代码已无外部引用，外部二进制扩展仍可能绕过 Writer。

## 未完成边界

内部职位编辑/加载/备份、字段私有化、持久化 DTO、公告、联盟、战争、动态变量、沙巴克和市场事务仍需迁移，根 TODO 第 144 项保持未勾选。
