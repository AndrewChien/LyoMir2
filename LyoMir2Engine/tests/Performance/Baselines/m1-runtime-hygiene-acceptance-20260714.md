# M1 低风险分配、日志与网络缓冲池验收（2026-07-14）

## 结论

M1 范围通过：已确认的低风险集合/日志热点有同机分配基线；GameSvr 与四个 Gate/Login 服务的日志队列均有硬容量和丢弃可见性；SocketAsyncEventArgs 与敏感协议缓冲具有容量、清零、归还和异常/停机门禁。

该结论不包含业务消息 Channel 背压、完整协议 Span 解析或逐帧复制清零，后者继续保持 Phase 2 未完成。

## 既有量化证据

来自 `hot-path-allocations-20260712.md`，同机 Release/BenchmarkDotNet ShortRun，每次操作执行 1,024 次：

| 路径 | 改造前 | 改造后 | 分配变化 |
| --- | ---: | ---: | ---: |
| AI/怪物/装备集合判断 | 239.699 us / 262,144 B | 591.139 ns / 0 B | -100% |
| 日志记录入队/出队 | 23.971 us / 32,768 B | 20.132 us / 0 B | -100% |

来自 `bounded-object-pools-20260713.md`：

- `SocketAsyncEventArgsPool` 容量等于连接配置，池空明确拒绝，外来/重复归还拒绝；
- Socket 与 AOE 两条热点各 100,000 次 rent/return 为 0 B；
- EDcode/RobotSvr 协议缓冲在 finally 清除实际使用区并归还；
- GameSvr SendQueue/Broadcast 的拒绝、异常、发送和停机路径均归还缓冲。

## 日志硬容量收口

| 服务 | message 容量 | debug 容量 | 满载行为 | 恢复可见性 |
| --- | ---: | ---: | --- | --- |
| GameGate | 100 | 100 | TryEnqueue=false，累计 dropped | `[LOG-DROPPED]` 增量摘要 |
| LoginGate | 100 | 100 | TryEnqueue=false，累计 dropped | `[LOG-DROPPED]` 增量摘要 |
| LoginSvr | 100 | 100 | TryEnqueue=false，累计 dropped | `[LOG-DROPPED]` 增量摘要 |
| SelGate | 100 | 100 | TryEnqueue=false，累计 dropped | `[LOG-DROPPED]` 增量摘要 |

旧实现的 `Count < 100` 检查与 Enqueue 之间存在竞态；新实现先 CAS 预留计数，再发布到 FIFO。计数包含尚未发布的预留槽，因此任何时刻都不会接受超过 Capacity 的条目。消费者短暂遇到已预留未发布槽时在下一轮 10ms Tick 继续排空，不自旋等待。

## 专项门禁

`M1RuntimeHygieneTests` 共 5 项：

1. 容量 2 时 FIFO、第三条拒绝、Dropped=1、排空 Count=0；
2. 4,096 个并发生产尝试竞争容量 32，只接受 32，Dropped=4,064；
3. 四个 LogQueue 固定 `QueueCapacity=100` 且不再出现原始 ConcurrentQueue/`Count < 100`；
4. 四个 TimedService 直接输出丢弃增量，不递归入队；
5. 热路径分配与 Socket/协议池报告、容量 API和清零源码继续存在。

## 验证门禁

| 验证项 | 结果 |
| --- | --- |
| M1 运行时卫生专项 | 5/5 通过 |
| Robot.Core | 123/123 通过 |
| Simulation | 134/134 通过 |
| ScriptCompatibility | 2,027/2,027 通过 |
| 全解决方案 Release 构建 | 0 warning / 0 error |

## 边界

- 字符串格式化仍会在 TryEnqueue 前发生；M1 不以复杂 reservation/factory API换取饱和时单条字符串分配，只有剖析证明后才重评；
- 控制台输出仍由后台 TimedService 串行执行，网络线程只入队；
- 旧服务的无界业务消息 Channel 仍是 Phase 2 明确缺口，不属于“网络缓冲池”验收；
- M1 不宣称整服吞吐、CPU 或 GC 目标已经达成。
