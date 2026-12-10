# Phase 1 热路径清理验证报告

- 日期：2026-07-14
- 候选工作树基线：`92c83506`
- 配置：Release，Windows 11 10.0.26200.8655，Intel Core i9-9900（8C/16T），.NET 8.0.28，X64 RyuJIT，Concurrent Workstation GC
- 设计：`docs/Architecture/ADR/ADR-0097-phase1-hot-path-cleanup.md`

## 范围

本项汇总提交 `2fdb0569`、`c7a16d3e` 的集合/日志优化，并补齐机器人配置热重载快照、怪物掉落、饰品/寄售/命令常量判断和商人类型分派。不修改管理、启动、迁移和兼容参考源码中的冷路径 LINQ，也不声称全仓库已经不存在 `ArrayList` 或反射。

确认并持续门禁的方法包括：

- `UserEngine.ProcessWorldTick`
- `RobotPlayObject.Run`
- `StandardRobotBehavior.Decide`
- `RobotPlayObject.CaptureAIConfigRuntimeState`
- `RobotConfigHotReloadMonitor.CollectWatchFiles`
- `UserEngine.ApplyMonDropItem`
- `UserEngine.FindMerchant`

这些方法禁止 LINQ 枚举、闭包、临时 `ArrayList` 装箱和反射式类型分派。本报告对应提交当时仍保留公开脚本兼容字段 `m_AISayMsgList`；后续 ADR-0098 已明确承担外部程序集重编译影响，将其迁移为冷侧泛型集合和热侧紧凑数组快照。

## 热重载快照微基准

命令：

```powershell
dotnet run --project .\Performance\Benchmarks\Performance.Benchmarks.csproj `
  -c Release --no-restore -- `
  --filter "*RobotSnapshotCloneBenchmarks*" `
  --job short
```

输入包含 13 个装备名、13 个装备槽、49 个背包条目、17 个技能条目、48 个背包名、13 条 `ArrayList` 消息、16 个技能 ID 和 48 个物品 MakeIndex；物品使用生产 `TUserItem` 及其全部可变数组的真实深复制构造器。两条路径返回等价且独立拥有的快照。

| 方法 | Mean | StdDev | Allocated | Gen0 | Gen1 | 相对耗时 | 相对分配 |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| `LegacyLinqSnapshotClone` | 15.21 μs | 0.382 μs | 93.31 KB | 11.4136 | 1.8921 | 1.00 | 1.00 |
| `DirectLoopSnapshotClone` | 13.21 μs | 0.388 μs | 90.76 KB | 11.1084 | 1.8463 | 0.87 | 0.97 |

结果：同输入下新路径耗时约下降 13.2%，单次分配下降约 2.55 KB（2.7%）。快照仍需创建独立对象图，因此不以“零分配”为目标；下降来自移除 LINQ 迭代器、按容量构造列表和取消 `btValue` 二次复制。

ShortRun 为 1 launch、3 warmup、3 iteration，99.9% 置信区间较宽，耗时只用于方向性判断；分配由 MemoryDiagnoser 逐操作统计。

## 既有集合与日志基线

同机历史结果来自 `tests/Performance/Baselines/hot-path-allocations-20260712.md`：

| 场景（每次 1,024 次操作） | 旧路径 | 新路径 | 分配变化 |
| --- | ---: | ---: | ---: |
| 技能集合判断 | 239.699 μs / 262,144 B | 0.591 μs / 0 B | -100% |
| 日志记录入队/出队 | 23.971 μs / 32,768 B | 20.132 μs / 0 B | -100% |

日志的后台管理缓冲始终先完整记录；Low 采样与过载丢弃位于控制台队列侧。系统没有可据此跳过调用者字符串构造的“关闭日志”分支，本项不宣称完全延迟格式化。

## 行为与结构门禁

- 快照回滚保持装备名、装备槽、背包、技能、消息和生成 ID 的数量与顺序。
- `TUserItem` 及其 `btValue`、附加整数等可变数组为深复制；空列表元素保持为空。
- `TUserMagic` 运行态对象为独立副本，`MagicInfo` 沿用旧语义共享元数据引用。
- AI 配置和怪物掉落复用直接值判断；饰品、寄售状态和命令操作符不再创建临时数组或装箱集合。
- 商人查找直接使用 `NormNpc` 继承契约，不再调用 `GetType` 或 `Convert.ChangeType`。
- `MirLog` 既有测试继续覆盖有界队列、关键同步回退、Low 采样和后台管理记录完整性。

## 测试与构建

- Phase 1 热路径专项：3/3 通过。
- Robot.Core：128/128 通过。
- GameSvr.Simulation：135/135 通过。
- GameSvr.ScriptCompatibility：2,047/2,047 通过。
- `LyoMir2.sln` Release：0 warning / 0 error。
- 严格 UTF-8、BOM 保持、U+FFFD、Markdown/C# 结构、`git diff --check` 与禁区改动审计：通过。

## 回滚

这是局部语义等价替换，没有新增 Feature Flag、协议、存档、配置、后台线程、无界队列或池化所有权。需要回退时停止服务并回退本次提交；机器人运行态快照只存在于单次热重载调用中，不产生跨版本状态。
