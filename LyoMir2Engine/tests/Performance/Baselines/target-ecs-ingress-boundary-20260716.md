# 目标架构 ECS 外部入口命令边界验收报告

- 日期：2026-07-16
- 设计：`docs/Architecture/ADR/ADR-0164-target-ecs-ingress-boundary.md`
- 清单：`docs/Architecture/Inventories/EcsMutationIngressBoundary.json`

## 生产路径

| 来源 | 后台职责 | 命令边界 | 世界应用点 |
| --- | --- | --- | --- |
| 网络 callback | 池化复制、协议解析、会话校验 | `WorldCommandBuffer.TryEnqueueInput` | `Inputs/DrainWorldInputs` |
| 数据库 Worker | 执行脱离世界的 SQL/存储函数 | `EnqueueWorldDomainCommand` | `Inputs/DrainWorldDomainCommands` |
| 动态脚本 | 构造纯标量怪物命令 | `MonsterScriptCommandBuffer.TryEnqueue` | Authority Tick 限量 playback |
| 脚本重载 Worker | 编译并生成结果 DTO | 有界 reload completion queue | `Inputs` 阶段 drain |

数据库 API 硬化前存在 `completionRequiresWorld=false` 通用旁路；虽然唯一调用只更新账户缓存，仍无法证明未来 completion 不会触碰 ECS。本次删除参数、WorkItem 标志和 Worker 直调分支，所有 completion 统一进入世界命令交接。

## 既有同配置与故障数据

| 门禁 | 对照/配置 | 结果 |
| --- | --- | --- |
| 1 KiB 网络 callback | 直接借用 1.577 ns / 0 B | 池化有界队列往返 250.499 ns / 0 B |
| 数据库阻塞 | 队列 2 条、256 B；单项上限 512 B | 世界 5/5 Tick；额外条数和 513 B 即时拒绝；恢复后积压归零 |
| 脚本 ECS 并发 | 容量 128，256 生产者 | 恰好接受/回放 128 条，无超量、丢失或重复 |
| 脚本 ECS 默认预算 | 容量 4,096 | 每 Tick 最多回放 1,024 |

网络基准是进程内局部边界，不含真实 Socket 调度；数据库是进程内 SQLite/故障信号，不冒充生产 MySQL 长稳；脚本数据验证有界性而非吞吐提升。

## 自动门禁

总验收测试验证：

1. 四条入口清单均为 bounded 且 `directEcsMutation=false`；
2. 网络 parser 只能 `EnqueueUserMessage`，不能调用 `ProcessUserMessage`；
3. 数据库 completion API 不再含布尔旁路，Worker 不能直接执行 completion；
4. 脚本桥只调用 `TrySubmitScriptCommand`，命令存储为固定数组并由世界回放；
5. 四个 callback 源码根目录反向扫描不存在 ECS World、Authority 生命周期、结构 playback 或组件同步引用。

## 全量验证

| 验证项 | Release 结果 |
| --- | --- |
| `Robot.Core.Tests` | 128/128 通过 |
| `GameSvr.Simulation.Tests` | 153/153 通过 |
| `GameSvr.ScriptCompatibilityTests` | 2,423/2,423 通过 |
| `LyoMir2.sln` | 0 warning / 0 error |

## 回滚与限制

网络输入和脚本命令隔离是不可关闭的不变量。ECS Authority 可退回 Shadow/Disabled，数据库/网络/脚本队列容量与 Tick 预算可调整但不能取消硬上限。地图/区域单写者、真实断网/数据库长稳和最终回滚演练仍由独立 TODO 验收。
