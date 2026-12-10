# 主 Tick 脚本编译与文本扫描隔离验证（2026-07-13）

## 目标

验证 GameSvr 的世界 Tick 只消费已编译或已预解析的脚本结构，不在 Tick 内枚举 C# 脚本目录、读取源码、执行 Roslyn 动态编译、读取 TXT 文件、解析 TXT 主脚本或懒扫描标签；同时验证启动动态 NPC、运行期重载、容量上限和旧脚本失败回退。

## 隔离矩阵

| 路径 | Tick 内行为 | Tick 外行为 | 有界/失败语义 |
|---|---|---|---|
| C# `CompileFromDirectory` / Instrumented | 守卫立即抛出，不枚举目录 | 保持编译缓存与内容校验 | 记录编译拒绝 |
| C# `CompileFromFiles` / Instrumented | 守卫立即抛出，不检查源码集合 | 正常解析、绑定、Emit | 记录编译拒绝 |
| TXT `LoadScriptFile` | 只查预解析模板 | 文件/C# 文本源读取、完整解析并发布 | 缺失返回失败，不读盘 |
| TXT 标签查找 | 只消费匹配的预构建快照 | 可重建；关闭开关时线性回退 | 失配返回空快照 |
| `CREATENPC` | 先模板加载，再初始化和发布 | 保持旧缺失文件兼容 | 缺模板不进入地图/列表 |
| GM/批量重载 | 只提交请求、下一 Tick 有界应用 | 单 Worker 读取和解析 | 请求 512、完成 512、每 Tick 64 |

## 模板与预热边界

- 模板 Key 为 Merchant/NPC 类型加规范化 `LegacyScriptKey`，忽略大小写。
- 默认最多 4,096 项，严格 LRU；测试把容量设为 1 后确认旧项淘汰，Tick 内访问被淘汰项返回 0。
- 每次 Apply 创建新的 `List<TScript>` 和标签数组；Merchant 商品类型逐项复制，`TGoods.dwRefillTick` 重置，避免共享运行期补货时间。
- Merchant 服务标志保持旧解析器只置 true 的语义，价格倍率和商品集合使用模板值替换。
- 启动时递归预热 `Market_Def/**/*.txt`，支持嵌套相对路径；预热完成后才执行启动脚本一次性入口。
- Quest 条件和玩家状态仍在执行时动态判断，本项没有缓存 Quest 结果。

## 两阶段重载边界

1. 提交阶段不清空目标脚本；队列满时返回拒绝。
2. Worker 使用 detached `Merchant`/`NormNpc` 和独立 Parser 在 Tick 外读取并解析。
3. Worker 只发布模板和完成记录，不调用目标 NPC。
4. Inputs 阶段 Drain 后才调用目标 Loader；Tick 内 Loader 只消费模板。
5. 解析失败、模板缺失或应用异常均保留旧脚本，并计入失败指标。
6. 请求者使用弱引用，重载队列不会因反馈对象延长玩家生命周期。

## 定向边界结果

`ScriptMainTickIsolationTests` 6/6 通过：

| 验证 | 结果 |
|---|---:|
| Tick 内 C# 公开编译入口拒绝 | 4/4，拒绝计数 4 |
| TXT 模板命中且删除源文件后加载 | 通过，Tick 内无文件访问 |
| 模板容量 1 与淘汰后缺失 | 通过，Count=1、缺失拒绝=1 |
| 标签快照失配 | Tick 内不命中；Tick 外线性回退命中 |
| 后台重载世界对象隔离 | Drain 前旧标签有效，Drain 后新标签有效 |
| 生产源码顺序/门禁 | Tick Scope、预热、守卫、事务创建、异步重载均通过 |

完整兼容套件中的旧 `CREATENPC` 缺失文件场景仍通过：Tick 外直接调用保持历史返回语义；真实世界 Tick 开启隔离后，未预热模板会在任何地图初始化之前失败。

## 两轮固定验证

| 验证 | 结果 |
|---|---:|
| `Robot.Core.Tests` | 112/112 |
| `GameSvr.Simulation.Tests` | 118/118 |
| `GameSvr.ScriptCompatibilityTests` | 1,869/1,869 |
| `dotnet build .\LyoMir2.sln -c Release --nologo` | 0 warning / 0 error |

ADR、性能索引和 TODO 接线后的第二轮结果与首轮一致：112/112、118/118、1,869/1,869，全量 Release 构建 0 warning / 0 error。

## 指标与配置

`ScriptMainTickIsolationMetrics.Snapshot()` 提供：

- `DynamicCompilationRejected`
- `LegacyTextScanRejected`
- `TemplateHits` / `TemplateMisses`
- `TemplatesPublished` / `TemplateEvictions` / `TemplateCount`
- `ReloadRequestsAccepted` / `ReloadRequestsRejected`
- `ReloadCompleted` / `ReloadFailed`

Feature Flag `MainTickIsolationEnabled=false` 可恢复旧同步加载/重载路径。仅将 `TemplateCacheMaxEntries=0` 会清空模板，因此在隔离仍开启时应预期 Tick 内 TXT 加载全部安全失败；它不是完整回滚开关。

## 结论与限制

边界测试证明主 Tick 的已治理入口不会重复动态编译或扫描脚本文本，且重载 IO/解析被移到有界后台阶段。当前没有运行固定 Windows 性能机的前后吞吐、CPU 或 P99 对照，所以不声明具体性能提升百分比。

模板共享只读 `TScript` 解析对象，运行期不得原地修改这些对象；列表、标签和 Merchant 商品集合均在 Apply 时独立创建。Quest 动态选择、脚本指令/耗时/递归预算、事件分批、变量整数 ID 和 ECS 命令边界不在本项完成范围内。
