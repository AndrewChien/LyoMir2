# LyoMir2 真实运维恢复演练基线

- 日期：2026-07-16
- Run ID：`20260716T113518364Z-21248-a56da50c`
- 计划汇总 SHA-256：`5E32D5FEF1C434C25B337D5F579993F93A1128549A28C0948CC612D8B17AB4D0`
- 场景汇总 SHA-256：`3A2B9CFAD8DED4C2B882B3C472C057694D906CD90C3CD9A994D43FB0416EC326`
- 归一化结果：`tests/Performance/Baselines/operational-recovery-drill-20260716.json`
- 复现入口：`tests/Performance/LoadTests/Invoke-OperationalRecovery.ps1`
- 执行计划：`game-test.operational-drills.config.json`

## 结论

Release `win-x64` 的 GameSvr、DBSvr 和 MariaDB 11.4.5 真实多进程拓扑完成五个范围内场景，`Passed=true`、`OwnedProcessCleanupPassed=true`。演练只使用隔离端口、临时数据库和本轮记录的 PID；结束后没有 GameSvr、DBSvr、MariaDB 演练进程或监听端口遗留。用户于 2026-07-16 明确取消的 24 小时整服长稳保持 `excluded`，没有执行，也不再作为验收条件。

## 恢复结果

| 场景 | 故障注入 | 关键机器断言 | 结果 |
| --- | --- | --- | --- |
| 真实 Socket 断开/恢复 | 在父验证连接和真实 GameSvr 连接均已接入后强杀 owned DBSvr，并以原角色端口重启 | GameSvr 保持 ready，世界 Tick `122→133`；停机保存明确失败；恢复后连接数 `2`，保存/回读/SQL 行一致 | 通过 |
| 真实数据库停机/恢复 | 强杀 owned MariaDB，并以原 datadir/端口重启 | GameSvr、DBSvr 均未退出，世界 Tick `298→312`；写入在 `5,127 ms` 内失败，小于 `15,000 ms` 硬上限；恢复后读写和 SQL 一致 | 通过 |
| 生产式 GameSvr 重启 | 强杀 PID `25320` 并从同一 Release 发布物启动新进程 | 新 PID `28144` ready，DBSvr 连接数恢复为 `2`，重启前角色状态完整回读 | 通过 |
| 跨图事务阶段门禁 | 执行生产五阶段跨图消息/事务门禁 | 128 图、512 Tick、4 回放、65,536 执行；4 Worker/4 线程，`maxPerMap=1`；8,192/8,192 消息、1,024 转移；哈希 `0x4F5486FEE16EC315` | 通过 |
| Feature/checkpoint 回滚 | 复用 M10 已验收 Disabled/Shadow 单权威和 checkpoint 恢复机器证据 | 回滚路径、恢复状态和已有原始结果仍由防回归测试引用 | 通过 |

## 拓扑与判定

MariaDB 使用固定 SHA-256 的官方 Windows x64 便携包，不注册 Windows 服务。readiness 分别使用 MariaDB `SELECT 1`、DBSvr 角色 TCP 与 Admin `/health`、GameSvr Admin `/health` 和 `/metrics/snapshot`，没有以固定 sleep 代替服务就绪。Socket 场景验证的是 GameSvr↔DBSvr 角色数据真实 TCP 连接；它不宣称执行物理网卡断电，也不重复外推为 GameGate 或 RobotSvr 链路测试。

原始证据位于被忽略的 `.game-test/artifacts/20260716T113518364Z-21248-a56da50c`。版本化 JSON 保存计划/场景汇总、自动化输入和各组件日志的长度与 SHA-256，不提交包含本机绝对路径或运行日志的临时目录。脚本重跑时重新发布当前源码、按字节复制五个部署配置、校验 MariaDB 归档哈希，并在异常超时后只终止本轮 runner 进程树。

## 边界

本报告完成的是根 TODO 中仍属范围的断网、数据库故障、跨图、重启恢复和回滚组合演练。24 小时长稳已按用户指示取消，保持明确排除状态；取消长稳不会降低其余场景的通过条件，也不会把短时 SQLite/loopback 单测冒充本报告中的 MariaDB 和跨进程恢复结果。
