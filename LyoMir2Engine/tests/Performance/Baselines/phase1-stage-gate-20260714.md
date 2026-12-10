# Phase 1 总阶段门禁验证报告

- 日期：2026-07-14
- 候选工作树基线：`6da6cf07`
- 配置：Release，Windows 11 10.0.26200.8655，Intel Core i9-9900（8C/16T），.NET 8.0.28，X64 RyuJIT，Concurrent Workstation GC
- 覆盖设计：ADR-0097～ADR-0102

## 门禁结论

Phase 1 六项改造已同时满足以下条件，阶段门禁通过：

1. 行为门禁：各领域真实差分、边界、故障注入和兼容测试通过，Robot.Core、Simulation 与全部脚本兼容测试无失败或跳过。
2. CPU 门禁：八组同机新旧路径复跑的优化路径 Mean 全部低于旧路径；最窄的机器人快照组另以 MediumRun 收紧到 29/30 个有效样本，优化与旧路径 99.9% 置信区间分离。
3. 分配门禁：八组优化路径 Allocated 均不高于旧路径；应为零分配的紧凑读取、池化、缓存、Tick 快照和状态返回路径均为 0 B。
4. 池化门禁：并发租还、发送成功/拒绝/停机/取消/异常、广播多轮 Drain/执行异常/Dispose 组合压力结束后，跟踪池均为 `Outstanding=0` 且 Rent/Return 数量相等。

阶段门禁只确认 Phase 1 已实施范围，不提前声明 Phase 2 网络状态机、零复制广播、跨连接背压或后续 ECS/持久化工作已经完成。

## CPU 与分配复跑

命令：

```powershell
dotnet run --project .\Performance\Benchmarks\Performance.Benchmarks.csproj `
  -c Release --no-build -- `
  --filter '*RobotSnapshotCloneBenchmarks*' `
           '*CompactCollectionBenchmarks*' `
           '*PooledBufferBenchmarks*' `
           '*ProtocolSpanBenchmarks*' `
           '*Phase1*Benchmarks*' `
           '*ExceptionControlFlowBenchmarks*' `
  --job short
```

下表除机器人快照为随后补跑的 MediumRun 外，其余均为同一轮 ShortRun；分配由 MemoryDiagnoser 记录。Ratio 为优化路径/旧路径，`<0.001` 表示 BenchmarkDotNet 表格按三位小数显示为 0.000。

| 领域 | 优化路径 | 旧路径 | Mean Ratio | 优化分配 | 旧路径分配 | 结果 |
| --- | ---: | ---: | ---: | ---: | ---: | --- |
| 机器人快照（MediumRun） | 14.81 μs | 18.35 μs | 0.82 | 90.76 KB | 93.31 KB | CPU -19.3%，分配 -2.7% |
| 紧凑消息读取 | 29.78 μs | 45.84 μs | 0.65 | 0 B | 0 B | CPU -35.0%，分配持平 |
| 临时缓冲池化 | 2.039 μs | 15.692 μs | 0.13 | 0 B | 131,840 B | CPU -87.0%，分配归零 |
| Span 协议解析 | 52.69 μs | 163.58 μs | 0.32 | 112 KB | 472.01 KB | CPU -67.8%，分配 -76.3% |
| 共享编码器读取 | 4.075 μs | 1,094.532 μs | 0.004 | 0 B | 0 B | CPU -99.6%，分配持平 |
| 冻结技能元数据 | 20.25 μs | 6,719.23 μs | 0.003 | 0 B | 0 B | CPU -99.7%，分配持平 |
| Tick 时间快照 | 24.32 μs | 185.76 μs | 0.13 | 0 B | 0 B | CPU -86.9%，分配持平 |
| 状态返回控制流 | 1.168 μs | 2,600.876 μs | <0.001 | 0 B | 114,688 B | CPU -99.9%，分配归零 |

机器人快照的 ShortRun 初值为 21.70 μs 对 23.48 μs，优化路径标准差 3.708 μs，证据裕量不足，因此未直接放行。补跑命令如下：

```powershell
dotnet run --project .\Performance\Benchmarks\Performance.Benchmarks.csproj `
  -c Release --no-build -- `
  --filter '*RobotSnapshotCloneBenchmarks*' `
  --job medium
```

MediumRun 使用 2 launches、每次 10 warmup 和 15 measurement iterations。直接循环为 14.806 μs（N=30，StdDev 1.622 μs，99.9% CI 13.722～15.890 μs），旧 LINQ 为 18.352 μs（N=29，StdDev 2.058 μs，99.9% CI 16.948～19.755 μs）。两轮复跑均保持耗时和分配下降，阶段报告使用更严格的 MediumRun 结果。

状态返回组每次操作包含 1,024 次公式处理，其中 512 次为稳定非法输入；旧路径每操作产生 512 次异常，优化路径为 0 次异常。缓存类旧路径本身没有托管分配，门禁要求优化路径保持 0 B 而不是虚构分配收益。

## 行为门禁

- Phase 1 全专项：50/50 通过。
- Robot.Core：128/128 通过。
- GameSvr.Simulation：135/135 通过。
- GameSvr.ScriptCompatibility：2,124/2,124 通过。
- `LyoMir2.sln` Release：0 warning / 0 error。

专项继续执行真实生产入口：机器人配置快照、泛型集合顺序与容量、所有权故障注入、协议逐字段差分、缓存发布与 Tick 稳定性、结构化日志队列和无异常公式解析均未以 Markdown 文本存在作为放行条件。完整脚本套件覆盖冻结 Oracle、C#/TXT 运行时、持久化、并发和机器人共享规则，因此阶段勾选不依赖单一微基准。

## 池化泄漏组合压力

`Phase1StageGateAcceptanceTests` 新增三个独立运行时门禁：

- `PooledByteBuffer` 在最多 8 个并发 worker 上执行 32,768 次不同长度租还；跟踪池以引用身份拒绝未知或重复 Return。
- `SendQueue` 组合执行 2,048 次生产压力、固定容量拒绝、未启动 Stop 排空、在途取消和注入发送异常；每段结束同时检查队列条数、预留字节和池余额。
- `WorldOutputBatcher` 对 64 轮共 6,144 个真实 `WorldClientOutput` 分批 Drain，校验线长度与交付数；随后注入批输出和单帧输出异常，并由 Dispose 回收跨 Tick 长租约。

专项 3/3 通过。每个场景结束均断言 `Outstanding=0` 和 `RentCount=ReturnCount`；既有 `Phase1PooledBufferAcceptanceTests` 仍负责逐字节验证有效区清零、高水位清零、超限前拒绝及单次归还，阶段压力测试不替代这些所有权细节测试。

## 复现与审计

```powershell
dotnet test .\GameSvr.ScriptCompatibilityTests\GameSvr.ScriptCompatibilityTests.csproj -c Release --no-build --filter 'FullyQualifiedName~Phase1StageGateAcceptanceTests'
dotnet test .\GameSvr.ScriptCompatibilityTests\GameSvr.ScriptCompatibilityTests.csproj -c Release --no-build --filter 'FullyQualifiedName~Phase1'
dotnet test .\Robot.Core.Tests\Robot.Core.Tests.csproj -c Release --no-build
dotnet test .\GameSvr.Simulation.Tests\GameSvr.Simulation.Tests.csproj -c Release --no-build
dotnet test .\GameSvr.ScriptCompatibilityTests\GameSvr.ScriptCompatibilityTests.csproj -c Release --no-build
dotnet build .\LyoMir2.sln -c Release --nologo --no-restore
```

严格 UTF-8、BOM 保持、U+FFFD、Markdown fence/表格、C# 编译、`git diff --check` 和两个禁改对照目录的差异审计均作为提交前门禁。`BenchmarkDotNet.Artifacts/` 是本机复现产物，不纳入版本库。

## 回滚

本项只增加验收测试和阶段报告，没有协议、存档、数据库或生产配置迁移。回滚阶段门禁提交不会回滚 ADR-0097～ADR-0102 已独立提交的生产改造；若需撤销某一生产改造，应按对应 ADR 和单项报告的回滚边界单独处理。
