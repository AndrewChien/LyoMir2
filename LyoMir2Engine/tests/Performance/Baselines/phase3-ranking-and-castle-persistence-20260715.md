# Phase 3 排行快照与沙巴克持久化拆分验证报告

- 日期：2026-07-15
- 对照基线提交：`318bae77`（Phase 3 全局领域运行时首批拆分）
- 配置：Release，目标框架 .NET 8，Windows
- 设计：`docs/Architecture/ADR/ADR-0122-phase3-ranking-and-castle-persistence-slice.md`

## 完成范围

- `ScriptRankingService` 查询只读取原子发布的四类排行快照；查询不再同步打开 SQLite/MySQL，也不再遍历 `UserEngine.PlayObjects`。
- 世界 Tick 每 10 秒生成脱离对象图的在线排行数据；后台全局 Writer 每次维护刷新数据库、合并在线数据并原子替换快照。
- 数据库不可用时刷新失败隔离在后台维护域，查询仍读取已发布缓存；后台保留上次成功的数据库基线并叠加最近在线快照，不把数据库延迟带入脚本执行。
- `CastleManager.Save()` 从 `UserEngine.Run()` 删除，按原配置周期由全局维护 Writer执行；在线人数通知仍留在 `UserEngine.Run()`。

## 专项验证

```powershell
dotnet run --project .\GameSvr\GameSvr.csproj -c Release --no-build -- `
  --validate-global-domain-runtime-and-exit
```

结果：`[GlobalDomainValidation] OK bounded queue, dedicated writer, failure isolation and ranking snapshots passed.`

专项还验证了等级排序、经验排序、职业过滤和同名在线覆盖；无 `Server.conf` 的 headless 进程可完成验证。

## 完整验证

- Robot.Core：128/128 通过。
- GameSvr.Simulation：140/140 通过。
- GameSvr.ScriptCompatibility：2,277/2,277 通过。
- 对象 ECS 热路径单独零分配回归：通过；全量并行运行中的一次分配差异属于测量线程污染，未放宽零分配断言。
- `LyoMir2.sln` Release：0 warning / 0 error。

## 未完成边界

市场/寄售全局列表仍由玩家交易路径直接增删，行会/沙巴克即时命令仍未全部变成专用领域命令与只读快照；本报告不关闭“行会、沙巴克、市场、排行榜等全局状态”总待办，也不宣称跨进程全局一致性。
