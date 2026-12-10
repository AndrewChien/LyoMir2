# 过载审计与自动恢复验证（2026-07-14）

## 验证范围

验证四级过载的 requested、世界 applied、过载期间人工基线重算和自动恢复具有独立持久审计，且队列、文件、最近事件和故障模式全部有界、可见，不会因审计故障阻塞保护或静默永久修改玩法。

## 持久化边界

| 项目 | 默认值 | 硬边界/行为 |
| --- | ---: | --- |
| 生产者队列 | 1,024 | `TryWrite`，满时不阻塞并累计丢弃 |
| 最近事件 | 256 | 不可变数组发布，启动从文件恢复 |
| 单文件 | 4 MiB | 写前轮转，严格 UTF-8 JSONL |
| 文件总数 | 8 | 活动文件 + 7 个归档，删除最老 |
| 持久性 | 每事件 | `WriteThrough` + `Flush(true)` |
| 查询 | 100，最大 500 | GameSvr loopback/Bearer；AdminWeb PageAccess |

## 专项结果

审计、保护、锁门禁和页面专项组合 11/11 通过。真实临时文件系统结果：

- 容量 2 的未消费队列：2 条接收，第三条立即拒绝，Dropped=1；
- 进入轻度和恢复正常均产生 requested/applied，恢复事件显式 `Recovery=true`，应用 Tick=502；
- 12 条事件触发 4 KiB/3 文件测试轮转，文件数和每文件字节均未越界；
- 所有完整行可由 `System.Text.Json` 解析；
- 畸形尾行在重启时计数并跳过，有效最近事件仍可查询；
- 不可写路径产生 Degraded/LastFailure，但过载状态机仍进入 LightDegradation；
- GameSvr 和 AdminWeb 两级审计 GET 分别保留 loopback/Bearer 与 PageAccess。

## 完整回归

- `Robot.Core.Tests`：123/123 通过；
- `GameSvr.Simulation.Tests`：134/134 通过；
- `GameSvr.ScriptCompatibilityTests`：1,989/1,989 通过；
- `dotnet build .\LyoMir2.sln -c Release --no-restore --nologo`：0 warning、0 error。

## 恢复与玩法不变量

- 恢复仍按稳定 30 秒后只下降一级执行，保护到正常必须经过三段窗口；
- 每个恢复 requested 和世界 applied 都进入专用台账；
- 人工运行参数与过载覆盖层分离，过载中改人工值会产生 `EffectiveActionsUpdated`；
- 回到 Normal 使用当前人工基线；
- 审计文件不被读取为控制命令，不回写环境变量、INI 或玩法配置；
- 重启时只恢复历史审计视图，不恢复旧过载级别。

## 页面限制

AdminWeb 运行观测页已显示审计健康、容量、丢弃/失败/畸形数和最近事件，980px/620px 响应式规则及 Razor Release 编译通过。当前会话此前按浏览器技能检查，浏览器实例列表为 `[]`，因此没有桌面/移动截图、像素重叠和真实点击链结论。
