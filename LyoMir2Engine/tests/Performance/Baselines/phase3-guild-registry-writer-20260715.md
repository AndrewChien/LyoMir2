# Phase 3 行会注册表 Writer 验证报告

- 日期：2026-07-15
- 对照基线提交：`4dc5edf2`（Phase 3 行会纯状态 Writer）
- 配置：Release，目标框架 .NET 8，Windows
- 设计：`docs/Architecture/ADR/ADR-0137-phase3-guild-registry-writer.md`

## 完成范围

- 将 `AssociationManager` 的公开可变 `IList<Association>` 收口为 Writer 私有 `List<Association>`。
- 创建、删除、清空与加载的注册表结构提交进入全局有界 Writer；维护扫描继续在同一 Writer 执行。
- 注册表读路径改为 `Volatile` 发布/捕获的数组快照，对外枚举返回脱离副本。
- 创建前在调用线程解析会长对象，Writer 不主动遍历在线玩家；加载联盟前先发布完整名称快照。
- 运行时服务改为实例依赖，专项和无配置 headless 可直接注入，不触发正式服务器配置加载。

## 可复现行为

- 128 个不同名称由并发调用者提交，最终快照为 128 项且逐项身份一致。
- 32 个相同名称同时提交，成功数严格为 1；加上唯一项后总数为 129。
- 清空调用方取得的列表副本后，权威快照仍为 129 项。
- 64 个已注册对象并发删除后，最终快照为 65 项；已删除名称均查不到，保留名称均返回原对象。
- 测试结束时 Writer `Pending=0`，接纳命令数不少于 224。
- headless 另以 32 个唯一名称、16 个重复名称和并发删除覆盖同一生产实现，完整排空后退出码为 0。

本批不提供吞吐加速结论。注册表是低频全局结构，数组复制和同步排队是可测的写侧成本，换取的是单写所有权、无锁稳定读取和确定的同名冲突结果；真实负载性能门禁应在完整全局领域迁移后统一执行。

## 验证结果

- `Phase3GuildRegistryWriterAcceptanceTests`：2/2 通过；
- `--validate-global-domain-runtime-and-exit`：退出码 0，包含注册表并发、重复拒绝、快照发布和停止排空；
- GameSvr.ScriptCompatibility：2,341/2,341 通过；
- Robot.Core：128/128 通过；
- GameSvr.Simulation：153/153 通过；
- `LyoMir2.sln` Release：0 warning / 0 error。

## 回滚与风险

- `LYOMIR2_GLOBAL_STATE_WRITER_MODE=Disabled` 可回到兼容调用线程写，但不保留并发写保证。
- 快照元素仍是可变 `Association` 引用，不能据此跨线程安全读取成员、职位、联盟或战争集合。
- 创建和删除仍在 Writer 中同步保存文件，备份在提交前执行；I/O 失败只保留旧日志行为，没有数据库或文件级事务补偿。
- `MemberOfGuild` 虽稳定枚举注册表快照，仍会读取尚未快照化的成员列表；完整行会读写隔离必须在后续批次完成。

## 未完成边界

成员、职位、公告、联盟、战争、会战成员、动态变量、玩家引用与文件副作用仍需迁移；沙巴克即时状态和市场跨资产事务也未完成。上述边界闭环前，根 TODO 第 144 项保持未勾选。
