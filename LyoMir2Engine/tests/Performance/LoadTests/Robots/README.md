# 假人阶梯压测

`Performance.LoadTests --robot-staircase` 在同一进程内为每个身份创建真实 `RobotRuntime`，经生产 `ProtocolRobotFleetScheduler` 的单一共享 Timer、单动作 Worker、有界 Channel 和全局动作速率门执行高层决策。输入循环覆盖用药、攻击、拾取和空场景；共享的角色/物品数组是只读事实，不创建地图或客户端世界副本。

## 标准验收命令

```powershell
dotnet run --project .\Performance\LoadTests\Performance.LoadTests.csproj -c Release -- --robot-staircase --robot-counts 1000,5000,10000 --decisions-per-robot 2 --decision-interval-ms 50 --action-rate-per-second 100000 --timeout-seconds 180 --output .\Performance\Results\robot-staircase-20260713.json
```

参数：

- `--robot-counts`：逗号分隔的阶梯，单档范围 1..10,000；默认 `1000,5000,10000`。
- `--decisions-per-robot`：每机器人最低目标决策数；默认 2。
- `--decision-interval-ms`：共享调度 Tick，范围 10..60,000 ms；默认 50 ms。
- `--action-rate-per-second`：全局动作速率上限，范围 1..100,000；默认 100,000。
- `--timeout-seconds`：每档完成目标的最长等待；默认 180 秒。
- `--output`：JSON 报告路径；同目录自动生成同名 CSV。

通过条件是目标数、单 Timer、有界队列排空和会话完整释放。吞吐、CPU、内存、GC、线程、P50/P95/P99/P99.9 均记录为环境基线，不设置跨机器的武断数值阈值。已提交的 2026-07-13 实测结果由 `RobotStaircaseAcceptanceReportTests` 持续校验；详见 `docs/Architecture/ADR/ADR-0048-robot-staircase-load-acceptance.md`。
