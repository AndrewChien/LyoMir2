# 网络、世界、AI 与持久化有界边界验证报告

日期：2026-07-16

## 范围

本报告验证活动运行时的网络、世界输入/输出、AI/寻路/假人和持久化异步边界均有硬容量、明确背压或拒绝策略，并确认可变网络负载不会只限制条数而保留无限字节增长。

结构化清单：`docs/Architecture/Inventories/BoundedBoundaryInventory.json`。

## 修复前差距

活动源码原有 8 个无界 Channel：LoginGate 2、SelGate 2、LoginSvr 2、DBSvr 1、MakePlayer 1。另有 GameSvr 管理假人任务与 GameGate 延迟断开两个裸队列没有接纳上限。核心 GameGate、GameSvr 世界与持久化已实现的局部有界性不能覆盖这些缺口。

## 修复结果

| 边界 | 条数上限 | 字节/内存上限 | 满载策略 |
|---|---:|---:|---|
| LoginGate 入站/出站 | 各 4,096 | 各 8 MiB | 拒绝并关闭连接/会话 |
| SelGate 入站/出站 | 各 4,096 | 各 8 MiB | 拒绝并关闭连接/会话 |
| LoginSvr 网关/用户 | 4,096 / 8,192 | 8 / 16 MiB | 拒绝并关闭网关/会话 |
| DBSvr 网关 | 4,096 | 16 MiB | 拒绝并关闭网关 |
| MakePlayer 接收 | 4,096 | 16 MiB | 拒绝并关闭客户端 |
| GameGate 延迟断开 | 65,535 | 固定 `int` | 同步发送离线通知 |
| GameSvr 管理假人任务 | 256 | 固定工作项槽 | API 返回 Rejected |
| 公共 AsynQueue | 默认 1,024，最大 65,536 | 由泛型条数约束 | 明确抛出容量异常 |

`BoundedPayloadChannel<T>` 使用同一个 CAS 预算预留条数和负载字节；Channel 接纳失败、完成或读取均保持预算平衡。不能通过并发生产者分别越过两个上限。

## 四域总门禁

- 网络：GameGate 入站默认 8,192 条、单连接 64 条、最大帧 10,240 B；GameSvr gate 接收 4,096 条/64 MiB、发送 1,024 条/4 MiB；本批 8 条遗留队列全部补齐双预算。
- 世界：输入、领域命令和输出默认各 65,536；输出另有 64 MiB，总量满时仅合并可覆盖消息，关键结果拒绝并沿调用链传播。
- AI：寻路请求/结果/缓存为构造期固定数组；RobotSvr 登录/动作默认 1,024、最大 100,000；管理假人任务固定 256 并返回拒绝状态。
- 持久化：账户/角色/物品/行会/世界/审计/排行/加载分别为 1,024/1,000/4,096/512/512/8,192/512/1,024；满载记录域和原因，角色安全合并不新增槽位。

## 源码与行为门禁

- 递归扫描 13 个活动运行时根目录，`Channel.CreateUnbounded` 为 0。
- 唯一保留的 `CreateUnbounded` 位于 `tests/Performance/Benchmarks/Phase2GatewayFlowControlBenchmarks.cs`，是 frozen legacy 对照，不被生产引用。
- 共享队列专项 3/3：条数、字节、FIFO、完成、读取归还、超大单消息拒绝和 4,096 路并发接纳均通过。
- src/LoginGate/SelGate 消费者不再因一个失效会话或控制包退出，避免有界队列失去消费者后永久满载。

## 结论

根 TODO 第 38 项具备生产实现、结构化清单和可失败回归门禁，可以完成。容量满时系统以拒绝、会话断开、可覆盖消息合并或明确任务失败保护内存，不存在活动无界 Channel；不把 Performance legacy 对照计入生产结论。
