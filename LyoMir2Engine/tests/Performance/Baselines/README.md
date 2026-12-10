# 性能基线

此目录保存同机器、同配置、同负载采集的性能基线 JSON。不得手工伪造性能结论；每份结果必须记录硬件、操作系统、.NET 运行时、发布参数、场景、负载和采集时间。

## 当前 master 基线

- `master.json`：S1～S4 默认 actors/ticks、固定种子 `20260712` 的 Release 结果。
- `deterministic-replay.sample.json`：快照 + 输入流 + 预期关键状态哈希。
- `baselines.json`：门禁阈值和专用 Runner 标签。
- `runtime-options-20260712.json` / `.md`：Server GC、Tiered Compilation、Dynamic PGO、ReadyToRun 的 11 次单变量实测记录。
- `runtime-mode-comparison-20260714.md`：同一 self-contained 负载下 JIT+PGO、ReadyToRun、Native AOT 的 11 次启动、吞吐、峰值内存与完整部署成本对比。
- `vectorization-evaluation-20260714.md`：批量距离、视野 mask、属性 flat clamp 的标量、Vector、AVX2 与 AoS 打包成本对比。
- `unsafe-intrinsics-policy-20260714.md`：生产 unsafe/Intrinsics 剖析准入、纯托管协议等价替换、硬件门禁与回退测试边界。
- `source-generator-evaluation-20260714.md`：协议 Span codec、缓存组件查询、静态命令与动态脚本绑定的生成代码上界和准入结论。
- `phase1-span-protocol-parsing-20260714.md`：默认包、网关头、DB 变长帧和活动入口的 Span/BinaryPrimitives 差分、异常边界与同机分配基准。
- `phase1-hot-cache-snapshots-20260714.md`：共享编码器、技能 Frozen 目录、模板/只读配置所有权和每 Tick 时间/热配置快照验证。
- `phase1-structured-logging-control-flow-20260714.md`：src/GameSvr/Gate/LoginSvr/DBSvr 结构化分级、采样、有界批量、停机排空，以及公式解析无异常状态返回验证。
- `phase1-stage-gate-20260714.md`：Phase 1 八组 CPU/分配同机复跑、行为兼容总门禁，以及并发池、发送队列和广播批处理组合租约泄漏压力验证。
- `phase2-network-flow-inventory-20260714.md`：客户端→GameGate→GameSvr 正常收发、会话控制、线协议、托管复制、线程/阶段切换和遗留缺口的源码锚定全链路图谱。
- `phase2-network-copy-audit-20260714.md`：16 个网络复制/物化站点的 removed/optimized/retained 所有权审计、10,000 组 envelope 字节差分、跨回调 remainder 与同机分配基准。
- `phase2-internal-gateway-framing-20260714.md`：客户端线协议不变、内部 4 B 小端线上帧、双端 legacy 回滚、owned/borrowed 缓冲契约、每切分点验收与 framing 增量成本。
- `phase2-saea-client-transport-20260714.md`：共享主动连接默认 SAEA、部分发送/顺序/重连/停止所有权、显式 APM 回滚、发送硬上限与 loopback MediumRun 分配对照。
- `phase2-output-coalescing-20260715.md`：GameSvr 固定输出槽、五协议拥塞合并、关键消息保护、完整字节账本、灰度回滚与 MediumRun 同机对照。
- `m1-runtime-hygiene-acceptance-20260714.md`：低风险集合/日志分配、四服务日志硬容量和 Socket/协议缓冲池的 M1 汇总验收。
- `m3-map-shard-poc-acceptance-20260714.md`：真实门地图固定 Worker、单写者、有界队列、Tick 汇合与串行回滚的 M3 PoC 验收。
- `m5-world-object-monster-authority-20260714.md`：地面物/效果跨 Tick ECS 权威、原子水合/降级，以及怪物移动与 AI Authority 三重门禁验收。
- `m6-combat-buff-visibility-acceptance-20260714.md`：战斗/死亡事件、Buff、视野 Authority 与玩家复杂领域保留边界的组合验收。
- `m7-in-process-robot-core-acceptance-20260714.md`：GameSvr 进程内假人的共享感知、Runtime、统一命令与有界世界输入链验收。
- `m8-robotsvr-protocol-load-acceptance-20260714.md`：RobotSvr Hosted、真实协议、共享 Runtime、Fleet 压测与 Headless 边界验收。
- `m9-persistence-global-service-acceptance-20260714.md`：世界快照到七域有界持久化流水线，以及首批八个脚本运行时服务根只读上下文验收。
- `m10-capacity-fault-recovery-rollback-drill-20260714.md`：当前提交容量复跑、数据库故障、过载/审计恢复与 ECS/Robot.Core 灰度回滚组合演练。
- `operational-recovery-drill-20260716.json` / `.md`：真实 GameSvr、DBSvr、MariaDB 多进程拓扑的 Socket 断开、数据库停机、GameSvr 重启、跨图事务和回滚最终演练；24 小时长稳按用户指示保持排除。
- `hotspots-20260712.json` / `hotspots-20260712.md` / `hotspots-20260712-load.json`：S1～S4 的 CPU/分配 Top 20、锁竞争实测结果和同轮环境/状态哈希。
- `ecs-chunk-layout-20260712.json`：真实 26,992 怪物下 64～1024 实体 SoA Chunk、64 B 载荷倍数、LOH 与池化重建分配对比，选择 512 实体/Chunk。
- `ecs-candidates-chunk512-20260712.json`：把自研候选容量由 256 调整为 512 后，与 Arch/DefaultEcs 的同输入状态哈希和操作结果复核。
- `ecs-object-vs-candidates-20260712.json`：保守旧式可变对象基线与自研 Chunk、Arch、DefaultEcs 的真实 26,992 怪物对照；状态哈希一致，但 ECS 尚未显著优于对象遍历，阶段门禁保持关闭。
- `phase4-production-chunked-soa-20260715.md`：把 512 槽池化 Chunk/SoA 选型落实到生产投射物 System，验证连续 span 扫描、跨 Chunk swap-back、generation、零分配和完整归还；不改变真实负载性能总门禁结论。
- `final-performance-gate-20260716.json` / `.md`：冻结 S1～S4 legacy Oracle，与当前路径在同进程交替执行 7 个成对样本，强制操作数/状态哈希等价，并以可失败门禁验证 3x 总吞吐、5x 怪物/战斗、CPU、分配、Gen2 和固定 Tick 尾延迟预算。
- `gc-soak-gate-20260716.json` / `.md`：S1～S4 各一次初始化后连续执行默认 Tick 的 200 倍，在无循环内人工 GC 的 31.39 亿次等价操作中比较 current/frozen legacy 的 Gen2、GC 总暂停、分配、保留堆和持续 Tick P99.9。
- `bounded-boundary-audit-20260716.md`：网络、世界输入/输出、AI/寻路和七域持久化的条数/字节硬容量、满载拒绝/断开策略、活动源码无 `CreateUnbounded` 门禁与共享双预算队列并发验证。
- `world-persistence-boundary-20260713.md`：角色/金币提交线程与 `FrontEngine` worker 的 journal 文件数、线程所有权和快照脱离对象图验证。
- `persistence-domain-queues-20260713.md`：账户、角色、物品、行会、世界状态五域硬容量、拒绝、停止、worker 消费和指标验证。
- `persistence-entity-key-ordering-20260713.md`：五域并发生产、租约、重试、journal 恢复与停服 drain 的同键顺序验证。
- character-save-coalescing-20260713.md：角色短窗安全合并、容量内原地替换、in-flight 顺序与 journal 一致性验证。
- `persistence-sql-batching-20260713.md`：角色聚合四张集合表的 16 行批量 INSERT、prepared 参数复用、事务与结构化耗时验证。
- `persistence-resilience-quarantine-20260713.md`：src/DBSvr/LoginSvr transient-only 指数退避、HalfOpen 单探针熔断、永久错误有界隔离与 SQLite locked 故障注入验证。
- `critical-journal-durability-20260713.md`：账号、非幂等金币、寄售快照 WriteThrough/Flush(true) 强 journal、角色 BufferedSnapshot 与崩溃丢失窗口验证。
- `best-effort-persistence-isolation-20260713.md`：角色/账户关键 worker 与审计、排行等非关键有界队列的物理线程隔离及慢写故障注入。
- `database-fault-world-tick-continuity-20260713.md`：慢/断开数据库故障下注入真实 World Tick 连续性，以及加载请求和 persistence→world 交接硬容量验证。
- `script-runtime-observability-20260713.md`：C#/TXT 脚本调用数、总耗时、96 桶 P99、当前线程分配、异常数、MaxKeys 溢出与生产入口接线验证。
- `script-cache-and-lookup-indexes-20260713.md`：C# 三层编译缓存、内容校验和、无变化 Reload、TXT 标签索引与变量解析计划的有界性和兼容验证。
- `main-tick-script-isolation-20260713.md`：世界 Tick 编译硬拒绝、TXT 预解析模板、启动预热与两阶段有界重载验证。
- `script-execution-budgets-20260713.md`：同步 C#/TXT 指令、单 Tick 脚本耗时、统一递归和事件接纳硬预算验证。
- `deferred-script-event-batching-20260713.md`：关键同步白名单、显式延迟事件、全局 FIFO 有界队列和单 Tick 分批验证。
- `script-variable-integer-ids-20260713.md`：TXT 静态固定变量解析期整数 ID、热路径直达、动态回退与零字符串缓存查询验证。
- `script-ecs-command-boundary-20260713.md`：动态脚本 ECS 语义门禁、纯标量有界命令、generation/FIFO/世界线程回放与降级清空验证。
- `legacy-script-differential-replay-20260713.md`：冻结旧源码指纹、独立 Oracle、当前真实解析/处理与双路径逐步差分回放验证。
- `lock-classification-20260713.md`：Roslyn 初始实扫 433 个生产锁站点、125 个分类组；当前清单滚动为 372 个站点、95 个组，并保留新增锁/次数漂移门禁。
- `single-writer-lock-elimination-20260713.md`：路径 worker 与机器人预算 AI 线程两组明确 owner 的 3 处消锁、误用拒绝和一致快照验证。
- `phase9-concurrency-gate-20260714.json` / `phase9-concurrency-stability-20260714.md`：旧 `_sync` 与当前单写者/seqlock 的五轮同机竞争对照，以及串行执行器、对象池、路径 worker、锁诊断和跨线程所有权固定压力门禁。
- `operational-metrics-exposure-20260714.md`：GameSvr 服务/分片吞吐、Tick、实体、消息、GC、线程、队列和 DB 的有界快照契约、两级受权 API、热路径零分配与 256 分片容量验证。
- `operational-alerts-20260714.md`：固定容量精确 P99/P99.9、持续积压、GC 长暂停、分片过载和 DB 队列告警状态、转移日志与热路径零分配验证。
- `admin-observability-dashboard-20260714.md`：AdminWeb 分片负载、假人宿主/AI 预算、网络/持久化积压页面、轻量宿主端点、自动刷新与受权 SSR 验证。

更新基线必须在带有 `lyomir2-performance` 标签的同一台 Windows 性能机执行：

```powershell
dotnet build .\LyoMir2.sln -c Release --nologo
dotnet run --project .\Performance\LoadTests\Performance.LoadTests.csproj -c Release --no-build -- --scenario all --output .\Performance\Baselines\master.json
```

基线变更必须与性能报告、原因和剖析证据一并评审，不能为了让回归通过而单独放宽阈值。

## 本地比较

```powershell
dotnet run --project .\Performance\LoadTests\Performance.LoadTests.csproj -c Release --no-build -- --scenario all --output .\artifacts\performance\current.json
dotnet run --project .\Performance\LoadTests\Performance.LoadTests.csproj -c Release --no-build -- --compare-baseline --baseline .\Performance\Baselines\master.json --current .\artifacts\performance\current.json --max-cpu-regression 50 --max-allocation-regression 15 --max-p99-regression 50 --max-throughput-regression 30
```

比较器强制检查机器名、CPU、逻辑核心、NUMA、Windows、.NET、Server GC、Release 配置和每个场景的 actors/ticks；状态哈希变化也会直接阻断。

Phase 2 内部链池化接收状态机的同机 MediumRun、每切分点/恶意长度/租还清零证据见 `phase2-pooled-receive-state-machine-20260714.md`。

Phase 2 内部逻辑包直接 Span parser、异步 pooled body lease 和 64 包 MediumRun 对照见 `phase2-direct-span-packet-parser-20260714.md`。

Phase 2 共享只读广播负载、16 段 scatter/gather 窗口、租约所有权和 256 观察者 MediumRun 对照见 `phase2-shared-broadcast-payload-20260714.md`。

Phase 2 移动/外观拥塞安全合并、关键消息同步回退、固定槽顺序与容量 1 MediumRun 对照见 `phase2-output-coalescing-20260715.md`。

Phase 2 GameGate 入站/下行/最终发送的每连接条数、字节、最大帧、积压年龄、代际隔离、异步部分发送循环及其安全成本见 `phase2-gateway-flow-control-20260715.md`。

## CI

`.github/workflows/performance-regression.yml` 只在固定自托管 Windows 性能 Runner 上运行，依次执行 Release 构建、100 次确定性回放、S1～S4 和基线比较。CPU、分配、P99 或吞吐超限时命令返回非零值，Pull Request 检查失败，并始终上传本次结果 JSON。
