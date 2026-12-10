# 容量模型运行器

`--capacity-model` 生成本机实体/玩家/假人每核心系数，以及真人、进程内假人、协议假人每 GiB 会话系数。标准命令：

```powershell
dotnet run --project .\Performance\LoadTests\Performance.LoadTests.csproj -c Release -- --capacity-model --output .\Performance\Results\capacity-model-20260714.json
```

同目录自动生成 `-cpu.csv` 和 `-memory.csv`。常用参数：

- `--entity-counts`：怪物 AI 实体代理阶梯；
- `--player-counts`：玩家移动/视野代理阶梯；
- `--robot-counts`：真实 src/Robot.Core/Fleet 阶梯，单档上限 10,000；
- `--memory-counts`：三类会话的独立子进程内存阶梯；
- `--scenario-ticks`、`--scenario-trials`：CPU 档 Tick 和重复次数；
- `--tick-p99-ms`：CPU 档最差 P99 门槛；
- `--robot-decision-interval-ms`、`--robot-decision-p99-ms`：假人目标频率和执行 P99 门槛；
- `--cpu-budget-percent`、`--memory-budget-percent`：规划时可使用的 CPU/内存比例。

默认策略为 Tick P99 20 ms、CPU 70%、内存 65%、会话斜率额外 15% 安全系数。最高档仍通过时报告会保留 lower-bound 标记，不会把未测得的饱和点写成精确容量。

S1/S2 是确定性 CPU 代理；内存是空会话留存。JSON 中的 `EvidenceKind`、每档 `Limitations` 和全局限制是模型契约的一部分。生产 canary 应保留公式，只替换同环境实测系数。
