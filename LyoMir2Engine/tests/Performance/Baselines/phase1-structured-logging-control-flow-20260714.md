# Phase 1 结构化日志与异常控制流验证报告

- 日期：2026-07-14
- 候选工作树基线：`5469cfb0`
- 配置：Release，Windows 11 10.0.26200.8655，Intel Core i9-9900（8C/16T），.NET 8.0.28，X64 RyuJIT，Concurrent Workstation GC
- 设计：`docs/Architecture/ADR/ADR-0102-structured-logging-status-control-flow.md`

## 完成范围

| 领域 | 完成结果 |
| --- | --- |
| 结构模型 | JSON Lines 固定 envelope；Trace～Critical；文本/整数/浮点/布尔类型化字段 |
| 有界队列 | 65,536 总硬上限、4,096 批次硬上限；容量、采样、过滤和写失败计数 |
| 采样与分级 | Trace/Debug 确定性采样；GameSvr 最低级别和批量环境配置 |
| 错误可靠性 | 满队列 Error/Critical 同步 `Console.Error` 兜底；外部写失败隔离计数 |
| GameSvr | `MirLog` 内部结构化，旧 API 保留；管理缓冲在控制台过滤前完整记录类型字段 |
| Gate/LoginSvr | 四套容量 100 的旧字符串队列统一到共享结构化管线，TimedService 批量与停机排空 |
| DBSvr | 4,096 容量/128 批次/100 ms 排空；Program finally 排空，生产直写迁移 |
| Host | GameGate、LoginGate、SelGate、LoginSvr、DBSvr 清空默认日志 provider |
| 高价值诊断 | 三套 SQL 命令和保存重试/熔断/隔离日志改为稳定事件名与类型字段 |
| 协议/会话错误 | Gate 与 LoginSvr 活动直写点迁为 Protocol/Session 事件 |
| 公式解析 | Span 值类型递归下降；语法错误、除零、未知函数、溢出以 `bool/out` 返回 |

## 行为与格式验证

- `StructuredLogJsonFormatter` 输出可由 `System.Text.Json` 逐行解析；UTC、sequence、severity、source、category、event 和 message 完整。
- 文本、整数、浮点和布尔属性分别保持 JSON string/number/number/boolean；引号、反斜线、控制字符、有效代理对和孤立代理项均有确定转义。
- 2 容量队列装满后普通日志明确拒绝，Error 同步兜底；既有两条日志仍按 FIFO 批量排空。
- Debug 三选一采样稳定保留第 3 条；最低 Warning 时 Information 计入 filtered 而不入队。
- Dispose 排空最后一批并拒绝后续写入；注入抛错 TextWriter 后异常不逃逸且 write failure 计数递增。
- GameAdminLogBuffer 保留 Error/GameSvr/Database.Save/Save.Failed 和 Text/Integer 类型值；旧 MessageType/MessageLevel 仍存在。
- 五个 Generic Host 均包含 `ClearProviders`。Gate/LoginSvr 生产协议与会话目标文件无活动 `Console.WriteLine`；DBSvr 的 DBShare、Program、HumDataService、MySQL/SQLite PlayDataService 无直接主日志输出。
- GameGate 退出时 Stop Host 后排空；LoginSvr 停服报告只入队一次，不再重复同步打印。

## 公式兼容与失败路径

- 验证乘加优先级、括号、右结合 `2^3^2`、既有 `-2^2 == 4`、TRUNC、INT、MOD、`%`、小数和固定 RANDOM。
- 验证 decimal 正负极值经 `/0.1` 返回极值，未因保守边界检查误拒绝合法输入。
- null、空白、除零、MOD 零、未知函数、缺少操作数/括号、尾随逗号、无数字、加乘除溢出、负数小数幂和无限幂全部返回 `false`，无异常逃逸。
- 预热后 20,000 次 `1/(2-2)` 生产解析为 0 B，证明失败路径没有异常对象、Substring 或标识符大写字符串分配。

## 微基准

命令：

```powershell
dotnet run --project .\Performance\Benchmarks\Performance.Benchmarks.csproj `
  -c Release --no-build -- `
  --filter *ExceptionControlFlowBenchmarks* --job short
```

BenchmarkDotNet 0.15.8，ShortRun 为 1 次 launch、3 次 warmup、3 次正式迭代；每操作执行 1,024 次除法，其中 512 次无效。

| 方法 | Mean | Ratio | Gen0 | Allocated |
| --- | ---: | ---: | ---: | ---: |
| `StatusReturnControlFlow` | 1.145 μs | 0.000 | 0 | 0 B |
| `ExceptionAsControlFlow` | 2,708.739 μs | 1.001 | 11.7188 | 114,688 B |

状态返回约为异常控制流耗时的 0.00042，约快 2,366 倍，并消除每操作 512 个异常及 114,688 B。ShortRun 是同机方向性微基准，不外推为整服吞吐比例。

## 完整门禁

- 结构化日志/公式专项：35/35 通过。
- Robot.Core：128/128 通过。
- GameSvr.Simulation：135/135 通过。
- GameSvr.ScriptCompatibility：2,121/2,121 通过。
- `LyoMir2.sln` Release：0 warning / 0 error。
- `git diff --check`、UTF-8/BOM/U+FFFD、Markdown/C#/JSON/YAML 和禁改目录检查：全部通过；`BenchmarkDotNet.Artifacts/` 只作为未跟踪本机证据，不提交。

## 边界与后续

本项保留旧日志方法作为兼容入口，因此没有虚假宣称所有历史消息都已领域化；兼容消息至少拥有统一 envelope、级别和来源。高价值 SQL、保存韧性、协议及会话错误已经字段化。

控制台日志不是可靠存储，进程强杀仍可能丢失队列尾部；错误满队列仅保证尝试同步兜底。Phase 1 的行为、CPU/分配趋势和池化内存泄漏总门禁必须在下一条待办单独复核，本报告不提前勾选阶段门禁。

## 回滚

本项无数据库、配置、存档或线协议迁移。回滚提交并重启 GameSvr、Gate、LoginSvr、DBSvr 即可恢复旧控制台格式和公式解析路径；外部日志采集器需与代码版本同步切换纯文本/JSON Lines 规则。
