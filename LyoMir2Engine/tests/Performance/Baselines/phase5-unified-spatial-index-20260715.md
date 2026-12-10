# Phase 5 统一空间索引验证报告（2026-07-15）

## 范围

本报告验收 TODO 第 194 项：让带地图、中心和有限半径的玩家、刷新怪、商人、任务 NPC 查询复用 `ObserverGrid` 内唯一实体空间索引，替代 Authority 正常路径中的全实体列表扫描。

本项不把全图广播、全图计数、名称检索、排名快照或管理命令误算为邻域查询，也不验收第 62、187 项及最终吞吐、CPU、P99、GC 容量目标。

## 生产接线

统一查询直接使用既有 `ISpatialIndex`/`UniformGridSpatialIndex` 契约，不创建第二张 Actor 网格。以下生产入口已接线：

- `UserEngine.CryCry`、`GetMapOfRangeHumanCount`、`GetMapRangeMonster`、`GetMerchantList`、`GetNpcList`、`GetMapRageHuman`；
- 内部 `GetMapRangePlayersForSpatialAction` 与范围 `MAPMESSAGE`；
- 环境效果 `RANGE`、范围 GotoLabel、有限范围系统消息和 `DOTAUNT`；
- 带范围的 `CHANGEMONABILITY`、`RECALCMONABILITY`，以及非全图 `CHANGEMAPMONAPPR`。

怪物目标搜索与 AOE 已使用同一 Host 的 `_grid.QueryEntities`，视野进入/离开差量由同一 `ObserverGrid` 维护。地面物、魔法效果、投射物仍写入同一实体索引；地形、门、动态占位与地面物格属性继续由分层格索引维护。

## 兼容性与回退

- 圆形网格查询使用方形范围的外包圆，再按各旧入口的 `<` 或 `<=` X/Y 边界精筛；
- 玩家、商人、任务 NPC 维护引用身份和旧列表序；刷新怪维护刷新点序与 `CertList` 序，Authority 输出顺序与 Legacy 一致；
- Shadow 对照数量、对象引用和顺序，不应用结果；
- Disabled 完全走 Legacy；Authority 遇到 Host 降级、硬容量、查询截断、generation、地图、坐标、类型、成员或顺序异常时整批回退，不泄漏部分结果；
- `FINDMONPOINT` 等没有半径参数的全图语义继续全图枚举，不通过人为半径改变脚本结果。

## 分配与观测

Host 按 `LYOMIR_VISIBILITY_GRID_MAX_ENTITIES` 一次性预分配查询快照与排序键。预热后连续 1,000 次玩家 count-only Authority 查询的当前线程分配为 0 B。

新增 `lyomir2.world.spatial.actor.*` 七项累计指标，覆盖查询、候选、结果、Authority 应用/回退和 Shadow 检查/差异。锁等级仍为 68；`VisibilityGridShadowHost._sync` 当前 10 个站点，锁清单总计 403 个 occurrence、98 组，其中所有权消除 102 个 occurrence。

## 定向验证

`UnifiedActorSpatialQueryTests` 共 9 项，覆盖：

1. 刷新怪过滤和旧容器顺序；
2. 玩家过滤与 count-only；
3. Shadow 数量、引用和顺序对照；
4. 容量降级与 generation 复用；
5. 商人/任务 NPC 精确成员身份；
6. 严格 `< range` 边界与过滤标志；
7. 刷新点和 `CertList` 插入/删除重排；
8. 1,000 次 count-only 当前线程 0 B；
9. 生产范围入口共享索引的源码门禁。

统一空间查询与锁清单组合结果：10/10 通过。

## 完整验证

提交前执行：

```powershell
dotnet build .\LyoMir2.sln -c Release --no-restore
dotnet test .\GameSvr.ScriptCompatibilityTests\GameSvr.ScriptCompatibilityTests.csproj -c Release --no-build
dotnet test .\LyoMir2.sln -c Release --no-build -m:1
```

结果：

- `GameSvr.ScriptCompatibilityTests`：2,331/2,331；
- `Robot.Core.Tests`：128/128；
- `GameSvr.Simulation.Tests`：153/153；
- `LyoMir2.sln` Release：0 warning、0 error。

脚本兼容程序集先独立执行 2,331/2,331，再由解决方案全量测试复跑 2,331/2,331；两次结果一致。完整测试没有失败、跳过或需要隐藏的计时抖动。

## 结论

有限半径 Actor 查询现在与视野、怪物目标搜索和 AOE 共享同一实体空间索引，Authority 正常路径不再扫描全实体列表；旧边界、成员身份和容器顺序均有 Shadow 与专项门禁，容量或一致性异常可完整回退。完整构建和全量测试均已通过，本项可以验收。
