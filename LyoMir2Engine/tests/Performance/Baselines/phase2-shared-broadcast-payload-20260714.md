# Phase 2 共享只读广播负载验证报告

> 后续状态（2026-07-15）：ADR-0110 已把当前清单升级到 schema 9，GameGate 下行 lease 和最终发送现在按连接有界并使用异步部分发送循环；本报告的 schema 7 广播正文共享数据仍是落地时快照。

- 日期：2026-07-14
- 对照基线提交：`db1b590e`（Phase 2 直接 Span 逻辑包解析）
- 配置：Release，Windows 11 10.0.26200.8655，Intel Core i9-9900（8C/16T），.NET 8.0.28，X64 RyuJIT，Concurrent Workstation GC
- 设计：`docs/Architecture/ADR/ADR-0108-phase2-shared-readonly-broadcast-payload.md`
- 清单：本项落地时 schema 7；当前 `docs/Architecture/Inventories/GameClientGateGameSvrNetworkFlow.json` 已由后续流控升级到 schema 9

## 完成范围

| 范围 | 结果 |
| --- | --- |
| canonical body | `SharedWorldOutputPayload.Body` 为 `ReadOnlyMemory<byte>`，同一 payload 的所有观察者正文段引用同一个数组 |
| 批元数据 | 每批池化一份 4 B prefix + 每观察者 20 B header，不再池化完整 per-Gate body aggregate |
| 异步保活 | 池化 `WorldClientOutput[]` 跨 SendQueue/Socket 保持 canonical body 强引用，终止时清除并归还 |
| Socket | `IList<ArraySegment<byte>>` scatter/gather，Windows 每次最多 16 段、对齐窗口 8 组 header/body，支持从段内继续部分发送 |
| 所有权 | 入队成功才转移；Gate 不存在、流控丢弃、拒绝、异常、Stop/drain、发送完成均恰好释放 |
| wire | 默认 4 B aggregate prefix、20 B header、正文和顺序逐字节不变；legacy 只移除 prefix |
| 背压 | 仍按完整逻辑 wire bytes 计费，不因正文共享绕过条数或字节上限 |
| 回滚 | `LYOMIR2_BROADCAST_BATCHING=0/false/off` 恢复旧逐玩家输出 |

## 行为门禁

`Phase2SharedBroadcastPayloadTests` 覆盖 10 个事实组：

1. 多观察者正文 segment 与 canonical `byte[]` 引用相同，默认 wire 逐字节一致。
2. legacy 视图只移除 4 B transport prefix。
3. 20 个观察者跨三个 16 段窗口推进，`Advance` 可跨 header/body 边界。
4. SendQueue 以 7 B 部分发送循环完成，不调用连续发送委托。
5. Stop/drain 归还所有排队共享批次。
6. Channel 满时队列不取得所有权，调用方仍可释放。
7. 向量发送异常释放 in-flight 批次并排空剩余批次。
8. `WorldOutputBatcher` 对 100 个观察者按上限分成两批，正文不复制。
9. Windows 真实 loopback Socket 发送 20 个观察者、超过一个向量窗口，接收字节完全一致。
10. 源码/清单/ADR/报告门禁反向断言 `output.Payload.Body.CopyTo` 已消失；当前 schema 8 继续保留 schema 7 的共享正文与回滚契约。

## 性能对照

工作负载：256 个观察者共享同一 `ClientPacket + 256 B message`，canonical body 为 268 B。旧基准复用预分配连续目标，写 4 B prefix、256 个 20 B header，并把 268 B body 复制 256 次；新基准调用生产 `SharedGateSendBatch.Create`，只写元数据并建立共享正文段。

ShortRun 方向检查：旧 `2.871 us / 0 B`，新 `995.965 ns / 88 B`。只有三轮，不作为最终结论。

正式 MediumRun：

| 方法 | Mean | Error（99.9% CI 半宽） | StdDev | 99.9% CI | Gen0/1k | Allocated | MValue |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| `LegacyPerObserverBodyCopy` | 4.153 us | 0.7968 us | 1.1681 us | 3.356～4.950 us | 0 | 0 B | 4.00 |
| `SharedReadonlyScatterGather` | 1.390 us | 0.2811 us | 0.4206 us | 1.109～1.671 us | 0.0095 | 88 B | 2.93 |

新路径局部批构造均值约下降 66.5%，99.9% 区间完全分离。新增 88 B 是每批一个 `SharedGateSendBatch` 所有权对象，不是每观察者正文数组；元数据和 output 引用数组来自池。两组均多峰，尤其旧组 MValue 4.00，因此这里只把区间分离作为局部方向证据，不把绝对均值用于容量承诺。

基准不执行 Socket、Channel、GameGate parser、最终 `#...!` 编码或客户端发送。Windows 16 段限制意味着大广播的对齐窗口只有 8 组 header/body，部分发送后的调用可能从任意段内继续；实际端到端吞吐必须由后续慢客户端、连接风暴和发送积压压力测试决定。

## 清单变化

- schema 6 → 7，新增 `sharedBroadcastPayload` 的 canonical body、元数据/引用租约、所有权转移、16 段窗口、计费、legacy 和终止释放契约。
- `OUT-02` 固定 shared metadata + body references；`OUT-03` 区分共享批直接转移与 raw/control 连续复制；`OUT-04` 固定连续租约或共享向量租约都持有到真实 Socket 终止。
- `CP-OUT-02` 从 retained 改为 removed，旧 anchor `output.Payload.Body.CopyTo` 被反向断言不存在。
- 17 个复制点现为 retained 7、optimized 3、removed 7；known gaps 仍为 7 项。
- `GAP-10` 收窄为 GameGate 每接收者异步正文 lease 和最终 client wire，没有把它伪装成已关闭。

## 未完成边界

- GameGate `SessionManager._sendMsgList` 和客户端 `SendQueue` 仍无界；共享批次只覆盖 GameSvr→GameGate 内部发送侧。
- GameGate 默认 parser 仍按 `GM_DATA` 接收者取得一个 pooled body lease，`ClientSession` 仍创建最终客户端 wire 数组。
- GameGate 对客户端仍执行一次同步 `Socket.Send`，部分发送不续发。
- 移动/外观拥塞合并已由后续 ADR-0109 与 `phase2-output-coalescing-20260715.md` 完成；连接级命令/字节/帧/时间额度、网络线程隔离和慢客户端/恶意包/连接风暴/重连压力仍未完成。

因此本项只证明 GameSvr 广播使用共享只读负载并消除 `CP-OUT-02` 的逐观察者 canonical body copy；不声明端到端零复制、所有网络迁移完成或 TCP 传输字节减少。

## 验证命令

```powershell
dotnet test .\GameSvr.ScriptCompatibilityTests\GameSvr.ScriptCompatibilityTests.csproj `
  -c Release --no-restore --nologo `
  --filter 'FullyQualifiedName~Phase2SharedBroadcastPayloadTests'

dotnet run --project .\Performance\Benchmarks\Performance.Benchmarks.csproj `
  -c Release --no-build -- `
  --filter '*Phase2SharedBroadcastPayloadBenchmarks*' `
  --job medium
```

## 完整验证

- 共享广播专项：10/10 通过。
- Phase 2 framing、清单、复制、transport、状态机、parser 与共享广播组合：64/64 通过。
- Robot.Core：128/128 通过。
- GameSvr.Simulation：135/135 通过。
- GameSvr.ScriptCompatibility：2,188/2,188 通过。
- `LyoMir2.sln` Release：0 warning / 0 error。
- JSON 严格解析、UTF-8/BOM、U+FFFD、Markdown/Mermaid 围栏、锁清单、`git diff --check` 和两个禁改对照目录差异审计：通过。
