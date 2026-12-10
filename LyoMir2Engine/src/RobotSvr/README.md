# RobotSvr

RobotSvr 是无界面协议兼容验证、端到端测试、外部压测与独立机器人宿主。项目恢复 SDK 默认编译项，所有剩余 C# 都必须进入构建；当前生产来源只有 `Program.cs` 与 `Host/**`。旧 WinForms/DirectDraw 客户端翻译树已从工作区退役，不再保留第二套地图、Actor、怪物、战斗或场景实现；需要追溯时使用 Git 历史和带 SHA-256 的迁移清单。所有在线模式都为每个身份创建独立 `RobotRuntime`，并通过同一个 `Robot.Core` 与 `Robot.ProtocolAdapter` 决策和编码，不存在 RobotSvr 专用行为规则。

## 旧客户端树退役

完成对 `ClMain.cs`、`MShare.cs`、`Objects/`、`Scenes/`、`Maps/` 共 72 个 C# 文件、1,578,327 字节的逐文件清点后，已删除全部旧源文件。详细路径、原始字节数、SHA-256、分类、处置和替代模块记录在 `docs/Architecture/Inventories/RobotSvrLegacyTreeInventory.json`；`RobotSvrLegacyTreeRetirementTests` 校验清单完整性、目录持续不存在以及活动宿主不重新引用 Drawing、Registry、WinForms 或旧命名空间。

可保留的 Headless 行为边界已经明确落位：高层策略、目标选择、冷却与运行态在 `Robot.Core`；协议登录状态机和本地轻量感知在 `src/RobotSvr/Host`；高层命令到线协议的编码在 `Robot.ProtocolAdapter`；地图、怪物、掉落和战斗权威继续只属于 GameSvr。场景、绘图、资源、注册表和全局客户端状态属于表现层而删除，客户端地图/Actor/怪物特例属于重复权威规则而删除。初始五处语法修复的历史基线见 ADR-0031，最终盘点与退役决策见 `docs/Architecture/ADR/ADR-0034-robotsvr-legacy-tree-retirement.md`。

## Headless 依赖边界

在旧世界树之外最后残留的 `ClFunc.cs` 是 58,161 字节的未编译客户端背包/UI 辅助翻译文件，仍直接依赖已退役的 `MShare`、`FrmDlg` 和 `ClMain`。该文件已删除；`RobotSvr.csproj` 同时移除 `EnableDefaultCompileItems=false` 与手工 `Compile Include` 白名单，恢复 SDK 默认编译所有 C#，以后不能再把桌面旧代码藏在项目目录中而绕过编译。

RobotSvr 目标框架保持跨平台 `net8.0`，不启用 Windows Forms、WPF 或 Windows targeting；唯一包依赖为 `Microsoft.Extensions.Hosting`，项目依赖仅为 `Robot.Core` 和 `Robot.ProtocolAdapter`。仓库契约测试会拒绝 Drawing、WinForms、Registry、ResourceManager、旧 UI 全局符号、Windows Desktop 程序集以及图像/声音/客户端资源扩展名。详见 `docs/Architecture/ADR/ADR-0036-robotsvr-headless-dependency-retirement.md`。

`RobotSvr` 已作为独立项目进入 `LyoMir2.sln` 的全部 Release 构建映射；`.github/workflows/robotsvr-ci.yml` 在 Windows 托管 Runner 上显式构建项目、运行 src/RobotSvr/ProtocolRobot 测试并通过 `--smoke` 执行无网络离线冒烟。`RobotSvrCiIntegrationTests` 同时锁定解决方案映射和 CI 关键命令，避免只依赖间接构建。详见 `docs/Architecture/ADR/ADR-0032-robotsvr-solution-ci-gate.md`。

## Generic Host 生命周期

命令行参数通过校验后，`RobotSvrApplication` 会创建真正的 .NET Generic Host，并注册唯一的 `RobotSvrHostedService : BackgroundService`。无参数启动或显式 `--standby` 会进入常驻待命状态，直到启动器、Ctrl+C 或操作系统发出停止信号；不会再自动执行四帧演示并退出，也不会在缺少账号凭据时隐式连接网关。离线回放、显式 `--smoke`、真实协议会话与有限外部压测全部由该服务执行；有限工作负载结束后，服务先原子写入 `RobotSvrProcessState` 的最终退出码，再调用 `StopApplication()` 停止宿主。进程状态默认未完成且退出码为 1，因此只创建空 Host 不能被误判为成功。

`--help` 和参数错误继续在宿主创建前返回；取消映射为退出码 130，业务失败映射为非零退出码。Generic Host 默认日志 Provider 已清空，避免生命周期日志混入标准输出的 JSON 命令流。`RobotSvrHostTests` 锁定实际 `IHostedService` 注册、默认常驻状态、显式四帧工作负载、状态完成和有限宿主自行停止。详见 `docs/Architecture/ADR/ADR-0033-robotsvr-hosted-service-lifecycle.md`。

## 共享 Fleet 调度与缓冲

一个 `ProtocolRobotFleetRunner` 工作负载只创建一个 `ProtocolRobotFleetScheduler` 和一个 `PeriodicTimer`。所有已连接会话注册到该调度器，由同一 Tick 产生单次决策工作项，再通过 Fleet 级有界动作队列和唯一动作 Worker 执行；会话自身只保留必要的异步 Socket 接收，不创建专属线程、`Timer`、`PeriodicTimer` 或长期 `Task.Delay` 决策循环。同一会话最多存在一个排队中或执行中的决策，单个会话决策失败只移除自身，不会终止其他在线机器人；注销会先禁止新决策，再等待排队中或执行中的决策结束，随后才释放连接。

Fleet 从基础 `RobotConfiguration` 派生身份时共享只读 `RobotBehaviorConfig`，但每个机器人仍拥有独立的身份、随机种子、`RobotRuntime` 与 Blackboard。未知地图摘要为进程级 `static readonly`；Gateway 的 GB2312 编码实例以及收发字节数组通过 `ArrayPool<byte>.Shared` 复用，并在每次 I/O 后归还。架构测试以 256 个会话验证一个调度 Timer 驱动全部会话，并锁定故障隔离、注销排空和无每机器人线程/Timer。详见 `docs/Architecture/ADR/ADR-0037-robotsvr-shared-fleet-scheduling.md`。

登录握手仍可能使用短生命周期超时 `CancellationTokenSource`，这不是每机器人长期调度 Timer。Fleet 级准入、背压、速率与关闭契约见下一节和 `docs/Architecture/ADR/ADR-0038-robotsvr-admission-backpressure-graceful-shutdown.md`。

## 准入、背压与优雅关闭

真实协议 Fleet 同时受请求连接数与 `--max-connections` 软上限约束，二者都不能超过 10000 的硬上限。`--startup-concurrency` 决定固定登录 Worker 数量；全 Fleet 共享 `--login-rate` 登录启动速率门和 `--action-rate` 决策尝试速率门。登录请求与动作工作项分别进入容量由 `--queue-capacity` 指定的 bounded `Channel`，满载策略均为 `Wait` 背压，不静默丢弃关键登录或动作请求，也不创建每机器人队列或限速 Timer。

停止时先关闭登录 Writer、停止产生新动作，再在 `--shutdown-grace-seconds` 内等待登录 Worker 和动作队列结束；超过时限后才强制取消准入与正在执行的动作，随后取消会话接收、等待注册无排队中/执行中决策并释放 Socket。已取消登录若遇到忽略取消并迟到返回的 Connector，会立即释放该 Session。最终摘要输出 `graceful`、登录/动作峰值队列深度和实际发生等待的节流计数，便于外部编排区分正常排空与超时中止。

## 离线回放

运行内置冒烟场景：

```powershell
dotnet run --project .\RobotSvr\RobotSvr.csproj -c Release -- --smoke
```

回放 JSONL 快照：

```powershell
dotnet run --project .\RobotSvr\RobotSvr.csproj -c Release -- --replay .\frames.jsonl --output .\commands.jsonl
```

无客户端重复决策负载：

```powershell
dotnet run --project .\RobotSvr\RobotSvr.csproj -c Release -- --replay .\frames.jsonl --repeat 1000 --output .\commands.jsonl
```

每一行输入是 `RobotReplayFrame`，宿主将其转换为 `RobotObservation`，由 `Robot.ProtocolAdapter` 调用唯一的 `Robot.Core` 决策，再输出 `RobotCommandFrame`。摘要写入标准错误并包含决策流 SHA-256，便于协议回放和回归比较。

## 真实协议模式

真实连接必须显式使用 `--live`，不会因为环境变量或无参数启动而隐式连接。RobotSvr 根据会话数和时长把工作负载明确分类：

| 配置 | 定位 | 结束条件 |
| --- | --- | --- |
| 单会话、不设置时长 | `IndependentHost` 独立生产宿主 | Ctrl+C、宿主取消或连接失败 |
| 单会话、设置时长 | `CompatibilityValidation` 协议兼容/端到端验证 | 到达时长或连接失败 |
| 多会话、设置时长 | `ExternalLoad` 外部压测 | 到达时长；单会话失败不终止其他会话 |

### 单会话协议验证

```powershell
dotnet run --project .\RobotSvr\RobotSvr.csproj -c Release -- `
  --live `
  --login-host 127.0.0.1 `
  --login-port 7000 `
  --account robot01 `
  --password change-me `
  --character 机器人一号 `
  --duration-seconds 60 `
  --decision-interval-ms 250
```

### 多会话外部压测

账号、密码和角色支持 .NET 复合格式中的 `{0}` 索引；`--start-index` 同时决定模板索引和基础机器人身份偏移。下面会生成 `robot0001` 到 `robot0200`，最多同时执行 16 个登录握手，全部在线会话使用异步 Socket 和线程池，不创建每机器人专属线程：

```powershell
dotnet run --project .\RobotSvr\RobotSvr.csproj -c Release -- `
  --live `
  --account "robot{0:D4}" `
  --password "password{0:D4}" `
  --character "机器人{0:D4}" `
  --connections 200 `
  --start-index 1 `
  --startup-concurrency 16 `
  --max-connections 500 `
  --login-rate 50 `
  --action-rate 2000 `
  --queue-capacity 256 `
  --shutdown-grace-seconds 15 `
  --duration-seconds 600 `
  --decision-interval-ms 250
```

`--connections` 与 `--max-connections` 的硬上限均为 10000，`--startup-concurrency` 上限为 512，登录/动作速率上限为每秒 100000，队列容量上限为 100000，关闭排空时限上限为 300 秒，有限工作负载最长 86400 秒。多会话必须设置有限时长，避免误把外部压测当成无限生产集群。每个会话使用唯一 `RobotIdentity` 和派生随机种子；连接失败被隔离并在最终逐会话结果及聚合摘要中报告。摘要包含请求数、已连接数、完成数、失败数、时长内未启动数、命令总数、优雅关闭状态、峰值队列、节流计数和耗时；任一失败或未启动会使进程返回非零退出码，便于 CI/压测编排判定。

`--server <name>` 可覆盖 LoginGate 返回的首个服务器名。`--live` 与 `--replay` 互斥，并且必须同时提供账号、密码和角色名；登录/批量参数若没有显式 `--live` 会直接报错。命令行密码可能被本机进程查看工具看到，生产部署应由受控启动器保护参数与进程权限。

`ProtocolRobotSession` 严格执行以下状态机：

1. LoginGate：`CM_IDPASSWORD` → `SM_PASSOK_SELECTSERVER` → `CM_SELECTSERVER` → `SM_SELECTSERVER_OK`；
2. SelGate：`CM_QUERYCHR` → `SM_QUERYCHR` → `CM_SELCHR` → `SM_STARTPLAY`；
3. GameGate：`**account/character/certification/version/0` → `SM_LOGON`；
4. 登录后把轻量协议状态投影为 `IRobotPerception`，调用共享 Runtime，再由 `ProtocolRobotCommandEncoder` 发送真实 `CM_*` 命令。

TCP 层处理分片、粘包、`#...!` 边界、一位客户端序号、GB2312 编解码、连接/登录超时和取消；它不会创建旧 `ClMain`、地图、场景或 Actor 世界。`ProtocolRobotFleetRunner` 以固定 Worker 限制同时处于登录阶段的数量，并以全局速率门和有界队列实施背压；连接成功后不再占用登录 Worker。有限时长或外部取消会执行两阶段关闭并异步释放 Socket。

## 真实 Socket 全生命周期与重连

默认 `ProtocolRobotSessionConnector` 返回 `ResilientProtocolRobotSession`。GameGate 接收链路出现 Socket/IO 断线时，会先释放旧连接，再按有上限的指数退避重新执行 LoginGate、SelGate、GameGate 三段完整登录；重连期间共享调度器不会积压动作，决策调用直接返回无命令。默认最多重试 5 次、退避基数 250ms，可用 `--reconnect-max-attempts <0..100>` 和 `--reconnect-base-delay-ms <10..60000>` 调整；取消或 Ctrl+C 可立即打断退避及握手，次数耗尽则会话明确失败。

```powershell
dotnet run --project .\RobotSvr\RobotSvr.csproj -c Release -- `
  --live `
  --account robot01 `
  --password change-me `
  --character 机器人一号 `
  --reconnect-max-attempts 8 `
  --reconnect-base-delay-ms 500
```

`ProtocolRobotEndToEndAcceptanceTests` 不是序列化 mock：测试启动真实 Loopback TCP Listener，实际经过两轮 src/LoginGate/SelGate/GameGate Socket、GB2312 和 `#...!` 帧。首轮验证登录后发出 `CM_WALK`，接收服务端可见目标后发出 `CM_HIT`；服务器主动断线后验证完整重连和第二轮移动；最后取消接收、释放会话并由服务器观察 EOF，从而覆盖构建后的启动执行、登录、移动、战斗、重连和优雅退出。详见 `docs/Architecture/ADR/ADR-0046-robotsvr-end-to-end-acceptance.md`。
## 双适配器标准场景一致性

`docs/Architecture/Acceptance/robot-adapter-standard-scenario.json` 固定 13 帧标准场景和三个确定性随机种子，覆盖 `RobotDecisionKind` 当前全部九种结果：无命令、用药、攻击、追踪角色、拾取、追踪物品、游走、宿主 directive 定点移动和紧急回城。`StandardScenarioProducesIdenticalHighLevelDecisionsAcrossAdapters` 为每个种子创建互不共享 Runtime 与感知 backing memory 的 src/GameSvr/协议机器人，并逐帧比较 Core 决策、统一命令、Runtime State、Blackboard 和 Snapshot。新增决策枚举而未扩充标准场景时门禁会直接失败。宿主队列与 `CM_*` 只是不同传输表达，不要求字节级相同。详见 `docs/Architecture/ADR/ADR-0047-dual-adapter-standard-scenario-acceptance.md`。
## 1,000/5,000/10,000 阶梯压测

`Performance.LoadTests --robot-staircase` 使用真实 `RobotRuntime` 和生产 `ProtocolRobotFleetScheduler` 完成三档 Release 压测，并输出 JSON/CSV。2026-07-13 同机实测完成 2,589 / 14,803 / 29,981 次决策，吞吐分别为 8,173.1 / 9,249.8 / 9,146.1 次/秒；10,000 档峰值私有内存 37.27 MiB、线程 15/15/15（前/峰/后）、动作队列峰值 9,999/10,000，退出后队列与活动会话均为 0。该结果是共享高层决策与 Fleet 调度基线，不等同于 10,000 条真实 Socket 或完整 GameSvr 世界压测。详见 `docs/Architecture/ADR/ADR-0048-robot-staircase-load-acceptance.md` 与 `tests/Performance/LoadTests/Robots/README.md`。
## 局部感知与服务端权威边界

`ProtocolRobotPerceptionState` 不是客户端世界副本，只保存机器人自身对象标识、当前位置、单调 Tick，以及最多 256 个由服务端消息明确给出的局部可见角色。未知地图显式投影为 `MapId=-1`、`InstanceId=-1`、`Width=0`、`Height=0`、`Capabilities=None`，不会伪造地图尺寸，也不会推断用物或回城能力；地面物品、技能、背包和任务在尚未收到对应协议事实前均保持为空。

协议输入只允许 `SM_LOGON` 和属于自身对象的 `SM_TURN`、`SM_WALK`、`SM_RUN` 修正自身坐标；其他对象只有携带可解码角色描述的移动/转向消息才可创建局部条目，后续移动、死亡和消失消息只更新或删除既有条目。客户端 Race 仅用于把玩家、守卫、商人标记为不可攻击，其余目标作为共享核心候选；这不构成本地阵营或战斗裁决。本地已提交命令仍只允许 `Move + CM_WALK` 做短期自身移动预测。攻击命令不能本地生成死亡、掉落、伤害、地图网格或战斗结果；地图阻挡、寻路、归属、伤害结算和最终状态始终由 GameSvr 唯一裁决。

### 可执行资源与权威门禁

`RobotResourceAuthorityAcceptanceTests` 会扫描活动 Host，禁止无界 Channel，要求登录与动作队列都使用等待式背压和全局容量上限；会话、重连会话、网关连接与感知状态不得创建私有线程或 Timer，共享 `PeriodicTimer` 只能归属 Fleet 调度器与遥测发布器。感知反射门禁禁止实例地图摘要和数组，并以 320 个服务端角色输入验证每身份最多保存 256 个局部角色；客户端攻击提交还必须保持自身、目标和地图状态不变。

已提交万人报告的回归门禁同时要求各档峰值线程相对档前增量不超过 8、10,000 档与 1,000 档峰值差不超过 8，且绝对峰值小于 100。当前三档峰值为 14/15/15，10,000 档线程前/峰/后为 15/15/15，动作队列峰值 9,999/10,000 且退出为 0。旧 `Objects/Scenes/Maps` 客户端世界树仍由退役清单测试阻止回归。完整决策和证据见 `docs/Architecture/ADR/ADR-0049-robot-resource-authority-acceptance.md`。

## 运行连续性：热重载、存档与恢复

GameSvr 的旧 TXT 配置链路现在会读取 `[RobotCore]`，可热更新恢复阈值/冷却、攻击/拾取/搜索距离、拾取与游走开关、游走半径及间隔。更新通过 `RobotRuntime.ReloadBehavior` 原子替换不可变策略；Runtime 实例、生命周期、最后观察 Tick、Blackboard、决策序号和随机状态均保持连续。非法值先由旧诊断读取器限界或拒绝，失败时继续保留上一份可用配置。

Shared Core 不再用 `ObjectId` 作为重启身份，而是对规范化角色名计算稳定正数身份，并把快照写入 `Envir/CSharpRuntimeState/robot-core/robot-{identity}.json`。写入使用独立临时文件、落盘刷新和原子覆盖；统一 `RobotLifecycleService.SaveRuntimeState` 捕获活动假人前会同时 checkpoint Core。进程重启或对象重建后，同名假人恢复 Tick、启动次数和完整黑板，但采用本次启动/热发布的当前行为参数；身份、随机种子或模式版本不一致仍明确拒绝恢复。

M11 后进程内 Shared Core 固定为 `Authoritative`，每次高层决策都只能把统一命令提交到有界世界输入队列。旧 Disabled/Shadow 模式、兼容对照指标和 AI 线程直写世界回退均已删除；管理后台改为显示真实决策数及命令接受/拒绝。运行连续性历史验收见 ADR-0050，退役决定见 ADR-0096。
## 与生产进程内宿主的边界

生产服大规模假人默认由 GameSvr 的 `Robot.GameSvrAdapter` 进程内承载，不经过 Socket，不生成协议副本，也不创建完整客户端世界。只有显式设置 `LYOMIR_ROBOT_HOST_MODE=protocol`（或 `robotsvr` / `external`）时，GameSvr 才停止恢复和创建进程内假人，为外部协议宿主让出所有权。

该环境变量只决定 GameSvr 是否让出宿主所有权，不会替 RobotSvr 注入账号或自动启动连接；外部宿主仍必须显式执行 `RobotSvr --live ...`。确需独立生产承载时只能使用单会话无时长模式，并继续经过每身份独立的 `RobotRuntime`、统一高层命令和真实协议适配器，不能恢复旧客户端行为、地图或战斗规则。

当前局部感知模型除登录与自身坐标外，只保存服务端明确下发的有限可见角色；地面物品、背包、技能和任务尚无完整协议投影。因此当前“独立宿主”已具备共享核心、移动、基础目标攻击和有界自动重连，但不代表完整玩法机器人或高可用生产集群已经迁移完成。
## 管理后台协议宿主遥测

真实 `--live` 模式会把解析后的连接预算和运行结果发布为原子 JSON 快照，供 GameSvr `/runtime/robots` 与 AdminWeb 假人主页读取。默认文件为 `%TEMP%\LyoMir2\robotsvr-status.json`；RobotSvr 与 GameSvr 分离部署时，必须在两端设置相同的共享路径：

```powershell
$env:LYOMIR_ROBOT_PROTOCOL_STATUS_FILE = '\\monitor-share\lyomir2\robotsvr-status.json'
$env:LYOMIR_ROBOT_PROTOCOL_STATUS_STALE_SECONDS = '10'
```

运行期间每 2 秒刷新心跳，最终写入 `Completed`、`Faulted` 或 `Canceled`，并保留真实的最大连接、登录/动作速率、有界队列容量、关闭宽限、连接/完成/失败数、峰值队列、节流计数和最近会话错误。写入使用临时文件落盘后原子替换；离线 replay 不会冒充协议生产宿主。协议模式已选中但文件缺失、损坏或心跳过期时，后台会明确显示故障，不会用 CLI 默认值伪造当前预算。设计与回滚见 `docs/Architecture/ADR/ADR-0044-robot-admin-unified-host-observability.md`。
