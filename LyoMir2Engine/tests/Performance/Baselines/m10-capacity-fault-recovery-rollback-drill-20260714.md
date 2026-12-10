# M10 容量、故障、恢复与回滚演练（2026-07-14）

## 范围

在报告编码修复提交 `31d1ad1c` 上重新执行本机容量阶梯，并组合验证数据库故障连续性、四级过载恢复、审计重启恢复、机器人 checkpoint 恢复和 ECS/Robot.Core 灰度回滚。

## 原始证据

| 文件 | SHA-256 |
| --- | --- |
| `tests/Performance/Results/m10-robot-staircase-20260714.json` | `BCF3C838B5E6E7225123B3E059632642E562BD5BFFA282E930BAA8DBBA825B10` |
| `tests/Performance/Results/m10-robot-staircase-20260714.csv` | `22978DC4511EC3D2373B1B5CA1229508ECD789B1AD83717946242D2E72EB2049` |
| `tests/Performance/Results/m10-capacity-model-20260714.json` | `1264F546669015281A2D8727B4AC791029D0512E6BC7516D629FDF9512F593CE` |
| `tests/Performance/Results/m10-capacity-model-20260714-cpu.csv` | `DE602B370A9B7F4801A07296864549E14290F64A30D52B7A93304973E11A8C83` |
| `tests/Performance/Results/m10-capacity-model-20260714-memory.csv` | `F2B1147149BE6B82C23A51C2A2DFD76D75CDEA0DC485071668EA14DF3877A1F6` |

两份 JSON 的 `SourceRevision` 均为 `1.0.0+31d1ad1c04597363524bb395e2b155fae440549c`，环境均记录 Release、Windows、CPU、逻辑核、内存、.NET 与 GC 模式。

## 容量结果

| 证据 | 结果 |
| --- | ---: |
| Robot 1,000/5,000/10,000 阶梯 | 3/3 通过 |
| 实体 AI CPU 阶梯 | 4/4 通过，规划下界 280,000/核心 |
| 玩家世界 CPU 阶梯 | 5/5 通过，规划下界 35,000/核心 |
| src/Robot.Core/Fleet CPU 阶梯 | 3/3 通过，10,000 并发下界 |
| 真人/进程内假人/协议假人内存 | 9/9 子进程样本通过 |

## 演练链

| 链 | 永久验收条件 |
| --- | --- |
| 数据库故障 | critical worker 阻塞时世界 Tick 继续；全部交接与写队列硬容量拒绝；释放后可排空 |
| 过载恢复 | 0→1→2→3 有进入延迟；3→2→1→0 逐级恢复；人工基线不被覆盖 |
| 审计恢复 | JSONL 写穿透/轮转；重启恢复有效事件；畸形尾行与不可写路径显式降级 |
| 机器人恢复 | 新 Store/Runtime 恢复 Tick、生命周期、黑板和随机状态；当前行为配置可漂移 |
| 灰度回滚 | ECS 七条 Authority 链与 Robot.Core 均保留 Disabled/Shadow 和单权威回退 |

## 专项结果

| 专项 | 结果 |
| --- | ---: |
| Robot 容量、Fleet 与运行态恢复 | 12/12 通过 |
| GameSvr 容量、故障、恢复与灰度回滚 | 109/109 通过 |
| M10 专项合计 | 121/121 通过 |

## 完整门禁

| 门禁 | 结果 |
| --- | ---: |
| Robot.Core 完整回归 | 128/128 通过 |
| GameSvr.Simulation 完整回归 | 135/135 通过 |
| ScriptCompatibility 完整回归 | 2,058/2,058 通过 |
| 全解决方案 Release 构建 | 0 warning / 0 error |

## 限制

本轮为同机可重复演练，不是生产 canary、真实 10,000 Socket 或 24 小时长稳；容量系数只适用于报告环境，最终全目标门禁仍需单独证明真实网络、跨图、GC 和整服吞吐。
