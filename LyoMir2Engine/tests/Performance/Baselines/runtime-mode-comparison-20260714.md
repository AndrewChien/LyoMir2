# JIT+PGO、ReadyToRun、Native AOT 综合对比（2026-07-14）

## 结论摘要

- GameSvr：保持 JIT+PGO；Roslyn 动态脚本禁止 AOT，R2R 不因启动收益自动获得批准；
- 静态 AOT 候选：在各自协议/功能回归通过后优先 Native AOT；
- ReadyToRun：只作为“不能 AOT 且启动 SLO 明确”的条件选项，必须使用目标进程自己的吞吐证据；
- 本结论是同机、同 runtime pack、同 self-contained 边界下的代理对比，不是完整服务器性能承诺。

机器可读报告：`tests/Performance/Results/runtime-mode-comparison-20260714.json`。

## 环境与口径

| 项目 | 值 |
| --- | --- |
| CPU | Intel Core i9-9900，16 逻辑核 |
| OS | Windows 10.0.26200 X64 |
| SDK | 11.0.100-preview.5.26302.115；仓库无 global.json |
| self-contained runtime | .NET 8.0.27 / win-x64 / Release |
| 输入 | `MonGen.txt`，SHA-256 `9A52...EFAA`，26,992 怪物 |
| 候选 | legacy 单线程；关闭受控并行 |
| 操作 | 顺序更新、随机访问、结构变化、缓存查询 |
| 样本 | 每模式启动/负载各预热 1 次；11 轮固定种子洗牌；共 66 个正式进程 |
| 启动 | 预热后 OS 文件缓存；入口固定标记；外层进程墙钟中位数 |
| 吞吐 | 宿主内部每操作 7 样本中位数，再取 7 个进程中位数 |
| 内存 | 外部每 10 ms 轮询峰值 Working Set / Private Memory |
| 部署 | self-contained，非 single-file，递归非 PDB 字节与文件数 |

所有模式使用 `LyoMir2RuntimeModeComparison` 编译切片，统一排除未参与 legacy 负载的 Arch、DefaultEcs 和其传递包。该切片避免第三方 AOT 警告与无关部署字节污染结果；每种模式的 `obj/project.assets.json` 位于采集输出目录，普通 ECS 候选构建缓存保持原状。三类发布均为 0 warning、0 error。

## 启动、内存与部署

| 模式 | 启动 ms | 相对 JIT | Working Set B | 相对 JIT | Private B | 相对 JIT | 运行字节 | 文件 |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| JIT+PGO | 94.1171 | 0% | 50,028,544 | 0% | 31,862,784 | 0% | 74,046,148 | 186 |
| ReadyToRun | 55.4784 | -41.05% | 45,223,936 | -9.60% | 28,188,672 | -11.53% | 74,308,804（+0.35%） | 186 |
| Native AOT | 29.6842 | -68.46% | 33,525,760 | -32.99% | 26,591,232 | -16.54% | 4,086,784（-94.48%） | 1 |

三种模式的 legacy retained managed 中位数相同，均为 3,966,000 B。JIT/R2R 各有 83,128 B PDB；AOT PDB 为 44,396,544 B，均单列且未计入运行部署。若发布平台要求符号随应用分发，应将符号制品成本另行加入。

## 操作吞吐

| 操作 | JIT+PGO ops/s | R2R ops/s | R2R 变化 | AOT ops/s | AOT 变化 |
| --- | ---: | ---: | ---: | ---: | ---: |
| 顺序遍历更新 | 133,529,846.26 | 94,851,258.02 | -28.97% | 135,477,709.23 | +1.46% |
| 随机实体访问 | 116,207,082.12 | 107,709,497.21 | -7.31% | 123,293,365.31 | +6.10% |
| 结构变化 | 31,020,408.16 | 34,790,457.77 | +12.15% | 57,649,572.65 | +85.84% |
| 缓存查询 | 430,733,085.83 | 145,264,682.39 | -66.28% | 471,217,530.99 | +9.40% |

外层完整负载墙钟包含输入解析、候选验证、强制 GC、内存测量和 JSON 写入，不作为吞吐结论。R2R 虽保留 Tiered PGO，但在本短生命周期内仍出现顺序与缓存查询回退；AOT 四类操作均不低于 JIT+PGO。

## 语义与运行时证明

- 全部模式的最终状态 SHA-256：`DF13FAD9C9B315D152C62D7A7224EACE9B98B2D69554BD543588766328583839`；
- 四类操作 checksum 在 21 个负载进程、三种模式之间完全一致；
- JIT+PGO：`DynamicCodeSupported=true`、`DynamicCodeCompiled=true`、`ReadyToRun=0`、`TieredPGO=1`；
- ReadyToRun：动态代码为 true、`ReadyToRun=1`、`TieredPGO=1`；
- Native AOT：动态代码支持与编译均为 false；
- 66 个正式进程 stderr 均为 0 B，墙钟、Working Set、Private Memory 均大于 0。

## 复现

```powershell
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\Performance\Tools\Measure-RuntimeModes.ps1 `
  -Repetitions 11 `
  -OutputDirectory artifacts/performance/runtime-mode-comparison `
  -ReportPath tests/Performance/Results/runtime-mode-comparison-20260714.json

dotnet test .\GameSvr.ScriptCompatibilityTests\GameSvr.ScriptCompatibilityTests.csproj `
  -c Release --no-restore --nologo --filter FullyQualifiedName~RuntimeModeComparisonTests
```

## 回归与构建门禁

- 运行时模式报告/编译切片专项：5/5；
- `Robot.Core.Tests`：123/123；
- `GameSvr.Simulation.Tests`：134/134；
- `GameSvr.ScriptCompatibilityTests`：2,007/2,007；
- 全解决方案普通 `Release --no-restore`：0 warning、0 error；
- 三类 self-contained 发布：0 warning、0 error；
- 采集后普通 `Performance.EcsComparison Release --no-restore`：0 warning、0 error，证明独立 `MSBuildProjectExtensionsPath` 未污染默认 assets。

## 限制

- 结果只属于报告中的机器、SDK、runtime pack、源码与热状态；
- 启动是预热后的文件缓存结果，不是冷启动；
- legacy 代理不覆盖网络、Roslyn、DB、世界分片或完整 GameSvr；
- R2R 或 AOT 的实际采用必须回到目标进程做端到端 canary；
- GameSvr 的动态脚本边界不因 AOT 代理结果而改变。
