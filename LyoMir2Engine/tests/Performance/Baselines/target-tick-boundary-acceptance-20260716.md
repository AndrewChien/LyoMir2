# 目标架构 Tick 边界批处理验收报告

- 日期：2026-07-16
- 设计：`docs/Architecture/ADR/ADR-0162-target-tick-boundary-pipeline.md`
- 性质：既有同配置基准与生产门禁的汇总验收，不重复运行新的微基准

## 生产契约

| 要求 | 生产实现 | 硬边界 |
| --- | --- | --- |
| Tick 边界吸收输入 | `WorldCommandBuffer`，`DrainWorldDomainCommands`，`DrainWorldInputs` | 输入与领域命令均为有界 Channel，并有每 Tick 最大排空数 |
| System 分阶段 | `ProcessWorldTick` 十类固定阶段 | 阶段固定枚举、duration、预算、持续超限告警 |
| 结构变化延迟提交 | 两类固定容量 ECS structural command buffer | `TrySpawn/TryUpsert/TryDestroy` 只登记，`ApplyStructuralChanges` 批量 playback |
| 输出批量生成 | 固定槽输出 FIFO，`WorldOutputBatcher` | 命令数、总字节、每批消息数和每批字节四重上限 |

生产顺序门禁确认输入先于玩家/怪物系统，世界对象结构 playback 先于兴趣管理，输出 drain 先于 Buff、世界对象和怪物 Authority 快照提交。输出批处理在 command buffer 排空后执行 `FlushAll`，不把未完成批次留到下一 Tick。

## 同配置数据索引

| 对照 | 旧路径 | 新路径 | 结论 |
| --- | ---: | ---: | --- |
| 每 Tick 阶段遥测 | 334.258 ns，0 B | 1.087 us，0 B | 新增十类边界约 752.4 ns/Tick，稳态 0 B |
| 256 观察者广播批构造 | 4.153 us，0 B | 1.390 us，88 B/批 | 均值下降约 66.5%，正文不再逐观察者复制 |
| 拥塞移动状态输出 | 302.142 ns，88 B | 232.746 ns，0 B | 固定槽合并均值下降约 23.0%，分配归零 |

数据来源：

- `tests/Performance/Baselines/phase3-world-tick-stage-split-20260715.md`
- `tests/Performance/Baselines/phase2-shared-broadcast-payload-20260714.md`
- `tests/Performance/Baselines/phase2-output-coalescing-20260715.md`

各来源报告包含 BenchmarkDotNet 配置、99.9% 区间、MValue、工作负载限制和复现命令。本汇总不把局部微基准外推为整服吞吐，也不覆盖真实 Socket、热点地图或 24 小时长稳。

## 自动门禁

`TargetArchitectureTickBoundaryAcceptanceTests` 反向锁定：

1. 输入、领域命令和输出容器均保持硬容量；
2. Inputs、系统阶段、结构 playback、兴趣管理、Outputs、Snapshots 的生产顺序不被绕过；
3. 怪物与世界对象结构命令保持固定容量数组并延迟 playback；
4. 输出必须先 drain 再统一 flush；
5. TODO、ADR、报告同时保留回滚和未完成边界。

## 回滚与限制

- `LYOMIR2_WORLD_COMMAND_BUFFERS=0` 恢复旧直接输入/输出路径。
- `LYOMIR2_BROADCAST_BATCHING=0` 恢复逐消息输出。
- 各 ECS Authority 独立支持 Shadow/Disabled，并在容量、generation 或一致性异常时降级。
- 地图/区域分片单写者、异步回调 ECS 写入口总审计和真实长稳验收不属于本项，相关 TODO 不勾选。

## 本轮完整验证

- 目标架构 Tick 边界专项：2/2 通过。
- Robot.Core：128/128 通过。
- GameSvr.Simulation：153/153 通过。首轮 `ObserverGrid` 零分配断言受测试宿主噪声影响记录 6,272 B；该用例独立连续 5/5 为 0 B，随后全量复跑通过，未放宽门槛。
- GameSvr.ScriptCompatibility：2,414/2,414 通过。首轮 `BoundedObjectPool` 零分配断言受测试宿主噪声影响记录 6,952 B；该用例独立连续 5/5 为 0 B，随后全量复跑通过，未放宽门槛。
- `LyoMir2.sln` Release：0 warning / 0 error。
- TODO UTF-8 BOM 与 mixed EOL 保持；新增 C#/Markdown 为 UTF-8 无 BOM、LF-only；U+FFFD、Markdown 围栏、`git diff --check` 和两个禁改目录差异审计通过。
