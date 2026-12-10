# Source Generator 候选评估（2026-07-14）

## 结论

- 协议编解码：`PilotRecommended`，仅批准 canonical schema + Span codec 的隔离 PoC，不接入生产；
- 组件查询：`NoGenerator`，3 个生产查询已构造期缓存；
- 静态命令绑定：`ProfileBeforePilot`，代理收益明显但现有 Trace 未证明是热点；
- 动态脚本绑定：`NoMainBuildGenerator`，主构建期看不到运行时 Roslyn 程序集中的模块。

机器可读报告：`tests/Performance/Results/source-generator-evaluation-20260714.json`。

## 环境与方法

| 项目 | 值 |
| --- | --- |
| CPU | Intel Core i9-9900，8C/16T |
| Runtime | .NET 8.0.28 X64，Windows |
| 预热 | 每实现 256 次 |
| 采样 | 11 trial 固定种子洗牌，每 trial 100,000 次，取中位数 |
| 正确性 | 预热与所有正式 trial 的校验和必须一致 |
| 分配 | `GC.GetAllocatedBytesForCurrentThread()`，按操作折算 |
| 实现边界 | 手写 generated-shape proxy，不是生产 Roslyn Generator |

## 生产清单

| 候选 | 数量/现状 |
| --- | ---: |
| 自定义 Source Generator 实现 | 0 |
| `Packets` 类型 | 35 |
| 手写 packet writer / reader | 32 / 32 |
| 构造期缓存的生产 DefaultEcs 查询 | 3 |
| 静态 `BaseCommond` 组 | 164，反射发现与 Invoke |
| 动态脚本文件 / `IScriptModule` | 1,790 / 1,785，运行时反射发现 |

## 协议 codec 上界

输入为真实 `SystemModule.ClientPacket` 12 字节布局。三条路径在全部 trial 中得到相同校验和 `381833361`。

| 实现 | ns/op | B/op | 相对当前 | 分配下降 |
| --- | ---: | ---: | ---: | ---: |
| current `GetBuffer()` | 155.797 | 424 | 1.00x | 0% |
| generated-shape array | 13.547 | 40 | 11.50x | 90.57% |
| generated-shape reused Span | 17.304 | 0 | 9.00x | 100% |

数组代理本轮略快于复用 Span，不应据此选择所有权模型；核心证据是两者都消除了 MemoryStream/BinaryWriter 和中间复制，而 Span 路径还消除了最终数组分配。只有调用方接受目标 Span 时才能获得 0 B，保留 `GetBuffer(): byte[]` 契约时至少仍需最终数组。

协议 PoC 必须先覆盖：小端整数、定长 Pascal 字符串、空串/截断、嵌套包、数组、短缓冲拒绝、旧新黄金字节和随机差分。没有 schema 时直接从字段反射生成会把别名字段和非线性语义错误地写入线协议。

## 静态命令绑定上界

两条路径在全部 trial 中得到相同校验和 `1118174225`。

| 实现 | ns/op | B/op | 相对反射 | 分配下降 |
| --- | ---: | ---: | ---: | ---: |
| `MethodInfo.Invoke` | 33.852 | 40 | 1.00x | 0% |
| generated-shape delegate | 0.928 | 0 | 36.48x | 100% |

该结果只隔离 Invoke 与 `object[]`。现有 `hotspots-20260712.md` 不含 CommandManager、BaseCommond 或 MethodInfo.Invoke；在命令重负载剖析前，不批准把 164 个组迁入生成注册表。

## 组件查询与动态脚本

- `DefaultEcsHighVolumeEntityWorld`、`DefaultEcsMonsterWorld`、`DefaultEcsPlayerProjectionWorld` 都把 `EntitySet` 保存为 readonly 字段，只在构造函数调用一次 `.AsSet()`；不存在每 Tick 反射或查询构建可供生成器消除。
- 动态脚本由 `ScriptCompiler` 在运行时编译并加载进 collectible `ScriptLoadContext`。主 GameSvr 编译期生成器无法枚举 1,785 个模块；在动态 Compilation 中运行生成器会增加每次未命中缓存的编译工作，并必须重现模块排序、catalog、按需 Import、AutoRegister 和卸载边界。

## 复现

```powershell
dotnet build .\Performance\Benchmarks\Performance.Benchmarks.csproj -c Release --no-restore --nologo
dotnet run --project .\Performance\Benchmarks\Performance.Benchmarks.csproj `
  -c Release --no-build -- `
  --source-generator-evaluation `
  --output .\Performance\Results\source-generator-evaluation-20260714.json

dotnet test .\GameSvr.ScriptCompatibilityTests\GameSvr.ScriptCompatibilityTests.csproj `
  -c Release --no-restore --nologo --filter FullyQualifiedName~SourceGeneratorEvaluationTests
```

## 验证门禁

| 验证项 | 结果 |
| --- | --- |
| Source Generator 评估专项 | 5/5 通过 |
| Robot.Core | 123/123 通过 |
| Simulation | 134/134 通过 |
| ScriptCompatibility | 2,022/2,022 通过 |
| 全解决方案 Release 构建 | 0 warning / 0 error |

## 限制

- 微基准不包含 Socket、加密、队列、脚本解析或世界 Tick，不能外推整服吞吐；
- generated-shape proxy 证明可达代码形态，不证明 Generator 的增量构建、诊断、IDE 或发布集成质量；
- 本项没有新增 Analyzer 引用、生产 `.g.cs` 或生产路径调用；
- 机器、Runtime、调用契约或 packet schema 变化后必须重跑。
