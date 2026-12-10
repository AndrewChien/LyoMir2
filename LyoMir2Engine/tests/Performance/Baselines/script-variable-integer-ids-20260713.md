# TXT 高频变量整数 ID 验证报告（2026-07-13）

## 范围

本报告验证 Phase 8「高频变量使用整数 ID/索引，减少字符串字典查找」的解析期预编译、运行期直达、动态回退、配置回滚和真实动作/条件接线。它是确定性功能与热路径门禁报告，不是固定性能机上的吞吐基线。

## 实现边界

TXT 动作和条件解析完成后，为静态固定变量参数生成沿用旧 `valNo` 的整数 ID。每条命令使用定长值类型槽保存 ID 与源参数，不创建 `Dictionary` 或 `int[]`。运行期只有参数仍匹配解析来源且功能开启时才直接使用 ID；参数变化、包装变量、手工构造对象以及开关关闭时回退旧 `M2Share.GetValNameNo` 有界 LRU。

已迁移的高频路径包括：

- `MOVR`、`MOV`；
- `INC`、`DEC`；
- `DIV`、`MUL`、`PERCENT`、`SUM`；
- 固定变量条件 `CheckVarNameNo` 的类型判定和值读取。

命名变量、列表变量、动态变量和玩家当前值不在解析期固化，继续按旧语义实时读取。

## 配置与观测

| 配置/指标 | 默认值或语义 |
|---|---|
| `TxtScripts.VariableIntegerIdsEnabled` | `true`；关闭后完整回退字符串解析 |
| `PreparedIds` | 解析期成功生成的固定变量参数槽数 |
| `IndexedResolutions` | 运行期直接命中整数 ID 的次数 |
| `FallbackResolutions` | 参数变化、未准备或关闭开关时的旧路径次数 |

指标使用固定原子计数，不按变量名创建无界标签。

## 代表性整数编码

专项测试确认预编译值与旧 `M2Share.ParseValNameNo` 一致：

| 变量 | 整数 ID |
|---|---:|
| `P01` | 1 |
| `G01` | 101 |
| `M01` | 301 |
| `A01` | 701 |
| `T123` | 8,623 |
| `U123` | 9,223 |
| `J123` | 9,823 |
| `Z123` | 10,323 |

内部结构以 `ID + 1` 编码有效性，公开解析值仍是表中的旧 `valNo`。

## 热路径证据

真实入口测试依次执行：

```text
MOV P01 10
INC P01 5
NOT EQUAL P01 5
```

执行结果：

- `P01` 最终为 15；
- 条件左值为 15、右值为 5；
- 变量字符串缓存 `Hits=0`、`Misses=0`；
- `IndexedResolutions>=3`、`FallbackResolutions=0`。

这证明静态固定变量的动作写入、增量更新、条件分类和值读取均可绕过字符串字典。数值字面量在 `MOV` 分类时也直接判定，不会为了证明其不是变量而产生缓存未命中。

## 兼容与回滚证据

专项测试同时确认：

- `p01` 可复用 `P01` 的预编译 ID；
- 将已准备参数改为 `G01` 时不会错误使用旧 P ID，而是回退并得到 G 编码；
- 未调用 Prepare 的手工对象走旧缓存路径；
- `VariableIntegerIdsEnabled=false` 时静态参数也完整回退；
- 解析期使用纯 `ParseValNameNo`，字符串 LRU hit/miss 保持为 0。

## 专项与固定验证

| 验证 | 首轮结果 | 二轮结果 |
|---|---:|---:|
| `ScriptVariableIntegerIdTests` | 13/13 | 13/13（包含于兼容测试） |
| `Robot.Core.Tests` | 112/112 | 112/112 |
| `GameSvr.Simulation.Tests` | 118/118 | 118/118 |
| `GameSvr.ScriptCompatibilityTests` | 1,897/1,897 | 1,897/1,897 |
| `dotnet build .\LyoMir2.sln -c Release --nologo` | 0 warning / 0 error | 0 warning / 0 error |

`.NET 11 preview` 的 `NETSDK1057` 是当前 SDK 环境提示，不是项目警告。

## 结论与限制

已迁移热路径中的静态固定变量现在直接使用整数 ID 和既有数组/持久化槽位索引，不再执行字符串字典查询；无法静态确定的脚本继续由旧路径保证兼容。

本次没有采集同一固定 Windows 性能机上的变更前后 CPU、分配、吞吐或 Tick P99，因而不声明性能改善百分比。脚本 ECS 命令隔离和旧引擎对照回放仍未完成。
