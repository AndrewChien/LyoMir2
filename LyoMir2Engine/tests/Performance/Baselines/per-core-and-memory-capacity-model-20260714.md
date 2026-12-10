# 每核心与每 GiB 会话容量模型验证（2026-07-14）

## 验证范围

验证容量规划不再依赖口头估算：CPU 模型覆盖活跃怪物实体代理、玩家移动/视野代理和真实 src/Robot.Core/Fleet 假人决策；内存模型覆盖真实空 `TPlayObject`、空 `RobotPlayObject` 和协议假人逻辑会话，并输出可复算 JSON/CSV。

## 环境与策略

| 项目 | 值 |
| --- | --- |
| CPU | Intel Core i9-9900，16 逻辑核，1 NUMA node |
| 可用内存 | 63.92 GiB |
| OS / Runtime | Windows 10.0.26200 / .NET 8.0.28 X64 |
| GC / 构建 | Workstation GC / Release |
| Tick SLO | 三次最差 P99 <= 20 ms |
| CPU 预算 | 已验证连续通过档位的 70% |
| 假人周期 | 50 ms，即 20 decisions/s/robot |
| 内存预算 | 每 GiB 使用 65%，保留 35% |
| 会话安全系数 | 观测上界再乘 1.15 |
| 托管线性门禁 | 最大相对偏差 <= 15% |

## CPU 原始阶梯

每个 S1/S2 档位执行 256 Tick、固定种子 3 次；表中为三次最差值，所有同档状态哈希一致。

| 档位 | 数量 | 最差 P99 ms | 最差 P99.9 ms | 通过 |
| --- | ---: | ---: | ---: | --- |
| 怪物 AI 实体代理 | 100,000 | 1.7892 | 2.1111 | 是 |
| 怪物 AI 实体代理 | 200,000 | 3.6349 | 4.0801 | 是 |
| 怪物 AI 实体代理 | 300,000 | 6.1614 | 6.4087 | 是 |
| 怪物 AI 实体代理 | 400,000 | 6.1191 | 7.4605 | 是 |
| 玩家移动/视野代理 | 10,000 | 1.1034 | 1.2676 | 是 |
| 玩家移动/视野代理 | 20,000 | 2.4217 | 2.5804 | 是 |
| 玩家移动/视野代理 | 30,000 | 3.2030 | 3.4394 | 是 |
| 玩家移动/视野代理 | 40,000 | 4.2149 | 4.4278 | 是 |
| 玩家移动/视野代理 | 50,000 | 5.1484 | 5.7561 | 是 |

两组最高档均未越过 SLO，报告保留 `IsLowerBound=true`。规划系数为 400,000 × 70% = 280,000 实体代理/核心，以及 50,000 × 70% = 35,000 玩家代理/核心，不宣称精确饱和点。

## 假人决策阶梯

| 假人数 | 决策/秒 | 决策 P99 ms | CPU | core-equivalent | 决策/秒/核心 | 队列峰值/容量 |
| ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| 1,000 | 9,576.85 | 0.0023 | 1.01% | 0.1620 | 59,114.67 | 999/1,000 |
| 5,000 | 10,708.71 | 0.0027 | 1.60% | 0.2563 | 41,786.43 | 4,999/5,000 |
| 10,000 | 9,970.32 | 0.0022 | 1.53% | 0.2454 | 40,631.83 | 9,999/10,000 |

三档均达到目标、单 Timer、队列未越界并最终排空、会话全部释放。取 5,000/10,000 高档较低的 40,631.83 decisions/s/core，按 70% CPU 和 20 Hz 得 `floor(40631.83 × 0.70 / 20) = 1,422 robots/core`。10,000 是已验证并发下界，不等于每核规划系数。

## 内存阶梯与模型

每个样本在全新子进程中预热和完全 GC，避免前一档保留的 GC 段污染下一档。完整前后字节见 CSV。

| 会话 | 256 managed/private delta | 1,024 managed/private delta | 4,096 managed/private delta |
| --- | ---: | ---: | ---: |
| 空真人 | 13,756,248 / 18,259,968 | 55,018,688 / 60,592,128 | 220,068,760 / 232,648,704 |
| 空进程内假人 | 14,128,880 / 19,021,824 | 56,509,608 / 57,802,752 | 226,032,456 / 232,656,896 |
| 协议假人逻辑会话 | 285,272 / 417,792 | 1,113,704 / 3,104,768 | 4,441,096 / 9,097,216 |

| 会话 | managed slope B | managed 最大偏差 | private slope B | private 最大偏差 | 规划 B/会话 | 会话/GiB |
| --- | ---: | ---: | ---: | ---: | ---: | ---: |
| 空真人 | 53,727.84 | 0.014% | 56,991.30 | 25.16% | 82,028 | 8,508 |
| 空进程内假人 | 55,183.82 | 0.013% | 56,844.42 | 30.71% | 85,450 | 8,167 |
| 协议假人逻辑会话 | 1,084.56 | 2.746% | 2,266.37 | 33.78% | 3,487 | 200,152 |

托管留存三类都通过 15% 线性门禁。Private Memory 因 GC 段提交粒度不线性，不作为对象线性失败条件；规划字节仍取 managed slope、private slope、任一档最大 delta/session 三者最大，再乘 1.15，所以私有内存峰值没有被丢弃。

## 机器证据与测试

- 原始报告：`tests/Performance/Results/capacity-model-20260714.json`；
- CPU 明细：`tests/Performance/Results/capacity-model-20260714-cpu.csv`；
- 内存明细：`tests/Performance/Results/capacity-model-20260714-memory.csv`；
- `CapacityModelTests`：6/6，通过连续阶梯、预算、斜率、最大档密度、假人频率归一化、混合公式和提交报告契约；
- 容量命令完整运行：23.5 秒，所有 CPU/机器人/内存档通过，总 `Passed=true`。
- 完整回归：`Robot.Core.Tests` 123/123、`GameSvr.Simulation.Tests` 134/134、`GameSvr.ScriptCompatibilityTests` 1,995/1,995；
- 全解决方案 `Release --no-restore` 构建：0 warning、0 error。

复现命令：

```powershell
dotnet run --project .\Performance\LoadTests\Performance.LoadTests.csproj -c Release -- --capacity-model --output .\Performance\Results\capacity-model-20260714.json
dotnet test .\GameSvr.ScriptCompatibilityTests\GameSvr.ScriptCompatibilityTests.csproj -c Release --no-restore --nologo --filter FullyQualifiedName~CapacityModelTests
```

## 结论边界

- S1/S2 是单核确定性 CPU 代理，不是完整 GameSvr；
- 空会话不包含填充背包、真实视野、脚本、Socket/TLS/内核缓冲与 DB cache；
- 协议假人在 GameSvr 仍产生普通玩家会话，部署总量必须同时计 GameSvr 与 RobotSvr；
- 当前系数仅适用于报告所列机器、Release、Workstation GC 和源码版本，环境变化必须重跑；
- 模型用于容量规划，准入和故障保护仍由实时指标、告警和四级过载策略决定。

在以上边界内，每核心实体/玩家/假人和每 GiB 三类会话已具备可执行、带安全余量、可回归的容量模型。
