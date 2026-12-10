# Phase 3 世界领域命令有界交接验证报告

- 日期：2026-07-16
- 对照基线提交：`09b09547`（Phase 3 沙巴克战争状态 Writer）
- 配置：Release，目标框架 .NET 8，Windows
- 设计：`docs/Architecture/ADR/ADR-0151-phase3-world-domain-command-handoff.md`

## 完成范围

- `WorldCommandBuffer` 新增独立有界 `WorldDomainCommand` 通道、单调 FIFO 序号、停止清空、环境容量和每 Tick 执行预算。
- `UserEngine` 在 `WorldStage.Inputs` 中先排空领域命令再处理玩家输入；未启动时保持同步兼容，运行中强制交给世界线程，退出/停止后明确拒绝。
- 世界领域执行器隔离单项异常并继续排空后续动作；领域和玩家命令共同更新 world input 接受、拒绝与总深度指标。
- 沙巴克战争维护、强制开停战和停战的玩家、门墙、守卫操作由 PostCommit 迁回世界输入阶段；文件和消息仍在 PostCommit。
- 新增 `_domainWriteLock` 必要锁组，锁清单更新为 404 次/99 组，CSV 与固定计数同步。

## 可复现行为

- 容量 2 的领域通道接纳 `first`、`second`，拒绝 `overflow`；排空 sequence 为 1、2，入队 Tick 为 11、12，执行顺序保持 FIFO。
- 停止前 Pending 为 1，`Stop()` 后为 0，停止状态可见且后续命令被拒绝。
- 未启动 `UserEngine` 在调用线程执行领域动作，保持启动加载与既有 headless 夹具语义；调用 `Stop()` 后不再旁路内联。
- 真实世界线程启动后，测试线程投递一条抛异常动作和一条后续动作；两条均被接纳，后续动作仍完成且执行线程 ID 不等于调用线程，最终 Pending 为 0。
- 停战捕获提交时城主快照，玩家列表在世界线程内查询；PostCommit 源码中不再直接出现玩家状态、移动、守卫、墙体或城门写调用。
- headless 使用生产领域通道验证硬容量、FIFO、拒绝、失败隔离、停止拒绝和最终 Pending 为 0，输出 `bounded world-domain handoff`。

本批不提供吞吐提升数据。世界领域命令属于沙巴克低频控制面，本批证据用于证明线程所有权、有界背压和故障隔离，不用于宣称世界 Tick 吞吐提升。领域通道默认每 Tick 上限 1,024，避免异常生产者无限占用 Inputs 阶段；真实长稳容量仍需后续整服负载验证。

## 验证结果

- 世界领域交接/锁/战争 Writer/世界阶段组合专项：11/11 通过；
- `--validate-global-domain-runtime-and-exit`：退出码 0，输出包含 `bounded world-domain handoff`；
- GameSvr.ScriptCompatibility：2,377/2,377 通过；
- Robot.Core：128/128 通过；
- GameSvr.Simulation：153/153 通过；
- `LyoMir2.sln` Release：0 warning / 0 error。

## 风险

- 文件/广播与下一 Tick 世界动作不是一个持久化事务，进程崩溃窗口不具备 exactly-once；拒绝和执行异常依赖现有 world input/PostCommit 指标及错误日志告警。
- 停服清空已接纳但未执行的领域命令，避免世界线程退出后跨线程补执行；这意味着停服窗口内的低频沙巴克对象副作用可能不执行，领域状态快照仍是权威状态，启动恢复必须据配置重建对象状态。
- 当前 world input 深度指标聚合玩家和领域通道，能反映总背压但不能单独展示 castle 深度；后续若领域命令量上升，应增加固定 domain 枚举的分项指标，不能用动态 reason 标签。
- 门墙、弓箭手和守卫仍为公开旧对象引用，配置保存仍可能读取对象图；本批不把“回到世界线程”表述为对象图已私有化。

## 未完成边界

沙巴克防御对象图私有化与布局/运行态快照、配置保存的稳定持久化快照，以及市场跨玩家资产 durable WAL/outbox、事务 ID、幂等应用和重启恢复仍未完成。根 TODO 第 144 项保持未勾选。
