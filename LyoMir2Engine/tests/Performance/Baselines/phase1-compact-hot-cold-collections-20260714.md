# Phase 1 泛型紧凑集合与冷热分离验证报告

- 日期：2026-07-14
- 候选工作树基线：`30f974f7`
- 配置：Release，Windows 11 10.0.26200.8655，Intel Core i9-9900（8C/16T），.NET 8.0.28，X64 RyuJIT，Concurrent Workstation GC
- 设计：`docs/Architecture/ADR/ADR-0098-phase1-compact-hot-cold-collections.md`

## 生产清单

统计只包含活动 GameSvr C# 源码中的真实声明、构造和签名，不把注释、测试、Benchmark 或 `ScriptSystem/ReferenceOpenMir2` 差分基线计入生产所有权。

| 所有权 | 改造前引用 | 改造后 | 结果 |
| --- | ---: | ---: | --- |
| 机器人消息与 AI 配置 | 6 | 0 | 冷侧 `IList<string>`，热侧已发布 `string[]` |
| 游戏/登录审计保留 | 6 | 0 | `List<string>`，仍由有界 best-effort 域维护 |
| 行会公告与团队战名单 | 4 | 0 | `List<string>` |
| TXT/C# 任务日记 | 5 | 0 | `List<string>` |
| 城堡金币查询 | 3 | 0 | `List<string>` / `ICollection<string>` |
| 登录会话输出 | 1 | 0 | `ICollection<TSessInfo>` |
| 永久为空的怪物/路径点死集合 | 4 | 0 | 字段、构造和无调用 Count 一并删除 |
| **合计** | **29** | **0** | 活动生产所有权完成迁移 |

`ReferenceOpenMir2` 仍有 4 处可执行旧 `ArrayList`，用于差分测试的旧引擎输入，不是生产路径；专项测试固定该排除边界，防止用修改旧基线伪造生产清零。

## 冷写热读

`RobotSayMessageCollection` 是唯一消息所有者：

```text
AI 配置/脚本冷写
  -> List<string> 完整构建
  -> RobotSayMessageCollection.ReplaceWith
  -> 复制 string[]
  -> Volatile.Write 发布
  -> RobotPlayObject.Struck 使用固定数组引用热读
```

公开 `IList<string>` 的 `Add`、`Insert`、索引赋值、`Remove`、`RemoveAt`、`Clear` 都会发布新数组。已取得的旧数组永不原地修改，因此热读不会观察半完成更新。配置回滚通过相同入口恢复顺序、重复项和空值。

审计的冷热边界保持不变：战斗、交易和登录调用者只提交有界 Audit 命令，兼容 `List<string>` 由 best-effort worker 冷侧维护；满载保持 8,192 条并按 FIFO 淘汰。

## 微基准

命令：

```powershell
dotnet run --project .\Performance\Benchmarks\Performance.Benchmarks.csproj `
  -c Release --no-restore -- `
  --filter "*CompactCollectionBenchmarks*" `
  --job short
```

每次操作固定读取 10 条消息 16,384 次，并累加字符串长度，避免无效代码消除。

| 方法 | Mean | Error | StdDev | Ratio | Allocated |
| --- | ---: | ---: | ---: | ---: | ---: |
| `LegacyArrayListMessageRead` | 43.74 μs | 1.737 μs | 0.095 μs | 1.00 | 0 B |
| `CompactArrayMessageRead` | 29.00 μs | 0.347 μs | 0.019 μs | 0.66 | 0 B |

新热布局耗时下降约 33.7%。两条读取路径本身都不分配，因此分配门禁由真实 `RobotPlayObject` 的 10,000 次读取测试补充，结果为当前线程 0 B。ShortRun 为 1 launch、3 warmup、3 iteration；耗时用于方向性与回归比较。

## 行为门禁

- 冷集合批量替换后与调用者列表脱离，外部后续修改不会污染热快照。
- 每类修改都发布新数组，先前数组的顺序、空值和内容保持稳定。
- AI 配置失败回滚继续恢复消息、物品、技能和生成 ID。
- 泛型审计缓冲保持 8,192 条硬容量及 FIFO 顺序。
- `m_MonFreeList`、`FPointList` 和无调用 `TPointManager.Count` 不再存在。
- 活动生产目录源码门禁禁止 `ArrayList` 回流。

## 测试与构建

- Phase 1 泛型紧凑集合专项：5/5 通过。
- Phase 1 热路径专项：3/3 通过。
- Robot.Core：128/128 通过。
- GameSvr.Simulation：135/135 通过。
- GameSvr.ScriptCompatibility：2,052/2,052 通过。
- `LyoMir2.sln` Release：0 warning / 0 error。
- 严格 UTF-8、BOM 保持、U+FFFD、Markdown/C# 结构、`git diff --check` 与禁区改动审计：通过。

## 回滚

本次没有新增协议、存档、队列、线程或池化内存。外部程序集若依赖旧机器人/行会/任务日记字段元数据或城堡/会话方法签名，需要与服务器一起重新编译；无法同步升级时停止服务并回退本次提交。热快照只存在于进程内，不需要数据迁移或清理。
