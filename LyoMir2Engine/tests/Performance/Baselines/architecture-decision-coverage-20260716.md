# 五类核心架构决策覆盖验收

- 日期：2026-07-16
- 当前证据基线：`e2f18c4334f4cb2f95dc91b9ef5bf4eb12ebda7a`
- 元决策：`docs/Architecture/ADR/ADR-0170-architecture-decision-coverage.md`
- 人工索引：`docs/Architecture/ADR/README.md`
- 机器清单：`docs/Architecture/Inventories/ArchitectureDecisionCoverage.json`

## 验收结论

ECS、地图分片、网络、持久化和统一假人决策五类架构现在都有唯一当前主决策、保留历史限定的补充 ADR、真实生产源码锚点、机器边界清单、验收报告和明确回滚控制。覆盖注册表不是文件名列表：专项会打开所有引用，验证 ADR 已接受/实施、生产 `.cs` 存在、JSON 可解析、报告存在，并把类别集合固定为恰好五类。

本项只收口已经完成的生产决策证据，没有修改算法、协议、线程、队列、数据库或假人行为。各领域的性能结论仍来自其原始同配置报告，本报告不重新聚合数值并宣称新的性能收益。

## 五类覆盖

| 类别 | 当前主决策 | 生产证据重点 | 回滚边界 |
| --- | --- | --- | --- |
| ECS | ADR-0163 | 怪物/召唤、地面物/效果、Buff/DoT、投射物权威与入口代际门禁 | 各域显式 Shadow/Disabled |
| 地图分片 | ADR-0165 | 固定 Worker、稳定亲和、单写者、跨分片有界消息和热点降级 | `LYOMIR2_MAP_SHARD_MODE=Disabled` |
| 网络 | ADR-0167 | framing、Span parser、池化半包、流控、线程隔离和缓冲所有权 | framing/transport/flow-control 显式旧模式 |
| 持久化 | ADR-0094 | 脱离对象图快照、七域硬容量、同键顺序、双 worker、事务/journal/熔断 | 仅匹配数据格式的整版本回退，不绕过安全边界 |
| 统一假人决策 | ADR-0168 | 唯一 Robot.Core、src/GameSvr/RobotSvr 双适配器、旧权威树退役 | 显式宿主切换或 Core/adapter/checkpoint 整体回退 |

支持 ADR 继续保留候选、PoC、Shadow 和当时未完成边界，避免用后续结果改写历史。任何生产 ownership、协议、容量、故障语义、机器人权威或回滚方式变化，都必须同时更新对应 ADR、机器清单、验收报告和覆盖注册表。

## 回放与证据

使用仓库现有正式回放引擎和样本执行：

```powershell
dotnet run --project .\Performance\LoadTests\Performance.LoadTests.csproj -c Release --no-restore -- --deterministic-replay run --input .\Performance\Baselines\deterministic-replay.sample.json --repeat 100
```

结果为 `repeats=100`，100 次状态哈希均为 `6E0B3BE7A70555DC`。这证明本次文档、清单和测试收口没有改变该确定性世界样本，不代表完整生产世界、真实网络或数据库故障已经演练。

各领域原始负载和性能证据由覆盖清单引用，重点包括 ECS 真实负载、地图分片生产验收、Phase 2 网络压力、M9 持久化组合验收及 RobotRuntime/Fleet 阶梯。机器专项不会复制报告里的数值，也不会把不同日期、不同提交的数据拼成新的收益。

## 验证状态

- 架构覆盖专项：2/2 通过；
- 确定性世界回放：100/100 通过，哈希 `6E0B3BE7A70555DC`；
- `Robot.Core.Tests`：130/130 通过；
- `GameSvr.Simulation.Tests`：161/161 通过；
- `GameSvr.ScriptCompatibilityTests`：2442/2442 通过；
- `dotnet build .\LyoMir2.sln -c Release --no-restore --nologo`：0 warning / 0 error；
- UTF-8、U+FFFD、JSON、Markdown 和 C# 编译检查通过。

## 不宣称

本项没有执行 24 小时生产长稳、真实 Socket 断网、真实数据库停机、生产式重启恢复或 canary。机器清单把这些内容列入 `notClaimed`，根 TODO 的相关最终验收继续保持未勾选。文档覆盖也不替代各生产域已有的 Feature Flag、指标、硬容量、恢复语义和运维手册。
