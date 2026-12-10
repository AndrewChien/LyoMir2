# 旧引擎脚本差分回放验证报告（2026-07-13）

## 目的

本报告记录 Phase 8「扩展脚本兼容测试与旧引擎对照回放」的确定性正确性门禁。它不是吞吐/延迟基准，不给出性能提升百分比；目标是让旧引擎公共脚本语义拥有可追溯、逐步比较、可重复的回归证据。

## 基线与证据

Fixture：`tests/GameSvr.ScriptCompatibilityTests/Fixtures/legacy-script-replay-v1.json`。

冻结的只读旧源码共五个文件：

| 文件 | 字节数 | SHA-256 |
|---|---:|---|
| `ScriptParsers.cs` | 102,749 | `c60737b4224c88d8e1d0a6d404d9a7c46b7c29b54a06128cc512d84acf75c6e7` |
| `ExecutionCode.cs` | 26,689 | `f1fb2d0129d0d3e210859a957d0ac1f783e889090f12baf35b2a6fc4d340a88e` |
| `ConditionCode.cs` | 17,025 | `3569249584ee8aa37ae8582682f3e5dfb7f670530cb8d9905aa9f39c2aa446d4` |
| `ExecutionProcessingSys.cs` | 752,435 | `28fa218f800c67f1ae4683b63f8f91ada002c24a9392333d423b9d3eb35c8007` |
| `ConditionProcessingSys.cs` | 303,813 | `8ea27cc6a3f498c12cd4414323b0319b28863dfeb9c240d20014231501978650` |

摘要按原始字节计算，源码 marker 另行证明动作/条件定义和分发表仍存在。禁止修改目录仅被读取；摘要变化必须人工重新取证，测试不会自动更新 Golden。

## 覆盖矩阵

### Fixture 规模

| 项目 | 数量 |
|---|---:|
| 解析 Golden 案例 | 7 |
| 回放场景 | 5 |
| 动作步骤 | 28 |
| 条件步骤 | 15 |
| 总步骤 | 43 |
| Feature Flag 路径 | 2（整数 ID / 字符串回退） |
| 场景差分用例 | 10 |
| 新增 xUnit 用例 | 19 |

### 语义覆盖

- 变量族：冻结旧基线与当前实现共有的 `P/N/S`。
- 动作：`MOV`、`INC`、`DEC`、`SUM`、`MUL`、`DIV`、`PERCENT`。
- 条件：`EQUAL`、`LARGE`、`SMALL`。
- 结构：两参数和三参数算术、跨 `P/N` 复制、`S` 字符串复制/拼接、负值、`NOT` 与 `!`。
- 解析：引擎前缀、旧命令名、BOM、NBSP、全角空格、零宽字符。
- 确定性：十个回放组合重复 16 轮，共记录 1,376 个步骤轨迹，SHA-256 必须稳定。

`U/T/J/Z` 等持久变量属于当前扩展能力，已由既有专项覆盖，但旧冻结源码不具备同一公共入口，所以本报告不把它们计入旧引擎差分。版本 1 也不覆盖地图、物品、数据库、网络、随机数、时钟或完整 NPC 服务进程。

## 执行方式

当前侧调用生产私有解析器与生产 `NormNpc` 动作/条件处理器；旧侧使用与当前实现无依赖的冻结 Oracle。每一步比较所有观察变量，条件步骤额外比较布尔结果，最后再与 Fixture 的旧 Golden 终态比较。

专项命令：

```powershell
dotnet test .\GameSvr.ScriptCompatibilityTests\GameSvr.ScriptCompatibilityTests.csproj -c Release --nologo --filter FullyQualifiedName~LegacyScriptDifferentialReplayTests

dotnet test .\GameSvr.ScriptCompatibilityTests\GameSvr.ScriptCompatibilityTests.csproj -c Release --nologo --filter "FullyQualifiedName~LegacyScriptDifferentialReplayTests|FullyQualifiedName~TxtParserCompatibilityTests|FullyQualifiedName~ScriptVariableIntegerIdTests|FullyQualifiedName~ScriptEcsCommandBoundaryTests"
```

固定门禁：

```powershell
dotnet test .\Robot.Core.Tests\Robot.Core.Tests.csproj -c Release --nologo
dotnet test .\GameSvr.Simulation.Tests\GameSvr.Simulation.Tests.csproj -c Release --nologo
dotnet test .\GameSvr.ScriptCompatibilityTests\GameSvr.ScriptCompatibilityTests.csproj -c Release --nologo
dotnet build .\LyoMir2.sln -c Release --nologo
```

## 结果

| 验证 | 首轮 | 文档后复验 |
|---|---:|---:|
| 差分专项 | 19/19 | 19/19（由脚本兼容全量包含） |
| 相关脚本组合 | 1,489/1,489 | 1,489/1,489（由脚本兼容全量包含） |
| `Robot.Core.Tests` | 112/112 | 112/112 |
| `GameSvr.Simulation.Tests` | 126/126 | 126/126 |
| `GameSvr.ScriptCompatibilityTests` | 1,927/1,927 | 1,927/1,927 |
| `LyoMir2.sln` Release | 0 warning / 0 error | 0 warning / 0 error |

结论：冻结旧源码证据、独立 Oracle、当前真实解析/处理、逐步状态比较、双 Feature Flag 和重复轨迹哈希均通过。该结论只适用于 Fixture 明确覆盖的公共脚本子集，不等同于完整旧服务端双进程回放，也不把既有 1,900 余项当前实现回归测试虚构为旧引擎差分。
