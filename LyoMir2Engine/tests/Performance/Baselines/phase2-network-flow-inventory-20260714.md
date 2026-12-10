# Phase 2 客户端 → GameGate → GameSvr 网络全链路清单

- 日期：2026-07-14
- 候选工作树基线：`f5b211d7`
- 机器可读清单：`docs/Architecture/Inventories/GameClientGateGameSvrNetworkFlow.json`
- 范围：游戏客户端进入 GameGate 后到 GameSvr 世界线程，再沿原路输出到游戏客户端

本文是**现状图，不是目标架构**。它完整记录当前活动游戏链的正常收发、会话控制、托管复制和线程/阶段切换，用作 Phase 2 后续逐项迁移的事实基线。内部 framing、共享主动连接 transport、池化接收、直接 Span 逻辑 parser、共享只读广播、GameSvr 拥塞输出安全合并、GameGate 每连接流控和 GameSvr 网络线程隔离迁移后，同一清单升级为 schema 10，以 `retained`、`optimized`、`removed` 保留历史站点和当前证据，并记录默认线上长度前缀、SAEA transport、两级有界接收边界、pool lease、scatter/gather、保守合并、连接代际额度和异步部分发送契约。LoginGate→LoginSvr、SelGate→DBSvr 与 RobotSvr 独立协议宿主不通向 GameSvr，不在本链路范围。

## 全链路图

```mermaid
flowchart LR
    subgraph Client["游戏客户端进程"]
        COut["客户端 #...! 编码发送"]
        CIn["客户端 #...! 解码接收"]
    end
    subgraph GateIo["GameGate Socket I/O 回调"]
        GClientRx["IN-01 / IN-02\n客户端 SAEA 接收"]
        GServerTx["IN-05\nSAEA SendAsync 泵到 GameSvr"]
        GServerRx["OUT-05 / OUT-06\nSAEA ReceiveAsync 回调"]
    end
    subgraph GateWorkers["GameGate ThreadPool 消费者"]
        GDecode["IN-03 / IN-04\n客户端解码与内部帧构造"]
        GEncode["OUT-07\n服务端帧转客户端线格式"]
        GClientTx["OUT-08\n每连接异步部分发送循环"]
    end
    subgraph ServerIo["GameSvr Socket I/O 回调"]
        SReceive["IN-06 / IN-07\n池化接收段复制并入队"]
    end
    subgraph ServerParse["GameSvr 单接收消费者"]
        SParse["IN-08\n内部帧解析与世界输入入队"]
    end
    subgraph World["GameSvr 固定 Tick 世界线程"]
        WInput["IN-09\nInputs 阶段执行命令"]
        WLogic["世界逻辑阶段"]
        WOutput["OUT-01 / OUT-02\nOutputs 阶段共享正文与元数据"]
    end
    subgraph ServerSend["GameSvr 每 Gate 发送消费者"]
        SSend["OUT-03 / OUT-04\n有界租约队列、向量 SendAsync"]
    end

    COut -->|"WIRE-01 客户端线协议"| GClientRx
    GClientRx -->|"TS-01 有界 Channel / 每连接额度"| GDecode
    GDecode --> GServerTx
    GServerTx -->|"WIRE-02 内部 TCP 字节流 / TS-02"| SReceive
    SReceive -->|"TS-03 有界池化接收队列"| SParse
    SParse -->|"TS-10 有界 WorldCommandBuffer"| WInput
    WInput --> WLogic
    WLogic -->|"TS-04 同线程阶段边界"| WOutput
    WOutput -->|"WIRE-03 长度 envelope"| SSend
    SSend -->|"WIRE-02 / TS-06"| GServerRx
    GServerRx -->|"TS-07 有界 Channel / 每连接额度"| GEncode
    GEncode -->|"TS-08 每连接有界 FIFO"| GClientTx
    GClientTx -->|"WIRE-01 / TS-09"| CIn
```

## 入站路径

| ID | 执行位置 | 当前动作与所有权 | 队列/边界 |
| --- | --- | --- | --- |
| `IN-01` | GameGate Socket I/O completion | `ISocketServer.ProcessReceive` 暴露池化 `AsyncUserToken.ReceiveBuffer` 借用段，回调返回后同一段继续接收 | SAEA 池有界，无队列 |
| `IN-02` | 同一 I/O 回调 | 先检查 10,240 B 最大帧并预留全局/每连接条数与字节，再把 borrowed Span 复制为 owned 数组；拒绝路径不分配 | `ServerManager._reviceMsgList` 全局 8,192 条、每连接默认 64 条 |
| `IN-03` | GameGate ThreadPool Channel 消费者 | 队列项携带原 `TSessionInfo` 代际；处理、过期、异常和 Stop 均向同一对象归还额度 | 有界 Channel 出队，默认 5 秒最大年龄 |
| `IN-04` | 同一消费者 | 防攻击/限速、`#...!` 解码、生成 20 B `PacketHeader` + 12 B `ClientPacket` + 尾部的 owned 逻辑帧 | 直接调用 `ClientThread.SendBuffer` |
| `IN-05` | 同一消费者发起，SAEA completion 续发 | 默认以 `CreateOwnedFrame` 创建 4 B 小端长度前缀 + 逻辑帧的独占 transport 数组，由串行 `SendAsync(SocketAsyncEventArgs)` 泵完整发送后释放引用；legacy APM 复用逻辑帧 | 每连接最多 1,024 个数组、含活动发送最多 16 MiB；超限报错并断开 |
| `IN-06` | GameSvr Socket I/O completion | 共享 `ISocketServer` 再次提供池化接收段 | SAEA 池有界，无队列 |
| `IN-07` | 同一 I/O 回调 | 先预留全局 64 MiB 字节额度，再把借用段复制进清零 pool lease；队列项绑定原 `GateService` 实例，拒绝只断开该 Gate | `GameGateReceiveQueue<GateService>` 4,096 条与 64 MiB 双硬上限 |
| `IN-08` | 单一异步接收消费者 | `GateService` 处理半包/粘包，Span 读头与正文，物化 `ClientPacket` 和 payload 字符串 | 玩家消息无条件写入有界 `WorldCommandBuffer._inputs` |
| `IN-09` | GameSvr 专用世界线程 | 固定 Tick Inputs 阶段 Drain，校验 Session 后调用 `ProcessUserMessage` | 单写者世界逻辑 |

`LYOMIR2_WORLD_COMMAND_BUFFERS=0/false/off` 仍可控制旧输出回滚，但不再允许玩家网络输入绕过 `WorldCommandBuffer`。Socket I/O 回调只取得独立池化所有权并入队，解析消费者只把玩家命令提交到世界输入队列；`ProcessUserMessage` 仅由固定 Tick 的 `DrainWorldInputs` 调用。

## 出站路径

| ID | 执行位置 | 当前动作与所有权 | 队列/边界 |
| --- | --- | --- | --- |
| `OUT-01` | GameSvr 世界线程 | `TPlayObject.SendSocket` 优先进入 Tick 共享 payload；结构化 payload 携带主体 ID，只有五协议白名单可在拥塞时合并；不支持或关闭时由 `GateOutputEnvelope` 一次精确分配 fallback envelope | 有界固定槽 `WorldCommandBuffer`；关键消息最终失败同步回退 |
| `OUT-02` | 同一世界线程 Outputs 阶段 | 固定槽按全局 FIFO 排空；拥塞替换的最新同 key 状态已移到队尾并取得新序号。`WorldOutputBatcher` flush 只池化 4 B prefix、每接收者 header 和 output 引用，正文继续引用 canonical body | 完整 wire bytes 仍有界计费；这是同线程阶段边界 |
| `OUT-03` | 同一世界线程 | `GateService.HandleSharedSendBatch` 把共享批所有权直接转给 SendQueue；raw/control `HandleSendBuffer` 仍复制进连续池化租约 | 入队成功才转移；拒绝/丢弃/异常释放并按既有策略关闭 |
| `OUT-04` | GameSvr 每 Gate ThreadPool 消费者 | 共享批以最多 16 个 `ArraySegment` 循环 `Socket.SendAsync`；对齐窗口为 8 组 header/body，部分发送可从段内跨窗口推进；连续消息仍可小包聚合 | 两类租约都持有到真实发送完成/失败/Stop/drain 后清零归还 |
| `OUT-05` | GameGate SAEA receive completion | `IClientScoket` 的 pooled receive args 通过同步 `ReceivedData` 把 borrowed Span 交给 GameGate；没有 owned 订阅者时不复制 datagram | 旧 `ReceivedDatagram` ABI 仅供显式兼容调用方 |
| `OUT-06` | 同一 SAEA 回调 | parser 借用 Span；目标会话和双层额度接纳后才租 cleared pool body，消息持有精确 `TSessionInfo` 代际、入队时间和额度 | `_sendMsgList` 全局 32,768 条，并受每连接消息/字节、全局字节、最大帧和年龄约束 |
| `OUT-07` | GameGate ThreadPool Channel 消费者 | `ProcessSvrData` 借用 message payload Span 创建最终 `#...!` 数组；成功后转移到目标代际独立 FIFO，所有终止路径归还 body lease | 每连接默认 256 条/8 MiB；全局 32,768 条/64 MiB |
| `OUT-08` | 每连接异步单消费者 | `Socket.SendAsync` 循环处理部分发送，直到完整 frame 结束；超时取最老 frame 剩余寿命 | 每连接 FIFO，慢连接与其他连接并行隔离，过期/失败断开并排空目标连接 |

## 线协议边界

| ID | 边界 | 当前格式 | 长度语义 |
| --- | --- | --- | --- |
| `WIRE-01` | 客户端 ↔ GameGate | `#` + 编码的 12 B `ClientPacket` + 可选正文 + `!` | 线上没有二进制长度前缀，依赖定界与编码规则 |
| `WIRE-02` | GameGate ↔ GameSvr | 4 B 小端 payload length + 一个或多个 20 B `PacketHeader` + `abs(PackLength)` 正文 | 默认前缀真实进入 TCP；payload 为 20 B～4 MiB，内部逻辑头继续保留正负正文语义 |
| `WIRE-03` | GameSvr 世界输出 → `GateService` | 逻辑上仍为 4 B 小端 aggregate 长度 + 一个或多个内部逻辑帧；共享广播以 prefix/header/body 向量段表示 | 默认完整 envelope 进入 TCP；仅 `LYOMIR2_INTERNAL_GATEWAY_FRAMING=legacy/0/false/off` 时跳过前缀 |

客户端 `#...!` 线协议完全未改。连接创建时固定 `LYOMIR2_INTERNAL_GATEWAY_FRAMING` 模式，默认 `length-prefixed`，避免运行中环境变量变化让同一 TCP 连接混用协议；显式 legacy 值提供双端回滚。`CreateOwnedFrame` 返回调用方独占数组，`TryReadFrame` 返回的 payload 只在输入 Span 生命周期内借用。共享广播默认由 `LYOMIR2_BROADCAST_BATCHING` 启用；同一个 canonical body 被多个观察者 segment 引用，Windows 每次最多发送 16 段，对齐窗口为 8 组 header/body，完整逻辑字节和顺序不变。

## 托管复制清单

| ID | 状态 | 当前结论 |
| --- | --- | --- |
| `CP-IN-01` | retained | GameGate SAEA 借用段跨有界异步 Channel，仍需独立 owned 数组；最大帧和双层额度先于复制，拒绝不分配 |
| `CP-IN-02` | retained | 客户端定界编码协议转换为内部二进制协议的最终 owned frame |
| `CP-IN-03` | optimized | SAEA 借用段跨真实异步边界必须复制；先预留 64 MiB 字节额度，再进入清零归还的 pool lease，不创建 exact callback 数组 |
| `CP-IN-04` | removed | 默认状态机追加到单个 frame-sized pool lease，不再按 callback 分配 exact merged array |
| `CP-IN-05` | optimized | 半帧跨 callback 的必要 copy 保留，但目标是有界、清零并归还的 ArrayPool lease |
| `CP-IN-06` | optimized | GameGate 控制/数据逻辑帧保留 owned array，移除 `GetBuffer` 头数组与两次 `BlockCopy` |
| `CP-IN-07` | retained | 默认 SAEA 发送泵跨 `SendBuffer` 返回、部分发送和异步 completion 持有长度前缀 transport 数组；后续池化 lease 才可消除或复用该分配 |
| `CP-OUT-01` | retained | 每 Tick 唯一 key 只创建一份 canonical 共享 body，不是每观察者复制 |
| `CP-OUT-02` | removed | `SharedGateSendBatch` 只写池化 prefix/header，所有观察者正文段直接引用 canonical body；output 引用租约跨异步发送保活 |
| `CP-OUT-03` | retained | raw/control 仍需跨线程连续租约；共享批则直接转移元数据/引用租约，不执行此 copy |
| `CP-OUT-04` | retained | raw/control 的可选连续聚合仍用一次池化 copy 换系统调用；共享批不进入该聚合 |
| `CP-OUT-05` | removed | GameGate 默认内部链订阅同步 borrowed 事件，不再创建 callback datagram；其他显式 owned 订阅者继续兼容 |
| `CP-OUT-06` | optimized | `GM_DATA` 跨异步 Channel 的必要 copy 保留，但 exact 临时数组改为有硬上限、清零归还的 ArrayPool lease；legacy 回滚仍 owned |
| `CP-OUT-07` | removed | 粘连完整 frame 直接从 callback Span 逐个消费，真实半包进入 pool lease，不再创建/压缩 tail array |
| `CP-OUT-08` | retained | `#...!` 是交给异步客户端发送队列的最终 client wire 数组 |
| `CP-OUT-09` | removed | fallback 由 `GateOutputEnvelope` 一次数组分配直接写 prefix/header/packet/payload |
| `CP-CTL-01` | removed | `GM_TEST` 补齐 88 B padding，成为 prefix 120、总长 124 B 的合法 envelope，仍不经过 stream 与最终二次复制 |

固定的 17 个站点现为 retained 7、optimized 4、removed 6。机器清单为每项保存 `reason` 和当前 `anchor`，可唯一定位的旧 anchor 继续反向断言不存在。`CP-IN-03` 因新增异步边界从 removed 调整为 optimized，但使用池化租约且稳态 0 B；GameSvr 广播不再做逐观察者 canonical body copy，GameGate 仍创建最终 client wire。详细成本另见 `phase2-gateway-flow-control-20260715.md` 与 `phase2-network-thread-isolation-20260715.md`。

## 线程与阶段边界

| ID | From → To | 机制 | 有界性/结论 |
| --- | --- | --- | --- |
| `TS-01` | GameGate I/O callback → 入站消费者 | `_reviceMsgList` | 全局/每连接有界，真实线程切换 |
| `TS-02` | GameGate 入站消费者 → GameSvr I/O callback | GameGate SAEA Send + TCP + GameSvr SAEA Receive | 跨进程/线程 |
| `TS-03` | GameSvr I/O callback → 接收解析消费者 | `GameGateReceiveQueue<GateService>` | 4,096 条/64 MiB 有界，真实线程切换 |
| `TS-10` | 接收解析消费者 → 世界线程 | `WorldCommandBuffer._inputs` | 有界，真实线程切换；回滚开关不得绕过 |
| `TS-04` | 世界逻辑阶段 → Outputs 阶段 | `WorldCommandBuffer` 固定输出槽 | 条数/字节有界、拥塞合并可回滚，但仍是同一专用线程的阶段切换 |
| `TS-05` | 世界线程 → 每 Gate 发送消费者 | GameSvr `SendQueue` | 有界，真实线程切换 |
| `TS-06` | GameSvr 发送消费者 → GameGate SAEA callback | GameSvr SendAsync + TCP + GameGate SAEA ReceiveAsync | 跨进程/线程 |
| `TS-07` | GameGate SAEA callback → 服务端消息消费者 | `_sendMsgList` | 全局/每连接有界，真实线程切换 |
| `TS-08` | 服务端消息消费者 → 客户端发送消费者 | 每连接 FIFO + 异步单消费者 | 条数/字节/年龄有界，真实线程切换 |
| `TS-09` | 客户端发送消费者 → 游戏客户端 | 可取消 `Socket.SendAsync` 部分发送循环 | 跨进程，完整帧发送或断开 |

## 会话与控制路径

| ID | 事件 | 路径 |
| --- | --- | --- |
| `CTL-01` | 客户端连接 | GameGate SAEA accept → 分配 Session → `UserEnter` 发送 `GM_OPEN` |
| `CTL-02` | GameSvr 建立 Gate 用户 | `GM_OPEN` → `OpenNewUser` → 绑定 Socket/SocketIdx |
| `CTL-03` | 客户端断开 | GameGate 回调加入 `_waitCloseList` → TimedService 延迟发送 `GM_CLOSE` |
| `CTL-04` | Gate 心跳 | TimedService 发送 `GM_CHECKCLIENT`，GameSvr 设置 `boSendKeepAlive` 并回应检查包 |
| `CTL-05` | 用户索引回传 | GameSvr `GM_SERVERUSERINDEX` → GameGate 更新 `m_nSvrListIdx`，后续入站头携带该索引 |

## 未完成边界

| ID | 已确认现状 | 对应后续工作 |
| --- | --- | --- |
| `GAP-10` | GameSvr 已消除逐观察者 canonical body copy；GameGate 仍按接收者取得异步正文 lease 并创建客户端 wire 数组 | 异步正文所有权与最终编码复用 |

历史 `GAP-07` 已由 framing 关闭，`GAP-03/GAP-08` 分别由 SAEA transport 和池化状态机关闭；schema 9 以有界双层额度、连接代际隔离和异步部分发送循环关闭 `GAP-01/GAP-02/GAP-06`；schema 10 再以真实有界池化接收队列和不可回滚的玩家输入隔离关闭 `GAP-04/GAP-05/GAP-09`。当前只保留 1 项。本报告不声明“所有网络迁移已完成”或“零复制已完成”。

## 自动门禁

`Phase2NetworkFlowInventoryTests` 解析 JSON，检查所有 ID、生产 anchor、复制状态和旧 anchor；schema 10 还逐项对照接收队列 4,096 条/64 MiB/4,194,308 B 硬上限、`GateService` 代际身份、玩家输入不可绕过策略、停机排空和 6 个接收隔离指标，并反向拒绝 Socket callback 与世界输入直执 gap。

验证命令：

```powershell
dotnet test .\GameSvr.ScriptCompatibilityTests\GameSvr.ScriptCompatibilityTests.csproj `
  -c Release --filter 'FullyQualifiedName~Phase2NetworkFlowInventoryTests'
```

任何网络重构改变 anchor、所有权或线程边界时，该测试会先失败；提交者必须同步更新实现、JSON 清单、图和对应后续 TODO，不能只修改图绕过事实核对。

## 完整验证

- Phase 2 内部 framing、网络清单、复制、现代 transport、池化状态机、Span parser、共享广播、拥塞合并、GameGate 流控与 GameSvr 网络线程隔离组合专项：117/117 通过。
- Robot.Core：128/128 通过。
- GameSvr.Simulation：135/135 通过。
- GameSvr.ScriptCompatibility：2,241/2,241 通过。
- `LyoMir2.sln` Release：0 warning / 0 error。
- JSON 严格解析、UTF-8/BOM、U+FFFD、Markdown/Mermaid 围栏、`git diff --check` 和两个禁改对照目录差异审计：通过。

初始图谱项本身没有修改生产行为；schema 2～8 依次固定复制、framing、SAEA transport、池化接收、Span parser、共享广播和拥塞合并，schema 9 固定 GameGate 三层有界队列、每连接额度、积压年龄、代际隔离与异步部分发送循环，当前 schema 10 固定 GameSvr callback → parser → world 的两级有界线程边界。以后每消除一个复制点或改变一个线程边界，仍必须更新同一份结构化清单和对应证据。
