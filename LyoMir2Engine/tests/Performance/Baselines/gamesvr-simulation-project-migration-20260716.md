# GameSvr.Simulation 项目职责迁移验收

- 日期：2026-07-16
- ADR：`docs/Architecture/ADR/ADR-0166-gamesvr-simulation-project-boundary.md`
- 边界清单：`docs/Architecture/Inventories/GameSvrSimulationBoundary.json`
- 原始基准：`tests/Performance/Results/gamesvr-simulation-project-migration-20260716.txt`、`.csv`、`.md`

## 迁移结果

`GameSvr.Simulation` 现在真实拥有固定 Tick 算法、固定地图 Worker 核心、ECS/Chunked SoA、空间索引/可见性和确定性世界回放引擎。`GameSvr` 只保留地图写租约、随机流、Feature Flag 和指标适配；`Performance.LoadTests` 只保留回放 JSON/CLI 适配。独立项目仅引用 `SystemModule` 和 DefaultEcs 包，不反向引用 GameSvr、网络、数据库、机器人或负载宿主。

## 行为证据

- 独立 Worker 核心在两条固定线程上并行执行两个分片，同分片同 Tick 在入队前拒绝，`Dispose` 后所有 Worker 退出；
- 生产宿主继续保证真实地图写租约、异常释放、随机流、稳定亲和、有界队列和既有指标；
- 固定 Tick 核心通过注入接口上报 Tick/跳 Tick，生产适配仍写入原有 `GameServerMetrics`；
- 确定性回放引擎对输入按 Tick/Sequence 规范排序，拒绝重复实体、未知实体和期望哈希不一致；
- CLI 自测在迁移后引擎上重复 20 次，稳定哈希为 `6E0B3BE7A70555DC`。

## 同配置性能

迁移前后均使用 Windows 11、Intel Core i9-9900（8C/16T）、.NET 8.0.28、Release/InProcess、8 次预热和 12 次测量；工作量均为 4 张地图、每图 8,192 个真实 `AnimalObject` 子类、每次 `Run` 128 次整数工作。

| 状态 | 旧串行 Mean | Authority Mean | Ratio | Authority Allocated/Tick |
| --- | ---: | ---: | ---: | ---: |
| 迁移前 | 7.607 ms | 2.128 ms | 0.28 | 2,042 B |
| 项目迁移后 | 7.989 ms | 1.900 ms | 0.24 | 2,050 B |

迁移后的独立核心没有观察到吞吐回退；单次结果仍受线程调度噪声影响，不能把 1.900 ms 与 2.128 ms 的差异宣称为优化收益。Authority 仍有约 2 KiB/Tick 调度分配，也不据此外推在线整服 P99 或单热点地图扩展性。

## 验证状态

- `GameSvr.Simulation.Tests`：161/161 通过；
- 迁移相关生产/结构/锁专项：34/34 通过；
- `Robot.Core.Tests`：128/128 通过；
- `GameSvr.ScriptCompatibilityTests`：2436/2436 通过；
- `dotnet build .\LyoMir2.sln -c Release --no-restore --nologo`：0 warning / 0 error。

## 回滚

运行时行为未更换环境变量：固定 Tick 可用 `LYOMIR2_FIXED_TICK_SCHEDULER=off` 回到旧循环，地图分片可用 `LYOMIR2_MAP_SHARD_MODE=Disabled` 回到协调线程串行阶段。项目边界迁移不改变协议、快照 JSON、领域数据或持久化格式。
