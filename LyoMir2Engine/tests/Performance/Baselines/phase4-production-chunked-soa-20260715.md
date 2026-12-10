# Phase 4 生产 Chunk/SoA 验证报告（2026-07-15）

## 范围

本报告验收 TODO 第 181 项：让需要逐 Tick 全量推进的生产投射物 System 顺序扫描连续组件内存。改造把投射物跨 Tick 状态从 DefaultEcs 逐实体组件访问迁入固定 512 槽的池化 Chunk/SoA；DefaultEcs 只保留结构实体/tag，不形成第二份状态权威。

本报告不验收“真实负载显著优于旧对象遍历”。该门禁仍由第 187 项单独控制并保持未完成。

## 参数来源

布局参数没有凭经验指定。既有 `ecs-chunk-layout-20260712.json` 使用同机、同配置、同一份 26,992 怪物输入，比较五档容量和池化开关：

| 指标 | 512 槽池化结果 |
| --- | ---: |
| Chunk 数 | 53 |
| 每 Chunk 有效载荷 | 53,248 B |
| 最大组件数组 | 20,480 B |
| 单数组进入 LOH | 否 |
| 顺序更新 | 9.353 ns/entity，0 B |
| 随机访问 | 7.027 ns/op，0 B |
| 32 次池化重建分配 | 113,152 B |
| 32 次非池化重建分配 | 90,584,576 B |

因此生产存储固定使用 512 槽和 `ArrayPool<T>`，同时保留硬容量与完整归还生命周期。该结果是布局微基准，不外推为整服性能。

## 生产布局

每个 `ProjectileChunkedSoaStore` 在构造时按 `LYOMIR_PROJECTILE_MAX_ENTITIES` 对应容量一次性租借全部 Chunk。每个 Chunk 有三列：

| 连续列 | 用途 |
| --- | --- |
| `ProjectileIdentityComponent[]` | EntityId 与稳定生成序 |
| `TransformComponent[]` | 当前地图坐标 |
| `ProjectileComponent[]` | 施法者/目标、起终点、阶段、时钟、伤害与脚本上下文 |

三列均无托管引用，512 槽单数组均低于 85,000 B。`Advance` 和完整哈希按活动 Chunk 获取三个 `Span<T>`，只扫描有效长度；源码门禁禁止逐 Entity 的状态 `Get<T>()` 或向 DefaultEcs 写回三类组件。

## 结构与身份门禁

固定稀疏映射只把 entity index 映射到 dense slot，实际读取还必须匹配完整 generation。删除将最后一行跨 Chunk 复制到空槽，更新被移动实体映射并清零旧尾行，因此活动范围始终是无洞的 `[0..Count)`。

专项创建 513 个实体形成两个 Chunk，让第一个实体到期后验证：

- 活动数由 513 降为 512，活动 Chunk 由 2 降为 1；
- 原第 513 个实体跨 Chunk 移入首槽后，身份、快照和空间索引保持正确；
- 被销毁句柄立即失效；
- 新实体复用相同 index 但 generation 不同，旧句柄仍无效；
- 活动数回到 513 后重新形成两个 Chunk。

## 确定性与分配

状态哈希覆盖身份、当前位置、施法者/目标双重身份、地图、起终点、生成/到期 Tick、持续时间、半径、伤害、脚本技能和执行阶段，并在哈希前按稳定实体身份排序，不依赖 swap-back 后的 slot 顺序。

两份 World 对同一生成命令与 Tick 序列产生相同哈希和到期影响。预热 64 次后连续 10,000 次 `Advance` + `ComputeStateHash`：

| 指标 | 结果 | 门禁 |
| --- | ---: | ---: |
| 当前线程分配 | 0 B | 0 B |
| 推进与哈希次数 | 10,000 | 10,000 |

## 回滚与资源所有权

`LYOMIR_PROJECTILE_MODE=Disabled|Shadow|Authority` 继续提供旧列表回滚、影子对照和新权威切换。World 实体、提交环和阶段吸收上限不变；所有 Chunk 在构造时租借，Dispose 时按三列清零并归还，不存在动态扩容、无界队列或未归还池化数组。

## 验证命令

```powershell
dotnet build .\LyoMir2.sln -c Release --no-restore
dotnet test .\GameSvr.Simulation.Tests\GameSvr.Simulation.Tests.csproj -c Release --no-build --filter "FullyQualifiedName~DefaultEcsProjectileWorldTests"
dotnet test .\GameSvr.ScriptCompatibilityTests\GameSvr.ScriptCompatibilityTests.csproj -c Release --no-build --filter "FullyQualifiedName~Phase4ChunkedSoaProductionTests|FullyQualifiedName~ProjectileAuthorityProductionTests|FullyQualifiedName~Phase3WorldTickStageTests|FullyQualifiedName~M5AuthorityAcceptanceTests|FullyQualifiedName~M6AuthorityAcceptanceTests|FullyQualifiedName~M7InProcessRobotCoreAcceptanceTests|FullyQualifiedName~LockClassificationInventoryTests"
dotnet test .\LyoMir2.sln -c Release --no-build -m:1
```

结果：

- 投射物 World 专项：5/5；
- Chunk/SoA 生产源码门禁：2/2；
- 生产/阶段/历史/锁组合：23/23；
- ScriptCompatibility：2,322/2,322；
- Robot.Core：128/128；
- Simulation：153/153；
- Release 全量构建：0 warning、0 error。

首次全量测试中，既有 `ProtocolRobotFleetArchitectureTests.DecisionFailureIsIsolatedFromOtherScheduledSessions` 在并行测试负载下等待失败通知超过 1 秒；同一二进制独立复跑 59 ms 通过。检查发现该类的两个 `PeriodicTimer`/deadline 用例未加入仓库已有的 `TimingSensitiveTestsCollection`，而同类 Fleet 限流和遥测用例已在该禁并行集合中。修复只给测试类增加集合特性，没有修改生产调度器、1 秒/2 秒期限或断言；之后完整 Robot.Core 128/128 连续三轮通过，整套解决方案复跑也通过 2,322/128/153。该过程按测试调度抖动如实记录，不把首次失败隐藏成成功。

## 结论

生产投射物 System 现在按固定 512 槽 Chunk 顺序扫描三列连续组件 span，结构删除保持 dense，DefaultEcs 不保存第二份状态，池化数组有明确硬容量和归还边界。第 181 项可以完成。

2026-07-12 对象基线在多数操作仍快于 ECS 候选，本次没有生成相反的真实负载证据，因此第 187 项以及吞吐、CPU、P99、GC 最终目标继续保持未完成。
