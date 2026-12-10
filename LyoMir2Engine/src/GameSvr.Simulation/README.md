# GameSvr.Simulation

面向 GameSvr 的纯 C# 世界模拟边界。当前首先提供带 generation 的 `EntityId` 与单写者 `EntityRegistry`，保证槽位复用后旧句柄可检测并拒绝。

约束：

- `Generation == 0` 永不分配，因此 `default(EntityId)` 无效；
- 销毁时先递增 generation，再回收 index；
- `EntityRegistry` 遵循地图/分片单写者模型，不通过内部锁掩盖并发写；
- 后续 ECS、空间索引、命令缓冲和回放必须只通过稳定句柄跨阶段引用实体。

## 怪物 ECS 基础设施

- 业务层只依赖 `IMonsterEcsWorld`，`DefaultEcs` 被封装在 `DefaultEcsMonsterWorld` 内；
- Transform、Movement、Health、Combat、Target、AIState、Cooldown、SpawnLink、Status 均为无托管引用的紧凑 `struct`；
- 名称、文本和模板配置不进入热组件，实体只保存 `TemplateId`，并从启动期构建的 `FrozenDictionary` 共享解析不可变模板；
- 活跃怪物查询在世界构造时创建并缓存；仅 Disabled/Shadow 的旧冷却推进使用该 `EntitySet`，Authority 改由时间轮到期桶驱动；
- 创建/销毁只写入固定容量 `MonsterEntityCommandBuffer`，阶段末统一回放，满载时拒绝并计数；
- 高频事件使用固定容量 `DoubleBufferedEventBuffer<T>`，生产和消费阶段隔离，禁止无界增长；
- `ComputeStateHash` 按稳定槽位顺序生成确定性哈希，为后续对象模型/ECS 影子对照提供基础。

八类怪物热状态现已支持在生产 Tick 边界切换为 ECS 权威存储；旧 `AnimalObject` 保留行为与脚本 Facade，不再作为跨 Tick 的唯一状态源。AI 分频、怪物 Cooldown 时间轮、目标搜索、有界异步寻路、战斗解析流水线、AOE 空间组件批处理与 Buff 紧凑时间轮均已完成独立迁移；跨系统战斗事件拆分仍是后续任务。

## 怪物 ECS 影子与权威运行

- `LYOMIR_ECS_MONSTER_MODE` 支持 `Disabled`、`Shadow`、`Authority`；默认和未知值均关闭；
- `Shadow` 在旧怪物逻辑后只读投影真实 `AnimalObject`，不回写旧对象；
- `Authority` 在整 Tick 输入处理前，从 ECS 原子水合 Transform、Movement、Health、Combat、Target、AIState、Cooldown、SpawnLink 对应的旧对象 Facade；旧行为、脚本和协议顺序执行后，在 Tick 输出阶段结束时把变更提交回 ECS；
- 第一 Tick 从旧对象注册实体，第二 Tick 起跨 Tick 权威值来自 ECS；冷却在两次提交间按真实 Tick 差推进，怪物目标同时保存 generation 安全的实体句柄和跨对象类型的 `ExternalObjectId`；
- `ComputeStateHash` 覆盖八类热组件、模板、状态和目标；地图、模板、出生链接、目标解析、实体容量、结构命令或全状态哈希任一失败，Authority 永久降级为 Shadow，不进行部分水合；
- 最大实体数与结构命令容量由 `LYOMIR_ECS_MONSTER_MAX_ENTITIES`、`LYOMIR_ECS_MONSTER_STRUCTURAL_CAPACITY` 控制，均为硬边界；
- `UserEngine.EffectiveMonsterEcsMode`、`MonsterEcsHydratedMonsters`、`MonsterEcsAuthorityFallbacks`、`MonsterEcsAuthorityFallbackReason` 暴露权威状态与降级原因；原影子哈希指标继续用于两种模式；
- 旧 `AnimalObject.Run/SearchViewRange` 仍是行为执行 Facade；本迁移只完成热状态权威拆分，不代表 AI System、战斗流水线或所有怪物子类私有计时器已 ECS 化；
- 关闭开关或设置为 `Shadow` 并重启即可完整回滚。设计、门禁和限制见 `docs/Architecture/ADR/ADR-0013-monster-hot-state-authority.md`。

## 统一空间索引

- `UniformGridSpatialIndex` 按地图和 8 格单元维护实体，槽位由 `EntityId.Index + Generation` 校验；
- 怪物创建、位置同步和销毁与 ECS 世界同一边界更新索引，索引失败会拒绝对应变更，避免状态悄然分叉；
- 邻域查询由调用方提供 `Span<SpatialEntry>`，支持栈上或有界池化结果，并报告截断，全程不创建临时 `List`；
- 查询可按地图、实体层、圆形距离、排除实体和阵营掩码过滤；
- `LayeredSpatialCellIndex` 以每格 2 B 的地形/标志数组独立存储地形阻挡、门/关门、动态占位和地面物存在性；地图加载、`MapCellinfo.Attribute`、对象增删/清空及共享门状态变化均同步更新；
- `ArroundDoorOpened` 已改用无分配矩形层查询；玩家/怪物邻域全扫描仍未全部替换；地面物/效果跨 Tick 高频状态已由 ECS 权威化，地图格继续提供结构与脚本兼容 Facade。
- 真实 26,992 怪物三候选对比与取舍见 `docs/Architecture/ADR/ADR-0009-spatial-index.md`。

## 观察者网格差量与生产权威迁移

- `ObserverGrid` 以独立实体网格和观察者网格维护方形传奇视野，实体/观察者创建、移动、换图、层或阵营变化、销毁及非空间可见语义变化只触发有界差量更新；
- 每个观察者保留 generation 安全的可见集合；`Entered`、`Left`、`Changed` 在固定容量缓冲中按实体合并，删除句柄会延迟到所有观察者不再引用后回收；
- `LYOMIR_VISIBILITY_GRID_MODE` 支持 `Disabled`、`Shadow`、`Authority`：关闭时完全走旧路径，影子模式只对照，权威模式由网格差量维护 actor/item/event 可见集合并驱动协议，单次失败则当前 Tick 回退旧扫描；
- 权威路径覆盖 `RM_DISAPPEAR`、`RM_TURN`、`RM_DEATH`、`RM_SKELETON`、`RM_ITEMSHOW`、`RM_ITEMHIDE`、`RM_SHOWEVENT`、`RM_HIDEEVENT`；死亡、隐身、幽灵、固定隐藏、观察模式、主人/宠物 3 格等语义字段通过 setter touch 网格；
- 差量溢出后使用宿主预分配快照有界重同步；快照截断、观察者缺失或容量拒绝时显式回退，容量降级后不再尝试权威路径，避免静默漏实体；
- `LYOMIR_VISIBILITY_MAP_MAINTENANCE_CELLS_PER_TICK` 控制独立地图过期清理预算，默认每 Tick 2,048 格；陈旧 `OS_MOVINGOBJECT` 仅清理旧坐标 wrapper，不误删 actor 当前 generation 句柄；
- `lyomir2.visibility.*` 指标同时暴露 entered/left/changed/resync/mismatch/rejection 与 authority applies/fallbacks/resyncs；
- 纯内核 500 步随机对照、生产权威 400 步固定种子协议/状态回放、1,000 次稳态当前线程 0 B 分配、38 个 Simulation 测试和 1,676 个脚本兼容测试均通过。

## 地面物与魔法效果影子/权威运行

- `LYOMIR_ECS_WORLD_OBJECT_MODE` 支持 `Disabled`、`Shadow`、`Authority`；默认及未知值均关闭；
- `Shadow` 只投影和比较哈希，旧地图格仍是唯一权威源；`Authority` 在 Inputs 前原子水合全部已跟踪对象 Facade，在 Outputs 后提交本 Tick 变更，跨 Tick 高频状态只以 ECS 为权威；
- `Envirnoment.AddToMap`、`AddToMapItemEvent`、`AddToMapMineEvent` 与 `DeleteFromMap` 只向有界多生产者队列发布增删通知，不在地图写路径直接修改 ECS；
- 世界 Tick 单写者消费通知，将 `MapItem`、`Event` 投影为紧凑组件，并通过固定容量 `HighVolumeEntityCommandBuffer` 批量应用；
- 地面物和效果使用同一 `UniformGridSpatialIndex`，但分别位于 `GroundItem`、`MagicEffect` 层，可按层独立查询；
- 地面物权威字段覆盖外观、动画、堆叠/死亡掉落/自动拾取标志、数量、实际脚本拾取模式与时限、所有者稳定 ID；效果覆盖类型、参数、伤害、开启/关闭/运行时钟、所有者稳定 ID 和可见/激活/关闭标志；
- 名称、`TUserItem`、脚本来源文本以及地图格 `CellObject` 继续留在 Tick 内兼容 Facade，不形成第二份跨 Tick 高频状态；所有者非零 ID 无法解析、generation/位置/不可变时钟不一致、容量拒绝或哈希分歧都会在任何回写前或提交后永久降级 Shadow；
- `LYOMIR_ECS_WORLD_OBJECT_MAX_ENTITIES`、`LYOMIR_ECS_WORLD_OBJECT_STRUCTURAL_CAPACITY`、`LYOMIR_ECS_WORLD_OBJECT_MUTATION_CAPACITY`、`LYOMIR_ECS_WORLD_OBJECT_MAX_MUTATIONS_PER_TICK` 控制容量；任何队列、实体或命令拒绝都会计数并令该 Tick 对照失败；
- `EffectiveWorldObjectEcsMode`、累计水合数、降级数/原因及 hydrated/fallback 指标暴露实际状态；设置 `Shadow` 可保留对照，设置 `Disabled` 可完整关闭；详见 `docs/Architecture/ADR/ADR-0010-world-object-ecs-shadow.md` 与 `docs/Architecture/ADR/ADR-0090-m5-world-object-monster-authority.md`。

## 同 Tick 广播批处理与序列化负载复用

- `TPlayObject.SendSocket(ClientPacket, string)` 在观察器、抑制传输及离线语义检查后，优先把 socket 元数据与共享客户端负载提交给 `UserEngine`；空 `ClientPacket`、关闭开关或无 `UserEngine` 时保留原逐玩家序列化路径；
- `TickBroadcastPayloadCache` 以 `Recog/Ident/Param/Tag/Series/message` 为键，同一 Tick 只生成一次 `ClientPacket + GB2312 payload`；旧 Tick 并发迟到只单独序列化，不会清空较新 Tick 缓存；
- `WorldCommandBuffer` 对共享负载只持有引用，但容量仍按每个接收者完整 wire frame 保守预留，缓存或队列容量不足均不丢消息；
- `WorldOutputBatcher` 按 `ProducedAtTick + GateIndex + MessageType` 合并每个网关上连续且可保序的输出；消息类型、Tick、原始缓冲或批大小边界变化时立即 flush，不跨类型重排；
- 批缓冲由 `ArrayPool<byte>` 长期复用，`GateManager/GateService` 通过 `ReadOnlySpan<byte>` 立即复制到有界 `SendQueue` 后才归还；与 socket 层 `LYOMIR2_GATE_SEND_BATCHING` 的多次发送合并互补，不重复承担同一职责；
- `LYOMIR2_BROADCAST_BATCHING=0/false/off` 可恢复旧路径；`LYOMIR2_BROADCAST_PAYLOAD_CACHE`、`LYOMIR2_BROADCAST_MAX_BATCH_BYTES`、`LYOMIR2_BROADCAST_MAX_BATCH_MESSAGES` 控制有界容量；
- `lyomir2.broadcast.*` 指标发布序列化、复用、节省字节、缓存拒绝、批数、批消息数与批字节；批 flush 指标不附消息类型标签，避免在广播热路径装箱；
- 9 个定向测试覆盖 wire 格式、共享引用、Tick 隔离、旧 Tick 迟到、容量拒绝、类型/Tick 分批、顺序与批上限；全量脚本兼容测试为 1,681 个，38 个 Simulation 测试及两次全量 Release 构建均通过。详见 `docs/Architecture/ADR/ADR-0012-broadcast-output-batching.md`。
## 怪物 AI 有界分频调度

- `MonsterAiFrequencyScheduler` 以固定容量槽、generation 安全句柄和预分配最小堆调度每 Tick、100 ms、500 ms、1 s、事件驱动五个频段；同到期时间稳定排序，重复/执行中唤醒合并，单 Tick 派发量有硬上限；
- `LYOMIR_MONSTER_AI_SCHEDULER_MODE=Disabled|Shadow|Authority`，默认关闭。Shadow 保留旧扫描并承担额外验证成本；Authority 首 Tick bootstrap，稳态只消费到期堆，不再扫描全部 `CertList`；
- 生产分类为：消息/逃跑及可见目标每 Tick，不可见目标 100 ms，可见空闲 500 ms，死亡/幽灵 1 s，不可见空闲为事件优先加 1 s 安全维护；消息、目标和玩家/宝宝进入视野会唤醒；
- 原 `m_nRunTime`、`m_nProcessRunCount`、搜索、复活、`Run()`、幽灵回收和时间预算语义继续保留；容量或绑定失败永久回退 Legacy；
- 该调度器只完成 AI 执行机会分频；怪物 ECS Cooldown 时间轮由 ADR-0015 独立定义，玩家技能、Buff 与私有计时器仍未迁移。详见 `docs/Architecture/ADR/ADR-0014-monster-ai-frequency-scheduler.md`。


## 怪物冷却有界时间轮

- `BoundedTimerWheel` 使用固定桶头、固定 Entry 数组、intrusive 双向链表和 generation 句柄；创建、重排、取消、到期均不创建每计时器对象，容量不足直接拒绝；
- `CooldownComponent.ReadyFlags` 显式区分“剩余 0 ms 但旧逻辑严格 `>` 尚未就绪”和“已经就绪”，Attack/Skill 两个槽位按 `remaining + 1 ms` 调度，非分辨率整数倍到期也在实际毫秒边界处理；
- `LYOMIR_ECS_MONSTER_COOLDOWN_SCHEDULER_MODE=Disabled|Shadow|Authority`，默认关闭。Disabled 保留旧实体扫描；Shadow 同时运行旧扫描和时间轮并对比 remaining/ready；Authority 只推进经过的桶并处理到期 Entry，不再每 Tick 遍历全部怪物递减冷却；
- 桶数和分辨率由 `LYOMIR_ECS_MONSTER_COOLDOWN_BUCKETS`、`LYOMIR_ECS_MONSTER_COOLDOWN_RESOLUTION_MS` 控制；句柄/容量异常永久降级 Disabled，实体创建回滚、销毁和槽复用都会取消旧计时器；
- `UserEngine.EffectiveMonsterCooldownSchedulerMode`、`MonsterCooldownSchedulerMetrics`、`MonsterCooldownSchedulerFallbackReason` 暴露实际模式、调度/重排/取消/到期、桶访问、Entry 检查、Legacy 扫描、影子分歧和回退；
- 本迁移范围是怪物 ECS `CooldownComponent`。玩家技能、Buff 与怪物子类私有计时器仍属于各自后续 TODO，不因复用该基础设施而视为完成。详见 `docs/Architecture/ADR/ADR-0015-monster-cooldown-timer-wheel.md`。


## 怪物目标空间批量搜索

- `LYOMIR_MONSTER_TARGET_SEARCH_MODE=Disabled|Shadow|Authority`，默认关闭。Authority 从统一 `ObserverGrid` 获取候选，不扫描 `m_VisibleActors`；Shadow 保留 Legacy 权威，只验证其结果是否位于空间静态候选包络，避免重复执行可能调用 `BreakCrazyMode` 的 `IsProperTarget`。
- 空间索引批量应用地图、Player/Monster Layer、排除自身、阵营掩码和距离平方过滤；普通无主怪物预排除 `PassiveNpc`。外接圆保证旧正方形视野角点不丢失，随后再用正方形边界、死亡、可见性、隐藏/CoolEye 与 `IsProperTarget` 精筛，并保留旧 Manhattan 目标优先级。
- `LYOMIR_MONSTER_TARGET_SEARCH_MAX_CANDIDATES` 默认 512，限制 16..8192。候选和解析缓冲区固定容量；截断、跟踪降级、句柄缺失或索引位置陈旧均在语义检查前回退 Legacy，Authority 稳态查询不分配。
- `lyomir2.monster.target.*` 与 `UserEngine.MonsterTargetMetrics` 暴露查询、候选、阵营预过滤、语义检查、Authority 选择/空结果/回退、截断及 Shadow 分歧。生产兼容测试覆盖空间包络、旧语义保持、回退副作用边界和 1000 次稳态当前线程 0 B。
- 本项仅迁移 `TAnimalObject.SearchTarget` 与 `sub_4C959C`；AOE 与战斗流水线现已由 ADR-0019、ADR-0018 独立完成。详见 `docs/Architecture/ADR/ADR-0016-monster-target-spatial-search.md`。


## 怪物有界异步寻路

- `LYOMIR_MONSTER_PATHFINDING_MODE=Disabled|Shadow|Authority`，默认关闭。全进程共享一个 `BoundedPathfindingService` worker，不为每只怪物创建 Task；Shadow 只提交和验证结果，Authority 才等待并应用首步方向。
- 请求/结果环形队列、批次、直接映射缓存、单次扩展节点和地图快照数量都有启动期硬上限；队列满、快照失败、搜索超限、无路径或超时均计数并回退原 `GotoTargetXY` 贪心移动。
- `LayeredSpatialCellIndex.NavigationVersion` 只跟踪静态地形和 ClosedDoor 实际变化；后台线程读取不可变静态导航快照，动态占位继续由世界线程最终调用旧 `WalkTo` 验证。
- 缓存键包含 mapId、地图版本、起点和终点。异步提交同时验证 EntityId generation、requestId、地图对象/mapId、地图版本、起点和终点，拒绝槽复用、迟到及旧地图结果。
- `MonsterAiMove` 脚本仍在寻路前执行；脚本修改后的目标才提交。`lyomir2.monster.path.*` 与 `UserEngine.MonsterPathfindingMetrics` 暴露容量、批处理、缓存、搜索、提交拒绝、Authority 和回退指标。
- 本项只迁移怪物通用 `TAnimalObject.GotoTargetXY`；玩家自动寻路、跨图路径、技能位移和动态群体避障仍未完成，战斗流水线已由 ADR-0018 独立完成。详见 `docs/Architecture/ADR/ADR-0017-bounded-async-monster-pathfinding.md`。


## 有界战斗解析数据流水线

- `LYOMIR_COMBAT_PIPELINE_MODE=Disabled|Shadow|Authority`，默认关闭。Authority 将物理/魔法命中计算、受击反应、扣血和死亡写入 `Hit -> Damage -> Death` 固定阶段；Shadow 保留 Legacy 权威且不重放随机、脚本、反伤或消息副作用。
- Hit、Damage、Death 使用独立固定容量环形队列，单次 drain 有硬预算；生产命令只保存 generation 安全 `EntityId`、sequence 和整数载荷，容量、跟踪、sequence 或预算异常安全回退 Legacy。
- Authority 消费者直接调用非虚 `Apply*PipelineCore`。公共入口提交后同步 drain，保持伤害结果、HP、死亡状态及后续协议读取立即可见；世界 Tick 还在 Humans、Monsters、Merchants、Npcs 阶段后安全 flush。
- 嵌套反伤通过独立 sequence 在同一单写者流水线内解析，槽复用后的旧 generation 命令被拒绝。`lyomir2.combat.*` 与 `UserEngine.CombatPipelineMetrics` 暴露提交、处理、拒绝、回退、Shadow 和预算指标。
- Death 后续的脚本、任务、掉落与网络副作用现已由 ADR-0021 的有界领域事件消费者链承接；Hit/Damage/Death 数据解析本身仍见 `docs/Architecture/ADR/ADR-0018-bounded-combat-resolution-pipeline.md`。


## AOE 空间索引与连续组件批处理

- `LYOMIR_AOE_SPATIAL_MODE` 支持 `Disabled`、`Shadow`、`Authority`；默认和未知值均关闭，`LYOMIR_AOE_MAX_CANDIDATES` 默认 2,048、范围 64..8,192；
- `ObserverGrid.QueryEntities` 先按 Player/Monster 层批量取得方形外包圆候选，再以方形范围精筛；查询截断、generation、地图、位置、未跟踪对象或 lane 容量异常均整批回退 Legacy；
- 空间候选通过预分配 stamp 标记后，`GetMapBaseObjects` 路径按旧 `x -> y -> MapCell.ObjList` 顺序写入批次，`MagPushArround` 按旧 `m_VisibleActors` 顺序写入，保留随机、符物、脚本、消息和伤害顺序；
- `BoundedAoeComponentBatch` 以固定容量 SoA 连续保存 EntityId、对象 ID、位置、HP、MaxHP、物防、魔防、race、life attribute、flags 和 computed power；
- `MagBigExplosion` 批量填充统一 power，`MagElecBlizzard` 按连续生命属性数组生成亡灵全伤/非亡灵十分之一 power；最终合法目标判断和副作用继续按旧顺序同步执行；
- `MagicManager` 使用四 lane 固定批次池，Authority 稳态不创建目标 `List`，嵌套耗尽回退 Legacy；跨 Tick 的 `MagicEvent.BaseObjectList` 仍保留领域集合；
- `lyomir2.aoe.*` 暴露查询、候选、目标、组件批次、Authority、回退、拒绝及 Shadow 差异；设计与回滚见 `docs/Architecture/ADR/ADR-0019-aoe-spatial-component-batches.md`。

## 统一 Actor 空间查询

- `ISpatialIndex`/`UniformGridSpatialIndex` 是唯一实体空间契约；视野、怪物目标搜索、AOE 与 Actor 范围入口复用 `VisibilityGridShadowHost` 中同一个 `ObserverGrid`，不维护旁路 Actor 网格；
- 玩家、刷新怪、商人和任务 NPC 查询先取方形范围的外包圆候选，再按旧入口的 `<` 或 `<=` X/Y 边界精筛；成员身份与旧列表顺序由专用成员表/顺序表同步；
- `LYOMIR_VISIBILITY_GRID_MODE=Shadow` 对照数量、引用和顺序，`Authority` 权威返回；容量、截断、generation、地图、位置、成员或顺序异常整批回退 Legacy，`Disabled` 完整关闭；
- 全图广播、全图计数、名称检索、排名快照与管理命令没有半径语义，继续使用全图集合；设计和验收边界见 `docs/Architecture/ADR/ADR-0134-phase5-unified-spatial-index.md`。

## Buff 紧凑存储与时间轮

- `CompactBuffTimerWheel` 使用固定容量 Entry、固定桶和 owner 侵入式链表；未激活 Buff 不占 Entry，不活跃 Actor 不再扫描 12 个状态槽与 6 个能力槽；
- kind 0..11 对应状态倒计时、12..17 对应临时能力到期、18 对应绿毒周期任务；永久状态 `>= 60000` 不进入倒计时轮；
- 世界 Tick 开始只推进时间轮并生成 owner due bitmask，Actor `Run()` 再严格按状态槽、能力槽、绿毒顺序执行旧领域副作用；
- 公共数组继续作为脚本和存档 Facade，仓库内写入统一通过 `SetStatusTime` / `SetTemporaryAbilityStatus`，数组替换或对象释放通过 `ResetBuffSchedulerTracking` 取消旧 generation；
- `LYOMIR_BUFF_SCHEDULER_MODE` 支持 `Disabled`、`Shadow`、`Authority`；容量、owner、时钟或输出缓冲异常时整体回退 Legacy；
- 容量、owner 数、桶数、分辨率和每 Tick 到期上限分别由 `LYOMIR_BUFF_SCHEDULER_CAPACITY`、`LYOMIR_BUFF_SCHEDULER_MAX_OWNERS`、`LYOMIR_BUFF_SCHEDULER_BUCKETS`、`LYOMIR_BUFF_SCHEDULER_RESOLUTION_MS`、`LYOMIR_BUFF_SCHEDULER_MAX_DUE_PER_TICK` 控制；
- `lyomir2.buff.*` 暴露推进、桶访问、Entry 检查、到期、调度、取消、水合、Authority/Legacy、Shadow 差异、回退、活跃 Entry 和跟踪 Actor；
- 完整设计、兼容边界和回滚方案见 `docs/Architecture/ADR/ADR-0020-compact-buff-timer-wheel.md`。

## 有界战斗领域事件消费者链

- `LYOMIR_COMBAT_EVENTS_MODE=Disabled|Shadow|Authority`，默认关闭；可与 `LYOMIR_COMBAT_PIPELINE_MODE` 独立灰度；
- Death 在写入任何死亡状态前先预留固定容量事件；Pending 与 Active 共同受硬上限约束，容量失败时当前事件完整回退 Legacy，避免双脚本或双掉落；
- 事件只携带 generation 安全 `EntityId`、sequence 和整数载荷，按 DeathState、OwnedSlaveScript、DeathFinalize、DeathScript、KillProgressionQuestAndNotice、PlayerConsequences、Drop、WorldAndNetwork 八阶段固定消费；
- Authority 同步 drain，保持 `Die()` 返回时任务、掉落和 `RM_DEATH` 已完成；Shadow 只比较结果，绝不重放随机、脚本、任务、掉落或网络；
- `LYOMIR_COMBAT_EVENTS_CAPACITY` 与 `LYOMIR_COMBAT_EVENTS_MAX_DRAIN` 提供硬容量/预算；`lyomir2.combat.events.*` 和 `UserEngine.CombatDomainEventMetrics` 提供完整观测；
- 设计、异常边界和回滚方案见 `docs/Architecture/ADR/ADR-0021-bounded-combat-domain-events.md`。
## 分片/系统可回放随机流

- `LYOMIR_RANDOM_STREAM_MODE=Disabled|Shadow|Authority`，默认关闭；Disabled 保持旧 `System.Random` 权威，Shadow 使用独立影子状态且不改变旧序列，Authority 使用新流；
- xoshiro256** 流由根种子、稳定分片哈希和 `Utility/World/Ai/Combat/Loot/Script/Network/Persistence` 系统类型派生，同 seed/key/调用序列可跨运行重放，不依赖 `string.GetHashCode()` 或 .NET `System.Random` 实现；
- `MapShardWorkerPool` 自动按 `ShardId` 进入单写者 World 流；世界阶段、攻击/施法、战斗流水线、死亡脚本/掉落/网络阶段显式切换系统且保留当前地图分片；
- 固定容量开放寻址 Registry 不使用无界字典；每条流首次绑定 Worker，跨线程、容量或恢复 key 异常显式回退 Legacy，Authority 正常抽取无共享全局锁；
- `LYOMIR_RANDOM_ROOT_SEED` 配置十进制或十六进制根种子，`LYOMIR_RANDOM_MAX_STREAMS` 默认 4,096、范围 16..65,536；流状态支持 capture/restore；
- `lyomir2.random.*` 暴露抽取、活跃/拒绝流、Legacy 回退、Shadow、跨线程拒绝和恢复指标；1,000 次 Authority 稳态当前线程 0 B；
- 详细算法、兼容边界和回滚见 `docs/Architecture/ADR/ADR-0022-sharded-replayable-random-streams.md`。
## 玩家热状态 ECS 投影

- `LYOMIR_PLAYER_ECS_PROJECTION_MODE=Disabled|Shadow|Projection`，默认关闭；Disabled 不创建玩家 ECS World；
- 世界 Humans 阶段完成后，`PlayerEcsProjectionHost` 将在线 `TPlayObject` 的位置、视野摘要、移动节拍、HP/MP 与战斗热属性同步到固定容量 `DefaultEcsPlayerProjectionWorld`；
- 投影组件均为无托管引用值类型，实体使用 generation 安全句柄；离线玩家在下一 Tick 移除，容量由 `LYOMIR_PLAYER_ECS_MAX_PLAYERS`（默认 4,096，范围 16..65,536）限定；
- `TPlayObject` 始终是唯一权威源，Projection 不回写对象；背包、仓库、无限仓库、交易、装备、邮件/包裹、任务、技能列表和脚本上下文继续由玩家领域对象及现有领域服务管理；
- `PlayerProjectionSchema` 使用严格字段白名单并验证全部组件无托管引用；新增字段若未经边界评审，ECS World 创建时立即 fail-fast；
- `PlayerComponentizationPolicy` 进一步限制类型准入：当前只批准七个既有投影组件；技能冷却、Buff、更细视野等候选全部延后，复杂事务/IO/托管对象图状态自动保留领域模型，当前新增迁移批准数为 0；
- 对外只提供 `PlayerProjectionSnapshot` 值快照，不暴露 DefaultEcs Entity、EntitySet、Chunk、组件 `ref` 或底层数组；
- 玩家脚本通过 `ScriptContext.PlayerState` / `ForPlayer` 获取 `PlayerScriptStateFacade`；热状态每次从权威 `TPlayObject` 读取为 `PlayerScriptHotState` 值快照，HP/MP 与位置写入复用现有 `ScriptApi`，不会直接改 ECS 投影；下一投影 Tick 才同步新值；
- 旧 Hook 参数保留 ABI 兼容，但生产脚本目录已通过契约测试禁止直接读取玩家 `m_WAbil`、`m_Abil`、坐标、移动目标及攻击节拍字段；Facade 的公开 API 不暴露领域对象或任何 ECS 存储内部引用；
- `lyomir2.world.players.ecs_projection.*` 暴露 Tick、观察、更新、移除、拒绝、差异和存活数；1,000 Tick 稳态当前线程 0 B；
- 设计、边界和回滚见 `docs/Architecture/ADR/ADR-0023-player-hot-state-ecs-projection.md`。
## 当前验证基线

- `Robot.Core.Tests`：100/100；
- `GameSvr.Simulation.Tests`：118/118；
- `GameSvr.ScriptCompatibilityTests`：1,814/1,814；
- 文档更新后 `LyoMir2.sln` Release 全量构建：0 warning、0 error。
## 假人生命周期统一输入管线

- `PlayerInputKind.RobotLifecycleTick` 与真人 `ClientPacket`、共享 Core `RobotCommand` 共用同一个 bounded `WorldCommandBuffer`，共享顺序、容量、拒绝指标和每 Tick Drain 预算；
- 默认 `RobotPlayerAI` 线程只生成假人引用快照并调用 `TryEnqueueRobotLifecycleTick`，世界副作用统一在 `WorldStage.Inputs` 的单写执行器中发生；
- `RunNotice`、`UserLogon`、`SearchViewRange`、`GameTimeChanged`、`Run`、Ghost 回收以及相关 Tick/Ready 状态写入均由世界线程执行；Ghost/离线假人的生命周期 Tick 不经过真人 Session 门禁；
- 同一假人最多存在一个 queued/in-flight 生命周期 Tick；容量拒绝、停止拒绝和执行完成都会释放 pending 标记；
- M11 后该输入管线是进程内假人的永久边界，即使全局真人输入兼容开关关闭，机器人生命周期和命令仍必须排队并由 Inputs Drain；不存在 AI 线程直写世界的运行时回退；
- 该阶段当时尚未迁移的活动列表锁与决策扫描现已分别由 ADR-0041、ADR-0042 完成；旧灰度设计已由 ADR-0096 取代。
## 活动假人分片注册表

- `AIPlayObjectRegistry` 取代 `UserEngine.m_AiPlayObjectList` 与全局 `_aiPlayObjectListLock`；对象按引用稳定归属固定写分片，成员新增/移除只能通过注册表边界。
- 每个分片 copy-on-write 发布不可变成员数组；全局只读快照按 mutation version 合并并按加入序号恢复旧列表顺序，无成员变化时复用缓存快照。
- 调度、活动名称/对象查询、配置重载、在线检查、踢出、Ghost 扫描与回收统计均读取发布快照，不再直接锁住或索引可变活动列表。
- `LYOMIR2_AI_PLAY_OBJECT_SHARDING=0|false|off` 可回滚为单分片；`LYOMIR2_AI_PLAY_OBJECT_SHARDS` 可配置 1..64 个分片，默认按处理器数限制在 2..16。
- 注册表只统一成员关系所有权；世界状态写入仍由世界 Inputs 阶段负责，决策预算分桶与生命周期服务统一不在本项范围。详见 `docs/Architecture/ADR/ADR-0041-ai-play-object-sharded-registry.md`。
## 假人决策预算分桶

- `RobotDecisionBudgetScheduler` 以世界 `_currentWorldTick` 为硬边界重置预算，默认每 Tick 最多成功生产 256 个假人生命周期输入；`LYOMIR2_ROBOT_MAX_DECISIONS_PER_TICK` 可在 1..10,000 范围调整。
- Ghost/未 Ready、Fast、Normal、Slow 四桶默认按 4/3/2/1 权重保留份额；空桶的未使用份额进入本 Tick 共享池，各桶独立循环游标避免长期偏向快照头部。
- 差异化频率直接复用每个机器人的 `m_nRunTime` 与 `m_dwRunTick`，默认 Fast/Normal 阈值为 100/300 ms，不改变旧生命周期严格到期条件。
- 同一机器人同一世界 Tick 最多成功调度一次；pending、容量或停止拒绝不消耗预算，可在同 Tick 重试。
- `RobotDecisionBudgetSnapshot` 提供本 Tick 上限、剩余、各桶成功数和累计成功/预算延迟/频率延迟/拒绝计数，供后续后台展示。
- 预算调度器是永久生产路径，不提供无预算全量扫描回退；容量、频率阈值和桶权重仍可通过各自的有界参数调整。旧灰度设计见 ADR-0042，退役决定见 ADR-0096。
## 统一假人生命周期服务

- 每个 `UserEngine` 唯一拥有 `RobotLifecycleService`；GameApp 启动恢复/自动登录、停服保存、管理后台操作、GM 命令与 NPC 命令均通过该生产边界。
- 服务统一协调 AutoLogin、运行态恢复/保存、完整角色快照、dirty/自动保存节流和 TXT 配置热重载；`UserEngine` 仅保留兼容委托，不再保存旧 dirty Tick 或 Watcher 字段。
- `RobotLifecycleSnapshot` 暴露统一服务开关、dirty、最近保存 Tick、排队/恢复/保存/角色加载计数及热重载状态，现由后台统一宿主面板作为单一数据源使用。
- `LYOMIR2_ROBOT_LIFECYCLE_SERVICE=0|false|off` 可关闭统一操作锁并回退协调策略；生产入口始终经过 façade，不再恢复已经删除的旧服务入口。
- AutoLogin 排队编排已成为生命周期服务私有实现；运行态/角色态仅保留 internal Store，TXT Watcher 仅保留由生命周期服务唯一拥有的 internal Monitor。
- 六个 options/result/status 数据契约集中到 `RobotLifecycleModels.cs`；四个旧兼容服务类型与源文件已删除，并由反射、源码所有权和单一定义测试阻止回流。
- 停服时若 `UserEngine` 未初始化，生命周期服务返回结构化持久化错误而不是触发空引用异常。详见 `docs/Architecture/ADR/ADR-0043-robot-lifecycle-service.md` 与 `docs/Architecture/ADR/ADR-0045-robot-lifecycle-duplicate-retirement.md`。
## 管理后台统一机器人宿主可观测性

- `/runtime/robots` 的 `HostOverview` 同时返回进程内 GameSvr 与协议 RobotSvr 两条 lane，明确区分选中模式、实际状态和遥测可用性；
- 进程内 lane 直接读取真实世界输入开关、每 Tick 决策预算及四桶使用量、累计延迟/拒绝、生命周期 dirty/保存/热重载状态和共享 Core 分歧/不支持指标；
- RobotSvr `--live` 通过原子状态文件发布真实 CLI 连接/速率/队列预算、2 秒心跳、Fleet 汇总、节流和会话故障；GameSvr 不使用默认值猜测协议状态；
- 默认状态文件为 `%TEMP%\LyoMir2\robotsvr-status.json`，可用 `LYOMIR_ROBOT_PROTOCOL_STATUS_FILE` 配置共享路径；`LYOMIR_ROBOT_PROTOCOL_STATUS_STALE_SECONDS` 控制 3..300 秒心跳过期阈值；
- AdminWeb 假人主页新增双宿主面板，统一显示模式、状态、预算、队列/节流、生命周期/心跳和结构化故障；
- 缺失、损坏、版本不兼容或过期遥测均显式报错但不阻塞世界模拟；详见 `docs/Architecture/ADR/ADR-0044-robot-admin-unified-host-observability.md`。
