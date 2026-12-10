# Phase 4 ECS 真实负载阶段门禁验证报告

日期：2026-07-16

## 范围

本报告验证根 TODO 第 209 项：同一真实怪物输入、同一 104 B 热组件、同一算法与操作序列下，自研 512 槽 Chunk 候选是否显著优于保守旧对象遍历，并保持完整状态哈希一致。

固定输入：

- `src/GameSvr/DataAssets/Envir/MonGen.txt`
- SHA-256：`9A52CCB5ED3FA7B1C1473AD0528077928CDE595D0FB3DFAB90F58846E536EFAA`
- 3,090 个有效刷怪行，26,992 个怪物，24,292 个活跃怪物，223 张地图
- 107,968 次固定随机访问，1,349 个结构实体 × 8 轮
- 32 次顺序更新，128 次缓存查询，32 次受控并行更新

## 实现验证

- Chunk 顺序/查询/并行按 Chunk 缓存组件数组，不再逐实体重复定位三个组件数组。
- packed location 为 4 B；符号位标识 active/inactive，slot 保持 swap-back 更新。
- 两 Archetype 共用预热 Chunk 池；结构变化中位分配与对象基线同为 1,336 B。
- 对象基线、组件宽度、更新函数、随机与结构集合均未修改。
- 四候选代表性串行状态和并行状态分别做完整快照 SHA-256 对照。

## 正式命令

```powershell
$env:DOTNET_TieredCompilation = '0'
$env:DOTNET_ReadyToRun = '0'
dotnet run --project .\Performance\EcsComparison\Performance.EcsComparison.csproj `
  -c Release --no-build -- `
  --assert-phase-gate `
  --output .\Performance\Baselines\ecs-phase4-gate-20260716.json
```

正式结果：

| 指标 | 结果 | 门槛 | 判定 |
|---|---:|---:|---|
| 代表性批次耗时比 | 55.35% | <= 80% | 通过 |
| 至少快 15% 的样本 | 7/7 | >= 5/7 | 通过 |
| 缓存查询耗时比 | 26.23% | <= 80% | 通过 |
| 受控并行耗时比 | 38.95% | <= 85% | 通过 |
| 驻留托管内存比 | 76.66% | <= 85% | 通过 |
| 代表性中位分配 | 1,336 B，与对象相同 | 不高于对象 | 通过 |
| 结构变化中位分配 | 1,336 B，与对象相同 | 不高于对象 | 通过 |

状态 SHA-256：

```text
C52453EAB53333433AB570D4235C2B8CC1C31A86B91EF5B3F664DBC393F07C69
```

重复性结果：

| 运行 | 代表性耗时比 | 胜出样本 | 查询比 | 并行比 | 内存比 | 结果 |
|---|---:|---:|---:|---:|---:|---|
| 优化 JIT 1 | 58.20% | 7/7 | 39.15% | 66.77% | 76.66% | 通过 |
| 默认运行时 | 48.90% | 7/7 | 37.72% | 72.39% | 76.66% | 通过 |
| 优化 JIT 2 | 57.93% | 7/7 | 46.93% | 55.78% | 76.66% | 通过 |
| 正式优化 JIT | 55.35% | 7/7 | 26.23% | 38.95% | 76.66% | 通过 |

## 构建与回归

- `Performance.EcsComparison.csproj` Release：0 warning / 0 error。
- `LyoMir2.sln` Release（实现后首次）：0 warning / 0 error。
- `GameSvr.ScriptCompatibilityTests`：2,399/2,399。
- `Robot.Core.Tests`：128/128。
- `GameSvr.Simulation.Tests`：153/153。
- `LockClassificationInventoryTests`：1/1；本批没有新增或移动生产锁位点。
- `GameSvr --validate-global-domain-runtime-and-exit` logic-headless：退出码 0，正式全局领域/市场 Writer 场景通过。
- 最终 `LyoMir2.sln` Release：0 warning / 0 error。

## 结论

阶段门禁通过。该结论仅覆盖固定真实输入和既定完整工作量；随机访问及结构变化微基准仍慢于对象基线，不据此宣称所有访问模式胜出，也不替代最终端到端吞吐、CPU、GC 和长稳验收。
