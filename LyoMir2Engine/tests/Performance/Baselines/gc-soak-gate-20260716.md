# Gen2 与长暂停持续门禁验证报告

日期：2026-07-16

## 范围

本报告验证 S1 移动视野、S2 怪物 AI、S3 群战脚本和 S4 登录存档在一次初始化后的持续运行中，current 相对 frozen legacy 是否显著减少 Gen2 与 GC 长暂停，并确认持续 Tick 尾延迟和保留堆没有越过硬门槛。

正式证据为 `tests/Performance/Baselines/gc-soak-gate-20260716.json`。环境为 Windows x64、Intel Core i9-9900、16 逻辑处理器、.NET 8.0.28、Release，`DOTNET_TieredCompilation=0`、`DOTNET_ReadyToRun=0`。

## 测量协议

- S1～S4 各只初始化一次，Tick 分别放大到 100,000、200,000、160,000、10,000。
- current 与 legacy 各执行 3,138,750,002 次操作；四场景操作数和最终状态哈希逐项相同。
- 持续循环内不调用人工 GC；两条路径边界的清理不计入集合次数与暂停时间。
- 门禁同时检查 Gen2 相对比例和绝对次数、GC 总暂停比例、强制回收后保留堆，以及所有持续 Tick 的 P99.9。

## 等价性

| 场景 | Tick | 操作数 | 状态哈希 |
|---|---:|---:|---|
| S1 | 100,000 | 462,750,002 | `D6A504DDCA2D7AB2` |
| S2 | 200,000 | 2,000,000,000 | `871E3B5489B3E7F2` |
| S3 | 160,000 | 656,000,000 | `F1819C614C3339CB` |
| S4 | 10,000 | 20,000,000 | `AD387A11FDB6BACF` |

## 正式结果

| 指标 | legacy | current | 比例/结果 | 门槛 | 判定 |
|---|---:|---:|---:|---:|---|
| 托管分配 | 13,129,350,912 B | 8,975,976 B | 0.0684% | 记录项 | 通过 |
| Gen0 | 1,570 | 1 | 0.064% | 记录项 | 通过 |
| Gen1 | 785 | 1 | 0.127% | 记录项 | 通过 |
| Gen2 | 2 | 1 | 50.00% | <=50%，current <=1 | 通过 |
| GC 总暂停 | 558.692 ms | 0.394 ms | 0.0705% | <=25% | 通过 |
| current 峰值托管堆 | - | 6,341,760 B | - | 记录项 | 通过 |
| current 峰值工作集 | - | 51,412,992 B | - | 记录项 | 通过 |
| current 回收后保留堆 | - | 1,293,856 B | - | <=134,217,728 B | 通过 |

GC 暂停下降 99.9295%。current 唯一一次 Gen2 没有在 46 万个总 Tick 中周期性重复，且全窗口 GC 暂停总计不足 0.4 ms。

### Tick P99.9

| 场景 | current P99.9 | 预算 | 判定 |
|---|---:|---:|---|
| S1 | 1.198 ms | 4 ms | 通过 |
| S2 | 0.057 ms | 1 ms | 通过 |
| S3 | 0.047 ms | 1 ms | 通过 |
| S4 | 0.733 ms | 25 ms | 通过 |

## 正式命令

```powershell
$env:DOTNET_TieredCompilation = '0'
$env:DOTNET_ReadyToRun = '0'
dotnet .\Performance\LoadTests\bin\Release\net8.0\Performance.LoadTests.dll `
  --gc-soak-gate --cycles 200 `
  --output .\Performance\Baselines\gc-soak-gate-20260716.json
```

## 结论与边界

该门禁支持完成根 TODO 第 37 项：同机器、同配置、同操作语义下，Gen2 次数下降 50%，GC 暂停下降 99.9295%，没有周期性 Full GC 或 Tick 长暂停证据。它是约 80 秒的进程内稳态门禁，不替代真实 Socket、生产数据库、跨图、重启恢复和 24 小时整服长稳；最终长稳演练项继续保持未完成。
