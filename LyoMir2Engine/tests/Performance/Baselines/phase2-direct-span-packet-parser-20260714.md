# Phase 2 内部逻辑包直接 Span 解析验证报告

- 日期：2026-07-14
- 对照基线提交：`ded1d670`（Phase 2 池化接收状态机迁移）
- 配置：Release，Windows 11 10.0.26200.8655，Intel Core i9-9900（8C/16T），.NET 8.0.28，X64 RyuJIT，Concurrent Workstation GC
- 设计：`docs/Architecture/ADR/ADR-0107-phase2-direct-span-logical-packet-parser.md`
- 清单：`docs/Architecture/Inventories/GameClientGateGameSvrNetworkFlow.json` schema 6

> 后续状态（2026-07-15）：ADR-0110 已把当前清单升级到 schema 9；本报告的 parser 数据不变。GameGate 每接收者异步正文租约和最终 client wire 仍存在，但已受连接级消息/字节、最大帧和积压年龄硬限制，最终发送支持部分发送续发。

## 完成范围

| 范围 | 结果 |
| --- | --- |
| 共享 parser | GameGate 与 GameSvr 默认长度前缀路径统一调用 `InternalGatewayLogicalPacketParser.Consume(ReadOnlySpan<byte>, ...)` |
| header | 20 B header 读为只读值类型，不再按读取创建 `PacketHeader` class |
| 完整验证 | 先验证整个 payload，再执行 handler；非法尾包不会部分执行前包 |
| 临时数组 | parser 源码无 `new byte[]`、`ToArray()`、stream 或 block copy；预热后 10,000×16 包为当前线程 0 B |
| 异步所有权 | `GM_DATA` 跨 `_sendMsgList` 时复制一次到最大 4,194,284 B 的 cleared ArrayPool lease |
| 消费 | `ClientSession` 直接消费 pooled body Span，只创建最终客户端 wire 数组 |
| 终止路径 | 正常、无会话、异常、写拒绝、Stop/drain 均归还；rent/return/outstanding/peak 可观测 |
| 回滚 | framing legacy 继续使用旧 raw-header parser 和 owned body array |

## 行为门禁

`Phase2DirectSpanPacketParserTests` 共有 11 个执行实例：

1. 同一 payload 的正长度、负长度和空正文按序借用并保持字段/内容一致。
2. 后置非法 PacketCode 在任何 handler 执行前拒绝整个 payload。
3. 拒绝 `int.MinValue`、正文截断、逻辑包上限和尾部残字节。
4. handler 拒绝后不继续分派后续已验证包。
5. 10,000 次、每次 16 包的预热后 parser 当前线程分配为 0 B。
6. 默认 GameGate 正长度正文进入 pooled lease，长度、内容、peak 和租还一致。
7. 默认 GameGate 负长度正文同样保持有符号语义并归还。
8. Stop/drain 归还所有排队 lease，停止后写入拒绝也即时归还。
9. legacy 回滚保持 owned body，不使用 pooled message buffer。
10. GameSvr payload 的非法尾包不会先设置前置 `GM_CHECKCLIENT` 状态，并 fault/断开。
11. 源码审计固定共享 parser、Span consumer、ArrayPool 清零归还和 legacy 边界，拒绝旧 `msgBuff` 临时数组。

## 性能对照

工作负载：一个连续内部 payload，包含 64 个 `GM_DATA` 逻辑包，每包 20 B header + 256 B body。旧基准冻结迁移前双遍 `PacketHeader.Read` class 物化和每包 body `ToArray()`；新基准执行生产共享值类型 parser。两者都先验证完整 payload，再读取相同字段、正文首尾字节和长度形成 checksum。

ShortRun 方向检查：旧 `3.402 us / 24,064 B`，新 `1.447 us / 0 B`。只有 3 次迭代，不作为最终结论。

正式 MediumRun：

| 方法 | Mean | Error（99.9% CI 半宽） | StdDev | 99.9% CI | Gen0/1k | Allocated |
| --- | ---: | ---: | ---: | ---: | ---: | ---: |
| `LegacyClassHeaderAndPerPacketBodyArray` | 3.133 us | 0.2559 us | 0.3670 us | 2.877～3.389 us | 2.8763 | 24,064 B |
| `DirectSpanValueParser` | 1.445 us | 0.0092 us | 0.0128 us | 1.436～1.454 us | 0 | 0 B |

新 parser 本轮均值约下降 53.9%，隔离工作负载分配下降 100%，99.9% 区间完全分离。BenchmarkDotNet 从新路径移除 3 个高 outlier；旧路径 MValue 2.17，显示轻微多峰，但旧区间下界仍高于新区间上界。基准不包含异步 pooled wrapper/lease、Channel、最终 wire 编码或 Socket，因此不能外推端到端延迟与整服吞吐。

## 清单变化

- schema 5 → 6，新增 `logicalPacketParser` 的输入、值类型 header、完整验证顺序、最大 pooled body、legacy ownership 和指标契约。
- `OUT-06` 固定默认 parser borrowed Span + 异步 pooled lease，`OUT-07` 固定消费者直接借用 message payload Span。
- `CP-OUT-06` 从 retained 改为 optimized：跨线程必要 copy 保留，但 exact temporary array 改为 cleared bounded pool lease。
- 17 个复制点变为 retained 8、optimized 3、removed 6；known gaps 仍为 7 项，没有把无界 Channel 或最终 wire 数组隐藏为已完成。

## 未完成边界

- GameGate 客户端入站、服务端消息和客户端发送 Channel 仍无界；pooled lease 可能在积压期间长期占用 bucket。
- `GatewayServerMessage` 仍是每异步消息一个小型托管 wrapper，本项只消除逐包临时 body 数组。
- GameSvr Socket callback 仍直接进入 GateService，Feature Flag 回退仍可能在网络线程执行世界逻辑。
- 最终 `#...!` 客户端 wire 仍按接收者创建数组并进入无界 SendQueue。
- 未执行慢客户端、连接风暴、真实跨进程恶意流量、长稳与重连压力。

因此本项只证明默认内部逻辑 parser 直接消费 Span 且不按包创建临时数组，并把真实异步所有权显式收口为可清零归还的 lease；不声明全链路零复制、背压、共享广播或网络线程隔离已经完成。
