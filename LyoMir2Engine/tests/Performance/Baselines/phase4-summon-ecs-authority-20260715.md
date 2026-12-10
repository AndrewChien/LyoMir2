# Phase 4 召唤物 ECS Authority 验证报告（2026-07-15）

## 范围

本报告记录 TODO 第 159 项的一次真实推进：在既有怪物 ECS Authority 上补齐召唤物主人关系和生命周期热状态，使其成为完整哈希覆盖的跨 Tick ECS 权威。第 159 项仍保持未完成，因为 Buff/DoT 实体状态和投射物生命周期尚未闭环。

## 组件布局

`SummonLinkComponent` 为 20 B 无托管值类型：

| 字段组 | 内容 |
| --- | --- |
| 身份 | `MasterExternalObjectId` |
| 时钟 | `RoyaltyTick`、`MasterTick` |
| 成长 | `KillCount`、`ExperienceLevel`、`MakeLevel` |
| 行为 | `AttackMode` |
| 标志 | `HideMasterName`、`NoLevelUp`、`Relaxed` |

普通怪物使用全零组件，因此所有怪物仍在同一缓存查询中，不为召唤物创建对象包装、接口组件或可变集合。

## Authority 门禁

1. Complete 阶段从真实 `AnimalObject` Facade 采集 owner 和召唤字段；
2. ECS spawn/update 与 Shadow 行哈希保存完全相同的数据；
3. 下一 Begin 阶段在任何对象写回前解析全部 owner 与 target；
4. 全部验证成功才批量水合，任一身份失败则零部分写回并降级 Shadow；
5. generation、容量、刷怪链接和完整哈希原有门禁保持不变。

生产测试先提交主人和九类召唤状态，再把对象侧主人引用、时钟、计数、等级、模式和标志全部破坏；下一 Authority Tick 恢复原值，随后完整哈希继续匹配。

## 验证命令

```powershell
dotnet build .\LyoMir2.sln -c Release --no-restore
dotnet test .\GameSvr.Simulation.Tests\GameSvr.Simulation.Tests.csproj -c Release --no-build --filter "FullyQualifiedName~MonsterEcsWorldTests|FullyQualifiedName~MonsterEcsShadowRunnerTests|FullyQualifiedName~TBaseObjectEcsFacadeTests"
dotnet test .\GameSvr.ScriptCompatibilityTests\GameSvr.ScriptCompatibilityTests.csproj -c Release --no-build --filter "FullyQualifiedName~MonsterEcsProductionShadowTests|FullyQualifiedName~TBaseObjectEcsFacadeProductionTests|FullyQualifiedName~M5AuthorityAcceptanceTests"
dotnet test .\GameSvr.ScriptCompatibilityTests\GameSvr.ScriptCompatibilityTests.csproj -c Release --no-build --filter "FullyQualifiedName~MonsterEcsProductionShadowTests.AuthoritySteadyStateDoesNotAllocatePerMonsterPerTick"
dotnet test .\LyoMir2.sln -c Release --no-build -m:1
```

结果：

- Simulation 受影响组合：13/13；
- 生产/M5/Facade 组合：14/14；
- 真实召唤物 100 Tick 稳态分配门禁：1/1；
- ScriptCompatibility：2,313/2,313；
- Robot.Core：128/128；
- Simulation：146/146；
- Release 全量构建：0 warning、0 error。

首次全量测试中，既有 `WarmDirectSpanParserAllocatesZeroBytes` 在独立测试进程内瞬时记录 336 B。未修改实现或放宽 0 B 断言；该测试随后连续独立通过两次，整套全量复跑也通过 2,313/2,313，因此按测试进程预热噪声记录，不把失败隐藏为成功。

## 结论

召唤物不再只是“恰好进入怪物集合”：其专属主人和生命周期热状态现在由 ECS 跨 Tick 保存、参与完整哈希并可原子恢复对象 Facade。该范围可以作为独立回滚点提交，但 TODO 第 159 项必须继续保持未勾选，直至 Buff/DoT 和投射物的生产实体生命周期也真正迁移。
