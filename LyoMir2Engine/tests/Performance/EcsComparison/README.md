# 真实怪物 ECS 候选对比

该工具只读解析 `src/GameSvr/DataAssets/Envir/MonGen.txt`（GBK/CP936），将每条刷怪配置按“数量”展开成确定性怪物工作集，并在同一接口后比较：

- 保守的旧式可变对象遍历基线（每怪物一个引用对象）；
- 项目内自研最小 Archetype/Chunk PoC；
- Arch 2.1.0；
- DefaultEcs 0.17.2。

业务与测试只依赖 `IMonsterEcsCandidate`，第三方 API 被限制在各自适配器内。该项目是选型与影子迁移工具，不是已经接管生产怪物逻辑的 ECS 世界。

## JIT 全候选对比

```powershell
dotnet run --project .\Performance\EcsComparison\Performance.EcsComparison.csproj `
  -c Release -- `
  --output .\Performance\Baselines\ecs-candidates-20260712.json
```

工具会先对每项操作执行 32 次同路径预热，再以轮转顺序交替执行 7 个样本并输出：真实串行阶段批次、顺序遍历、随机访问、结构变化、缓存查询、受控并行、托管驻留量、分配量和最终状态 SHA-256。对象基线与三个 ECS 候选的操作校验和、串行最终状态哈希或并行最终状态哈希不一致时命令失败。报告保留每个原始耗时样本，避免只凭单次最好值决策。

对象基线使用与 ECS 候选完全相同的 104 B 热字段和更新算法，活跃/非活跃列表采用 swap-back，避免用 O(n) 删除故意夸大 ECS 优势。它仍小于真实 `TMonster` 大对象，因此结果只作为保守下界。可单独筛选：

```powershell
dotnet run --project .\Performance\EcsComparison\Performance.EcsComparison.csproj `
  -c Release -- `
  --candidate legacy `
  --output .\artifacts\performance\ecs-object-baseline.json
```

2026-07-12 同机结果显示：四种实现的最终 SHA-256 和全部操作校验和一致，但对象基线在顺序、随机、结构变化和受控并行上均快于三个 ECS 候选；仅缓存查询由自研 Chunk/DefaultEcs 领先约 10%～11%。该历史结论和原始证据保留在 `tests/Performance/Baselines/ecs-object-vs-candidates-20260712.json`，当时阶段门禁未通过。

## Phase 4 可执行门禁

2026-07-16 起，自研 Chunk 候选按 Chunk 一次取得 Position/Vitals/AI 连续数组，扁平位置表由 8 B 的 `bool + int` 压缩为 4 B 编码，并用两个 Archetype 共享的预热 Chunk 池复用结构迁移释放的 Chunk。对象基线、104 B 字段、更新函数、实体序列、5% 结构变化和状态哈希均未改变。

“真实串行阶段批次”不是新增的有利算法，而是在同一候选实例上依次执行原有场景参数：32 次全活跃更新、107,968 次固定随机访问、1,349 个实体的 8 轮结构变化，以及 128 次缓存查询。阶段门禁固定要求：

- 代表性批次中位耗时不高于对象基线 80%，且至少 5/7 原始样本不高于对象基线 85%；
- 缓存查询不高于对象基线 80%，受控并行不高于 85%，驻留托管内存不高于 85%；
- 代表性批次和结构变化不得产生高于对象基线的托管分配；
- 所有候选的操作校验和、代表性批次最终状态 SHA-256 和并行最终状态 SHA-256 必须一致。

可执行并强制断言门禁：

```powershell
$env:DOTNET_TieredCompilation = '0'
$env:DOTNET_ReadyToRun = '0'
dotnet run --project .\Performance\EcsComparison\Performance.EcsComparison.csproj `
  -c Release -- `
  --assert-phase-gate `
  --output .\Performance\Baselines\ecs-phase4-gate-20260716.json
```

正式基线中，Chunk 代表性批次耗时比为 **55.35%**、胜出样本为 **7/7**，缓存查询比为 **26.23%**、受控并行比为 **38.95%**、驻留内存比为 **76.66%**；四候选最终状态 SHA-256 均为 `C52453EAB53333433AB570D4235C2B8CC1C31A86B91EF5B3F664DBC393F07C69`。阶段门禁因此通过。随机访问和结构变化微基准仍慢于对象基线，本结论只证明固定真实输入和既定完整操作组合的显著收益，不宣称每种访问模式都更快，也不单独授权绕过既有 Authority/Shadow 灰度规则。

## Chunk 容量、布局与池化基准

```powershell
dotnet run --project .\Performance\EcsComparison\Performance.EcsComparison.csproj `
  -c Release -- `
  --chunk-layout `
  --output .\Performance\Baselines\ecs-chunk-layout-20260712.json
```

该模式固定使用同一份 26,992 怪物工作集，对 64/128/256/512/1024 五档 SoA Chunk 容量分别测试普通数组和 `ArrayPool<T>`：

- 9 个样本；顺序更新 128 轮；固定随机访问 500,000 次；重建 32 轮；
- 校验每档容量、池化开关的初始化、顺序、随机和重建状态校验和完全一致；
- 记录组件数组有效载荷是否为 64 字节缓存线倍数、最大单数组是否达到 85,000 字节 LOH 阈值；
- 容量先按非池化同布局热路径评分选择，在最优值 10% 容差内优先更小 Chunk；池化必须同时满足重建分配下降至少 80% 且稳态更新零分配。

本机结果选择 **512 实体/Chunk + 有界生命周期池化**。512 档每 Chunk 有效载荷 53,248 B，最大组件数组 20,480 B，所有组件载荷均为 64 B 倍数且没有单数组进入 LOH；32 次重建分配由 90,584,576 B 降至 113,152 B，顺序和随机热路径均为 0 B 分配。CLR 不保证托管数组基址按缓存线对齐，因此当前决策只约束结构宽度和数组载荷，不引入未经剖析证明的 `unsafe` 对齐分配。

自研 PoC 已把固定容量从 256 调整为 512。池化只在具有明确租借、归还和容量上限的生产存储中启用；候选总对比工具仍用普通数组，避免共享 `ArrayPool<T>` 的进程级驻留量污染“候选拥有内存”统计。

## Native AOT 兼容性检查

```powershell
dotnet publish .\Performance\EcsComparison\Performance.EcsComparison.csproj `
  -c Release -r win-x64 -p:PublishAot=true -p:StripSymbols=true `
  -o .\Performance\EcsComparison\bin\aot-win-x64

.\Performance\EcsComparison\bin\aot-win-x64\Performance.EcsComparison.exe `
  --candidate arch --skip-parallel `
  --output .\Performance\Baselines\ecs-candidate-aot-arch-20260712.json
```

候选筛选器为 `legacy`/`object`、`chunk`、`arch`、`defaultecs`。`--skip-parallel` 用于把 AOT 串行语义与同参数 JIT 结果逐项对比；并行仍应单独运行验证确定性。

## 固定输入

当前基线输入：

- SHA-256：`9A52CCB5ED3FA7B1C1473AD0528077928CDE595D0FB3DFAB90F58846E536EFAA`
- 有效刷怪行：3,090
- 忽略的章节标题行：1
- 展开怪物：26,992
- 地图：223
- 热组件宽度：104 字节/怪物

输入哈希或工作流参数变化后必须生成新文件，不得覆盖旧结果后继续声称是同一基线。
