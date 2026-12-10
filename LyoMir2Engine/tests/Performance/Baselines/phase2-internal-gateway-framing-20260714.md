# Phase 2 内部长度前缀帧与缓冲所有权验证报告

- 日期：2026-07-14
- 候选基线提交：`cb1f4a8d`
- 配置：Release，Windows 11 10.0.26200.8655，Intel Core i9-9900（8C/16T），.NET 8.0.28，X64 RyuJIT，Concurrent Workstation GC
- 设计：`docs/Architecture/ADR/ADR-0104-phase2-internal-length-prefixed-framing.md`
- 清单：`docs/Architecture/Inventories/GameClientGateGameSvrNetworkFlow.json` schema 3

> 后续状态（2026-07-14）：共享主动连接、池化接收和逻辑 parser 默认路径已由 ADR-0105/0106/0107 迁移到 SAEA + borrowed/pool state machine + direct Span parser，机器清单升为 schema 6。本文的 APM、owned remainder 描述和数据是 framing 完成时的历史快照；长度前缀发送数组仍因 SAEA 部分发送的异步所有权逐 frame 保留，当前 transport/receive/parser 对照见 `phase2-saea-client-transport-20260714.md`、`phase2-pooled-receive-state-machine-20260714.md`、`phase2-direct-span-packet-parser-20260714.md`。

## 完成范围

| 范围 | 完成结果 |
| --- | --- |
| 客户端协议 | `#...!` 首尾定界、编码和 ClientPacket 语义不变；吃药限速响应修回复客户端队列 |
| 内部线上格式 | 默认 `4 B little-endian payload length + one or more legacy logical frames` |
| 长度边界 | payload 20 B～4 MiB；截断、零、负数、过小和超限有明确状态 |
| GameGate 上行 | 每连接固定模式；默认创建 APM 独占 transport 数组，legacy 复用逻辑帧 |
| GameSvr 入站 | 借用 SAEA Span 切 transport frame；ADR-0106 后跨 callback remainder 使用有界清零 pool lease |
| GameSvr 下行 | 复用既有 aggregate envelope，默认从 offset 0 发送；legacy 只发送 payload |
| GameGate 下行 | 先切 transport frame，再验证一个或多个逻辑帧；异步 `GM_DATA` body 独占 |
| 控制帧 | 心跳、接收确认、用户索引响应和 GateManager 检查包都遵循相同 framing mode |
| 回滚 | `LYOMIR2_INTERNAL_GATEWAY_FRAMING=legacy/0/false/off` 双端保留旧裸帧路径 |
| 机器清单 | schema 3，删除已解决 `GAP-07`，新增上行包装所有权站点 `CP-IN-07` |

## 帧与所有权契约

```text
transport frame
  4 B payload length (little-endian, 20 B..4 MiB)
  payload
    20 B PacketHeader + abs(PackLength) body
    [optional additional logical frames]
```

writer 返回 owned `byte[]`，调用方可交给异步发送；reader 返回 borrowed `ReadOnlySpan<byte>`，不得越过输入 Span 生命周期。连接创建后模式固定。默认下行直接发送 GameSvr 既有 envelope，legacy 通过 `SelectSocketFrame` 选择其 payload；两条路径都先验证 envelope 声明长度与实际长度一致。

当前结构化清单共 17 个复制/物化站点：上一项 16 个历史站点的 retained 10、optimized 3、removed 3 结论不变；新增 `CP-IN-07` 后总计 retained 11、optimized 3、removed 3。新增分配不是“冗余复制已消失”的回退，而是旧 APM 跨调用生命周期所需的明确所有权，下一项现代 Socket/池化状态机必须以 lease 取代后才能移除。

## 行为门禁

- `CreateOwnedFrame` 后修改源逻辑数组不会改变 transport frame；读出的 payload 与原始逻辑帧逐字节一致。
- reader 对完整 frame 之前的每个字节长度均返回 `NeedMoreData`，并能依次读取同一 callback 内连续两个 transport frame。
- `int.MinValue`、`-1`、`0`、19 B 和 4 MiB + 1 均被拒绝；writer 同样拒绝小于 20 B 的 payload。
- GameSvr 与 GameGate 分别遍历完整 frame 的每个跨 callback 切分点，第二段到达后执行心跳语义且 remainder 归零。
- GameSvr 与 GameGate legacy 模式都继续消费裸 20 B header；默认/legacy 发送选择分别逐字节等于完整 envelope/逻辑 payload。
- GameSvr 批量输出和三个直发控制入口均使用同一 mode；`GM_TEST` 现为 prefix 120、总长 124 B 的合法 frame。
- 客户端吃药限速响应构造正确容量的 `#...!` wire 并进入 `_sendQueue`，不再调用内部 `ClientThread.SendBuffer`。

## BenchmarkDotNet

命令：

```powershell
dotnet run --project .\Performance\Benchmarks\Performance.Benchmarks.csproj `
  -c Release --no-restore -- `
  --filter '*Phase2InternalFraming*Benchmarks*' --job short

# 本机安全软件干扰隔离子进程时，使用 BenchmarkDotNet 官方进程内工具链复跑同组：
dotnet run --project .\Performance\Benchmarks\Performance.Benchmarks.csproj `
  -c Release --no-restore -- `
  --filter '*Phase2InternalFraming*Benchmarks*' --job short --inProcess
```

BenchmarkDotNet 0.15.8；1 launch、3 warmup、3 iteration。解析组使用常规隔离进程；发送组首次隔离进程被本机安全软件干扰并丢失生成的 runtimeconfig，因此该轮无结果且未引用，随后用 BenchmarkDotNet `--inProcess` 工具链完整复跑同组新旧方法。

| 方法 | Mean | Allocated | 结论 |
| --- | ---: | ---: | --- |
| `LegacyReuseOwnedLogicalFrame` | 1.601 ns | 0 B | 旧 APM 直接复用调用方已有数组；接近计时噪声 |
| `LengthPrefixedOwnedTransportFrame` | 30.449 ns | 304 B | 256 B body 的 owned transport 包装成本 |
| `LegacyLogicalFrameParse` | 9.912 ns | 48 B | 直接读取逻辑头 |
| `LengthPrefixedTransportFrameParse` | 14.270 ns | 48 B | 先切长度 frame 再读取同一逻辑头 |

长度前缀解析增加约 4.36 ns，未增加解析分配。默认 GameGate 上行增加约 28.85 ns 和 304 B owned 数组；有效数组为 4 + 20 + 256 = 280 B，其余为托管数组头与对齐。每个 transport frame 线上固定增加 4 B。GameSvr 下行复用已有 envelope，不新增第二份 wire 数组。ShortRun 只说明 framing 的局部增量成本，不外推整服吞吐。

## 完整门禁

- Phase 2 内部 framing、网络清单与复制专项：23/23 通过（framing 12、清单 3、复制 8）。
- Robot.Core：128/128 通过。
- GameSvr.Simulation：135/135 通过。
- GameSvr.ScriptCompatibility：2,147/2,147 通过。
- `LyoMir2.sln` Release：0 warning / 0 error。
- 严格 UTF-8、原 BOM、U+FFFD、JSON、Markdown/Mermaid 围栏、禁改目录和 `git diff --check`：通过；`BenchmarkDotNet.Artifacts/` 仅为未跟踪本机产物，不提交。

## 未完成边界

- GameGate 主动连接仍为 APM `BeginReceive`/`BeginSend`，上行 transport 包装仍逐 frame 分配。
- 本报告提交时两端跨 callback remainder 仍是 owned 数组；该边界已由 ADR-0106 的 4,194,308 B 有界池化连接状态机关闭。
- GameGate 三个业务 Channel 仍无界；GameSvr 仍可能在关闭世界命令缓冲时由 Socket callback 直接执行世界逻辑。
- GameGate 客户端输出仍是单次同步 `Socket.Send`；逐接收者 client wire、共享广播、拥塞合并和连接级背压尚未治理。
- 慢客户端、恶意包、连接风暴、发送积压与重连专项压测仍属于后续 Phase 2 条目。

因此本报告对应事项只证明客户端协议保持不变、内部线上长度前缀与当时缓冲所有权契约已完整接线。现代 transport 和池化状态机随后由 ADR-0105/0106 独立完成；零复制广播、完整背压或网络线程隔离仍未完成。

## 回滚

在 GameGate 与 GameSvr 两端同时设置 `LYOMIR2_INTERNAL_GATEWAY_FRAMING=legacy` 并重启/重建连接，可回到旧裸逻辑帧。不得只切换一端；连接内也不得运行中切换。回滚不修改客户端、数据库、脚本、玩法或存档格式。
