# Phase 3 寄售市场专用 Writer 验证报告

- 日期：2026-07-15
- 对照基线提交：`231bdfa0`（Phase 5 统一空间索引）
- 配置：Release，目标框架 .NET 8，Windows
- 设计：`docs/Architecture/ADR/ADR-0135-phase3-selloff-market-dedicated-writer.md`

## 完成范围

- 新增独立市场专用 Writer、有界 Channel、单消费者线程、同步结果传播、故障隔离和排空停止。
- 市场集合 set/replace/add/clear/insert/remove/remove-at 与 listing 预约/提交/取消迁入 Writer；读路径继续使用短锁返回稳定结果。
- `GlobalDomainRuntimeService` 负责市场 Writer 启停，默认生产启用，并可通过 Feature Flag 回滚。
- 新增 10 项容量、积压、吞吐、拒绝、失败、停止和线程指标。
- 修复停止超时后重复停止可能提前释放事件句柄的竞态；停止中拒绝旁路，线程真实退出后才进入停服兼容回退。

## 可复现行为

- 并发串行：32 路 `Add` 全部完成，`Enqueued=32`、`Drained=32`、`Pending=0`，只观察到一个非调用 Writer 线程。
- 硬背压：容量为 1，第一项占用 Writer、第二项占用队列时，第三项立即拒绝，`Rejected=1`。
- 故障隔离：一个命令抛出 `InvalidOperationException` 后，`Failed=1`，后续 `Add` 正常完成。
- 停止：正常停止后 `WriterThreadId=0`、`Pending=0`、`StopTimeouts=0`；注入阻塞造成超时后，停止中写被拒绝，解除阻塞后可确认线程退出且重复停止成功。

这些数据验证容量和所有权语义，不构成吞吐提升结论。新路径是同步提交到专用线程，会增加一次有界排队和线程切换；本批目标是隔离写所有权与建立背压，未进行同负载吞吐外推。

## 命令与结果

```powershell
dotnet test .\GameSvr.ScriptCompatibilityTests\GameSvr.ScriptCompatibilityTests.csproj `
  -c Release --no-build `
  --filter "FullyQualifiedName~Phase3SellOffMarketRuntimeAcceptanceTests"

dotnet test .\GameSvr.ScriptCompatibilityTests\GameSvr.ScriptCompatibilityTests.csproj `
  -c Release --no-build `
  --filter "FullyQualifiedName~LockClassificationInventoryTests"

dotnet run --project .\GameSvr\GameSvr.csproj -c Release --no-build -- `
  --validate-global-domain-runtime-and-exit
```

结果：

- 市场专项：16/16 通过；
- 锁分类门禁：1/1 通过，JSON 403 occurrence / 98 group，CSV 403 条，市场组 18 条；
- headless：退出码 0，输出 `OK bounded queues, dedicated global and market writers, failure isolation, draining shutdown and ranking snapshots passed.`；
- GameSvr.ScriptCompatibility：2,336/2,336 通过；
- Robot.Core：128/128 通过；
- GameSvr.Simulation：153/153 通过；
- `LyoMir2.sln` Release：0 warning / 0 error。

## 回滚与风险

- 设置 `LYOMIR2_GLOBAL_MARKET_WRITER_MODE=Disabled` 可回到原短锁路径；容量与停止时间可独立配置。
- 队列满会拒绝写，调用方不会静默丢失 void 结构写；返回 bool 的兼容 API 按失败返回。生产容量需结合 rejected/pending 指标告警。
- Writer 为进程内非耐久队列；进程崩溃仍依赖现有数据库快照和 journal，不具备外部消息队列的耐久保证。
- 可变 `TDealOffInfo` 仍可能由旧路径直接改字段，不能把本批结果解释为完整市场单写者或完整资产事务。

## 未完成边界

后续必须迁移旧挂单状态直写，建立市场状态提交与玩家世界副作用之间的事务协议，并完成行会/沙巴克即时写专用所有权。上述边界完成前，根 TODO 第 144 项保持 `[ ]`。
