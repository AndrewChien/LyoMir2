# Phase 1 池化缓冲所有权与清零验证报告

- 日期：2026-07-14
- 候选工作树基线：`fa1a6b13`
- 配置：Release，Windows 11 10.0.26200.8655，Intel Core i9-9900（8C/16T），.NET 8.0.28，X64 RyuJIT，Concurrent Workstation GC
- 设计：`docs/Architecture/ADR/ADR-0099-phase1-pooled-buffer-ownership.md`

## 完成范围

活动服务器和协议工具的临时数组租约已完成显式所有权审计：

| 域 | 改造结果 |
| --- | --- |
| `SendQueue` | 单消息、批数组、拒绝、异常、取消和停机排空统一清零归还；消息 4 MiB、批 1 MiB、队列 64 MiB/65,536 条硬上限 |
| `WorldOutputBatcher` | 单帧使用短租约；gate 批缓冲保留跨 Tick 长租约并记录历史写入高水位；1 MiB/4096 条硬上限 |
| EDcode | GB2312 输入 64 KiB、派生编码/解码 128 KiB 上限；异常也按最大可能写入区清零 |
| RobotSvr 网关 | 发送帧 1 MiB、接收块 4 KiB 上限；异步操作完成后才归还 |
| 延迟样本 | 65,536 个 `long` 上限；数值槽使用前覆盖，明确 `clearArray: false` |
| MirLog | 队列 65,536、批 4096 上限；含字符串引用的 `LogRecord[]` 始终完整清零 |
| 协议录制工具 | 64 KiB 固定缓冲；跨读取记录高水位并在连接结束、取消或异常时清零 |

`PooledByteBuffer` 是字节数组的统一边界：超限在底层 Rent 前拒绝，零长度只请求最小租约，归还前清除夹紧后的有效区。框架池允许返回大于请求的桶数组，因此硬上限约束业务请求与保留量，不错误假设物理数组长度。

本项没有引入 `MemoryPool<T>`。当前 Socket、Encoding 和协议写入接口需要数组或直接使用 `Memory<byte>` 包装数组，改用 `IMemoryOwner<T>` 不能消除复制，还会要求在既有数组 API 边界提取或复制。未来只有在消费者原生接收 `Memory<T>` 且需要跨组件长期所有权时再评估。

## 所有权故障门禁

专项注入池会以 `0xCC` 填满租约，并在 Return 时复制数组快照。由此同时验证：

- 超上限请求不调用底层池；Rent 故障后队列字节预留回到 0。
- Channel 停机排空的消息有效区为 0，且没有 outstanding lease。
- 批发送成功后源消息租约与批租约分别只归还一次，批数组只清除实际写入区。
- 异步发送被取消时，在途消息仍由 `finally` 清零归还。
- 广播单帧完整线区清零；长期 gate 缓冲第二次短 Drain 不会丢失第一次长帧形成的清零高水位。
- EDcode 超过 64 KiB 的文本在编码/解码前拒绝。
- 字节、引用和无引用数值数组的三类清零策略均有源码门禁。

池化相关专项连同既有 M1、对象池、EDcode、SendQueue 和 MirLog 门禁共 47/47 通过。

## 微基准

命令：

```powershell
dotnet run --project .\Performance\Benchmarks\Performance.Benchmarks.csproj `
  -c Release --no-restore -- `
  --filter "*PooledBufferBenchmarks*" `
  --job short
```

每次操作创建或租用 32 个 4 KiB 缓冲，写入首尾字节并累计校验值。池化路径把完整 4 KiB 有效区清零后归还，清零成本已计入结果。

| 方法 | Mean | Error | StdDev | Ratio | Gen0 | Allocated |
| --- | ---: | ---: | ---: | ---: | ---: | ---: |
| `PooledTemporaryBuffers` | 1.990 μs | 1.678 μs | 0.0920 μs | 0.42 | 0 | 0 B |
| `LegacyAllocateTemporaryBuffers` | 4.768 μs | 5.000 μs | 0.2740 μs | 1.00 | 15.7547 | 131,840 B |

池化路径托管分配由每操作 131,840 B 降为 0 B，平均耗时约下降 58.3%。ShortRun 只有 1 launch、3 warmup、3 iteration，耗时用于方向性和回归比较；分配结果由 MemoryDiagnoser 与故障注入专项共同约束。

## 完整门禁

- Phase 1 池化相关专项：47/47 通过。
- Robot.Core：128/128 通过。
- GameSvr.Simulation：135/135 通过。
- GameSvr.ScriptCompatibility：2,065/2,065 通过。
- `LyoMir2.sln` Release：0 warning / 0 error。
- 严格 UTF-8、BOM 保持、U+FFFD、Markdown/C# 结构、`git diff --check` 与禁区改动审计：通过。

## 未包含与后续

协议解析、Gateway/Socket 返回值和广播负载中仍有必须返回给调用者或尚未迁移的逐帧 `new byte[]`。本项没有把这些分配伪装成已消失；后续“协议解析使用 Span/ReadOnlySpan/BinaryPrimitives”和 Phase 2 网关迁移继续处理。Benchmark/ECS 比较工程只用于测量，不计入生产租约数量，但其已有租约也保持显式归还。

## 回滚

本次没有协议格式、存档或数据库迁移。新硬上限只拒绝异常配置和超大帧，正常默认值不变。需要回滚时停止服务，回退本提交并重新启动；进程内租约无需数据清理。
