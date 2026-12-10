# 角色存档安全合并验证（2026-07-13）

## 目标

验证短时间重复角色快照只在安全边界内替换尚未执行的逻辑槽位，降低重复 journal/DB 提交，同时不破坏同账户顺序、重试恢复和五域硬容量。

## 环境与命令

- 平台：Windows，仓库当前开发机
- 配置：Release
- 日期：2026-07-13
- 固定验证：

```powershell
dotnet test .\Robot.Core.Tests\Robot.Core.Tests.csproj -c Release --nologo
dotnet test .\GameSvr.Simulation.Tests\GameSvr.Simulation.Tests.csproj -c Release --nologo
dotnet test .\GameSvr.ScriptCompatibilityTests\GameSvr.ScriptCompatibilityTests.csproj -c Release --nologo
dotnet build .\LyoMir2.sln -c Release --nologo
```

## 实现场景

### 容量已满时原地合并

Character 容量设为 1，按同账户提交 v1、v2，安全判定允许 v2 取代 v1：

| 指标/状态 | 结果 |
|---|---:|
| Depth | 1 |
| Accepted | 2 |
| Completed（租约完成前） | 0 |
| Coalesced | 1 |
| RejectedCapacity | 0 |
| Sequence | 保持 v1 的逻辑槽位序号 |
| Revision | 2 |
| 实际租约 payload | v2 |

该场景证明合并不会通过增加隐藏积压绕开容量：队列仍只有一个逻辑槽位；它只更新尚未执行的安全版本。

### in-flight 顺序边界

v1 获得租约后提交 v2：

- v1 不可被替换；
- v2 作为新逻辑槽位追加，`Depth=2`、`Coalesced=0`；
- v1 完成前，同账户 v2 不可获得租约；
- v1 完成后才轮到 v2。

### 拒绝矩阵

下列组合均保持两条独立记录，不执行合并：

- 不同 session；
- 不同角色名；
- 新捕获时间早于旧快照；
- 首次入队超过一秒；
- 旧记录已有 journal 文件；
- 旧记录已经重试；
- 候选已经 in-flight。

### journal 一致性

角色 worker 先获得 envelope 租约，再调用 `PersistSaveSnapshot`，随后执行 DB 保存。旧的队列快照临时列表和批量 journal 方法已删除。因为 in-flight envelope 不能被替换，写入 journal 的 payload 与随后提交数据库的 payload 是同一版本，消除了合并期间生成陈旧孤儿 journal 的竞态。

## 测试结果

首轮实现后固定验证：

| 项目 | 结果 |
|---|---:|
| Robot.Core.Tests | 112/112 |
| GameSvr.Simulation.Tests | 118/118 |
| GameSvr.ScriptCompatibilityTests | 1,838/1,838 |
| LyoMir2.sln Release | 0 warning，0 error |

本报告记录的是确定性功能/边界验证，不宣称真实数据库吞吐提升。批大小、SQL 耗时和连接池利用率将在后续“批量 SQL、显式事务、参数复用和连接池”任务中单独采集。
