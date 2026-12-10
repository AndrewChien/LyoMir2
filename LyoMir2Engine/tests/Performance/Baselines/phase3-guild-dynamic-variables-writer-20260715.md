# Phase 3 行会动态变量 Writer 验证报告

- 日期：2026-07-15
- 对照基线提交：`9abe8f1e`（Phase 3 行会关系快照 Writer）
- 配置：Release，目标框架 .NET 8，Windows
- 设计：`docs/Architecture/ADR/ADR-0142-phase3-guild-dynamic-variables-writer.md`

## 完成范围

- 行会动态变量从公开 `Dictionary<string, TDynamicVar>` 迁入 `Association` 私有 Core。
- 声明、计算和文件加载提交统一进入全局 Writer。
- 变量值复制为不可变快照，并通过大小写不敏感只读字典发布。
- 占位符、引用读取、当前对象读取、保存和在线排行只消费快照。
- `LOADVAR` 文件读取与 `SAVEVAR` 文件写入均留在调用线程，Writer 不执行该文件 I/O。

## 可复现行为

- 32 路唯一声明全部成功，16 路同名声明仅 1 个成功。
- 64 路 `counter + 1` 最终为 64；除零返回明确结果且不改变值。
- 字符串 `+/-`、同类型加载更新、缺失变量加载新增和异类型加载拒绝均通过。
- 计算前快照在计算、加载后仍保持原值；`ReadOnlyDictionary` 拒绝 `Clear`。
- 真实 NPC 脚本将行会积分从 7 加至 12，保存到 GB2312 兼容配置文件，改为 1 后加载恢复为 12；`<$GUILD(积分)>` 同步返回 12。

本批不提供吞吐数据。动态变量属于脚本低频状态，当前证据只证明 Writer 串行、快照隔离和脚本兼容，不用于宣称整服性能改善。

## 验证结果

- 行会动态变量 Writer 专项：2/2 通过；
- 动态变量脚本与排行组合专项：5/5 通过；
- GameSvr.ScriptCompatibility：2,350/2,350 通过；
- `--validate-global-domain-runtime-and-exit`：退出码 0；
- Robot.Core：128/128 通过；
- GameSvr.Simulation：153/153 通过；
- `LyoMir2.sln` Release：0 warning / 0 error。

## 回滚与风险

- 状态 Writer 可由 `LYOMIR2_GLOBAL_STATE_WRITER_MODE=Disabled` 回滚，私有 Core 不重新公开。
- 行会变量使用内存快照，只有脚本显式 `SAVEVAR` 才写指定文件，保持旧持久化语义。
- 玩家和全局动态变量仍是各自的可变字典；它们不属于行会对象，但后续若要求跨线程访问，需要按各自所有者单独迁移。

## 未完成边界

行会玩家/消息/文件副作用拆分、沙巴克即时状态和市场跨资产事务仍未完成，根 TODO 第 144 项保持未勾选。
