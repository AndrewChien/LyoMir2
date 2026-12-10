# Vector<T> 与 AVX2 布局成本评估（2026-07-14）

## 结论

- 当前生产批量距离、ObserverGrid 视野和玩家属性重算：不接入 Vector/AVX2；
- 理想 SoA kernel 明显更快，但 AoS→SoA 临时打包在生产候选上限内抵消收益；
- 未来只有持久 SoA 已由权威数据布局自然提供、剖析证明批量 kernel 为热点时才重评；
- 本项没有引入生产 `unsafe`，评估 AVX2 有硬件门禁和标量回退。

机器可读报告：`tests/Performance/Results/vectorization-evaluation-20260714.json`。

## 环境与门禁

| 项目 | 值 |
| --- | --- |
| CPU | Intel Core i9-9900，8C/16T |
| Runtime | .NET 8.0.28 X64，Release |
| Vector | hardware accelerated，`Vector<int>.Count=8` |
| Intrinsics | Vector256 hardware accelerated，AVX2 supported |
| 数量档 | 29、128、512、2,048、16,384 |
| 预热 | 每 size/实现 256 次，随后等待 Tiered JIT 完成窗口 |
| 采样 | 每 trial 至少 2,000,000 元素，11 trial 固定种子洗牌，取 batch 中位数 |
| 正确性 | 每档计时前完整比较标量、Vector、AVX2 输出 |
| unsafe | `AllowUnsafeBlocks=false` |

## 验证门禁

| 验证项 | 结果 |
| --- | --- |
| Vector 专项 | 5/5 通过 |
| Robot.Core | 123/123 通过 |
| Simulation | 134/134 通过 |
| ScriptCompatibility | 2,012/2,012 通过 |
| 全解决方案 Release 构建 | 0 warning / 0 error |

## 距离结果

生产证据：Robot.Core 目标为 AoS record；MonsterTargetSearch 最大 512 候选；AOE 最大 2,048 候选。

| Count | scalar AoS ns | Vector SoA | AVX2 SoA | pack+Vector | pack+AVX2 |
| ---: | ---: | ---: | ---: | ---: | ---: |
| 29 | 49.1931 | 2.82x | 3.34x | 0.70x | 0.81x |
| 128 | 210.3680 | 5.34x | 8.93x | 0.87x | 0.93x |
| 512 | 857.6549 | 5.87x | 11.19x | 0.89x | 0.98x |
| 2,048 | 14,743.6475 | 25.14x | 45.41x | 3.92x | 4.24x |
| 16,384 | 153,572.9508 | 31.80x | 53.45x | 4.96x | 5.43x |

512 以内 pack 仍慢于直接 AoS 标量。2,048 档开始获益来自更大批量对分支与布局成本的摊销，只能作为持久 SoA/大批 AOE 的后续候选，不能改变目标搜索路径。

## 视野 mask 结果

生产证据：ObserverGrid 使用 `SpatialEntry[]` AoS，之后继续维护 `HashSet<EntityId>`、pending 字典、generation 和对象可见语义。

| Count | scalar AoS ns | Vector SoA | AVX2 SoA | pack+Vector | pack+AVX2 |
| ---: | ---: | ---: | ---: | ---: | ---: |
| 29 | 41.6139 | 1.28x | 1.72x | 0.32x | 0.33x |
| 128 | 149.2864 | 1.62x | 3.26x | 0.31x | 0.34x |
| 512 | 600.2048 | 1.69x | 3.79x | 0.31x | 0.35x |
| 2,048 | 3,215.3689 | 2.25x | 4.32x | 0.42x | 0.44x |
| 16,384 | 114,182.7869 | 6.80x | 10.49x | 1.55x | 1.69x |

当前最大 2,048 档的 pack 路径仍退化 56%～58%，且尚未计入真实 HashSet/字典/对象分支，不采用临时 mask buffer。

## 属性上界结果

生产证据：每玩家 29 个脚本属性槽，但真实重算跨不同字段宽度、packed min/max、百分比、装备、随机区间和回调。此处只测连续同构 `base + delta` + ushort clamp。

| Count | scalar ns | Vector | AVX2 |
| ---: | ---: | ---: | ---: |
| 29 | 160.3756 | 2.22x | 2.82x |
| 128 | 113.7024 | 2.87x | 8.04x |
| 512 | 445.8781 | 3.08x | 6.40x |
| 2,048 | 2,030.7377 | 3.53x | 6.72x |
| 16,384 | 25,488.5246 | 4.12x | 8.61x |

该表是连续数组 kernel 上界。没有 canonical stat buffer 时，打包/解包和异构语义无法摊销，不批准生产改造。

## 复现

```powershell
dotnet build .\Performance\Benchmarks\Performance.Benchmarks.csproj -c Release --no-restore --nologo
dotnet run --project .\Performance\Benchmarks\Performance.Benchmarks.csproj `
  -c Release --no-build -- `
  --vector-evaluation `
  --output .\Performance\Results\vectorization-evaluation-20260714.json

dotnet test .\GameSvr.ScriptCompatibilityTests\GameSvr.ScriptCompatibilityTests.csproj `
  -c Release --no-restore --nologo --filter FullyQualifiedName~VectorizationEvaluationTests
```

## 限制

- 本机分支预测、缓存层级、Vector 宽度和 AVX2 支持不可外推；
- SoA kernel 不含从生产对象图提取数据的成本，pack 方法才是当前布局的端到端对照；
- 属性 kernel 不含完整重算语义，只用于否定或保留后续候选资格；
- 16,384 档远超当前视野/目标候选上限，不得用于宣称现有路径收益。
