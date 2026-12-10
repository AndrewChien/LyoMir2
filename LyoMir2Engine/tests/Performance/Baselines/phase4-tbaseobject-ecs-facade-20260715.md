# Phase 4 TBaseObject ECS Facade 验证报告（2026-07-15）

## 范围

本报告验证 TODO 第 161 项：为旧 `TBaseObject` API 设计统一的 ECS 实体句柄 Facade，并以可执行所有权策略禁止对象模型和 ECS 长期双写两份权威状态。

覆盖玩家只读投影与怪物 Authority 两条生产路径。地面物品、魔法效果等不是 `TBaseObject`，不在此统一 API 的覆盖范围内；其他高数量实体完整迁移、Chunk/SoA 和 Phase 4 真实负载总门禁也不在本报告范围内。

## 环境

- OS：Windows 11 10.0.26200.8875
- CPU：Intel Core i9-9900，8 核 / 16 逻辑处理器
- Benchmark Runtime：.NET 8.0.28，X64 RyuJIT x86-64-v3
- BenchmarkDotNet：0.15.8
- 构建 SDK：11.0.100-preview.5.26302.115
- 配置：Release

## 正确性契约

`TBaseObjectEcsHandle` 固定携带：

1. `Kind`：玩家或怪物；
2. `AuthorityScopeId`：玩家投影 World 或怪物 runner 的非零生命周期标识；
3. `ExternalObjectId`：旧对象身份；
4. `EntityId`：slot index 与 generation。

读取时必须同时满足 kind、scope、外部 ID、generation 和 ECS 身份组件一致。Facade 返回无托管引用的值快照，不返回 DefaultEcs 存储对象、组件引用或写入口。

`TBaseObjectEcsFacadePolicy` 的有效组合只有：

| AuthorityOwner | WriteRoute | 语义 |
| --- | --- | --- |
| `DomainObject` | `DomainApi` | 玩家对象模型唯一可写，ECS 是下一 Tick 刷新的只读投影 |
| `EcsWorld` | `EcsCommandBuffer` | 怪物 ECS 跨 Tick 唯一可写，旧对象只是 Tick 内 Facade |

两个交叉组合和默认值均无效。怪物 Shadow 模式不签发统一 Authority 句柄；生产源码门禁同时验证 `UserEngine` 实际安装玩家与怪物 Bridge。

## 基准

命令：

```powershell
dotnet run --project .\Performance\Benchmarks\Performance.Benchmarks.csproj -c Release --no-build -- --filter "*Phase4PlayerProjectionHandleBenchmarks*" --job short --warmupCount 3 --iterationCount 8
```

每次 Benchmark 调用执行 1,024 次快照读取，表中为 BenchmarkDotNet 按单次读取折算的结果：

| Method | Mean | Error（99.9%） | StdDev | Ratio | Allocated |
| --- | ---: | ---: | ---: | ---: | ---: |
| `TBaseObjectFacadeRead` | 24.885 ns | 4.859 ns | 2.158 ns | 0.76 | 0 B |
| `StableHandleRead` | 29.131 ns | 2.893 ns | 1.285 ns | 0.89 | 0 B |
| `EntityIdRead` | 32.864 ns | 3.394 ns | 1.507 ns | 1.00 | 0 B |

三组均保持 0 B/op。每组有一个离群值被 BenchmarkDotNet 剔除，且 99.9% 置信区间明显重叠，因此均值和 ratio 只描述本次短测，不能证明 Facade 快于内部 `EntityId` 读取。门禁结论限于：统一 Facade 的完整读取处于约 25 ns 量级且没有托管分配。

Facade 用于旧对象与 ECS 的边界访问；ECS System 内部继续使用缓存查询和连续组件访问，不在热循环承担 Host、scope 与外部身份分派。

## 验证命令

```powershell
dotnet build .\LyoMir2.sln -c Release --no-restore
dotnet test .\GameSvr.Simulation.Tests\GameSvr.Simulation.Tests.csproj -c Release --no-build --filter "FullyQualifiedName~TBaseObjectEcsFacadeTests"
dotnet test .\GameSvr.ScriptCompatibilityTests\GameSvr.ScriptCompatibilityTests.csproj -c Release --no-build --filter "FullyQualifiedName~TBaseObjectEcsFacadeProductionTests"
dotnet test .\GameSvr.Simulation.Tests\GameSvr.Simulation.Tests.csproj -c Release --no-build --filter "FullyQualifiedName~TBaseObjectEcsFacadeTests|FullyQualifiedName~PlayerProjectionTests|FullyQualifiedName~MonsterEcsWorldTests"
dotnet test .\GameSvr.ScriptCompatibilityTests\GameSvr.ScriptCompatibilityTests.csproj -c Release --no-build --filter "FullyQualifiedName~TBaseObjectEcsFacadeProductionTests|FullyQualifiedName~PlayerEcsProjectionProductionTests|FullyQualifiedName~MonsterEcsProductionShadowTests|FullyQualifiedName~ScriptEcsCommandBoundaryTests|FullyQualifiedName~M5AuthorityAcceptanceTests"
dotnet test .\LyoMir2.sln -c Release --no-build -m:1
```

结果：

- Facade Simulation 专项：4/4；
- Facade 生产专项：4/4；
- 受影响 Simulation 组合：14/14；
- 受影响生产/边界组合：29/29；
- ScriptCompatibility：2,312/2,312；
- Robot.Core：128/128；
- Simulation：145/145；
- Release 全量构建：0 warning、0 error。

## 结论

旧 `TBaseObject` 调用方现在可通过统一值类型句柄读取玩家或怪物权威快照，同时从返回契约明确唯一权威和唯一写路由。玩家仍由对象领域写入，怪物 Authority 仍由 ECS 命令缓冲写入；Shadow 不冒充权威，陈旧、伪造和跨宿主句柄均被拒绝。因此 TODO 第 161 项可以独立完成；第 159、176、182、189 等完整迁移与总门禁仍保持未完成。
