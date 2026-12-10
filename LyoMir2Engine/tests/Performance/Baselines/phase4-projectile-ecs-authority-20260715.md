# Phase 4 投射物 ECS Authority 验证报告（2026-07-15）

## 范围

本报告记录 TODO 第 159 项最后一类明确列举实体的生产迁移：将 `RM_DELAYMAGIC` 从每 Actor 延迟消息列表迁入固定容量 `DefaultEcsProjectileWorld`。范围包括有界命令吸收、跨 Tick 移动、空间层、分阶段到期、generation-safe 目标解析、脚本技能上下文、旧结算语义、故障回退和确定性状态哈希。

这不是客户端动画替换。旧消息到期后会重新校验目标位置并提交真实 `RM_MAGSTRUCK`，因此本次验证把完整服务端生命周期作为 Authority 边界。

## ECS 布局与阶段

| 组件/边界 | 保存内容 |
| --- | --- |
| `ProjectileIdentityComponent` | generation-safe 实体 ID、稳定生成序 |
| `ProjectileComponent` | 施法者/目标双重身份、地图、起终点、生成/到期 Tick、持续时间、半径、伤害、脚本技能 ID、执行阶段 |
| `TransformComponent` | 当前地图坐标 |
| `ActiveProjectileTag` | 预编译活动投射物查询 |
| 固定提交环 | Tick 外产生、阶段内批量吸收的生成命令 |
| `SpatialLayer.Projectile` | World 内当前投射物位置 |

Human 与 Monster 使用同一 World，但只在各自旧消息阶段前扫描匹配实体。未到期实体按整数插值推进位置；到期实体先按生成序输出，再销毁并推进 generation。输出 span 截断时，未输出实体留待下一次同阶段处理。

## Authority 与回滚门禁

Authority 下的 `SendDelayMsg(RM_DELAYMAGIC)` 仅提交固定命令，不再写 Actor 延迟列表。到期时宿主按 `EntityId` generation、外部 ObjectId 和引用身份重新解析施法者/目标，恢复脚本技能整数 ID 并调用旧语义结算体；陈旧目标不会误伤复用 slot 的新对象。

`Disabled` 完全保留旧列表；`Shadow` 同时投影 ECS，但不产生第二次伤害；Authority 的身份、实体容量或提交容量失败会让当前命令同步回退旧列表并标记 degraded。已接管实体继续处理，后续新命令继续回退，避免静默丢失。

## 硬容量与指标

启动配置固定以下边界：

- `LYOMIR_PROJECTILE_MAX_ENTITIES`：World 最大存活实体；
- `LYOMIR_PROJECTILE_SUBMISSION_CAPACITY`：待吸收命令环容量；
- `LYOMIR_PROJECTILE_MAX_SPAWNS_PER_STAGE`：单阶段最大吸收数；
- `LYOMIR_PROJECTILE_MODE`：Disabled、Shadow 或 Authority。

`GameServerMetrics` 暴露 submitted、submission_fallbacks、authority_applied、shadow_projected、output_truncations、moved、expired、alive 和 pending。容量拒绝、降级、输出截断和存活量均可观测。

## 分配与确定性门禁

专项测试预热后，对固定 World 执行 10,000 次 `Advance` 与完整 `ComputeStateHash`：

| 指标 | 结果 | 门禁 |
| --- | ---: | ---: |
| 当前线程分配 | 0 B | 0 B |
| 推进与哈希次数 | 10,000 | 10,000 |

两份独立 World 接收相同生成命令和 Tick 序列后，完整状态哈希、到期数量、顺序和影响内容完全一致。该结论只证明投射物 World 热路径的确定性与零分配，不外推为完整服务器吞吐、P99 或 Phase 4 真实负载性能优势。

## 锁清单

`VisibilityGridShadowHost._sync` 新增 `TrySubmitDelayedMagicProjectile` 与 `AdvanceProjectileAuthority` 两个规范站点，继续使用 order rank 68。机器清单滚动为 402 个站点、98 个锁组，其中“所有权消除”101 个站点、该锁 9 个站点。CSV 为 402 行数据，锁分类专项 1/1 通过，未放宽 wrapper、rank、分类或总数门禁。

## 验证命令

```powershell
dotnet build .\LyoMir2.sln -c Release --no-restore
dotnet test .\GameSvr.Simulation.Tests\GameSvr.Simulation.Tests.csproj -c Release --no-build --filter "FullyQualifiedName~DefaultEcsProjectileWorldTests"
dotnet test .\GameSvr.ScriptCompatibilityTests\GameSvr.ScriptCompatibilityTests.csproj -c Release --no-build --filter "FullyQualifiedName~ProjectileAuthorityProductionTests|FullyQualifiedName~Phase3WorldTickStageTests|FullyQualifiedName~M5AuthorityAcceptanceTests|FullyQualifiedName~M6AuthorityAcceptanceTests|FullyQualifiedName~M7InProcessRobotCoreAcceptanceTests|FullyQualifiedName~LockClassificationInventoryTests"
dotnet test .\LyoMir2.sln -c Release --no-build -m:1
```

结果：

- World 专项：4/4；
- 生产/阶段/历史/锁组合：21/21；
- ScriptCompatibility：2,320/2,320；
- Robot.Core：128/128；
- Simulation：152/152；
- Release 全量构建：0 warning、0 error；
- 锁站点：402/402，锁组：98/98；
- 10,000 次 `Advance` + `ComputeStateHash`：0 B。

## 结论

投射物现在具有有界、generation-safe、可回滚且可哈希对照的生产 ECS 生命周期；Actor 延迟列表在 Authority 下不再拥有该状态。至此第 159 项明确列举的怪物、召唤物、地面物/魔法效果、Buff/DoT 与投射物均具备生产迁移证据，可以勾选该首批范围。

第 62 项全部高频同构实体、第 181 项 Chunk/SoA 连续扫描、第 187 项真实负载性能总门禁和第 194 项统一 `SpatialIndex` 仍没有被本报告证明，继续保持未完成。
