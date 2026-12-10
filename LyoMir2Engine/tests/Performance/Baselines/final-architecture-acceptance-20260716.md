# LyoMir2 最终架构条件验收

- 日期：2026-07-16
- 当前证据基线：`c54af602` 及本报告关联的运维演练实现
- 决策：`docs/Architecture/ADR/ADR-0171-final-architecture-acceptance.md`
- 机器清单：`docs/Architecture/Inventories/FinalArchitectureAcceptance.json`
- 运维手册：`docs/Architecture/ProductionOperationsRunbook.md`

## 验收结论

七条硬性约束、八条每项完成定义和十一条最终验收均有当前仓库内的机器证据。`20260716T113518364Z-21248-a56da50c` 已在真实 GameSvr、DBSvr、MariaDB 多进程拓扑完成 Socket 断开恢复、数据库停机恢复、GameSvr 重启、跨图事务和回滚，且 owned-process 清理通过。用户于 2026-07-16 取消的 24 小时真实整服长稳保持明确排除，不执行且不再属于最终验收条件；机器清单因此可以设置 `fullyComplete=true`。

## 硬性约束

- 主解决方案列出的 28 个项目全部为 `.csproj`；排除两个只读参考树和 `src/LyoMicroServer/DlpSrc` 的第三方参考源码后，活动服务核心没有 `.vcxproj`、`.fsproj`、`.vbproj`、Rust、Go 或 C/C++ 必需实现。
- 从计划创建提交 `530aa8e44d5fc34ee682bd70c8384df7163cf924` 的父树到当前提交，`00-LyoCrystalServer禁止修改` 的 Git tree 始终为 `f9777b41c8ff9ace46f503d74645f223b0047e67`。`01-OpenMir2-C禁止修改` 在计划基线和当前 HEAD 均不是 Git 跟踪路径，任务历史没有该路径的提交或暂存差异；它只作本地参考，未作为任何提交内容修改。
- final performance gate 强制 S1-S4 操作数、状态哈希、脚本/存档结构完全等价后才比较性能；脚本差分回放、协议字节测试、战斗阶段顺序、持久化 journal/事务和跨图补偿均有独立门禁。
- 五类核心架构均有指标和回滚控制。稳定退役的旧假人行为、AI 线程直写和持久化直写不会为了形式上的 Feature Flag 重新引入；这类回滚必须使用显式宿主或匹配数据/checkpoint 的整版本回退。
- 性能结论来自同一 Windows x64、Intel i9-9900、16 逻辑处理器、.NET 8.0.28、Release 的相同 actors/ticks/seed/操作数成对结果；跨日期项目边界收口没有被归因为算法收益。
- 本轮新增文件为严格 UTF-8 无 BOM、LF-only，根 TODO 保留 UTF-8 BOM 和原 mixed EOL；JSON、Markdown、C# 与 U+FFFD 检查纳入提交门禁。
- M1-M11 与后续 Phase/目标架构任务均保存 ADR、报告、测试结果和独立 Git 快照；本项再次执行回放、全量测试和 Release 整解后才更新全局勾选。

## 完成定义

`ArchitectureDecisionCoverage.json` 把设计、风险、指标、性能和回滚映射到五类生产锚点。final gate、GC soak、robot linearity、网络/分片/ECS/持久化专项提供同配置或行为门禁；`BoundedBoundaryInventory.json` 记录网络、世界、AI 和七域持久化的条数/字节硬容量，活动 `Channel.CreateUnbounded` 为 0。

池化租约测试覆盖完成、拒绝、fault、cancel、stop 和 dispose 后 outstanding 归零；地图 Worker、网络消费者、持久化 worker 和 Robot Fleet 均有停止/释放门禁。稳定替代后删除的旧路径采用明确整版本回滚，不把不安全旧实现重新保留为运行时后门。

## 最终架构证据

| 条件 | 当前证据 | 结论 |
| --- | --- | --- |
| 世界不再全局串行 | 玩家/怪物/AI/商人/NPC/地图门按真实地图固定 Worker 执行；网络解析与持久化独立有界 worker | 通过 |
| 多核地图与热点策略 | 多图同配置基准、稳定亲和、单图单写；活动降频、预算、过载和显式串行回滚 | 通过 |
| 数据导向 ECS | 真实 26,992 怪物候选对比选择 DefaultEcs；四类高频域 Authority，复杂玩家领域保留对象模型 | 通过 |
| 跨域有界 | 网络条数/字节、世界 input/domain/output、路径、脚本、Robot Fleet、七域持久化均硬容量 | 通过 |
| 唯一假人核心 | GameSvr 与 RobotSvr 只经各自 adapter 使用同一 Robot.Core、配置、黑板和 Pipeline | 通过 |
| RobotSvr 职责 | 在解决方案中可编译运行，承担真实协议验证、Fleet 压测和独立 HostedService | 通过 |
| 无双权威世界 | RobotSvr 72 文件客户端世界树退役；GameSvr 旧 rollout/思考/躲避路径删除 | 通过 |
| 量化目标 | final gate、GC soak、robot linearity 原始 JSON 全部通过 | 通过 |
| 运维与 CI | 171 份顺序 ADR、基线/负载工具、统一运维手册、自托管 Windows 性能 PR 门禁 | 通过 |
| 最终真实演练 | GameSvr↔DBSvr 真实 Socket、MariaDB 停机/原 datadir 恢复、GameSvr 新 PID 重启、跨图事务和 Feature/checkpoint 回滚全部通过；长稳明确排除 | 通过 |

## 量化结果

S1-S4 同配置 final gate 的四场景总吞吐为 3.8356x，怪物+战斗为 6.6254x，固定操作 CPU 比 25.40%，托管分配比 1.68%，当前路径 Gen2 为 0，四场景最差 P99/P99.9 均在硬预算内。GC soak 连续 3,138,750,002 次等价操作中，current 分配为 legacy 的 0.0684%，GC 总暂停为 0.0705%，Gen2 为 1 次且没有周期性重复，保留堆和 Tick P99.9 均通过。

Robot linearity 的 1,000/5,000/10,000 三档单位 CPU 增长上界、托管内存线性、私有内存仿射、单 Timer、线程增量、有界队列和退出清空全部通过。性能结果仍只代表固定 logic-headless 负载；真实 Socket 和数据库恢复由独立运维演练证明，不把恢复结果反向外推为吞吐提升。已取消的 24 小时整服长稳不作为验收结论。

## 验证状态

- 最终架构专项：3/3 通过；
- 确定性世界回放：100/100 通过，哈希 `6E0B3BE7A70555DC`；
- `Robot.Core.Tests`：130/130 通过；
- `GameSvr.Simulation.Tests`：161/161 通过；
- `GameSvr.ScriptCompatibilityTests`：2445/2445 通过；
- `dotnet build .\LyoMir2.sln -c Release --no-restore --nologo`：0 warning / 0 error；
- 严格 UTF-8、U+FFFD、JSON、Markdown、C#、禁止目录和 `git diff --check` 通过。

## 运维恢复演练

`Invoke-OperationalRecovery.ps1` 固定 MariaDB 11.4.5 官方便携包及 SHA-256，从当前源码重新发布 GameSvr、DBSvr、LoginSvr，按字节复制五个原编码部署配置，并通过 MariaDB 查询、DBSvr Admin/角色 TCP 和 GameSvr Admin 指标判断 readiness。脚本与 `game-test.operational-drills.config.json` 使用独立 run ID、端口、datadir、发布和证据目录，超时只终止本轮 runner 进程树。

最终 run 的 Socket 故障窗口世界 Tick `122→133`，DBSvr 原端口恢复后连接数为 `2`；MariaDB 故障窗口 Tick `298→312`，停机写入在 `5,127 ms` 内明确失败，原 datadir/端口恢复后保存、回读与 SQL 行一致；GameSvr PID `25320→28144`，重启后连接数恢复为 `2`。跨图门禁完成 128 图、512 Tick、4 次回放和 1,024 次转移，哈希 `0x4F5486FEE16EC315`。五场景、清理、结构化结果和日志哈希见 `operational-recovery-drill-20260716.json`。

本次 Socket 边界是 GameSvr↔DBSvr 角色数据真实 TCP 连接，不冒充 src/GameGate/RobotSvr、物理网卡或生产 canary。24 小时长稳按用户指示保持 `excluded`；在该明确范围下，`remainingCriteria=[]`，最终组合演练可以完成。
