# 最终量化性能门禁验证报告

日期：2026-07-16

## 范围

本报告验证 S1 移动视野、S2 怪物 AI、S3 群战脚本和 S4 登录存档四个固定负载，在相同 actors、ticks、种子、操作数和最终状态下是否达到根 TODO 的吞吐、CPU、托管分配与 Tick 延迟量化目标。

正式证据：

- `tests/Performance/Baselines/final-performance-gate-20260716.json`
- 7 个成对样本，每条路径每个样本重复 4 次
- Windows x64、Intel Core i9-9900、16 逻辑处理器、.NET 8.0.28、Release
- `DOTNET_TieredCompilation=0`、`DOTNET_ReadyToRun=0`

## 等价性门禁

| 场景 | actors | ticks | 每 batch 操作数 | 状态哈希 | 等价结果 |
|---|---:|---:|---:|---|---|
| S1 | 2,000 | 500 | 9,255,008 | `D6A504DDCA2D7AB2` | 7/7 相同 |
| S2 | 10,000 | 1,000 | 40,000,000 | `DDC9739953E0ACF6` | 7/7 相同 |
| S3 | 4,000 | 800 | 13,120,000 | `3A6EF8B9C3F04478` | 7/7 相同 |
| S4 | 1,000 | 50 | 400,000 | `193CE5311AF45347` | 7/7 相同 |

操作数已包含 4 次重复。S4 逐次校验完整 JSON schema、Id、Name、Level、Experience、Inventory、字节长度和尾随数据；不是只比较最终哈希。

## 正式命令

```powershell
$env:DOTNET_TieredCompilation = '0'
$env:DOTNET_ReadyToRun = '0'
dotnet run --project .\Performance\LoadTests\Performance.LoadTests.csproj `
  -c Release --no-build -- `
  --final-performance-gate `
  --output .\Performance\Baselines\final-performance-gate-20260716.json
```

## 结果

| 指标 | 正式结果 | 硬门槛 | 判定 |
|---|---:|---:|---|
| 四场景总吞吐 | 3.8356x | >= 3.0x | 通过 |
| 达到 3x 的样本 | 7/7 | >= 5/7 | 通过 |
| S2+S3 怪物/战斗吞吐 | 6.6254x | >= 5.0x | 通过 |
| 固定操作 CPU 比 | 25.40% | <= 60% | 通过 |
| 托管分配比 | 1.68% | <= 20% | 通过 |
| 当前路径 Gen2 | 0 | = 0 | 通过 |

当前路径在场景初始化时创建固定数组和指标采集器，Tick 内不创建按 Actor/操作增长的对象；S1 大网格来自 `ArrayPool<int>` 并完整清理归还，S4 使用固定 256 B 复用缓冲。正式 7 轮共 28 个当前 batch 没有发生 Gen2。

### Tick 预算

预算是绝对上限，门禁使用七轮当前样本中的最差值，不用中位数掩盖尾延迟越界。

| 场景 | P99 预算 | 最差 P99 | P99.9 预算 | 最差 P99.9 | 判定 |
|---|---:|---:|---:|---:|---|
| S1 | 2 ms | 0.2174 ms | 4 ms | 0.4185 ms | 通过 |
| S2 | 0.5 ms | 0.1340 ms | 1 ms | 0.5519 ms | 通过 |
| S3 | 0.5 ms | 0.0343 ms | 1 ms | 0.1760 ms | 通过 |
| S4 | 20 ms | 0.3605 ms | 25 ms | 0.3605 ms | 通过 |

### 重复性

| 运行 | 总吞吐 | 怪物+战斗 | CPU 比 | 分配比 | 达标样本 | 结果 |
|---|---:|---:|---:|---:|---:|---|
| 独立优化 JIT | 3.89x | 6.11x | 25.81% | 1.68% | 7/7 | 通过 |
| 默认运行时 | 3.32x | 7.61x | 31.03% | 1.68% | 7/7 | 通过 |
| 正式优化 JIT | 3.84x | 6.63x | 25.40% | 1.68% | 7/7 | 通过 |

## 构建与回归

- `Performance.LoadTests.csproj` Release：0 warning / 0 error。
- `GameSvr.ScriptCompatibilityTests`：2,399/2,399。
- `Robot.Core.Tests`：128/128。
- `GameSvr.Simulation.Tests`：153/153。
- `LockClassificationInventoryTests`：1/1；本批没有新增或移动生产锁位点。
- `GameSvr --validate-global-domain-runtime-and-exit` logic-headless：退出码 0。
- `LyoMir2.sln` Release（实现后首次）：0 warning / 0 error；提交前最终结果见本批 Git 验证记录。

## 结论与未覆盖项

根 TODO 第 33～36、41 项具备可重复量化证据，可以完成。第 37 项要求证明不存在周期性全服卡顿，本次短时固定场景不足以完成；第 512 项还包含 GC 和容量总目标，也保持未完成。真实 Socket、生产数据库、跨图、重启恢复、24 小时长稳和 CI 最终接线不在本报告结论内。
