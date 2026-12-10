# Phase 3 已迁移生产边界综合阶段门禁报告

- 日期：2026-07-15
- 对照基线提交：`484ae870`（Phase 3 空图与过载图模拟降频）
- 配置：Release，目标框架 .NET 8，Windows
- 设计：`docs/Architecture/ADR/ADR-0125-phase3-integrated-stage-gate.md`

## 验收范围

本报告验证当前已经迁入分片的生产边界：固定地图 Worker 与地图单写者租约、真实门空间状态、生产分片消息总线、真实对象跨图五阶段事务。它不是旧世界全量迁移声明；玩家、怪物、NPC、脚本和未完成的全局领域即时写仍按 TODO 独立推进。

执行命令：

```powershell
dotnet .\GameSvr\bin\Release\GameSvr.dll --validate-phase3-stage-gate-and-exit
```

## 固定负载

| 维度 | 负载 | 硬验收结果 |
| --- | ---: | --- |
| 地图 | 128 张真实 `Envirnoment` | 128 个稳定 Worker 归属 |
| 地图 Tick | 512 | 每图 512 次，总计 65,536 次，无丢失/重复 |
| 固定 Worker | 4 | 4 个稳定线程全部参与，最大并发 4 |
| 处理器参与 | 采样 | 16 个处理器被观察到，门槛至少 2 |
| 同图写者 | 全过程 | 最大值 1 |
| 确定性回放 | 4 次独立池/世界 | 均为 `0x4F5486FEE16EC315` |
| 分片路由 | 8 来源 × 8 目标 | 64 路，每路 sequence 1..128 |
| 分片消息 | 8,192 | Published/Delivered 8,192/8,192，Rejected/Pending/Stale 0 |
| 未来 Tick | 每路后 64 条 | 8 个目标均先延迟、后完整排空 |
| 生产跨图 | 1,024 次双向往返 | 1,024 次提交，序号和路由切换均为 1,024 |
| 清理 | 每次跨图及池释放 | 上下文、幂等记录和活动 Worker 均归零 |

一次独立复跑输出：

```text
[Phase3StageGate] OK maps=128, ticks=512, replays=4, executions=65536, workers=4, threads=4, processors=16, maxConcurrent=4, maxPerMap=1, hash=0x4F5486FEE16EC315, mapMs=344; messages=8192/8192, deferredDrains=8, messageMs=18; transfers=1024, sequence=1024, routeSwitches=1024, transferMs=396.
```

耗时只用于记录本次运行，不是通过阈值，也不作为相对性能结论。阶段门禁判断依赖实际处理器参与、并发重叠、稳定线程归属、黄金哈希、连续序号和总量守恒。

## 回归结果

- 新增综合门禁测试：1/1 通过。
- Worker、写租约、协调器、生产跨图等受影响组合：33/33 通过。
- `ShardMessageBus`：5/5 通过。
- 独立综合门禁：退出码 0。
- GameSvr.ScriptCompatibility：2,302/2,302 通过。
- Robot.Core：128/128 通过。
- GameSvr.Simulation：140/140 通过。
- `LyoMir2.sln` Release：0 warning / 0 error。

## 风险与回滚

本次只新增验证入口、测试和文档，不改变生产调度、消息或跨图事务默认行为。若验证入口本身需要回滚，删除 `--validate-phase3-stage-gate-and-exit` 分支和场景文件即可；现有 `LYOMIR2_MAP_SHARD_POC` 与 `LYOMIR2_CROSS_MAP_TRANSACTIONS` 回滚开关保持不变。

进程级入口为真实对象构造临时准备最小配置时，仅处理不存在或为空的文件；非空部署配置不覆盖，本次新建文件退出时删除。该准备逻辑不进入常规服务器启动路径。
