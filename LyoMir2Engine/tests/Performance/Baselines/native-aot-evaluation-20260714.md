# Native AOT 候选与边界评估（2026-07-14）

## 验证范围

本基线评估三个网关、独立协议假人/压测宿主、合并式进程内压测器和 GameSvr。目标是确定哪些进程可以显式发布为 Native AOT、哪些仍需整改，以及哪些必须保留 JIT 动态代码能力；不在本项比较 JIT+PGO、ReadyToRun 和 Native AOT 的性能差异。

## 环境与发布策略

| 项目 | 值 |
| --- | --- |
| OS | Windows NT 10.0.26200.0，win-x64 |
| SDK | 11.0.100-preview.5.26302.115 |
| 目标 | net8.0 / Release / self-contained Native AOT |
| global.json | 不存在；本次由 .NET 11 preview SDK 驱动 |
| 启用方式 | `-p:LyoMir2NativeAotEvaluation=true` |
| Globalization | `InvariantGlobalization=false` |
| ILC | `IlcOptimizationPreference=Speed`，`StripSymbols=true` |

该属性只由四个候选可执行项目条件导入。普通 Release 不启用 AOT；GameGate 的常规 C# 10 设置也保持不变。SystemModule 作为 `netstandard2.1` IL 库隔离 `PublishAot` 的全局传播。

## 发布与运行结果

| 项目 | 分类 | 原生 EXE | 符号文件 | 最终 AOT/裁剪警告 | 最小运行探测 |
| --- | --- | ---: | ---: | --- | --- |
| LoginGate | Approved | 4,333,056 B | 19,294,692 B | 0 | `Count=0`，2 秒后存活，stderr 0 B |
| SelGate | Approved | 4,368,384 B | 19,704,292 B | 0 | `Count=0`，2 秒后存活，stderr 0 B |
| GameGate | Conditional | 9,718,784 B | 45,337,060 B | `IL2104`、`IL3053` | `Count=0`，2 秒后存活，stderr 0 B |
| RobotSvr | Approved | 7,089,152 B | 33,793,012 B | 0 | `--help` 内容完整，exit 0，stderr 0 B |
| Performance.LoadTests | Blocked | 不适用 | 不适用 | `LYOAOT002` 主动阻断 | 引用 GameSvr，不执行 |
| GameSvr | Prohibited | 不适用 | 不适用 | `LYOAOT001` 主动阻断 | Roslyn 动态脚本，不执行 |

符号文件是最终复发目录内所有 `.pdb` 之和，与运行部署 EXE 分列；相同原生 EXE 的 PDB 总量在不同发布轮次可能变化，因此不作为可复现部署大小门禁。JSON 原始证据位于 `tests/Performance/Results/native-aot-evaluation-20260714.json`。

GameGate 的警告来自 Spectre.Console 0.44.0（`IL2104`）和 SixLabors.ImageSharp 2.0.0（`IL2104`、`IL3053`）。它能生成原生 EXE 并通过启动探测，但不满足零警告批准门禁；不得通过 `NoWarn` 或裁剪警告抑制把它提升为 Approved。

## 兼容性整改

- 三个网关日志不再读取 `Exception.TargetSite`，保留异常类型全名和完整异常文本，消除该反射元数据依赖；
- RobotSvr 的遥测文档、回放输入和命令输出使用源生成 `RobotSvrJsonContext`；
- 回放继续使用 Web camelCase、大小写不敏感输入和 camelCase 字符串枚举，遥测继续输出缩进 JSON，逐行回放输出和哈希输入保持紧凑 JSON；
- GameGate 仅在 AOT opt-in 配置中使用 C# 12，以满足 Configuration Binder 源生成器要求，普通项目语言版本不变；
- GameSvr 和 Performance.LoadTests 分别以 `LYOAOT001`、`LYOAOT002` 在构建准备阶段拒绝 `PublishAot=true`。

## 回归与构建门禁

- Native AOT 项目/报告契约：7/7；
- RobotSvr 回放、宿主、遥测专项：15/15；
- `Robot.Core.Tests`：123/123；
- `GameSvr.Simulation.Tests`：134/134；
- `GameSvr.ScriptCompatibilityTests`：2,002/2,002；
- 全解决方案普通 `Release --no-restore`：0 warning、0 error；
- AOT 复发：LoginGate、SelGate、RobotSvr 零 AOT/裁剪警告，GameGate 仅保留报告中的第三方 `IL2104`/`IL3053`；
- 负向门禁：GameSvr exit 1 + `LYOAOT001`，Performance.LoadTests exit 1 + `LYOAOT002`。

## 复现命令

```powershell
dotnet publish .\LoginGate\LoginGate.csproj -c Release --no-restore -p:LyoMir2NativeAotEvaluation=true -o $env:TEMP\LyoMir2-AotEvaluation-LoginGate-20260714
dotnet publish .\SelGate\SelGate.csproj -c Release --no-restore -p:LyoMir2NativeAotEvaluation=true -o $env:TEMP\LyoMir2-AotEvaluation-SelGate-20260714
dotnet publish .\GameGate\GameGate.csproj -c Release --no-restore -p:LyoMir2NativeAotEvaluation=true -o $env:TEMP\LyoMir2-AotEvaluation-GameGate-20260714
dotnet publish .\RobotSvr\RobotSvr.csproj -c Release --no-restore -p:LyoMir2NativeAotEvaluation=true -o $env:TEMP\LyoMir2-AotEvaluation-RobotSvr-20260714

dotnet publish .\GameSvr\GameSvr.csproj -c Release --no-restore -p:PublishAot=true -r win-x64
dotnet publish .\Performance\LoadTests\Performance.LoadTests.csproj -c Release --no-restore -p:PublishAot=true -r win-x64

dotnet test .\GameSvr.ScriptCompatibilityTests\GameSvr.ScriptCompatibilityTests.csproj -c Release --no-restore --nologo --filter FullyQualifiedName~NativeAotEvaluationTests
```

## 结论边界

- Approved 表示本机 SDK/RID 下发布零 AOT/裁剪警告且最小运行探测通过，不替代真实协议流量与长期稳定性验证；
- GameGate 保持 Conditional，移除或升级控制台 Logo 图像依赖并重新得到零警告前不得生产批准；
- Performance.LoadTests 的进程内探针继续用 JIT；外部协议容量与压测可使用 RobotSvr；
- GameSvr 的 Roslyn 运行时编译和 collectible load context 是功能契约，不能为追求 AOT 强行删除；
- SDK、目标运行时、RID 或第三方包变化后必须重跑本报告。

在这些边界内，Native AOT 候选、阻断条件和生产批准标准已有可执行、可回归、可审计的结论。
