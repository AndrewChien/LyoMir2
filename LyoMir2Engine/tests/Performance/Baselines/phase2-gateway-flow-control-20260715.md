# Phase 2 GameGate 每连接流控验证报告

- 日期：2026-07-15
- 对照基线提交：`d56b8c09`（Phase 2 拥塞输出安全合并）
- 配置：Release，Windows 11 10.0.26200.8655，Intel Core i9-9900（8C/16T），.NET 8.0.28，X64 RyuJIT，Concurrent Workstation GC
- 设计：`docs/Architecture/ADR/ADR-0110-phase2-gateway-flow-control.md`
- 清单：`docs/Architecture/Inventories/GameClientGateGameSvrNetworkFlow.json` schema 9

## 完成范围

| 层级 | 硬边界与行为 |
| --- | --- |
| 客户端入站 | 全局 8,192 条、每连接 64 条、单帧 10,240 B；先检查和预留，后复制 borrowed SAEA Span |
| GameSvr 下行正文 | 有界 32,768 条；每连接消息/字节、全局字节、单帧和年龄限制；lease、会话代际与额度统一释放 |
| 最终客户端发送 | 每连接独立 FIFO/单异步消费者；256 条、8 MiB、全局 32,768 条/64 MiB；完整部分发送循环 |
| 积压时间 | 默认 5,000 ms，从最老排队 frame 计算；过期只断开并排空目标连接 |
| 回滚 | `LYOMIR2_GATEWAY_FLOW_CONTROL=0/false/off` 放宽连接级限制，但全局硬容量永不取消 |
| 身份隔离 | 额度和队列绑定 `TSessionInfo` 引用，不按可复用整数 ID 归并 |
| 可观测性 | 拒绝/字节/断开/过期 counter，三层入队 counter 与条数/字节 gauge；仅低基数标签 |

## 行为门禁

`Phase2GatewayFlowControlTests` 固定 16 个行为事实组：复制前拒绝超大入站帧；精确每连接额度；多连接隔离；入站和下行积压年龄；回滚仍保留全局硬上限；拒绝前不租正文；Stop/drain 清零归还；ID 重用不影响替代会话；最终发送 FIFO 与部分发送循环；慢会话不阻塞健康会话；额度拒绝和过期断开；128 条并发精确上限；64 轮固定种子额度模型；下行/最终发送最大帧；256 KiB loopback 逐字节一致且正常关闭移除状态；MeterListener 收到拒绝、字节和断开指标。第 17 项证据门禁固定 schema 9、ADR、实测安全成本、当前 TODO 已勾选以及后两项仍未完成。

清单门禁把 `IN-02/IN-03/OUT-06/OUT-07/OUT-08` 与 `TS-01/TS-07/TS-08/TS-09` 固定为有界，删除历史 `GAP-01/GAP-02/GAP-06`。复制站点仍为 retained 7、optimized 3、removed 7：`CP-IN-01` 仍是跨异步 Channel 的必要所有权复制，但移动到最大帧和双层额度检查之后。

## 性能对照

基准输入是一个 256 B payload。两组都执行一次 owned 数组复制和一次 Channel 写入/读取；新组额外执行生产 `GatewayFlowControl.TryReserve/Release` 的全局与每连接条数/字节 CAS。第一次运行因外部工具 5 秒超时被终止，不作为证据；以下只引用第二次完整 MediumRun。

| 方法 | Mean | 99.9% CI | StdDev | Allocated | 分布说明 |
| --- | ---: | ---: | ---: | ---: | --- |
| `LegacyUnboundedIngressRoundTrip` | 80.926 ns | 73.626～88.226 ns | 10.926 ns | 280 B | 多峰，MValue 2.92 |
| `BoundedPerConnectionIngressRoundTrip` | 197.473 ns | 169.967～224.979 ns | 41.170 ns | 280 B | 右偏，移除 1 个离群值 |

每次操作增加约 `116.547 ns`，新路径约为旧路径均值的 2.44 倍；托管分配保持 `280 B`，两组 99.9% 区间分离。这是固定内存、连接隔离、积压期限和确定断开策略的安全成本，不是性能提升。基准不执行真实 Socket、编码、跨进程调度或慢客户端，不外推整服吞吐、P99 或容量。

## 验证命令

```powershell
dotnet test .\GameSvr.ScriptCompatibilityTests\GameSvr.ScriptCompatibilityTests.csproj `
  -c Release --no-restore --nologo `
  --filter 'FullyQualifiedName~Phase2GatewayFlowControlTests'

dotnet run --project .\Performance\Benchmarks\Performance.Benchmarks.csproj `
  -c Release --no-build -- `
  --filter '*Phase2GatewayFlowControlBenchmarks*' `
  --job medium
```

## 未完成边界

- GameSvr 网络 callback 仍可能直接进入 `GateService`，世界命令缓冲回滚路径仍可能直接执行世界逻辑。
- 每接收者最终 client wire 数组仍存在；本项只让它的数量、字节、年龄和发送生命周期有界。
- 慢客户端、恶意包、连接风暴、发送积压和重连压力测试仍需单独完成。

因此本项只关闭“限制每连接入站命令、出站字节、最大帧和积压时间，实施背压与断开策略”，不提前勾选后两项网络 TODO。

## 完整验证

- GameGate 流控专项：17/17 通过。
- Phase 2 framing、清单、复制、transport、状态机、parser、共享广播、拥塞合并与流控组合：99/99 通过。
- 锁分类：1/1 通过，机器清单为 372 个生产锁站点、95 个组；新增 7 个每连接短临界区的 Socket await 均在锁外。
- Robot.Core：128/128 通过。
- GameSvr.Simulation：135/135 通过。
- GameSvr.ScriptCompatibility：2,223/2,223 通过。
- `LyoMir2.sln` Release：0 warning / 0 error。
- JSON、Markdown、UTF-8/BOM/U+FFFD/CRCRLF、`git diff --check` 与两个禁改目录差异审计：通过。
