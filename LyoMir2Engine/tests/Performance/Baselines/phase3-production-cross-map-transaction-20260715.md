# Phase 3 生产跨图五阶段事务验证报告

- 日期：2026-07-15
- 对照基线提交：`003fa311`（Phase 3 有界分片间消息契约）
- 配置：Release，Windows 11 10.0.26200.8875，Intel Core i9-9900（8C/16T），.NET 8.0.28，X64 RyuJIT，Concurrent Workstation GC
- 设计：`docs/Architecture/ADR/ADR-0120-phase3-production-cross-map-transaction.md`
- 原始基准：`tests/Performance/Results/phase3-production-cross-map-transaction-benchmark-20260715.txt`

## 完成范围

- 新增默认关闭的 `LYOMIR2_CROSS_MAP_TRANSACTIONS`，接受 `1/true/on`，并与地图分片 PoC 共享固定 Worker 池生命周期。
- 新增生产 `ProductionCrossMapTransferService`，把真实 `TBaseObject` 与 `Envirnoment.AddToMap/DeleteFromMap` 适配到既有五阶段协调器。
- 源冻结验证地图、坐标、成员位和源格成员关系；16 B 快照携带对象、源/目标坐标和 generation。冻结后，事务授权范围外的移动、加入、删除和地图计数写入会立即失败。
- 目标导入与源销毁分别在目标/源地图单写者租约中执行，兼容旧全局成员位并平衡两图人物/怪物计数。
- 路由切换更新地图对象、地图名/文件名和坐标，并在提交源销毁前执行现有玩家坐标钩子。
- 路由拒绝或导入失败完整恢复源路由、源成员位、目标格、地图计数和冻结位；补偿不完整时抛出异常，不进行不安全 fallback。
- `TBaseObject.SpaceMove` 仅对同服、不同地图启用事务；同图随机移动和跨服切换保持旧行为。事务钩子一旦执行，不重复走旧路径。
- 每次事务 finally 清理生产上下文与协调器幂等记录，64 次双向往返验证顺序单调且保留记录归零。

## 专项正确性

新增 `Phase3ProductionCrossMapTransferTests` 7 项：

1. 真实源/目标地图成功提交后，对象只在目标格，路由、坐标、计数、成员位和冻结位一致；
2. 坐标钩子拒绝后，目标导入删除，源图与计数完整恢复；
3. 无效目标格导致导入失败时，钩子不执行且源状态不变；
4. 64 次双向跨图序号严格增长，上下文与幂等记录每次归零；
5. Feature Flag 默认关闭并覆盖大小写真/假值；
6. 冻结对象拒绝事务授权范围外的移动、删除和目标加入，源/目标格与计数不变；
7. 静态生产门禁确认 `SpaceMove` 的 Feature Flag、事务调用、冻结重入和钩子不重复条件仍存在。

既有 `CrossMapTransferCoordinatorTests` 8 项继续覆盖五阶段顺序、导入/路由/源销毁失败、并发幂等、来源顺序倒退、陈旧 generation 和 30 次确定性回放。

## 性能结果

| 方法 | Mean | 99.9% CI | StdDev | Allocated |
| --- | ---: | ---: | ---: | ---: |
| `LegacyDeleteRouteAdd` | 151.087 ns | 125.961～176.214 ns | 18.168 ns | 120 B |
| `FiveStageWorkerTransaction` | 44.557 us | 40.223～48.890 us | 2.866 us | 5,155 B |

旧基线只执行地图数据层的删源、路由字段切换和加目标，不含脚本钩子、可见性消息或网络发送。五阶段路径包含源/目标单写者调度、快照、事务上下文、幂等和顺序门禁、路由回调与清理，约为旧边界 299 倍。结果用于明确正确性成本，不解释为业务性能改善；该低频管理路径默认关闭，后续可通过复用事务上下文、减少同步调度批次和消除临时数组降低分配。

## 复现命令

```powershell
dotnet test .\GameSvr.ScriptCompatibilityTests\GameSvr.ScriptCompatibilityTests.csproj `
  -c Release --no-restore `
  --filter 'FullyQualifiedName~Phase3ProductionCrossMapTransferTests|FullyQualifiedName~CrossMapTransferCoordinatorTests'

dotnet run --project .\Performance\Benchmarks\Performance.Benchmarks.csproj `
  -c Release --no-build -- `
  --filter '*Phase3ProductionCrossMapTransactionBenchmarks*' `
  --inProcess --iterationCount 12 --warmupCount 8
```

## 完整验证

- 生产跨图专项 + 协调器回归：15/15 通过。
- Robot.Core：128/128 通过。
- GameSvr.Simulation：140/140 通过。
- GameSvr.ScriptCompatibility：2,274/2,274 通过。
- `LyoMir2.sln` Release：0 warning / 0 error。
- Markdown、C#、项目文件、UTF-8/BOM/U+FFFD/CRCRLF、`git diff --check` 与禁改目录：通过。

## 未完成边界

本项只关闭同服跨地图的生产五阶段事务接入。Feature Flag 默认关闭以保留部署回退；跨服切换仍使用既有重连流程。全局状态服务分离、地图负载降级和 Phase 3 多图/同图/跨图总门禁继续保持未完成，不在本项提前打勾。
