# Phase 4 玩家稳定投影句柄验证报告（2026-07-15）

## 范围

本报告验证 TODO 第 160 项：玩家背包、交易、行会、脚本上下文等复杂领域继续保留对象模型，并通过可缓存、generation-safe、跨宿主生命周期安全的值类型句柄连接只读 ECS 投影。

不在本报告范围内：把玩家热状态切成 ECS 权威、旧 `TBaseObject` 全 API Facade、其他高数量实体完整迁移、Chunk/SoA 改造，以及 Phase 4 真实负载总门禁。

## 环境

- OS：Windows 11 10.0.26200.8875
- CPU：Intel Core i9-9900，8 核 / 16 逻辑处理器
- Benchmark Runtime：.NET 8.0.28，X64 RyuJIT x86-64-v3
- BenchmarkDotNet：0.15.8
- 构建 SDK：11.0.100-preview.5.26302.115
- 配置：Release

## 正确性契约

`PlayerProjectionHandle` 同时携带 `WorldInstanceId`、`ExternalObjectId` 和 `EntityId(index + generation)`。读取时必须同时满足：

1. 句柄字段均有效；
2. World 实例与签发宿主一致；
3. slot 存活且 generation 一致；
4. ECS 身份组件的外部对象 ID 与实体 ID 均与句柄一致。

测试覆盖同一玩家多 Tick 句柄稳定、离线后失效、slot 被另一玩家复用后旧 generation 失效、宿主重建后旧 World 句柄失效，以及领域集合与物品对象身份保持不变。

## 基准

命令：

```powershell
dotnet run --project .\Performance\Benchmarks\Performance.Benchmarks.csproj -c Release --no-build -- --filter "*Phase4PlayerProjectionHandleBenchmarks*" --job short --warmupCount 3 --iterationCount 8
```

每次 Benchmark 调用执行 1,024 次快照读取，表中已按单次读取折算：

| Method | Mean | Error（99.9%） | StdDev | Ratio | Allocated |
| --- | ---: | ---: | ---: | ---: | ---: |
| `EntityIdRead` | 27.019 ns | 0.661 ns | 0.294 ns | 1.00 | 0 B |
| `StableHandleRead` | 32.199 ns | 3.667 ns | 1.918 ns | 1.19 | 0 B |

稳定句柄比仅验证 slot generation 的内部 `EntityId` 读取多约 5.18 ns；两者均无托管分配。`StableHandleRead` 的短测分布呈两组平台，因此只把“0 B”和约 5 ns 量级的边界成本作为结论，不把 1.19 ratio 设为性能放行阈值。此前冗余字典校验版本的 MediumRun 为 36.56 ns / 0 B，审查后删除了不增加正确性的重复外部 ID 字典查找，最终代码以上述 ShortRun 为准。

句柄用于对象/ECS 边界读取；ECS System 内仍应直接使用缓存查询和连续组件访问，不在内循环承担 World 与外部身份校验。

## 验证命令

```powershell
dotnet build .\LyoMir2.sln -c Release --no-restore
dotnet test .\GameSvr.Simulation.Tests\GameSvr.Simulation.Tests.csproj -c Release --no-build --filter "FullyQualifiedName~PlayerProjectionTests|FullyQualifiedName~PlayerProjectionBoundaryTests|FullyQualifiedName~PlayerComponentizationPolicyTests"
dotnet test .\GameSvr.ScriptCompatibilityTests\GameSvr.ScriptCompatibilityTests.csproj -c Release --no-build --filter "FullyQualifiedName~PlayerEcsProjectionProductionTests|FullyQualifiedName~PlayerDomainOwnershipBoundaryTests|FullyQualifiedName~PlayerScriptStateFacadeTests"
dotnet test .\LyoMir2.sln -c Release --no-build -m:1
```

结果：

- 玩家 Simulation 专项：20/20；
- 玩家生产/领域/脚本专项：11/11；
- ScriptCompatibility：2,308/2,308；
- Robot.Core：128/128；
- Simulation：141/141；
- Release 全量构建：0 warning、0 error。

## 结论

玩家复杂领域继续由对象模型唯一拥有，ECS 只保存既有七类无托管热状态投影。生产宿主现在能签发和验证跨 Tick 稳定、离线/复用/宿主重建后可靠失效的句柄，且没有暴露 ECS 存储或创建第二份领域权威。因此 TODO 第 160 项可以独立完成；第 159、161、176、182 和 189 项仍保持未完成。
