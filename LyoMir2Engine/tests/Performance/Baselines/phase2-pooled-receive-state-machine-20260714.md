# Phase 2 池化接收状态机验证报告

> 后续状态（2026-07-14）：ADR-0107/schema 6 已让默认逻辑 parser 直接消费 Span，并把异步 `GM_DATA` exact body array 改为清零归还的有界 pool lease；本文性能数字仍只代表外层 receive 状态机。

- 日期：2026-07-14
- 对照基线提交：`462ebc57`（Phase 2 SAEA 主动连接迁移）
- 配置：Release，Windows 11 10.0.26200.8655，Intel Core i9-9900（8C/16T），.NET 8.0.28，X64 RyuJIT，Concurrent Workstation GC
- 设计：`docs/Architecture/ADR/ADR-0106-phase2-pooled-receive-state-machine.md`
- 清单：`docs/Architecture/Inventories/GameClientGateGameSvrNetworkFlow.json`（本项完成时 schema 5，当前 schema 6）

## 完成范围

| 范围 | 结果 |
| --- | --- |
| 现代 receive buffer | `IClientScoket` 的 1,024 B SAEA buffer 由 `ArrayPool<byte>.Shared` 租用，最终 completion 后清零归还；默认对象不再分配未使用 APM buffer |
| GameGate callback | 默认长度前缀连接同步借用 `ReceivedData` Span；无 owned 订阅者时不创建 datagram 数组 |
| GameSvr callback | 延续服务器 SAEA pooled segment 借用，不复制完整 callback |
| 半包 | 前缀和 payload 可在任意位置切分；只租一个 frame-sized buffer，后续片段追加，不做 exact merge 链 |
| 粘包 | 同一 callback 内连续完整 frame 直接逐个借用，不创建 tail/remainder 数组 |
| 恶意长度 | `<20`、负数、0、`>4 MiB`、`int.MinValue/int.MaxValue` 均在 payload rent 前 fault |
| 协议错误 | 非法内部 header、正文越界、尾部残字节、handler fault 均停止本字节流并断开连接 |
| 生命周期 | 完成、fault、reset、stop、dispose 全部清零有效区并归还租约；最大逻辑缓存 4,194,308 B |
| 指标 | completed、fragmented、protocol errors、rent/return、peak requested capacity 按连接累计 |
| 回滚 | framing legacy 开关恢复旧 raw-header/owned parser；transport APM 开关保持正交 |

## 行为门禁

`Phase2PooledReceiveStateMachineTests` 共 10 项：

1. 对一个合法 frame 的每个跨 callback 切分点验证半包状态、结果和清零租还。
2. 固定随机种子把三个粘连 frame 切成随机小块，顺序和内容逐项一致。
3. 六类恶意长度在 payload rent 前 fault，fault 后拒绝继续解析，显式 reset 后可恢复。
4. 非法 payload 阻断同 callback 后续粘连 frame，不发生部分执行。
5. 最大 4 MiB payload 分 64 KiB 块完成，requested capacity 恰为 4,194,308 B 且无 outstanding lease。
6. GameSvr 对非法 outer length 和非法逻辑 payload 均主动关闭 Socket。
7. src/GameGate/GameSvr 暴露 complete、fragment、protocol error 计数。
8. 真实 SAEA loopback 以 borrowed 事件接收 700 B，在没有 owned 订阅者时完整交付。
9. 源码审计固定 ArrayPool rent/return、borrowed 默认订阅、双端状态机 anchor，并拒绝旧每 completion 数组。
10. ADR、schema 5、MediumRun 数字、Feature Flag、TODO 完成项和下一项未完成边界保持一致。

既有 framing 每个切分点、多逻辑帧、legacy raw header、双端回滚测试继续通过；既有 SAEA owned ABI 和 legacy APM loopback 也继续通过，证明新增 borrowed 契约没有删除兼容事件。

## 性能对照

工作负载：一个 16 KiB transport payload，以 1 KiB callback 输入。旧方法冻结 `IClientScoket` owned datagram 加 src/GameGate/GameSvr exact remainder merge；新方法复用固定输入 Span，并让状态机只在半包期间借用 ArrayPool。两者执行相同长度前缀读取和首尾 checksum。

ShortRun 只作方向检查：旧 `12.928 us / 171,816 B`，新 `690.981 ns / 0 B`；因 3 次迭代的 99.9% 区间过宽，不作为完成结论。

正式 MediumRun：

| 方法 | Mean | Error（99.9% CI 半宽） | StdDev | 99.9% CI | Gen0/1k | Gen1/1k | Allocated |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| `LegacyOwnedDatagramAndExactFragmentMerge` | 24.816 us | 3.195 us | 4.783 us | 21.620～28.011 us | 20.5383 | 0.7324 | 171,816 B |
| `PooledBorrowedStateMachine` | 678.854 ns | 62.322 ns | 89.381 ns | 616.532～741.176 ns | 0 | 0 | 0 B |

本轮新路径均值约下降 97.3%，托管分配下降 100%，99.9% 区间完全分离。BenchmarkDotNet 从新路径移除 2 个高 outlier；旧路径分布为 multimodal（MValue 2.46），但即使取其区间下界仍远高于新路径上界。该基准隔离历史 callback/remainder 形状，不代表端到端生产延迟或满载吞吐。

## 清单变化

- schema 4 → 5，新增 `receiveStateMachine` 所有权、上限、错误动作和指标契约。
- `CP-IN-04` exact fragment merge 改为 removed；`CP-IN-05` 保留必要 copy 但改为 bounded pooled lease（optimized）。
- `CP-OUT-05` 在 GameSvr→GameGate 默认链移除 owned datagram；其他显式 owned 订阅者不伪装成已迁移。
- `CP-OUT-07` 的每 frame tail/最终 remainder array 从默认链移除。
- 17 个复制点变为 retained 9、optimized 2、removed 6；`GAP-08` 删除，known gaps 余 7 项。

## 验证结果

- Phase 2 framing、网络清单、复制、现代 transport 与池化状态机组合专项：43/43 通过，其中本项 `Phase2PooledReceiveStateMachineTests` 10/10 通过。
- 锁分类清单专项：1/1 通过；生产锁仍为 364 个站点、94 个锁组，其中必要 37 组/142 站点，本项没有新增锁。
- `Robot.Core.Tests`：128/128 通过。
- `GameSvr.Simulation.Tests`：135/135 通过。
- `GameSvr.ScriptCompatibilityTests`：2,167/2,167 通过。
- `LyoMir2.sln` Release 全量构建：0 warning、0 error。

## 未完成边界

- 本项完成时 `GM_DATA` 正文仍为异步 `_sendMsgList` 创建 owned byte array；后续 ADR-0107 已改为直接 Span parser + cleared pooled lease。
- GameGate 客户端入站以及服务端消息/客户端发送 Channel 仍无界。
- GameSvr 网络 callback 仍直接进入 GateService，配置回退仍可能直接触发世界逻辑。
- 合法最大 frame 的慢速发送时间、连接级速率和积压时间还没有治理。
- 未执行慢客户端、连接风暴、长稳、真实跨进程恶意流量和重连压力。

因此本项只证明默认内部链的接收 buffer、半包/粘包 frame 状态和协议错误边界已经池化、有界且可回滚；不声明 payload 零物化、全链路背压或网络压力事项完成。
