# Phase 3 全局领域运行时首批拆分验证报告

- 日期：2026-07-15
- 对照基线提交：`de90bc75`（Phase 3 生产跨图五阶段事务）
- 配置：Release，目标框架 .NET 8，Windows
- 设计：`docs/Architecture/ADR/ADR-0121-phase3-global-domain-runtime-first-slice.md`

## 完成范围

- 从 `GameServer.ProcessGameRun` 的 10 秒世界临界区删除 `GuildManager.Run()` 与 `CastleManager.Run()`。
- 新增 `GlobalDomainRuntimeService`：有界 Channel、唯一后台 Writer、周期维护合并、单项异常隔离、可配置容量/周期/单轮消费量和运行指标。
- 通过现有只读 `GameRuntimeServices` 聚合根发布服务，并在正常 Host 与 `--validate-startup-and-exit` Host 中注册同一实例。
- 新增独立验证入口 `--validate-global-domain-runtime-and-exit`，无需加载正式 `Server.conf` 即可执行。
- 停止路径关闭写端并排空已接纳工作，最多等待 5 秒且遵守 Host 提供的取消令牌。

## 专项结果

```powershell
dotnet run --project .\GameSvr\GameSvr.csproj -c Release --no-build -- `
  --validate-global-domain-runtime-and-exit
```

结果：`[GlobalDomainValidation] OK bounded queue, dedicated writer and failure isolation passed.`

覆盖内容：容量 2 的队列拒绝第 3 项；32 个命令保持同一专用 Writer；失败命令之后的命令继续执行。兼容性测试另外锁定 9 个只读运行时服务引用和 `GlobalDomains` 实例。

## 完整验证

- Robot.Core：128/128 通过。
- GameSvr.Simulation：140/140 通过。
- GameSvr.ScriptCompatibility：2,274/2,274 通过。
- `LyoMir2.sln` Release：0 warning / 0 error。

## 未完成边界

本次只完成行会与沙巴克的周期维护调度拆分；排行读模型刷新由后续 ADR-0122 迁移。市场/寄售、行会/沙巴克即时写命令及完整专用领域所有权尚未全部归入，因此根待办保持 `[ ]`，后续迁移不得引用本报告宣称总项完成。
