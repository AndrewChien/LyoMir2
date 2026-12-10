# 有界可重置对象池验证报告（2026-07-13）

## 目标与边界

验证生产自定义对象池只服务高频、生命周期明确的对象，具有硬容量、完整重置、重复/陈旧归还防护和异常/停机释放路径。报告只给出结构、正确性与分配结论，不把结果扩展为整服吞吐或 CPU 结论。

## 生产对象池盘点

| 类型 | 用途 | 容量来源 | 池满行为 | 重置与所有权 |
| --- | --- | --- | --- | --- |
| `SocketAsyncEventArgsPool` | Socket 读写事件参数高频复用 | `numConnections`，构造后固定 | TryRent false，连接/发送明确拒绝，不扩容 | owned + available 双集合；重复/外来归还拒绝；读写专用 reset 回调 |
| `AoeTargetBatchPool` | AOE 空间查询临时目标/组件批 | 构造时固定 lanes × candidates | 返回 unavailable lease，不创建后备批 | 每槽 generation token；Clear 后发布下一代 free；陈旧副本不能释放新租户 |

MapShardWorkerPool 是固定 worker 执行器，不复用业务对象；BufferManager 的 Stack 保存固定大缓冲切片索引；数据库连接池由驱动的 Maximum Pool Size 管理，均未误迁为自定义对象池。生产源码未发现 `ConcurrentBag<T>` 对象池。

## 修复前后静态结果

| 检查项 | 修复前 | 修复后 |
| --- | --- | --- |
| Socket 池硬容量 | Stack 仅有初始容量，Push 可增长 | owned 数量和 Stack 数量均受 Capacity 硬限制 |
| 池空行为 | Pop 抛异常 | TryRent=false，调用方明确拒绝 |
| 重复/外来归还 | 可再次 Push | TryReturn=false，且不重置可能属于新租户的对象 |
| 写事件参数清理顺序 | 先 Push，后 UserToken=null | 完全 reset 后才发布到 available |
| 发送异常 | 多条路径漏归还 | 所有同步异常先恢复固定缓冲并 TryReturn |
| 停机时 pending receive | 立即 Push，可能仍收到回调 | pending 完成前禁止 finalize/return |
| AOE 租约复制 | 重复 Dispose 可提前释放新租户 | generation CAS 拒绝同代重复和跨代陈旧 token |
| 敏感协议 ArrayPool | 直接 Return | 清除实际使用区后 Return |
| 广播批 Reset | Tick/MessageType 可残留 | Buffer、Length、Count、Tick、MessageType 全部复位 |

## 专项测试

`BoundedObjectPoolTests` 与 `ObjectPoolArchitectureTests`：8/8 通过。

覆盖：

1. Socket 池容量 2 时第三个对象和重复注册均被拒绝；
2. 租空不分配，外来/重复归还不改变池计数；
3. 20,000 次并行竞争后全部 8 个实例回池，容量未增长；
4. receive pending 状态下关闭不能 finalize，完成后只允许一次最终归还；
5. AOE lease 副本第一次归还后重新出租同一槽位，旧副本 Dispose 不会释放新租户；
6. Socket 与 AOE 两条热点路径各预热 2,048 次后，连续 100,000 次 rent/return 当前线程分配为 0 B；
7. 源码门禁禁止自定义池退回 Push/Pop 和生产引入 ConcurrentBag；
8. 协议缓冲清零与广播批完整标量重置被源码门禁锁定。

## ArrayPool 路径审计

- `src/GameSvr/GameGate/SendQueue.cs`：入队复制失败、TryWrite 异常/拒绝、单发 finally、批发复制 finally、批缓冲 finally、停机 drain 均归还；引用只在只读 `SendBuffer` 中持有，不存在成功入队后的第二所有者。
- `src/GameSvr/MirLog.cs`：单条与批量 `LogRecord[]` 均在 finally 以 `clearArray: true` 归还。
- `src/GameSvr/Simulation/BroadcastOutputPipeline.cs`：临时大帧在 finally 归还，长期 gate batch 在 Dispose 全部 Reset 并归还。
- `src/SystemModule/EDcode.cs`、`src/RobotSvr/Host/ProtocolGatewayConnection.cs`：可能承载登录/协议数据的实际使用区先清零再归还。

## 固定验证

文档更新前首轮：

```text
对象池专项：8/8 通过
Robot.Core.Tests：123/123 通过
GameSvr.Simulation.Tests：134/134 通过
GameSvr.ScriptCompatibilityTests：1,966/1,966 通过
锁分类清单：359 站点 / 93 组，1/1 通过
LyoMir2.sln Release：0 warning / 0 error
```

验证期间 `ActionQueuePeakCountsDirectReaderHandoff` 与 `HeartbeatRefreshesTimestampWithoutChangingRuntimeBudget` 两个依赖真实计时器/文件 IO 的 Robot 用例在并行测试负载下重复出现瞬时超时。将 Fleet 限流测试与遥测心跳测试纳入 `DisableParallelization = true` 的 timing-sensitive collection 后，完整 `Robot.Core.Tests` 连续 3 轮均为 123/123；该隔离未修改生产代码，也未放宽原有超时语义或断言。

文档更新后最终固定验证：

```text
对象池专项：8/8 通过
Robot.Core.Tests：123/123 通过
GameSvr.Simulation.Tests：134/134 通过
GameSvr.ScriptCompatibilityTests：1,966/1,966 通过
LyoMir2.sln Release：0 warning / 0 error
```

## 结论边界

自定义对象池已从“初始容量约定”收口为可执行的硬容量和所有权状态机，并覆盖异常、取消/停机与陈旧租约路径。100,000 次热租借归还为 0 B 只说明池操作本身无逐次托管分配；本报告未进行旧实现与新实现吞吐对比，因此不作性能倍数声明。
