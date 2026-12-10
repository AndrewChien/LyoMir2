# 持久化五域有界队列验证（2026-07-13）

## 范围

验证账户、角色、物品、行会和世界状态是否拥有分离的硬容量、拒绝、停止、worker 消费和指标边界。本报告不代表同键顺序、存档合并、批量 SQL、重试熔断或关键交易持久化已经完成。

## 默认容量

| 域 | 默认硬容量 | 当前生产入口 |
|---|---:|---|
| Account | 1,024 | 离线金币变更、通用延迟写 |
| Character | 1,000 | `TSaveRcd` 角色快照与 journal 恢复 |
| Item | 4,096 | 通用延迟写 |
| Guild | 512 | 通用延迟写 |
| WorldState | 512 | 通用延迟写 |

容量到达后 `TryEnqueue` 立即返回 false，不阻塞生产线程，也不会扩展底层集合。

## 固定场景结果

| 场景 | 结果 |
|---|---|
| 五域容量均设为 1，各提交第一条 | 五域深度各为 1，总 pending=5 |
| 各域再提交第二条 | 五域分别拒绝，`RejectedCapacity` 各为 1 |
| 统一停止后再提交 | 五域分别拒绝，`RejectedStopped` 各为 1，旧记录仍在 |
| 角色快照 + 离线金币 | 分别进入 Character 与 Account，互不占用对方容量 |
| Account/Item/Guild/WorldState 延迟写 | worker 全部执行，深度归零，完成数各为 1 |
| 旧无界列表源码门禁 | `m_SaveRcdList`、`m_ChangeGoldList` 均不存在 |

## 指标

每个域固定导出：`Capacity`、`Depth`、`HighWatermark`、`Accepted`、`Completed`、`RejectedCapacity`、`RejectedStopped`、`Accepting`。停服 drain 描述同时输出五域 `depth/capacity`，避免角色队列掩盖物品、行会或世界状态积压。

## 固定验证

```powershell
dotnet test .\Robot.Core.Tests\Robot.Core.Tests.csproj -c Release --nologo
dotnet test .\GameSvr.Simulation.Tests\GameSvr.Simulation.Tests.csproj -c Release --nologo
dotnet test .\GameSvr.ScriptCompatibilityTests\GameSvr.ScriptCompatibilityTests.csproj -c Release --nologo
dotnet build .\LyoMir2.sln -c Release --nologo
```

首轮结果：112/112、118/118、1,830/1,830，解决方案 Release 构建 0 warning、0 error。

## 风险观察

- 重点观察各域高水位、容量拒绝率和停服 drain 时间；不得用提高容量掩盖持续生产大于消费的问题。
- 通用延迟写必须捕获不可变数据；不得把世界可变对象引用交给 worker。
- 关键交易不能把普通有界内存队列当作强持久化确认，相关丢失窗口由后续 TODO 单独验收。
