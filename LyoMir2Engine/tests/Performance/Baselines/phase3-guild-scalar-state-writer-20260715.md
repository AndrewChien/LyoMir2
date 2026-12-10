# Phase 3 行会纯状态 Writer 验证报告

- 日期：2026-07-15
- 对照基线提交：`29bdc9b1`（Phase 3 市场专用 Writer）
- 配置：Release，目标框架 .NET 8，Windows
- 设计：`docs/Architecture/ADR/ADR-0136-phase3-guild-scalar-state-writer.md`

## 完成范围

- 为全局领域有界队列增加同步返回值和异常传播，不另建行会永久线程。
- 行会六项数值、经验、结盟授权和会战纯状态写进入唯一全局 Writer；读取改为原子快照。
- 队列满和停止中明确拒绝，启动前/完全停止后保留兼容内联；Feature Flag 可回滚即时状态写。
- 修复全局 Writer 停止后线程 ID 不清零，并增加九项 `state_writer` 指标。
- 保持旧 `m_n*` 赋值语法以及 `TeamFightDeadList` 反射字段类型兼容。

## 可复现行为

- 并发经验：64 路 `GainExp(1)` 后 `Experience=64`，线程集合基数为 1，且等于 `Metrics.WriterThreadId`。
- 并发会战：32 路各加 3 分并登记成员，最终 `nContestPoint=96`、成员数 32。
- 硬容量：容量 1 时第一项正在执行、第二项 Pending=1，第三项抛出有界队列拒绝；无无界等待。
- 故障：一个状态命令异常使 Failed 增长，后续命令仍返回 7。
- 停止：排空期间旁路写被拒绝；阻塞解除后 Pending=0、WriterThreadId=0，完全停止后兼容调用在线程内完成。

本批没有进行同配置吞吐基准，也不声称变快。同步状态命令增加一次有界排队、线程切换和完成通知，其收益是单写所有权、并发守恒与故障边界；性能结论必须等完整领域迁移后按真实脚本负载单独比较。

## 验证结果

- `Phase3GuildStateWriterAcceptanceTests`：3/3 通过；
- `--validate-global-domain-runtime-and-exit`：退出码 0，覆盖同步状态写、异常隔离和完整停服边界；
- GameSvr.ScriptCompatibility：2,339/2,339 通过，包含旧脚本数值加减与反射兼容；
- Robot.Core：128/128 通过；
- GameSvr.Simulation：153/153 通过；
- `LyoMir2.sln` Release：0 warning / 0 error。

## 回滚与风险

- `LYOMIR2_GLOBAL_STATE_WRITER_MODE=Disabled` 回到旧即时调用线程写；市场 Writer 使用独立开关，不受影响。
- 同步等待意味着 Writer 被文件或长命令占用时调用方会等待；队列有硬上限且拒绝可观测，但后续仍需把文件持久化与玩家/地图副作用分离。
- 公开兼容集合尚未变成不可变快照，本报告不能用于证明完整行会线程安全或完整全局状态迁移。

## 未完成边界

成员/职位、公告、联盟、战争、动态变量、行会注册表、沙巴克即时状态和市场跨资产事务仍需迁移。上述边界闭环前，根 TODO 第 144 项保持未勾选。
