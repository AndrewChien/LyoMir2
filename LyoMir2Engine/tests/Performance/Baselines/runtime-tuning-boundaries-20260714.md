# 动态运行参数边界验证（2026-07-14）

## 验证范围

验证非关键 AI 决策预算、广播批次、单 Tick 刷怪上限和 DBSvr 存档批大小能够在不停服时调整，同时不破坏 AI 单写者、广播 Drain/Flush、刷怪缺口重试和数据库事务内一致性。

## 参数与应用点

| 参数 | 所有进程 | 请求发布 | 实际应用边界 | 恢复值 |
| --- | --- | --- | --- | --- |
| AI 决策预算 | GameSvr | 管理线程发布 pending | 世界线程发布目标，AI writer 下一世界 Tick 重置时读取 | 启动环境值/256 |
| 广播批次字节/消息 | GameSvr | 管理线程发布 pending | 下一世界 Tick，上一 Drain 已全部 Flush | 启动环境值/64 KiB、256 |
| 刷怪上限 | GameSvr | 管理线程发布 pending | 下一世界 Tick 重置全局实际创建预算 | 启动环境值/0（不限） |
| 存档批大小 | DBSvr | DBSvr 原子发布 | 后续新建的角色保存事务只捕获一次 | 启动环境值/16 |

DBSvr 批大小限制为 1..32；GameSvr 刷怪请求被裁剪时返回未完成，不更新刷新点成功时间。

## 控制面与权限

- GameSvr：loopback + 独立 Bearer，默认端口 18081；
- DBSvr：loopback + 独立 Bearer，默认端口 18082；
- 两端均暴露 GET、预览 POST、版本化 PUT；
- AdminWeb GET/preview 要求 PageAccess；
- AdminWeb PUT 要求 ConfigSave，并校验 ConfigWrite 敏感 challenge；
- AdminWeb 覆盖 actor，成功和失败均向统一 sink 提交 Before/After/Diff；当前 GM 单一后台的既有 sink 为 no-op，不宣称生成持久审计文件；
- 页面按进程分开提交，自动刷新发现外部版本变化时废弃旧预览。

## 专项结果

以下组合 10/10 通过：

```powershell
dotnet test .\GameSvr.ScriptCompatibilityTests\GameSvr.ScriptCompatibilityTests.csproj -c Release --no-restore --nologo --filter "FullyQualifiedName~RuntimeTuningTests|FullyQualifiedName~PersistenceSqlBatchingSourceTests|FullyQualifiedName~ObservabilityDashboardTests"
```

覆盖结果：

1. requested/applied 版本从 0 到 1，应用前 Pending=true，世界 Tick 73 后 applied=1；
2. 旧 ExpectedVersion 被拒绝，恢复请求将四项值恢复到启动默认；
3. AI 预算从其他线程发布后，原 writer 可继续调度，下一 Tick 从 8 改为 3；
4. 广播消息上限由 8 降到 2 后，5 条消息形成 2/2/1 三批；
5. `UserEngine` 在世界 Tick 901 应用 AI=32、bytes=8192、messages=16、spawns=7；
6. DBSvr 批大小从 16 改为 8，旧版本冲突，再恢复为 16；
7. 源码门禁确认每种角色保存事务只捕获一次批大小、四张表使用同一局部值；
8. AdminWeb 两个 PUT 路由均受 ConfigSave，页面包含预览、恢复默认和敏感确认。

## 完整回归

- `Robot.Core.Tests`：123/123 通过；
- `GameSvr.Simulation.Tests`：134/134 通过；
- `GameSvr.ScriptCompatibilityTests`：1,981/1,981 通过；
- `dotnet build .\LyoMir2.sln -c Release --no-restore --nologo`：0 warning、0 error。

CAS 改造后的锁清单、锁内外部调用和运行参数专项门禁另行执行 7/7 通过；完整脚本兼容套件已再次覆盖这些门禁。

## HTTP 与页面验证

### DBSvr 真实进程

使用临时 SQLite、独立服务端口、独立管理端口和 Bearer 启动真实 DBSvr：

| 检查 | 结果 |
| --- | --- |
| 匿名 GET | HTTP 401 |
| 初始值 | version 0，batch 16 |
| 预览 | Valid=true |
| 更新 | version 1，batch 8 |
| 重复旧版本 | HTTP 409 |
| 恢复启动默认 | version 2，batch 16 |
| stderr | 0 B |

### AdminWeb 登录代理与 SSR

使用临时引导账号、真实 DBSvr 和固定 ISO 8601 JSON 的 GameSvr 管理模拟端点：

| 检查 | 结果 |
| --- | --- |
| 匿名 GameSvr 调参代理 | HTTP 401 |
| 登录后 GameSvr GET | version 0，AI 256 |
| 登录后 DBSvr GET | version 0，batch 16 |
| SSR | HTTP 200，命中“动态运行参数”“GameSvr 世界负载”“DBSvr 存档事务” |
| GameSvr 预览/确认更新 | Valid=true，经 ConfigWrite challenge 更新到 version 1 |
| DBSvr 预览/确认更新 | batch 16 -> version 1/batch 8 |
| DBSvr 恢复默认 | version 2/batch 16 |

第一次模拟验证曾因 Windows PowerShell 把 `DateTimeOffset` 输出为旧式 `/Date(...)\/` 而被 .NET 8 严格 JSON 解析拒绝；模拟端点改为 ISO 8601 后通过。生产解析没有为测试放宽。

### 浏览器限制

已按 `browser:control-in-app-browser` 技能初始化运行时、读取完整浏览器说明和 bootstrap 故障指引，并执行 `agent.browsers.list()`；结果仍为 `[]`。因此无法取得 1440px/390px 截图，也无法执行像素重叠、横向溢出和真实点击链检查。

替代证据包括 Razor Release 编译、真实登录 SSR、真实 AdminWeb 代理预览/确认写入、980px/620px scoped CSS 门禁和输入/按钮稳定尺寸约束。这些证据不等价于视觉截图，残余风险保留。

## 结论边界

- 动态值不写回配置文件；重启恢复启动值；
- GameSvr 与 DBSvr 分开提交，不提供跨进程原子事务；
- AI 配置由世界线程发布，实际配额由 AI writer 在下一观察 Tick 消费；
- 本项没有自动降级、告警联动或四级过载状态机，这些仍属于下一项待办。
