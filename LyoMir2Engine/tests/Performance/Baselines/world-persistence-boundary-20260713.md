# 世界线程持久化边界验证（2026-07-13）

## 范围

验证 GameSvr 角色定时/下线/停服存档与金币变更提交是否在世界线程执行 journal 或 DBSvr IO。该验证不代表后续分域有界队列、同键顺序、合并、批量 SQL、重试熔断和关键交易持久化已经完成。

## 固定方法

- 配置：Release，Windows，当前仓库同一提交候选。
- 角色数据：默认 `TPlayObject`，固定账号、角色名、会话、金币和状态数组。
- IO 观察：临时空目录；记录提交返回时文件数、显式执行 `TFrontEngine` worker 后文件数、捕获线程 ID 和持久化 IO 线程 ID。
- 门禁：运行时值断言 + 生产源码切片断言；不使用主观日志判断。

## 结果

| 路径 | 指标 | 改造前 | 改造后 |
|---|---|---:|---:|
| 角色快照提交 | 提交返回时 journal 文件 | 1 | 0 |
| 角色快照提交 | worker 后 journal 文件 | 1 | 1 |
| 角色快照提交 | journal IO 线程 | 提交线程 | worker 线程 |
| 金币变更提交 | 提交返回时 journal 文件 | 1 | 0 |
| 金币变更提交 | worker 后 journal 文件 | 1 | 1 |
| 金币变更提交 | journal IO 所在锁 | 提交锁内 | worker、提交锁外 |
| 快照所有权 | 捕获后修改原状态数组 | 后台可能观察变化 | 快照保持捕获值 |

结果证明世界存档提交阶段只产生脱离对象图的快照/变更集并写入内存边界，journal 与 DBSvr 请求均由持久化 worker 执行。

## 固定验证

```powershell
dotnet test .\Robot.Core.Tests\Robot.Core.Tests.csproj -c Release --nologo
dotnet test .\GameSvr.Simulation.Tests\GameSvr.Simulation.Tests.csproj -c Release --nologo
dotnet test .\GameSvr.ScriptCompatibilityTests\GameSvr.ScriptCompatibilityTests.csproj -c Release --nologo
dotnet build .\LyoMir2.sln -c Release --nologo
```

首轮结果：112/112、118/118、1,825/1,825，解决方案 Release 构建 0 warning、0 error。

## 风险观察

- 关注角色快照 protobuf 深拷贝的 Tick CPU、分配和快照大小；不得在没有等价所有权证明时删除深拷贝。
- 关注 worker 周期内尚未写 journal 的内存记录。最大可接受丢失窗口和关键交易强持久化另行验收。
- 关注 `FrontEngine` pending 深度和失败摘要；分域容量和硬背压由下一项 TODO 实现。
