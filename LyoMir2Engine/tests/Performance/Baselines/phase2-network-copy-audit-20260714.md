# Phase 2 网络复制审计与冗余复制消除

> 后续状态（2026-07-15）：本文的 16 站点/owned remainder 表格是 schema 2 快照。ADR-0110 后当前机器清单为 schema 9、17 站点（retained 7、optimized 3、removed 7）；GameGate 异步正文 lease 和最终 client wire 仍保留，但三层队列、连接额度、帧大小、字节与积压年龄均有硬上限，最终发送会完整续发部分结果。当前事实见 `phase2-network-flow-inventory-20260714.md`。

- 日期：2026-07-14
- 基线提交：`f5b211d7`
- 清单：`docs/Architecture/Inventories/GameClientGateGameSvrNetworkFlow.json` schema 2
- ADR：`docs/Architecture/ADR/ADR-0103-phase2-network-copy-ownership.md`
- 范围：客户端→GameGate→GameSvr 正常双向链及连接/心跳诊断控制 frame

> 后续状态：本文固定提交 `cb1f4a8d` 的 16 个历史复制站点和当时基准。ADR-0104 后，机器清单新增 `CP-IN-07` 上行 transport owned 包装，内部 4 B prefix 默认进入 TCP，`GM_TEST` 也已成为合法 124 B envelope；当前 framing 结论与增量成本见 `phase2-internal-gateway-framing-20260714.md`。

## 结论

16 个历史复制/物化站点已逐项分类：10 个 retained、3 个 optimized、3 个 removed。移除的是 GateManager 每次 Gate→GameSvr 回调整段数组、TPlayObject fallback 的 stream + 最终二次数组、GateManager `GM_TEST` 的 stream + 最终二次数组；优化的是 GateService fragment merge 后的二次 remainder、GameGate 每 frame/resync 的 tail array，以及 GameGate 控制 frame 的临时 header 数组。

这不是“零复制”。跨无界 Channel、异步 SessionManager、SendQueue、可复用 APM/SAEA 缓冲和最终 wire 表示仍需要明确所有权。清单对每个保留点写明理由，后续只能在对应队列/transport 所有权契约一起迁移时删除。

## 逐项结果

| ID | 状态 | 结果或保留原因 |
| --- | --- | --- |
| `CP-IN-01` | retained | SAEA segment 跨 ServerManager Channel，需 owned `TMessageData.Buffer` |
| `CP-IN-02` | retained | 客户端定界编码→内部二进制的最终 owned frame |
| `CP-IN-03` | removed | GateManager 借用 receive Span；只在不完整 frame 时复制 remainder |
| `CP-IN-04` | optimized | fragment 只合并一次，owner 原地压缩 |
| `CP-IN-05` | retained | SAEA segment 回调后复用，半帧必须跨回调拥有 |
| `CP-IN-06` | optimized | 最终 frame 直接写 header/body，无 header 临时数组和 `BlockCopy` |
| `CP-OUT-01` | retained | 同 Tick canonical body 已在相同 key 间共享 |
| `CP-OUT-02` | retained | per-Gate 池化 aggregate 维持顺序，后续共享广播再治理 |
| `CP-OUT-03` | retained | SendQueue 跨线程 lease |
| `CP-OUT-04` | retained | 有硬上限的可选聚合，用 copy 换系统调用 |
| `CP-OUT-05` | retained | 共享 APM 调用方存在 owned-array 契约，随现代 transport 迁移 |
| `CP-OUT-06` | retained | 正文跨 SessionManager Channel |
| `CP-OUT-07` | optimized | offset 解析，完整 frame 间 0 tail array，真实 remainder 原地压缩一次 |
| `CP-OUT-08` | retained | 最终 `#...!` client wire，由异步发送队列持有 |
| `CP-OUT-09` | removed | 一次精确分配直接写 fallback envelope |
| `CP-CTL-01` | removed | `GM_TEST` 字节形状不变，删除流与最终二次数组 |

结构化测试不仅检查当前 anchor，还要求旧 `removedAnchor` 不存在。必要复制也有正向源码断言，防止后续提交误把借用缓冲交给异步消费者。

## 行为与分配门禁

- 10,000 个固定种子随机 envelope 与冻结旧 `MemoryStream`/`BinaryWriter` Oracle 逐字节一致。
- `GM_TEST` 保持 36 B 实际 envelope 和值为 120 的小端 prefix。
- GateService 对有 offset 的 7 B + 13 B 跨 callback header 正确持有/清空 remainder，并执行心跳控制语义。
- direct envelope 10,000 次分配低于旧路径 45%；4 KiB 回调 10,000 次至少减少 40 MB 分配。
- 源码审计确认两条 stream、整段 SAEA clone、逐 frame tail/resync array、控制 header 临时数组消失；Channel/APM/SendQueue owned copy 仍在。

## BenchmarkDotNet

环境：Windows 11 25H2，Intel Core i9-9900（8C/16T），.NET 8.0.28 x64 RyuJIT，Concurrent Workstation GC，ShortRun（3 warmup、3 iteration、1 launch）。

| 基准 | Mean | Allocated | Ratio | Alloc Ratio |
| --- | ---: | ---: | ---: | ---: |
| BorrowedSpanDirectParse | 10.12 ns | 48 B | 0.03 | 0.01 |
| LegacyCallbackCloneThenParse | 304.72 ns | 4,168 B | 1.00 | 1.00 |
| DirectProductionEnvelope | 39.06 ns | 320 B | 0.11 | 0.15 |
| LegacyStreamAndFinalArray | 355.59 ns | 2,096 B | 1.00 | 1.00 |

回调基准使用真实 4 KiB `PacketHeader` frame 和生产 `PacketHeader.Read`，隔离已删除的 GateManager clone；48 B 是返回 `PacketHeader` 引用对象。envelope 基准直接调用生产 `GateOutputEnvelope`，320 B 是 292 B 结果数组含对象头/对齐后的唯一 owned allocation。旧 envelope 还包含 stream、writer、扩容 backing buffer、两个 `GetBuffer` 结果和最终数组。

## 当时未完成边界

- GameGate→GameSvr 仍为 `BeginReceive`/`BeginSend`，没有统一 SAEA/Pipelines。
- 本报告提交时 APM datagram copy 和真实跨 callback remainder 仍待处理；现已由 ADR-0105/0106 的 SAEA borrowed callback 与统一 pool lease 关闭默认内部链缺口。
- 在该提交中，内部 TCP 线上仍只有 20 B header 的 `PackLength`，4 B prefix 仍在 socket 前被消费；该缺口现已由 ADR-0104 解决。
- GameGate 三个 Channel 仍无界；世界命令缓冲关闭时仍可能在 Socket callback 执行世界逻辑。
- per-recipient 最终客户端 wire、慢客户端策略、拥塞合并、恶意包/连接风暴压测尚未完成。

因此只勾选“审计并逐项消除不必要复制”，后续 Phase 2 条目保持未勾选。

## 验证命令

```powershell
dotnet test .\GameSvr.ScriptCompatibilityTests\GameSvr.ScriptCompatibilityTests.csproj `
  -c Release --filter 'FullyQualifiedName~Phase2NetworkCopyAcceptanceTests|FullyQualifiedName~Phase2NetworkFlowInventoryTests'

dotnet run --project .\Performance\Benchmarks\Performance.Benchmarks.csproj `
  -c Release --no-build -- --filter '*Phase2*CopyBenchmarks*' --job short
```

## 完整验证

- Phase 2 网络链路清单与复制专项：11/11 通过（链路 3、复制差分/所有权 8）。
- Robot.Core：128/128 通过。
- GameSvr.Simulation：135/135 通过。
- GameSvr.ScriptCompatibility：2,135/2,135 通过。
- `LyoMir2.sln` Release：0 warning / 0 error。
- JSON 严格解析、严格 UTF-8、BOM/U+FFFD、Markdown/Mermaid 围栏、`git diff --check` 与禁改目录差异审计：通过。
