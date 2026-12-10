# Phase 2 GameSvr 网络线程隔离验证报告

- 日期：2026-07-15
- 对照基线提交：`484009ac`（Phase 2 GameGate 每连接流控）
- 配置：Release，Windows 11 10.0.26200.8655，Intel Core i9-9900（8C/16T），.NET 8.0.28，X64 RyuJIT，Concurrent Workstation GC
- 设计：`docs/Architecture/ADR/ADR-0111-phase2-network-thread-isolation.md`
- 清单：`docs/Architecture/Inventories/GameClientGateGameSvrNetworkFlow.json` schema 10

## 完成范围

| 边界 | 当前保证 |
| --- | --- |
| Socket callback → parser | callback 只预留、池化复制和 `TryWrite`；不调用 `HandleReceiveBuffer` 或世界逻辑 |
| 接收队列 | 默认 4,096 条、64 MiB、单块最多 4,194,308 B；条数/字节可在受限范围灰度调整，硬上限不能关闭 |
| 连接身份 | 队列项持有原 `GateService` 引用；连接 ID 重用不会投递到替代实例 |
| parser 消费 | 单一异步 FIFO 消费者；异常只断开目标 Gate，其他连接继续 |
| parser → world | 玩家消息无条件进入 `WorldCommandBuffer`；关闭旧开关也不能调用 `ProcessUserMessage` |
| 所有权 | 正常、满载、字节拒绝、异常、取消、complete 和 drain 全部清零归还 |
| Host 生命周期 | `AppService` 保存并等待消费者 Task，不留下 fire-and-forget 异常 |

## 行为门禁

`Phase2NetworkThreadIsolationTests` 覆盖 owned callback copy、源段复用隔离、条数满载、64 MiB 模型化字节拒绝、超大块租前拒绝、连接实例代际、处理异常、取消 drain、正常 complete/FIFO、旧开关关闭时仍只增加世界输入积压，以及生产源码反向断言。跟踪池要求每条终止路径 `RentCount == ReturnCount`、`OutstandingCount == 0` 且有效区已清零。

schema 10 把 `IN-07` 改为 callback 有界入队、`IN-08` 改为单解析消费者，新增 `TS-10` parser → world 边界；关闭 `GAP-04/GAP-05/GAP-09`，只保留最终 client wire 的 `GAP-10`。异步 ownership copy 使 `CP-IN-03` 从 removed 调整为 optimized，固定 17 个站点现为 retained 7、optimized 4、removed 6。

## 性能对照

基准每操作处理一个 1 KiB callback。旧组直接借用 Span 调用最小处理器；新组运行生产 `GameGateReceiveQueue` 的字节预留、ArrayPool rent/copy、有界 Channel 写读、处理器分派、清零和 return。两组都不执行真实 parser 或 Socket。

外部 MediumRun 第一次被 120 秒命令时限终止；第二次因 .NET 11 preview SDK 生成项目查找不到迁移目录中的 `project.assets.json` 而得到 `NA`。两次都不作为数据。下表来自同进程 InProcessEmitToolchain，10 次预热、15 次测量：

| 方法 | Mean | 99.9% CI | StdDev | Allocated | 分布 |
| --- | ---: | ---: | ---: | ---: | --- |
| `DirectBorrowedCallbackDispatch` | 1.577 ns | 1.423～1.731 ns | 0.144 ns | 0 B | 多峰，MValue 2.50 |
| `PooledQueuedWorkerRoundTrip` | 250.499 ns | 187.023～313.974 ns | 59.375 ns | 0 B | 明显双峰，MValue 3.75 |

新路径增加约 `248.922 ns`，均值约为直接最小调用的 158.8 倍；分配保持 0 B，99.9% 区间分离。比率很大主要因为旧基线只有两个字节读取，不能解释为真实网络回退比例。进程内作业不包含实际线程切换，也更易受同进程状态影响；结论仅为“固定内存和线程隔离具有可测的亚微秒局部安全成本，且稳态不增加托管分配”。

## 验证命令

```powershell
dotnet test .\GameSvr.ScriptCompatibilityTests\GameSvr.ScriptCompatibilityTests.csproj `
  -c Release --no-restore `
  --filter 'FullyQualifiedName~Phase2NetworkThreadIsolationTests'

dotnet run --project .\Performance\Benchmarks\Performance.Benchmarks.csproj `
  -c Release --no-build -- `
  --filter '*Phase2NetworkThreadIsolationBenchmarks*' `
  --inProcess --warmupCount 10 --iterationCount 15
```

## 未完成边界

- GameGate 最终 client wire 物化仍存在；本项不宣称端到端零复制。
- 慢客户端、恶意包、连接风暴、发送积压和重连压力测试属于下一项，仍不勾选。

因此本项只关闭“网络线程只解析/入队，绝不直接执行世界逻辑”。

## 完整验证

- 网络线程隔离专项：18/18 通过。
- Phase 2 framing、清单、复制、transport、状态机、parser、共享广播、拥塞合并、流控与线程隔离组合：117/117 通过。
- 受影响的网络清单/复制、机器人世界输入、预算调度和 M11 权威收口组合：44/44 通过。
- 锁分类：1/1 通过，仍为 372 个生产锁站点、95 个分类组；本项未新增 `lock`。
- Robot.Core：128/128 通过。
- GameSvr.Simulation：135/135 通过。
- GameSvr.ScriptCompatibility：2,241/2,241 通过；首轮两个指标监听器污染导致的零分配失败已修复，专项 3/3 后完整第二轮全过。
- `LyoMir2.sln` Release：0 warning / 0 error。
- JSON、Markdown、UTF-8/BOM/U+FFFD/CRCRLF、原换行策略、`git diff --check` 与两个禁改目录差异审计：通过。
