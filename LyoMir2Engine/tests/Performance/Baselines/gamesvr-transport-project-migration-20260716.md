# GameSvr.Transport 项目职责迁移验收

- 日期：2026-07-16
- ADR：`docs/Architecture/ADR/ADR-0167-gamesvr-transport-project-boundary.md`
- 边界清单：`docs/Architecture/Inventories/GameSvrTransportBoundary.json`
- 原始基准：`tests/Performance/Results/gamesvr-transport-project-migration-20260716`

## 迁移结果

`GameSvr.Transport` 现在真实拥有 GameGate 与 GameSvr 之间的长度前缀 framing、逻辑包直接 Span 协议适配、跨回调半包池化租约和 GameSvr 输出 envelope。四个生产核心已从 `src/SystemModule/Packet` 删除，没有保留重复实现；GameGate、GameSvr、脚本兼容测试、微基准和负载工具显式引用新项目。独立项目只引用 SystemModule，不反向引用 GameSvr、GameGate、数据库或性能宿主。

`GateOutputEnvelope` 保持 internal，只向 GameSvr、脚本兼容测试和微基准开放友元访问。完整 frame 仍借用输入 Span；只有半包跨 callback 时持有有界 ArrayPool 租约，并在完成、fault、reset、stop 和 dispose 路径清零归还。

## 行为与边界证据

- framing、任意切分点半包、随机粘包、恶意长度、非法逻辑尾包和 legacy 回滚继续在迁移后的类型上执行；
- 直接 parser 预热后 10,000 次、每次 16 包仍为当前线程 0 B，且先完整验证再 dispatch；
- 最大 4,194,308 B 状态机缓存、rent/return、outstanding、清零和协议错误断开语义保持不变；
- 新边界门禁解析解决方案、项目 XML 和 JSON 清单，验证四个新路径存在、四个旧路径不存在、五个消费者显式引用、项目只引用 SystemModule；
- 四个核心禁止出现 GameServerMetrics、Envirnoment、Socket、Channel、Sqlite 或 MySQL 宿主依赖；29 个解决方案项目全部保持 unsafe 编译关闭；
- framing、状态机、直接 parser、网络复制、网络清单和项目边界组合专项 46/46 通过。

## 同配置性能

迁移前数据来自同一台 Intel Core i9-9900、Windows 11、.NET 8.0.28、X64 RyuJIT、Concurrent Workstation GC 上的 2026-07-14 MediumRun 报告；迁移后使用相同 BenchmarkDotNet 工作负载、10 次预热、2 次启动、每次 15 次测量。直接 parser 处理 64 个 20 B header + 256 B body 逻辑包；状态机处理一个 16 KiB frame 的 1 KiB callbacks。

| 工作负载 | 状态 | Legacy Mean | 当前路径 Mean | 当前/Legacy | 当前路径分配 |
| --- | --- | ---: | ---: | ---: | ---: |
| 直接 Span parser | 迁移前 | 3.133 us | 1.445 us | 0.46 | 0 B |
| 直接 Span parser | 项目迁移后 | 5.395 us | 1.952 us | 0.37 | 0 B |
| 池化接收状态机 | 迁移前 | 24.816 us | 678.854 ns | 0.027 | 0 B |
| 池化接收状态机 | 项目迁移后 | 23.078 us | 715.568 ns | 0.031 | 0 B |

迁移后直接 parser 的当前路径 99.9% 区间为 `1.826～2.078 us`，同轮 legacy 为 `4.987～5.802 us`；池化状态机为 `644.646～786.490 ns`，同轮 legacy 为 `18.802～27.354 us`。两条当前路径均保持 0 B，且相对同轮 legacy 的性能优势没有结构性回退。

不能把跨日期绝对均值解释为本次项目迁移收益或确定性退化：本轮 parser 的当前路径和 legacy 都比历史运行慢，而其相对比值从约 0.46 变为 0.37；状态机的新旧绝对值接近，但两者分布均多峰。该基准不包含 Channel、Socket、最终客户端 wire 编码或整服负载，不能外推在线 P99 或吞吐。

## 验证状态

- `Robot.Core.Tests`：128/128 通过；
- `GameSvr.Simulation.Tests`：161/161 通过；
- `GameSvr.ScriptCompatibilityTests`：2438/2438 通过；
- `dotnet build .\LyoMir2.sln -c Release --no-restore --nologo`：0 warning / 0 error；
- UTF-8、U+FFFD、JSON、XML、Markdown 链接与 C# 编译检查通过。

## 回滚

运行时协议回滚仍使用 `LYOMIR2_INTERNAL_GATEWAY_FRAMING=legacy`，主动连接传输仍可用 `LYOMIR2_CLIENT_SOCKET_TRANSPORT=legacy` 回退；默认值、长度前缀、字节序、最大帧和指标名称均未改变。若需要回滚程序集边界，可撤销本次提交，将四个核心恢复到 SystemModule 并移除五个显式项目引用，不涉及存档、数据库或线上协议格式迁移。
