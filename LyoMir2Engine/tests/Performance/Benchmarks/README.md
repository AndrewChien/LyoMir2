# 性能微基准与专项评估

常规 BenchmarkDotNet 基准：

```powershell
dotnet run --project .\Performance\Benchmarks\Performance.Benchmarks.csproj -c Release -- --filter "*HotPathBenchmarks*"
```

机器人配置回滚快照复制对照：

```powershell
dotnet run --project .\Performance\Benchmarks\Performance.Benchmarks.csproj `
  -c Release --no-restore -- `
  --filter "*RobotSnapshotCloneBenchmarks*" `
  --job short
```

机器人冷配置到热快照的集合布局对照：

```powershell
dotnet run --project .\Performance\Benchmarks\Performance.Benchmarks.csproj `
  -c Release --no-restore -- `
  --filter "*CompactCollectionBenchmarks*" `
  --job short
```

Vector/AVX2 布局成本专项：

```powershell
dotnet run --project .\Performance\Benchmarks\Performance.Benchmarks.csproj `
  -c Release -- `
  --vector-evaluation `
  --output .\Performance\Results\vectorization-evaluation-20260714.json
```

专项先校验标量、`Vector<int>`、AVX2 的完整输出，再比较理想 SoA kernel 与包含 AoS→SoA 打包的端到端路径。AVX2 仅在 `Avx2.IsSupported` 时执行，项目禁止 unsafe。报告用于决定候选资格，不直接修改生产热路径。

Source Generator 候选专项：

```powershell
dotnet run --project .\Performance\Benchmarks\Performance.Benchmarks.csproj `
  -c Release -- `
  --source-generator-evaluation `
  --output .\Performance\Results\source-generator-evaluation-20260714.json
```

专项以真实 `ClientPacket.GetBuffer()` 和 `MethodInfo.Invoke` 为基线，对比手写 generated-shape array/Span codec 与强类型委托，并盘点缓存 ECS 查询和动态脚本模块边界。代理结果只用于决定 Source Generator 候选资格，不代表已经创建 Analyzer 或接入生产。

Phase 2 网络复制对照：

```powershell
dotnet run --project .\Performance\Benchmarks\Performance.Benchmarks.csproj `
  -c Release --no-build -- `
  --filter '*Phase2*CopyBenchmarks*' `
  --job short
```

`Phase2CallbackCopyBenchmarks` 用真实 4 KiB header frame 与生产 `PacketHeader.Read` 隔离 GateManager 旧整段 callback clone；`Phase2EnvelopeCopyBenchmarks` 直接比较冻结的 stream writer 与生产 `GateOutputEnvelope`。两组均同时记录 Mean 和 managed allocation，不能替代后续真实慢客户端、粘包或连接风暴压测。

Phase 2 内部长度前缀增量成本：

```powershell
dotnet run --project .\Performance\Benchmarks\Performance.Benchmarks.csproj `
  -c Release --no-restore -- `
  --filter '*Phase2InternalFraming*Benchmarks*' `
  --job short --inProcess
```

`Phase2InternalFramingSendBenchmarks` 隔离 GameGate 在旧 APM 所有权约束下创建 4 B 前缀 transport 数组的增量分配；`Phase2InternalFramingParseBenchmarks` 比较旧逻辑头直读与长度前缀切帧再读头。两组只度量内部 framing 成本；现代 Socket 和池化 remainder 后续已有独立基准，全链路压力测试仍未包含。

Phase 2 共享主动连接 transport 对照：

```powershell
dotnet run --project .\Performance\Benchmarks\Performance.Benchmarks.csproj `
  -c Release --no-restore -- `
  --filter '*Phase2ClientSocketTransportBenchmarks*' `
  --job medium --inProcess
```

基准在两组独立 loopback TCP 连接上顺序执行 256 B request/echo，比较 legacy APM 与生产 SAEA 的相同 owned-datagram 上层契约。最终 MediumRun 为 APM `99.80 us / 1,215 B`、无锁 SAEA `81.08 us / 736 B`；分配下降约 39.4%，本轮均值下降约 18.8% 且 99.9% 区间分离。结果只反映本机 transport 调度，不外推生产延迟；其后的池化接收状态机使用下方独立基准，恶意连接或慢客户端压力仍未包含。

Phase 2 池化接收状态机对照：

```powershell
dotnet run --project .\Performance\Benchmarks\Performance.Benchmarks.csproj `
  -c Release --no-build -- `
  --filter '*Phase2PooledReceiveStateMachineBenchmarks*' `
  --job medium
```

基准把一个 16 KiB 内部 frame 切为 1 KiB callback，比较冻结的 owned datagram + exact remainder merge 与生产 borrowed Span + ArrayPool 状态机。正式 MediumRun 为旧路径 `24.816 us / 171,816 B`、新路径 `678.854 ns / 0 B`，99.9% 区间分离。结果只证明局部 callback/framing 所有权改善；异步 `GM_DATA` 正文、慢连接时间背压和连接风暴不包含在内。

Phase 2 内部逻辑包直接 Span 解析对照：

```powershell
dotnet run --project .\Performance\Benchmarks\Performance.Benchmarks.csproj `
  -c Release --no-build -- `
  --filter '*Phase2DirectSpanPacketParserBenchmarks*' `
  --job medium
```

基准使用一个包含 64 个 256 B 正文逻辑包的连续 payload，冻结旧双遍 class header + 每包 body array，并与共享值类型 Span parser 比较。正式 MediumRun 为旧路径 `3.133 us / 24,064 B`、新路径 `1.445 us / 0 B`，均值约下降 53.9% 且 99.9% 区间完全分离。这里只隔离逻辑包验证/切片；跨异步 `SessionManager` 所需 pooled lease、最终客户端 wire 数组、Channel 背压和网络压力分别保留为明确边界。

Phase 2 共享只读广播负载对照：

```powershell
dotnet run --project .\Performance\Benchmarks\Performance.Benchmarks.csproj `
  -c Release --no-build -- `
  --filter '*Phase2SharedBroadcastPayloadBenchmarks*' `
  --job medium
```

基准构造 256 个观察者和同一份 268 B canonical body，比较冻结的逐观察者正文 copy 与生产 `SharedGateSendBatch` 元数据/引用租约。正式 MediumRun 为旧路径 `4.153 us / 0 B`、共享 scatter/gather `1.390 us / 88 B`，局部批构造均值约下降 66.5%，99.9% 区间完全分离；88 B 是每批所有权对象。两组均多峰，且基准不执行 Socket，因此不外推端到端吞吐；Windows 每次最多 16 段（对齐窗口 8 组 header/body）和 GameGate 最终 wire 边界见独立报告。

Phase 2 拥塞输出安全合并对照：

```powershell
dotnet run --project .\Performance\Benchmarks\Performance.Benchmarks.csproj `
  -c Release --no-build -- `
  --filter '*Phase2OutputCoalescingBenchmarks*' `
  --job medium
```

基准使用容量 1、已填满 movement 的生产 `WorldCommandBuffer`：旧组拒绝后执行生产同步单批 fallback，新组在固定槽内合并同 key 最新状态。正式 MediumRun 为旧路径 `302.142 ns / 88 B`、新路径 `232.746 ns / 0 B`，局部均值约下降 23.0%，99.9% 区间分离。新组明显右偏并移除 4 个离群值，旧组移除 1 个离群值；基准不含 Socket、GameGate Channel、最终客户端编码或慢客户端，不能外推端到端吞吐。

Phase 2 GameGate 每连接流控成本对照：

```powershell
dotnet run --project .\Performance\Benchmarks\Performance.Benchmarks.csproj `
  -c Release --no-build -- `
  --filter '*Phase2GatewayFlowControlBenchmarks*' `
  --job medium
```

基准对 256 B 入站 payload 执行相同 owned copy 和 Channel 往返，对比旧无界 Channel 与生产全局/每连接条数和字节 CAS 额度。完整 MediumRun 为旧路径 `80.926 ns / 280 B`、有界路径 `197.473 ns / 280 B`，增加 `116.547 ns`、约为旧均值 2.44 倍，99.9% 区间分离。该回归是固定内存、连接隔离和确定断开策略的安全成本；不执行真实 Socket，也不外推整服吞吐或尾延迟。
