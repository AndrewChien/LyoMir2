# Phase 4 Buff/DoT ECS Authority 验证报告（2026-07-15）

## 范围

本报告记录 TODO 第 159 项的一次真实推进：把 Buff/DoT 的跨 Tick 状态从 Actor 数组迁入固定容量紧凑 SoA，并与既有时间轮组成生产 Authority。第 159 项仍保持未完成，因为投射物生命周期尚未闭环。

## 状态布局

`CompactBuffStateStore` 按 owner slot 使用扁平数组保存：

| 字段组 | 列数 | 内容 |
| --- | ---: | --- |
| 身份 | 3 | active、generation、外部 ObjectId |
| 状态 | 24 | 12 组状态剩余时间与更新时间 Tick |
| 临时能力 | 12 | 6 组能力值与到期 Tick |
| 持续伤害 | 2 | 绿毒脉冲 Tick 与伤害点 |

热路径通过 `Span<T>` 在固定数组片段间复制，不创建每 Actor 对象、组件集合或快照数组。slot 释放时清零全部列，旧 generation 和错误 ObjectId 无法访问复用后的 slot。

## Authority 门禁

1. Tick 开始、Inputs 之前，先验证全部绑定 Actor 的 registry、generation、ObjectId、引用和四个数组形状；
2. 全部通过后才批量水合兼容 Facade，再推进时间轮并产生 due mask；
3. Tick 内旧战斗和脚本仍通过原字段工作，通知与 reschedule 同步提交当前值；
4. Snapshots 阶段先全体预检，再将 Facade 批量提交至 SoA 并同步时间轮；
5. 任一身份或形状错误均在批量写回前整体降级，不允许另一个合法 Actor 被部分水合。

生产测试覆盖两条跨 Tick路径：先破坏对象侧全部 Buff/DoT 字段，验证下一 Tick 从状态存储完整恢复；再在 Tick 内修改 Facade，经 Snapshots 提交后破坏字段，验证后续 Tick 恢复新值。完整状态哈希同时证明提交前后 SoA 内容符合预期。

## 分配门禁

测试在预热 64 次后，对同一 owner 连续执行 10,000 轮 `TryHydrate` 与 `TryCommit`：

| 指标 | 结果 | 门禁 |
| --- | ---: | ---: |
| 当前线程分配 | 0 B | 0 B |
| 提交次数 | 10,000 | 10,000 |
| 水合次数 | 10,000 | 10,000 |

该数字只证明紧凑状态存储热路径零分配，不外推为完整服务器 Tick 的吞吐或 P99 结论。

## 锁清单

`CompactBuffSchedulerHost._sync` 新增 `AuthorityStateHash` 与 `CompleteAuthorityTick` 两个规范诊断站点，沿用“所有权消除”类别和 order rank 59。机器清单同步为 400 个站点、98 个锁组，其中“所有权消除”99 个站点；CSV 更新为 400 行数据。锁分类专项 1/1 通过，未放宽 wrapper、rank、分类或总数门禁。

## 验证命令

```powershell
dotnet build .\LyoMir2.sln -c Release --no-restore
dotnet test .\GameSvr.ScriptCompatibilityTests\GameSvr.ScriptCompatibilityTests.csproj -c Release --no-build --filter "FullyQualifiedName~LockClassificationInventoryTests"
dotnet test .\GameSvr.Simulation.Tests\GameSvr.Simulation.Tests.csproj -c Release --no-build --filter "FullyQualifiedName~CompactBuffStateStoreTests|FullyQualifiedName~CompactBuffTimerWheelTests"
dotnet test .\GameSvr.ScriptCompatibilityTests\GameSvr.ScriptCompatibilityTests.csproj -c Release --no-build --filter "FullyQualifiedName~CompactBuffSchedulerProductionTests|FullyQualifiedName~M6AuthorityAcceptanceTests|FullyQualifiedName~Phase3WorldTickStageTests"
dotnet test .\LyoMir2.sln -c Release --no-build -m:1
```

结果：

- 锁分类专项：1/1；
- 状态存储/时间轮专项：8/8；
- 生产 Authority/M6/Tick 顺序专项：17/17；
- ScriptCompatibility：2,315/2,315；
- Robot.Core：128/128；
- Simulation：148/148；
- Release 全量构建：0 warning、0 error。

首次提交前全量测试中，既有 `WarmDirectSpanParserAllocatesZeroBytes` 在独立测试进程内瞬时记录 336 B，其他测试全部通过。未修改实现或放宽 0 B 断言；该门禁随后连续独立通过两次，整套全量复跑也通过 2,315/2,315，因此按测试进程预热噪声记录，不把首次失败隐藏为成功。

## 结论

Buff/DoT 现在具有独立的 generation-safe 状态实体边界：时间轮负责调度，紧凑 SoA 负责跨 Tick 状态，Actor 数组只承担 Tick 内兼容。该范围可以作为独立回滚点提交；投射物未完成前，TODO 第 159 项不得勾选。
