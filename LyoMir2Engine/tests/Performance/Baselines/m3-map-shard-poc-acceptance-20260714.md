# M3 两地图固定 Worker 分片 PoC 验收（2026-07-14）

## 范围

验收上线迁移顺序 M3：从天然隔离的真实门地图阶段验证固定 Worker、多地图并行、地图单写者、有界队列、Tick 汇合、可观测和串行回滚。

不验收完整世界多核吞吐，不迁移玩家、怪物、NPC、脚本或旧跨图入口。

## 配置与默认值

| 配置 | 默认 | 边界 |
| --- | ---: | --- |
| `LYOMIR2_MAP_SHARD_POC` | false | `1/true/on` 开启，`0/false/off` 关闭，无效值回退 false |
| `LYOMIR2_MAP_SHARD_WORKERS` | `clamp(CPU, 2, 8)` | 正整数 |
| `LYOMIR2_MAP_SHARD_QUEUE_CAPACITY` | 1,024 / Worker | 正整数，有界 Channel |
| `LYOMIR2_MAP_SHARD_TICK_TIMEOUT_MS` | 2,000 ms | 正整数 |

## 运行验证

`MapShardWorkerPoolTests` 5 项：

1. 两个真实 `Envirnoment` 在两个 Worker 同时进入，且 Worker 不同；
2. 同一地图由 8 个调用者提交 64 个 Tick，执行 64 次、最大写者 1；
3. 同 Tick 重复地图拒绝，尚未分配 shard；
4. 100 地图只使用 4 个固定 Worker；
5. 分片异常返回，下一 Tick 健康地图仍执行。

`M3MapShardPocAcceptanceTests` 4 项：

1. Flag 默认关闭并验证 true/off/invalid；
2. 默认与覆盖后的 Worker/Capacity/Timeout，以及非正参数拒绝；
3. 真实门地图接线、Bounded Channel SingleReader、重复分片检查、Tick wait 和指标源码；
4. ADR/TODO 继续声明完整世界和全量跨图未迁移。

专项合计 9/9 通过。

## 验证门禁

| 门禁 | 结果 |
| --- | ---: |
| M3 专项 | 9/9 通过 |
| Robot.Core 完整回归 | 123/123 通过 |
| GameSvr.Simulation 完整回归 | 134/134 通过 |
| ScriptCompatibility 完整回归 | 2,031/2,031 通过 |
| 全解决方案 Release 构建 | 0 warning / 0 error |

## 指标

PoC 暴露：assigned、queue depth、queued/completed/rejected、单 work duration、work per tick、tick duration、tick timeout、worker stop timeout。运维快照与告警已进一步对分片容量、吞吐、P99、队列 75% 和失败增量提供有界观察。

## 回滚与限制

- Flag 关闭时生产执行原串行 `ProcessMapDoorsForMap` 循环；
- PoC 没有整服前后吞吐数据，因此只证明并行/所有权机制正确，不宣称性能倍数；
- ADR-0006 的跨图协调器仍未接入旧 `TPlayObject.SpaceMove`、怪物和脚本传送；
- Phase 3 第 110～120 行保持未勾选，直到完整阶段预算、全量地图所有权、跨图迁移和多地图容量门禁分别完成。
