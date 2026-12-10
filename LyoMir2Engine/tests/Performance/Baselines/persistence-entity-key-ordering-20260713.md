# 持久化同键顺序门禁验证（2026-07-13）

## 范围

验证五域持久化队列在并发生产、潜在多消费者、失败重试、journal 恢复和停服 drain 下的 `(Domain, EntityKey)` 顺序。本报告不代表重复存档合并、批量 SQL、重试熔断、隔离队列或关键交易强持久化已经完成。

## 固定顺序场景

| 场景 | 结果 |
|---|---|
| Account 同键两条 + 异键一条 | 同键第一条在途时，异键可独立租出；同键第二条不可租出 |
| 直接完成未租出的同键第二条 | 返回 false，队列顺序不改变 |
| 同键第一条释放重试 | 再次获得同一 envelope、同一 `Sequence`；后续项继续阻塞 |
| 同键第一条完成 | 同键第二条随后可租出 |
| 128 个并发 Item 生产者、同一键 | 接受快照与实际租约执行的 `Sequence` 均严格单调一致 |
| Character journal 恢复 + 新快照 | 恢复记录先执行；停止接收后已接受记录仍按序 drain |
| Guild 同键 4 条延迟写 | worker 执行顺序固定为 0、1、2、3 |
| 大小写不同的账户键 | `OrdinalIgnoreCase` 视为同键，不允许并发绕过 |

## 运行时指标

每域在既有容量、深度、高水位、接受、完成和拒绝指标之外新增：

- `InFlight`：当前已租出但尚未完成/释放的记录数；
- `Retried`：调用 `ReleaseForRetry` 并保留原记录的次数。

`Depth` 包含等待与在途记录，租约不会释放容量，因此数据库慢或消费者停顿时仍受 ADR-0052 的硬上限约束。

## 首轮固定验证

```powershell
dotnet test .\Robot.Core.Tests\Robot.Core.Tests.csproj -c Release --nologo
dotnet test .\GameSvr.Simulation.Tests\GameSvr.Simulation.Tests.csproj -c Release --nologo
dotnet test .\GameSvr.ScriptCompatibilityTests\GameSvr.ScriptCompatibilityTests.csproj -c Release --nologo
dotnet build .\LyoMir2.sln -c Release --nologo
```

结果：112/112、118/118、1,834/1,834；解决方案 Release 构建 0 warning、0 error。

## 观察项

- 监控长时间不下降的 `InFlight`，它意味着消费者卡住或退出，同键后续项会被正确阻塞但需要运维处理。
- 监控 `Retried` 增长速度；本项只保证重试不乱序，指数退避、熔断和不可重试隔离由后续 TODO 验收。
- 不同键可以并行租出，但当前生产 worker 仍单线程执行 DB IO；后续增加 worker 时必须继续使用租约 API，禁止重新读取 `Snapshot` 直接提交。
