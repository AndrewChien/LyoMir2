# AdminWeb 运行观测页验证（2026-07-14）

## 验证范围

验证 AdminWeb 页面能够在 PageAccess 权限下聚合 GameSvr 指标与机器人宿主概览，展示分片负载、假人模式、AI 决策预算、网络和持久化积压，并确保自动刷新不请求完整机器人列表。

## 页面与数据源

| 视图 | 数据源 | 关键字段 |
| --- | --- | --- |
| 告警与 Tick | `/metrics/snapshot` | Alerts、Tick P99/P99.9、样本数 |
| 分片负载 | `/metrics/snapshot` | worker、capacity、depth、throughput、P99、items |
| 世界/网络积压 | `/metrics/snapshot` | world/network/log depth、bytes、messages/s、拒绝 |
| 持久化积压 | `/metrics/snapshot` | DB depth、provider、saves/s、P99/P99.9、failures |
| 假人模式与 AI 预算 | `/runtime/robots/host-overview` | selected mode、active/queue、core mode、decision budget、protocol telemetry |

AdminWeb 仍向 API 消费者暴露 `/api/admin/observability/metrics`，并新增 `/api/admin/observability/robot-host`；两者均要求 PageAccess。

## 刷新与容量边界

- 初始加载并行请求两个快照；默认自动刷新 5 秒，可选 15/30 秒或关闭；
- `PeriodicTimer` 每秒检查到期，组件释放时取消并等待循环；
- 自动刷新调用专用宿主概览，不调用 `GetRobotsAsync`；
- 宿主概览只扫描活动对象引用并聚合四个标量，排队快照只计数，不创建/序列化每个机器人 DTO；
- 分片条使用真实 `worker * capacityPerWorker`；其他队列条使用当前告警阈值并明确显示当前/阈值。

## 专项结果

`ObservabilityDashboardTests` 与既有 `RobotAdminHostOverviewTests` 组合：10/10 通过。

覆盖：

1. Blazor route、PageAccess、自动刷新、异步释放和导航入口；
2. 告警、分片、假人模式、AI 预算、网络/持久化四类视图字段；
3. 980px/620px 响应式断点、`min-width: 0`、表格滚动容器和 progressbar 语义；
4. 页面源码不含 `GetRobotsAsync`；
5. GameSvr 轻量路由、代理 DTO 和 AdminWeb PageAccess 路由；
6. 专用宿主方法不构造 `GameServerAdminActiveRobotDto` / `GameServerAdminQueuedRobotDto`。

完整回归：

- `Robot.Core.Tests`：123/123；
- `GameSvr.Simulation.Tests`：134/134；
- `GameSvr.ScriptCompatibilityTests`：1,975/1,975；
- `dotnet build .\LyoMir2.sln -c Release --nologo`：0 warning / 0 error。

## 真实 HTTP/SSR 验证

验证使用独立本地 AdminWeb、临时引导账号和只返回固定 JSON 的 GameSvr 模拟端点；结束后进程已关闭，未写仓库业务数据。

| 检查 | 结果 |
| --- | --- |
| 匿名 `GET /api/admin/observability/metrics` | HTTP 401 |
| 登录后 metrics API | Warning，5 个分片 |
| 登录后 robot-host API | InProcess，活动 48、排队 12、预算 64 |
| Blazor SSR | HTTP 200，无 GameSvr 不可用错误 |
| SSR 固定值 | 关键队列持续积压、赤月峡谷、MySql、286 / 256、37 / 64 均存在 |
| AdminWeb stderr | 0 B |

## 浏览器验证限制

已按 `browser:control-in-app-browser` 技能初始化浏览器运行时并读取故障指引；`agent.browsers.list()` 返回空列表。因此本次无法取得 1440px/390px 截图，也无法执行像素级文本重叠、横向溢出和移动导航点击检查。

已完成的替代证据仅包括 Razor Release 编译、真实登录 SSR、实际 DTO 值、HTML 结构和 scoped CSS 响应式门禁。这些证据不等价于视觉截图；后续在浏览器实例可用时仍应补做桌面/移动截图复核。

## 复核命令

```powershell
dotnet test .\GameSvr.ScriptCompatibilityTests\GameSvr.ScriptCompatibilityTests.csproj -c Release --no-restore --filter "FullyQualifiedName~ObservabilityDashboardTests|FullyQualifiedName~RobotAdminHostOverviewTests" --nologo
dotnet test .\Robot.Core.Tests\Robot.Core.Tests.csproj -c Release --no-restore --nologo
dotnet test .\GameSvr.Simulation.Tests\GameSvr.Simulation.Tests.csproj -c Release --no-restore --nologo
dotnet test .\GameSvr.ScriptCompatibilityTests\GameSvr.ScriptCompatibilityTests.csproj -c Release --no-restore --nologo
dotnet build .\LyoMir2.sln -c Release --nologo
```

## 结论边界

- 页面展示当前快照，不保存历史趋势；
- 非分片队列的条形是告警阈值进度，不是未知硬容量利用率；
- 轻量机器人端点仍需扫描引用快照，但不会生成全量 HTTP 明细；
- 本项不提供动态调参、降级动作或过载级别切换。
