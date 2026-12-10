# Phase 1 Span 协议解析验证报告

- 日期：2026-07-14
- 候选工作树基线：`3b45fe16`
- 配置：Release，Windows 11 10.0.26200.8655，Intel Core i9-9900（8C/16T），.NET 8.0.28，X64 RyuJIT，Concurrent Workstation GC
- 设计：`docs/Architecture/ADR/ADR-0100-phase1-span-protocol-parsing.md`

## 完成范围

| 协议面 | 完成结果 |
| --- | --- |
| 默认消息 | `ClientPacket` 12 字节固定布局通过 Span/BinaryPrimitives 读写，别名字段与旧解析器一致 |
| 网关内部头 | `PacketHeader` 20 字节固定布局通过 Span/BinaryPrimitives 读写 |
| EDcode | 字节/字符 Span 直接解码默认包；旧数组/字符串 API 委托到同一实现 |
| 客户端入口 | LoginGate、SelGate、GameGate 不再复制默认包编码切片，异常长度在读取前拒绝 |
| GameSvr 网关 | 内部头和默认包直接读取接收 Span，正文只在遗留字符串领域边界解码 |
| src/GameSvr/DBSvr | 两端统一解析 `RequestServerPacket`；DBSvr 去除完整帧范围数组与通用 BinaryReader 解析 |
| RobotSvr | 去除 `GetRange().ToArray()` 和消息头/正文子字符串；正文持有原字符串 Memory |
| 固定二进制字段 | 能力、地图头和校验码改为显式小端 `BinaryPrimitives` |

`RequestServerPacket` 的三个变长字段需要由请求对象跨解析调用持有，因此在字段最终所有权边界各复制一次；这不是临时切片。合法线格式保持 `# + Int32 总长度 + Int32 QueryId + UInt16/字段 × 3 + !` 不变，GB2312 EDcode 格式也未改变。

## 差分与异常门禁

- `ClientPacket`：固定种子 10,000 组随机 12 字节输入，新旧解析逐字段一致，新 writer 与原始字节一致。
- `PacketHeader`：固定种子 10,000 组随机 20 字节输入，新旧解析逐字段一致，新 writer 与原始字节一致。
- `RequestServerPacket`：1,000 组随机 Message/Packet/CheckKey 长度与内容逐字段对照；包含空 Message/Packet。
- 截断固定头、DB 帧任意长度截断、错误 `#`/`!`、错误声明长度和尾随数据均拒绝，不返回部分对象。
- 活动入口源码门禁确认不再使用默认包范围复制、DB `data[1..5]`、DBSvr 整包切片及 RobotSvr `GetRange().ToArray()`。

## 微基准

命令：

```powershell
dotnet run -c Release `
  --project .\Performance\Benchmarks\Performance.Benchmarks.csproj -- `
  --filter "*ProtocolSpanBenchmarks*" --job short --memory
```

每次 Benchmark 操作解析 1,024 个相同合法帧。旧路径包含 `_frame[2..^1]`、旧 DecodeBuf 返回数组和通用包解析；Span 路径从原帧直接解码固定默认头。

| 方法 | Mean | Error | StdDev | Ratio | Gen0 | Allocated |
| --- | ---: | ---: | ---: | ---: | ---: | ---: |
| `SpanDecodePacket` | 39.81 μs | 69.88 μs | 3.830 μs | 0.28 | 13.6719 | 112 KB |
| `LegacySliceDecodePacket` | 143.77 μs | 29.81 μs | 1.634 μs | 1.00 | 57.6172 | 472.01 KB |

平均耗时约下降 72.3%，分配约下降 76.3%。ShortRun 的耗时置信区间较宽，只用于同机方向性比较；分配差异由 MemoryDiagnoser 和专项线程分配断言共同约束。Span 路径每个包仍返回一个 `ClientPacket` 对象，故每操作保留 112 KB，未虚假声明零分配。

## 完整门禁

- Phase 1 Span 专项：10/10 通过。
- Robot.Core：128/128 通过。
- GameSvr.Simulation：135/135 通过。
- GameSvr.ScriptCompatibility：2,075/2,075 通过。
- `LyoMir2.sln` Release：0 warning / 0 error。
- 严格 UTF-8、BOM 保持、U+FFFD、Markdown/C# 结构、`git diff --check` 与禁区改动审计：通过。

## 未包含与后续

旧 Socket 回调统一、半包/粘包状态机、池化接收所有权、复杂变长对象零临时数组、广播共享负载、拥塞合并、连接级背压及慢客户端/恶意包压力测试属于 Phase 2，仍未完成且未勾选。DB 接收聚合器仍保留跨回调拥有的数组；本项只避免在完整帧进入解析器之前再创建一份切片。

## 回滚

本项无数据迁移。若出现未覆盖的客户端或 DB 协议差异，停止受影响服务，回退本提交并重启即可；合法协议录制可用于回退前后的逐包差分。
