# Phase 1 热数据缓存与 Tick 快照验证报告

- 日期：2026-07-14
- 候选工作树基线：`9e6a8a16`
- 配置：Release，Windows 11 10.0.26200.8655，Intel Core i9-9900（8C/16T），.NET 8.0.28，X64 RyuJIT，Concurrent Workstation GC
- 设计：`docs/Architecture/ADR/ADR-0101-phase1-hot-cache-snapshots.md`

## 完成范围

| 领域 | 完成结果 |
| --- | --- |
| 编码器 | 共享缓存 GB2312/GB18030；活动 SystemModule、GameSvr、RobotSvr、DBMigrator、AdminCore 与 C# 脚本不再重复查找代码页 |
| 技能元数据 | ID、原名、规范化书名三索引 Frozen catalog；完整加载后显式发布，兼容列表变更按身份/版本懒刷新 |
| Tick 时间 | 世界 Tick 边界一次捕获逻辑毫秒和 UTC；同步阶段稳定读取，嵌套作用域恢复 |
| Tick 热配置 | 脚本批量、公告、存档、释放、刷怪、怪物间隔、创业模式、刷怪倍率、在线显示和地面物清理标量按 Tick 冻结 |
| 业务消费者 | 角色、AI 生命周期、商人、怪物、NPC、Buff、ECS、地图门、事件、可见性维护改读同一业务时间 |
| 真实预算 | Human/NPC/Monster/Zen 执行预算与阶段耗时继续读取实时钟，不受 Tick 冻结影响 |
| TXT 模板 | 复用既有有界 LRU，验证容量、命中、未命中、发布和淘汰指标 |
| 怪物模板 | 复用共享 `MonsterTemplateCatalog`，实体只持有模板 ID，查询返回同一冷记录引用 |
| 根只读配置 | 别名数组复制并只读包装，逻辑键/相对路径索引冻结，拒绝外部集合写入 |

## 编码与技能兼容

- 128 路并发读取始终返回同一 GB2312 实例，中文/ASCII 混合文本字节与旧 `Encoding.GetEncoding("gb2312")` 一致。
- 生产源码门禁扫描五个活动根，唯一允许直接创建代码页实例的位置为 `LegacyProtocolEncoding`。测试旧基线、Performance 对照和冻结 `ReferenceOpenMir2` 不计入生产违规。
- 技能重复 ID、重复原名保持首项优先，原名查询继续大小写不敏感。
- 不同技能名归一到同一书名时返回未命中，避免静默选择错误技能。
- 单个已发布 catalog 不跟随源列表变化；`UserEngine.m_MagicList` 的 Add/Remove/Clear/Insert/索引赋值递增版本，变更后的首次查询由单发布者完整构建后替换引用。
- 兼容列表执行 Clear/Add 后，旧 ID/原名立即未命中且新 ID/原名命中；随后 ID 与原名各 100,000 次生产查询合计分配 0 B。规范化书名因现有 normalizer 创建字符串，不纳入零分配声明。

## Tick 一致性与所有权

- 固定输入的 `WorldTickSnapshot` 完整保留世界 Tick、逻辑毫秒、UTC 和 12 个热配置值；捕获后修改源配置不会改变当前快照。
- 嵌套作用域从外层切换到内层，释放内层后恢复外层，释放外层后 `Current` 明确拒绝读取。
- Tick 外 `BusinessTickCount`/`BusinessUtcNow` 明确回退实时钟，供事件构造和跨边界兼容入口使用。
- 100,000 次值类型作用域进入、读取和退出分配 0 B。
- 地图 worker 读取世界线程在 Tick 边界显式发布的逻辑毫秒，并由同步 worker pool 保证所有工作在下一 Tick 覆盖该值前完成，不依赖 ThreadStatic 跨线程传播。
- 源码门禁确认真实 `ProcessWorldTick` 调用 `Capture`/`Enter`，脚本重载与延迟事件读取快照值，同时预算判断仍调用实时 `GetTickCount()`。

## 微基准

命令：

```powershell
dotnet run --project .\Performance\Benchmarks\Performance.Benchmarks.csproj `
  -c Release --no-build -- `
  --filter *Phase1*Benchmarks* --job short
```

BenchmarkDotNet 0.15.8，ShortRun 为 1 次 launch、3 次 warmup、3 次正式迭代。

| 场景/方法 | 每操作工作量 | Mean | Ratio | Allocated |
| --- | ---: | ---: | ---: | ---: |
| `CachedEncodingRead` | 16,384 次 | 3.840 μs | 0.004 | 0 B |
| `LegacyEncodingLookup` | 16,384 次 | 995.053 μs | 1.000 | 0 B |
| `FrozenMetadataQueries` | 1,024 组 ID+原名 | 15.20 μs | 0.004 | 0 B |
| `LegacyLinearMetadataQueries` | 1,024 组 ID+原名 | 3,996.89 μs | 1.001 | 0 B |
| `TickSnapshotRead` | 65,536 次 | 14.85 μs | 0.10 | 0 B |
| `LegacyClockRead` | 65,536 次 | 144.79 μs | 1.00 | 0 B |

编码器读取平均耗时约下降 99.6%，技能查询约下降 99.6%，时间读取约下降 89.7%。这些数字表示固定批量微基准，不等同于整服吞吐提升；ShortRun 只作为同机方向性证据。

编码器基准直接读取生产 `LegacyProtocolEncoding`。为避免 BenchmarkDotNet Roslyn 4.14 与 GameSvr 动态脚本 Roslyn 4.10 产生依赖冲突，技能与时间基准采用生产相同数据形状和读取方式，不直接引用 GameSvr；专项测试直接执行生产 `MagicMetadataCatalog` 与 `WorldTickSnapshotContext`。

## 完整门禁

- Phase 1 缓存专项：11/11 通过；含技能兼容写入刷新及稳定生产查询 0 B。
- Robot.Core：128/128 通过。
- GameSvr.Simulation：135/135 通过。
- GameSvr.ScriptCompatibility：2,086/2,086 通过。
- `LyoMir2.sln` Release：0 warning / 0 error。
- 严格 UTF-8、BOM、U+FFFD、Markdown/C#/JSON/YAML、`git diff --check` 与禁区改动：全部通过，既有文件 BOM 0 变化、禁改目录 0 差异。

## 未包含与后续

本项没有把整个 `g_Config` 改成不可变对象，没有删除兼容公开列表，也没有承诺规范化动态字符串查询零分配。日志结构化/分级/采样/异步批量与异常正常控制流治理仍属于下一项；Phase 1 阶段总门禁必须等待该项完成，不能由本报告提前代替。

## 回滚

本项没有数据迁移。回滚提交并重启相关服务即可恢复旧编码查找、技能线性扫描和实时钟读取。回滚后无需重建数据库或配置文件。
