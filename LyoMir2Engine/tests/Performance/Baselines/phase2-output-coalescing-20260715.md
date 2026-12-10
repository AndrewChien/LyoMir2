# Phase 2 拥塞输出安全合并验证报告

> 后续状态（2026-07-15）：本报告的 schema 8 数据是拥塞合并落地快照；下一项已由 ADR-0110/schema 9 完成，GameGate 三层异步边界现在有全局/每连接硬上限、积压年龄、连接代际隔离和完整部分发送循环。

- 日期：2026-07-15
- 对照基线提交：`6aa486c5`（Phase 2 共享只读广播负载）
- 配置：Release，Windows 11 10.0.26200.8655，Intel Core i9-9900（8C/16T），.NET 8.0.28，X64 RyuJIT，Concurrent Workstation GC
- 设计：`docs/Architecture/ADR/ADR-0109-phase2-congestion-output-coalescing.md`
- 清单：`docs/Architecture/Inventories/GameClientGateGameSvrNetworkFlow.json` schema 8

## 完成范围

| 范围 | 结果 |
| --- | --- |
| 实施边界 | 只治理 GameSvr 结构化 `WorldCommandBuffer` 输出；GameGate 无界 Channel 和每连接额度留给后续任务 |
| 固定容量 | 输出 Channel 改为预分配固定槽 FIFO；条数与完整逻辑 wire bytes 硬上限不变 |
| 白名单 | 仅 `SM_TURN/WALK/RUN`、`SM_FEATURECHANGED`、`SM_APPEARANCECOLORCHANGED` 可覆盖 |
| 合并 key | `GateIndex + Socket + SocketIndex + SubjectId + CoalesceFamily` |
| 拥塞语义 | 低水位严格 FIFO；高水位或容量受压时替换最新同 key 槽并移到全局队尾 |
| family 隔离 | 可覆盖新消息只能清理相同完整 key 的旧槽，不能为不同状态族腾位；仅关键消息可清理同主体所有可覆盖槽 |
| 关键保护 | 未列入白名单、raw/control 均关键；只可清理同目标主体可覆盖槽，仍失败则同步 fallback |
| 所有权 | drain、Stop、替换、腾位和拒绝均配平槽/字节/索引，释放槽清空 payload/buffer 引用 |
| 灰度 | `LYOMIR2_OUTPUT_COALESCING=0/false/off` 恢复严格有界 FIFO；高水位默认 75%，可调 50～100 |
| 指标 | coalesced、superseded、coalesced.bytes 与既有 fallbacks |

## 行为门禁

`Phase2OutputCoalescingTests` 覆盖 18 个事实组：

1. 白名单恰好覆盖五个协议，冲撞、后退、战斗、死亡、物品和买卖协议保持关键。
2. 低于高水位时同 key 消息全部按 FIFO 保留。
3. 拥塞时 movement 只替换最新同 key 状态，保留最新 Tick、body 和新 sequence。
4. 被替换槽移到全局队尾，不越过中间关键消息。
5. Gate、socket、socket generation 和 subject 互相隔离。
6. movement、feature、appearance-color 三个 family 互相隔离。
7. 满队列关键消息只淘汰同主体可覆盖状态并成功入队，其他主体不受影响。
8. 全关键满队列返回 `false`，已有关键消息不被覆盖。
9. 原位替换准确调整字节；最新状态最终回退时旧陈旧状态不再排空。
10. Stop 后条数、字节、两个索引和所有槽引用归零。
11. Feature Flag 关闭后恢复严格 FIFO/拒绝，不产生合并指标。
12. 100 个并发关键生产者全部保留，最终队列 sequence 严格单调。
13. raw/control 输出从不合并，也不在满队列时伪装成成功。
14. 显式 `SubjectId` 必须与 canonical `ClientPacket.Recog` 一致，拒绝错误索引身份。
15. MeterListener 实际收到 coalesced、superseded 和 coalesced.bytes 三个低基数计数器。
16. 生产源码、schema 8、ADR、性能报告和 TODO 的完成/未完成边界由反向门禁固定。
17. 64 轮、每轮 256 次固定种子混合流量交错关键/可覆盖/raw、不同 key、随机排空和字节拒绝，逐步核对 depth、bytes、槽引用、索引和 sequence。
18. 满队列中没有同 key 槽时，新 movement 确定拒绝并回退，不淘汰同主体 feature 或 appearance-color。

既有 11 项 `WorldCommandBufferTests` 继续覆盖输入/输出容量、共享 payload、批量 wire 和停止所有权。

## 性能对照

工作负载使用容量 1、已填入一个 movement 的生产 `WorldCommandBuffer`。旧组显式关闭合并，后续同主体 movement 被拒绝后调用生产 `WorldOutputBatcher.ExecuteSingle` 并释放共享批；新组启用合并，在同一个预分配槽内替换状态。两组循环复用 64 份预建 payload，不把测试数据构造算入操作。

ShortRun 方向检查：旧 `365.451 ns / 88 B`，新 `285.393 ns / 0 B`。每组仅 3 次测量，不作为最终结论。

正式 MediumRun：

| 方法 | Mean | Error（99.9% CI 半宽） | StdDev | 99.9% CI | Gen0/1k | Allocated | MValue |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| `LegacyRejectedThenSynchronousFallback` | 302.142 ns | 19.289 ns | 27.040 ns | 282.854～321.431 ns | 0.0105 | 88 B | 2.00 |
| `CoalescedInFixedOutputSlot` | 232.746 ns | 5.718 ns | 8.200 ns | 227.028～238.464 ns | 0 | 0 B | 2.00 |

新路径局部均值约下降 23.0%，每操作托管分配从 88 B 降为 0 B，99.9% 区间完全分离。两组 MValue 均为 2.00；新组偏度 1.98、峰度 7.81，分布明显右偏，BenchmarkDotNet 移除 4 个离群值（251.98～278.25 ns）；旧组偏度 0.68、峰度 2.40，并移除 1 个 423.88 ns 离群值。因此报告保留完整区间和分布告警，不把单一均值当作容量承诺。

基准不执行 Socket、GameGate parser/Channel、最终 `#...!` 编码、慢客户端或真实连接积压。它只证明“有界队列拒绝 + 同步单批构造”可被同 key 固定槽合并更低成本地处理；不能外推端到端吞吐、P99 或服务器容量。

## 清单变化

- schema 7 → 8，新增 `outputCoalescing` 根契约，固定开关、高水位范围、五协议白名单、五字段 key、关键默认策略、顺序、计费和四个指标。
- `OUT-01/OUT-02` 从抽象输出 Channel 更新为固定槽、有界字节、保守合并和同步 fallback。
- 复制站点仍为 retained 7、optimized 3、removed 7；本项不以合并冒充复制点消除。
- known gaps 仍为 7；GameGate 无界业务 Channel、最终 client wire 和同步单次客户端 Send 都未关闭。

## 未完成边界

- GameGate `ServerManager._reviceMsgList`、`SessionManager._sendMsgList` 和客户端 `SendQueue` 仍无界。
- 尚未限制每连接入站命令、出站字节、最大帧和积压时间，也未实施对应背压/断开策略。
- 关闭世界命令缓冲时，网络回调仍可直接执行世界逻辑；“网络线程只解析/入队”尚未成为无条件保证。
- 慢客户端、恶意包、连接风暴、发送积压和重连压力测试尚未完成。

因此只勾选“可覆盖的移动/外观消息拥塞时合并；关键消息不得丢失”。下一条每连接额度和后续网络 TODO 保持未完成。

## 验证命令

```powershell
dotnet test .\GameSvr.ScriptCompatibilityTests\GameSvr.ScriptCompatibilityTests.csproj `
  -c Release --no-restore --nologo `
  --filter 'FullyQualifiedName~Phase2OutputCoalescingTests|FullyQualifiedName~WorldCommandBufferTests'

dotnet run --project .\Performance\Benchmarks\Performance.Benchmarks.csproj `
  -c Release --no-build -- `
  --filter '*Phase2OutputCoalescingBenchmarks*' `
  --job medium
```

## 完整验证

- 拥塞合并专项：18/18 通过。
- Phase 2 framing、清单、复制、transport、状态机、parser、共享广播与拥塞合并组合：82/82 通过。
- 受影响旧门禁：47/47 通过。
- 锁分类：1/1 通过，当前清单为 365 个生产锁站点、94 个分类组。
- Robot.Core：128/128 通过。
- GameSvr.Simulation：135/135 通过。
- GameSvr.ScriptCompatibility：2,206/2,206 通过。
- `LyoMir2.sln` Release：0 warning / 0 error。
- JSON 严格解析、UTF-8/BOM、U+FFFD、CRCRLF、Markdown 围栏、`git diff --check` 和两个禁改对照目录差异审计：通过。
