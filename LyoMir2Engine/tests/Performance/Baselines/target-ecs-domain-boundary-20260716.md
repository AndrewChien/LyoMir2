# 目标架构 ECS 与复杂领域边界验收报告

- 日期：2026-07-16
- 设计：`docs/Architecture/ADR/ADR-0163-target-ecs-domain-boundary.md`
- 清单：`docs/Architecture/Inventories/TargetEcsDomainBoundary.json`
- 性质：既有生产 Authority、同配置基准与领域策略的总验收

## 覆盖结论

| 类别 | 生产状态 | 回滚 |
| --- | --- | --- |
| 怪物/召唤物 | 八类怪物热状态和召唤主人/叛变/等级/模式组件由 ECS 跨 Tick 持有 | Shadow / Disabled |
| 地面物/魔法效果 | 结构、位置、拾取/效果时钟、所有者和热标志由高数量实体 World 持有 | Shadow / Disabled |
| Buff/DoT | 紧凑 SoA 状态与固定容量时间轮共同持有数值和到期时机 | Shadow / Disabled |
| 投射物 | generation-safe 实体、固定提交环和 512 槽 Chunk/SoA 持有完整生命周期 | Shadow / Disabled |
| 玩家热状态 | 七类无托管值类型只读投影，以稳定 World/identity/generation 句柄访问 | Projection / Disabled |
| 玩家复杂领域 | 十一类对象图、集合、事务、IO 和副作用状态强制留在对象/服务 | 不迁入 ECS |

## 同配置证据

真实刷怪输入固定为 3,090 个有效行、26,992 个怪物、24,292 个活跃怪物、223 张地图。自研 512 槽 Chunk 与保守对象基线执行相同 104 B 热状态、随机序列、结构集合和代表性工作量：

| 指标 | 对象 | Chunk | 比率/判定 |
| --- | ---: | ---: | ---: |
| 代表性批次中位耗时 | 17.4369 ms | 9.6518 ms | 55.35% |
| 受控并行中位耗时 | 10.1199 ms | 3.9415 ms | 38.95% |
| 驻留托管内存 | 3,966,000 B | 3,040,176 B | 76.66% |
| 代表性分配 | 1,336 B | 1,336 B | 不增加 |
| 对应样本胜出 | - | 7/7 | 通过 |

四候选最终状态 SHA-256 固定为 `C52453EAB53333433AB570D4235C2B8CC1C31A86B91EF5B3F664DBC393F07C69`。该隔离负载证明当前数据导向候选在固定代表性批次显著胜出，不外推为整服端到端吞吐。

其他边界数据：

- 投射物 10,000 次生产推进与完整哈希：0 B；
- 玩家内部 `EntityId` 读取：27.02 ns / 0 B；稳定句柄读取：32.20 ns / 0 B；
- 世界对象 32 实体、100 Tick Authority 水合/提交：预热后 0 B；
- 怪物及真实召唤物 Authority 持续 100 Tick：满足既定当前线程分配门禁。

来源报告：`ecs-phase4-gate-20260716.json`、`phase4-ecs-real-load-gate-20260716.md`、`phase4-production-chunked-soa-20260715.md`、`phase4-player-stable-projection-handle-20260715.md`、`phase4-summon-ecs-authority-20260715.md`、`phase4-buff-dot-ecs-authority-20260715.md`、`phase4-projectile-ecs-authority-20260715.md`。

## 自动验收

总门禁验证清单 schema、四组生产接线、跨 Tick 存储、玩家组件无托管引用、十一类 `KeepDomainOwned`、性能数据、回滚和值域扩展规则。既有专项继续验证 Authority 水合/提交、状态哈希、容量/generation/身份失败、池归还和 Shadow/Disabled 行为。

## 未完成边界

本项不表示玩家复杂领域迁入 ECS，也不表示所有旧 Actor Facade 已删除。地图/区域单写者、异步回调 ECS 命令入口、整服多核、最终长稳和故障演练仍按独立 TODO 验收。

## 本轮完整验证

- ECS/复杂领域总边界专项：4/4 通过。
- Robot.Core：128/128 通过。
- GameSvr.Simulation：153/153 通过。
- GameSvr.ScriptCompatibility：2,418/2,418 通过。
- `LyoMir2.sln` Release：0 warning / 0 error。
- JSON 严格解析、TODO UTF-8 BOM/mixed EOL、新文件 UTF-8 无 BOM/LF、U+FFFD、Markdown 围栏、`git diff --check` 和两个禁改目录差异审计通过。
