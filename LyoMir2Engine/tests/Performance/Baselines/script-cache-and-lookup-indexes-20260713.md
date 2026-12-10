# 脚本编译缓存与查找索引验证（2026-07-13）

## 目标

验证 GameSvr 能在不改变脚本语义和热重载回滚边界的前提下，复用 C# 脚本语法树、Roslyn 符号绑定和 Emit 结果，并将 TXT 标签跳转及常用变量名解析改为有界缓存/索引。

## 实现矩阵

| 区域 | Key / 失效依据 | 缓存值 | 默认硬上限 | 禁止缓存 |
|---|---|---|---:|---|
| SyntaxTree | 绝对路径 + 构建模式 + 插桩模式；内容校验和失效 | Roslyn `SyntaxTree` | 2,048 | 动态程序集类型 |
| Symbol | 全部脚本内容指纹 | `CSharpCompilation` | 8 | Registry、委托、ALC |
| CompileResult | 内容指纹 + 稳定程序集名 | 成功/失败诊断、PE/PDB 字节 | 8 | 已加载 Assembly / Type |
| TXT 标签 | 每 NPC 脚本列表显式重建快照 | 标签集合、首脚本、脚本引用集合 | 由脚本数据天然限定 | Quest 判断结果 |
| 固定变量名 | 忽略大小写的原始变量名 | 整数槽位或无效结果 | 4,096 | 变量当前值 |
| 命名变量 | 忽略大小写的变量表达式 | 匹配结果、种类、动态 Key | 4,096 | 玩家动态字典值 |

所有通用缓存使用严格 LRU；容量在配置读取时钳制为非负，运行期容量降低会在下一次访问/编译时 Trim，设置为 0 或关闭 Feature Flag 会清空旧项。

## 内容一致性与热重载边界

- 每次 C# 编译仍读取脚本文件并用 `SourceText.GetChecksum()` 参与 SHA-256 内容指纹，不依赖最后写入时间。
- 指纹还包含缓存版本、Debug/Release、普通/插桩模式、隐式 using 源码和排序后的完整路径，避免不同编译语义误命中。
- 缓存开启时 `ScriptManager` 使用稳定程序集名；相同活动指纹命中完整结果后，不创建新 ALC、不注册新 Registry、不增加 Version。
- 编译失败结果可以命中，但失败分支不发布，旧 Registry 保持活动。
- `Stop()` 清空活动指纹；重新 Start 不会因旧缓存而跳过加载。
- 缓存只保存 Roslyn 对象、诊断和 PE/PDB 字节，不持有 collectible ALC 中的类型或委托。

## TXT 标签与变量语义

- `@main` 仍选择旧正序中第一个含该标签的脚本。
- 当前玩家 `m_Script` 的归属检查使用引用相等集合，不改变对象身份语义。
- Quest 脚本仍按旧逆序动态检查玩家状态；没有缓存 Quest 条件或跳转结果。
- 脚本加载完成后显式重建标签快照，清空脚本时同步清空；关闭开关后回退线性扫描。
- P/G/M 等纯变量名解析可以复用整数结果；`S$`/`N$` 只复用解析计划，每次仍读取当前玩家动态字典，因此把 `alpha` 改为 `beta` 后下一次读取立即得到 `beta`。
- 高频变量尚未整体迁移为整数 ID/数组，本报告不把后续 TODO 视为完成。

## 定向结果

`ScriptCacheAndLookupTests` 7/7 通过，覆盖：

1. 相同内容第二次编译命中完整 PE/PDB 结果并累计 compile-skipped。
2. 文件改为相同长度内容且恢复旧 UTC 写入时间后，指纹变化并触发 SyntaxTree invalidation。
3. 相同内容使用不同程序集名时复用 Symbol 缓存；容量为 1 时 Symbol 与 CompileResult 均发生 LRU 淘汰。
4. 三层容量降为 0 后，同一源码连续两次均不再命中完整结果，旧条目被 Trim。
5. 失败诊断与失败结果可以复用。
6. 无变化 `ScriptManager.Reload()` 保持同一 Registry 实例和 Version。
7. 标签索引重建、Feature Flag 线性回退、未运行构造函数对象兼容、变量解析命中/淘汰/容量归零及动态值实时读取通过。
8. 同一测试类中的生产源码门禁确认所有缓存有容量字段，且编译器不声明 `BoundedLruCache<string, Type>`。

合并筛选 `ScriptCacheAndLookupTests|TxtParserCompatibilityTests`：1,453/1,453 通过。

## 两轮固定验证

| 验证 | 结果 |
|---|---:|
| `Robot.Core.Tests` | 112/112 |
| `GameSvr.Simulation.Tests` | 118/118 |
| `GameSvr.ScriptCompatibilityTests` | 1,863/1,863 |
| `dotnet build .\LyoMir2.sln -c Release --nologo` | 0 warning / 0 error |

ADR、性能索引和 TODO 接线后的第二轮结果与首轮一致：112/112、118/118、1,863/1,863，全量 Release 构建 0 warning / 0 error。

## 结论与限制

本项已经消除无变化 Reload 的重复 Emit/动态加载、重复 Roslyn 绑定、常见 TXT 标签线性扫描和变量名重复解析，并提供 hit/miss/eviction/invalidation/compile-skipped 计数。当前没有在固定 Windows 性能机上执行大规模脚本吞吐对照，因此不声明具体延迟或 CPU 改善百分比。

目录枚举和文件内容读取仍是 Reload 的一致性成本；任意运行期原地修改 `RecordList` 必须显式重建标签快照。主 Tick 全路径脚本文本扫描治理、变量整数 ID/数组迁移、脚本预算、事件分批与 ECS 命令隔离均属于后续 TODO。
