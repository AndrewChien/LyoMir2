# Phase 2 共享主动连接 SAEA 迁移验证报告

- 日期：2026-07-14
- 候选基线提交：`11cf7747`
- 配置：Release，Windows 11 10.0.26200.8655，Intel Core i9-9900（8C/16T），.NET 8.0.28，X64 RyuJIT，Concurrent Workstation GC
- 设计：`docs/Architecture/ADR/ADR-0105-phase2-saea-client-transport.md`
- 清单：`docs/Architecture/Inventories/GameClientGateGameSvrNetworkFlow.json` schema 4

## 完成范围

| 范围 | 完成结果 |
| --- | --- |
| 共享调用方 | GameGate、LoginGate、SelGate、DBSvr 与 GameSvr 的全部 `IClientScoket` 默认构造统一进入 SAEA |
| 连接 | 每连接独立 connect args 和状态代际；失败、断开、重连不污染下一连接 |
| 接收 | 每连接复用一个 receive args/1,024 B 缓冲；继续向上层交付 owned datagram |
| 发送 | 每连接复用一个 send args；串行泵按 `BytesTransferred` 续发并保持数组顺序 |
| 积压上限 | 最多 1,024 个待发送数组、含活动发送最多 16 MiB；超限明确报错并断开 |
| 停止 | 阻止新操作，清队列并关 Socket；挂起 completion 归零后释放 args 和缓冲引用 |
| 并发门禁 | 连接代际 5 个短锁站点纳入 364/94 清单；发送以 ConcurrentQueue + 64 位预算 CAS + 单 owner 无锁推进，事件、I/O 和释放均在锁外 |
| Feature Flag | `LYOMIR2_CLIENT_SOCKET_TRANSPORT=apm/legacy/0/false/off` 显式回滚；构造时固定 |
| 公开兼容 | 既有字段、方法和四类事件 ABI 不变；客户端与内部 framing 字节格式不变 |

活动生产代码中的 `BeginConnect`、`BeginReceive`、`BeginSend` 只保留在共享 facade 的显式 legacy 回滚分支。默认路径由 `ConnectAsync`、`ReceiveAsync`、`SendAsync(SocketAsyncEventArgs)` 完整覆盖。本报告冻结本项提交时的 schema 4 状态；后续 schema 5/ADR-0106 消除 GameGate 默认链的 `CP-OUT-05`，schema 6/ADR-0107 把 `CP-OUT-06` 改为 pooled async lease，`CP-IN-07` 异步发送 frame 仍 retained。

## 行为门禁

`Phase2ModernClientSocketTransportTests` 共 10 项：

1. 默认 SAEA 和五个显式 APM 回滚值。
2. SAEA 连接、owned datagram、远端关闭只通知一次。
3. 4 MiB 部分发送完整续发后才发送后续 257 B frame。
4. 显式断开后同对象重连，旧 completion 不污染新连接。
5. 未监听端口只发一次错误，状态复位后成功重连。
6. 慢端导致超过 16 MiB 时明确容量错误并断开，无无界增长或静默丢弃。
7. 256 个并发 producer 的定长记录由单泵逐项完整输出，每项恰好一次且块内不交错。
8. legacy APM 真实 loopback 双向收发回滚。
9. 源码审计确认默认 SAEA、无锁预算、发送上限和 legacy-only APM 入口。
10. ADR、schema 4、性能报告、未完成边界和 TODO 状态保持一致。

清单组合测试另验证 schema 4、Feature Flag、构造时固定、上限值、全部源码 anchor、known gaps 8 项，以及报告仍明确列出未完成边界。

## BenchmarkDotNet

命令：

```powershell
dotnet run --project .\Performance\Benchmarks\Performance.Benchmarks.csproj `
  -c Release --no-restore -- `
  --filter '*Phase2ClientSocketTransportBenchmarks*' `
  --job medium --inProcess
```

BenchmarkDotNet 0.15.8；2 launch、10 warmup、15 iteration。两种 transport 使用同进程内两条独立 loopback TCP 连接，每次执行相同 256 B request/echo，并保留相同的 owned datagram 上层契约。最终有效轮在无锁 MPSC、CAS 容量记账和锁外回调全部完成后重新采集；此前被工具短超时中止的启动和修复前轮次均未引用。

| 方法 | Mean | Error | StdDev | 99.9% CI | Allocated |
| --- | ---: | ---: | ---: | ---: | ---: |
| `LegacyApmRoundTrip` | 99.80 us | 6.284 us | 9.406 us | 93.513～106.081 us | 1,215 B |
| `SocketAsyncEventArgsRoundTrip` | 81.08 us | 4.901 us | 7.029 us | 76.184～85.986 us | 736 B |

SAEA 每次往返少分配 479 B，下降约 39.4%，并在该轮没有 Gen0/1,000 ops 记录。本机 loopback 均值少 18.71 us，下降约 18.8%，两个 99.9% 区间分离。BenchmarkDotNet 从 SAEA 移除 1 个 101.08 us outlier，并在 APM 检测到 73.06/78.51 us 两个 outlier；因此可以确认本轮局部调度数据改善，但不把它外推为生产跨进程、慢端或整服延迟结论。

被拒绝的中间实现把发送队列、prepare 和 advance 都包在默认 `OrderOnly` 诊断锁内，同配置得到 APM 77.81 us、SAEA 91.99 us，且区间分离为回归。该实现未进入最终生产路径，也未作为完成基线；它直接促使发送状态改为 `ConcurrentQueue`、单 64 位 CAS 预算和原子 pump owner，只把连接代际的冷路径锁纳入诊断。

## 完整门禁

- Phase 2 现代 transport 专项：10/10 通过；与网络清单组合：13/13 通过。
- Robot.Core：128/128 通过。
- GameSvr.Simulation：135/135 通过。
- GameSvr.ScriptCompatibility：2,157/2,157 通过。
- `LyoMir2.sln` Release：0 warning / 0 error。
- 严格 UTF-8、原 BOM/换行、U+FFFD、JSON、Markdown、C#、禁改目录和 `git diff --check`：通过；`BenchmarkDotNet.Artifacts/` 仅为未跟踪本机产物，不提交。

## 未完成边界

- 本报告提交时 receive args 不是池化租约、每 completion 创建 owned datagram、双端 remainder 创建 owned 数组；ADR-0106 已关闭 GameGate↔GameSvr 默认链的这些缺口，其他显式 `ReceivedDatagram` 调用方仍保持 owned ABI。
- GameGate 三个业务 Channel 仍无界；客户端下行仍是单次同步 `Socket.Send`，不具备完整慢端隔离。
- `ClientThread` 解析仍为 Span + owned remainder，不是直接消费 `ReadOnlySequence<byte>` 的统一连接状态机。
- 广播最终 client wire 仍逐接收者创建；可覆盖消息合并、关键消息不丢、连接级入站/出站速率和积压时间治理未完成。
- 未执行连接风暴、长稳、真实跨进程慢客户端、恶意长度与重连压力；这些不能由 loopback 单连接测试代替。

因此本项只证明共享主动连接的默认 APM 回调链已迁移到 SAEA，并修复部分发送、顺序、代际和停止所有权；不声明池化接收状态机、零物化解析、全链路背压、共享广播或网络线程隔离已经完成。

## 回滚

设置 `LYOMIR2_CLIENT_SOCKET_TRANSPORT=apm` 并重启对应进程或重建 `IClientScoket` 对象，可回到旧 APM transport。模式在对象构造时固定，不支持同一对象运行中切换。回滚不改变客户端协议、GameGate↔GameSvr framing、数据库、脚本、玩法或存档格式。
