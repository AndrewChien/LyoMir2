# Phase 2 网关网络压力门禁验证报告

- 日期：2026-07-15
- 对照基线提交：`f569093d`（Phase 2 网络线程隔离）
- 自动化运行 ID：`20260714T191159571Z-36668-a60dd374`（UTC）
- 场景运行 ID：`gateway-20260714T191215868Z-9532`（UTC）
- 配置：Release，Windows x64，1,000 连接，每连接 64 条，256 B 正文，3 试次，固定种子 20260715，单场景 30 秒硬超时
- 设计：`docs/Architecture/ADR/ADR-0112-phase2-gateway-network-pressure.md`

## 实现范围

新增 `Performance.LoadTests --gateway-network-pressure`，直接驱动 GameGate 生产 `SendQueue`、`ServerManager` 和共享 `InternalGatewayReceiveStateMachine`。发送侧只替换最终 Socket 委托为可控 headless transport，用于稳定阻塞或立即完成；队列、额度、断开、引用代际、接收状态机和池化清理由生产实现负责。

根 `game-test.config.json` 有两个严格依赖步骤：从当前源码发布 LoadTests 到 `.game-test/publish`，然后执行发布产物。计划参数均为 JSON 字符串数组。`-ValidateOnly` 先确认 config version、两步依赖图、仓库根、发布根和证据根；正式执行保存 plan snapshot、逐步骤 stdout/stderr、exit code、summary 和场景 JSON。

## 正式结果

自动化 summary 状态为 `passed`，发布与压力步骤退出码均为 0，压力 stderr 为 0 B。15 个场景试次全部 `Completed=true`、`Passed=true`，同场景三次状态哈希一致。

| 场景 | 试次 | 操作数 | 最大排队条数 | 最大排队字节 | 结果 |
| --- | ---: | ---: | ---: | ---: | --- |
| 慢客户端隔离 | 3 | 191,811 | 1 | 256 B | 健康连接全部推进，无错误断开 |
| 恶意包与半包状态机 | 3 | 3,207 | 64 | 16,384 B | 超大/非法/截断/粘包均按契约拒绝或 fault |
| 连接风暴 | 3 | 192,000 | 0 | 0 B | 192,000 条全部接受并完成 |
| 发送积压硬上限 | 3 | 390 | 64 | 16,384 B | 每连接与全局各形成一次确定拒绝 |
| 重连代际隔离 | 3 | 201 | 1 | 256 B | 旧实例取消不影响同 ID 新实例 |
| **合计** | **15** | **387,609** | **64** | **16,384 B** | **全部通过** |

汇总计数：accepted 384,585，rejected 3,009，disconnected 3,012。拒绝和断开主要来自 3,000 个超大正文、3 个入站每连接超限、6 个发送积压超限和 3 个旧代际关闭；它们都是场景预期结果，不是失败。

所有试次最终 `FinalQueueMessages=0`、`FinalQueueBytes=0`、`LeakedConnectionStates=0`。截断帧场景累计 pool rent/return 为 `3/3`。没有未完成场景、超时、异常或断言失败。

## 场景断言

| 风险 | 机器可判定断言 |
| --- | --- |
| 慢客户端 | 慢连接保持 1 条阻塞时，999 个健康连接各 64 条全部完成；健康连接 pending=0 且未断开 |
| 恶意包 | 1,000 个超大正文全部拒绝且入站额度保持 0；合法正文精确占满 64 条后下一条拒绝；非法长度 fault；截断 lease 在 Dispose 清零归还 |
| 连接风暴 | 每试次 64,000 条 accepted=sent，拒绝 0；关闭后 connection state、queue count 和 bytes 均为 0 |
| 发送积压 | 阻塞 transport 下每连接 64 条/16 KiB 精确占满；全局 64 条/16 KiB 精确占满；各自下一条只断开目标连接 |
| 重连 | 同一 SessionId 的旧、新对象拥有独立 pending；关闭旧实例后新实例不断开并可继续发送 |

## 复现命令

```powershell
powershell.exe -NoProfile -ExecutionPolicy Bypass `
  -File C:\Users\lyo\.codex\skills\game-automation-testing\scripts\Invoke-GameTestPlan.ps1 `
  -Plan .\game-test.config.json `
  -ValidateOnly

powershell.exe -NoProfile -ExecutionPolicy Bypass `
  -File C:\Users\lyo\.codex\skills\game-automation-testing\scripts\Invoke-GameTestPlan.ps1 `
  -Plan .\game-test.config.json
```

本机原始证据位于 `.game-test/artifacts/20260714T191159571Z-36668-a60dd374`，该目录按约定忽略，不作为源码提交内容。

## 限制

- 本轮使用生产队列、额度、断开和状态机，但 transport 是受控 headless 委托，不是 1,000 个真实 TCP Socket。
- 未启动完整 GameGate、GameSvr、数据库或真实客户端，不包含内核缓冲、端口、NAT、跨机网络和玩法负载。
- 连接风暴的瞬时排队峰值可为 0，因为立即完成 transport 能在采样前排空；场景验收依据 accepted/sent、拒绝、断开和最终状态，硬上限由发送积压场景精确验证。
- 耗时受预热和线程调度影响，不作为性能前后提升结论；本项只建立安全与稳定性门禁。
- 真实 Socket 风暴、断网、24 小时长稳和整服容量仍属于最终上线演练，不由本项替代。

因此本项只关闭“通过慢客户端、恶意包、连接风暴、发送积压与重连压测”。

## 完整验证

- 自动化计划验证：`Valid=true`，2 个步骤，发布根和证据根均位于仓库约定目录。
- 自动化正式计划：2/2 步骤通过；发布与压力命令 exit code 均为 0。
- 网关压力专项：3/3 通过。
- Phase 2 网络组合：120/120 通过。
- Robot.Core：128/128 通过。
- GameSvr.Simulation：135/135 通过。
- GameSvr.ScriptCompatibility：2,244/2,244 通过。
- `LyoMir2.sln` Release：0 warning / 0 error。
- JSON、Markdown 围栏、UTF-8/BOM、U+FFFD、CRCRLF、`git diff --check` 与两个禁改目录差异审计：通过。
