# Phase 3 沙巴克防御布局与运行态快照验证报告

- 日期：2026-07-16
- 对照基线提交：`39897b36`（Phase 3 世界领域命令有界交接）
- 配置：Release，目标框架 .NET 8，Windows
- 设计：`docs/Architecture/ADR/ADR-0152-phase3-castle-defense-layout-runtime-snapshots.md`

## 完成范围

- `TUserCastle` 的城门、三段城墙、12 个弓箭手、4 个守卫和皇宫门状态收口到私有槽；删除公开 `TObjUnit` 和未使用的 `TDefenseUnit`。
- 新增深复制、只读的布局快照和仅含标量的运行态快照，不向读者暴露任何世界对象引用。
- 配置加载改为完整布局候选一次应用；配置保存只消费布局/运行态快照，不读取 `BaseObject`、能力或生命状态字段。
- 世界 `Snapshots` 阶段统一发布所有城堡运行态；生成、维修、雇佣和门控制成功后同步刷新。
- NPC、脚本、条件和玩家协议迁到门状态、雇佣状态与领域方法，测试夹具不再注入旧公开对象槽。

## 可复现行为

- 12 个弓箭手和 4 个守卫布局从源数组复制；修改源数组后已发布首项名称保持 `archer-0`/`guard-0`，两个集合的 `Add` 均抛出 `NotSupportedException`。
- 正常城门发布 HP `1234/4321`、坐标 `501/502` 和 opened；随后把对象改为 HP 321、closed、dead 时旧快照保持不变，重新发布后得到 destroyed。
- 清除 dead 并发布得到 closed；设置 ghost 并发布得到 unavailable；不存在对象同样为 unavailable。
- 反射门禁确认 `_mainDoor`、三墙、`_archers`、`_guards`、`_palaceDoorStatus` 均为私有。
- 活动生产和测试代码排除当前门禁字符串后，七个旧字段、`TObjUnit`、`TDefenseUnit` 引用为 0；配置保存源码不含 `BaseObject`、`m_WAbil`、`m_boDeath`、`m_boGhost`、`m_boOpened`。
- headless 使用正式快照实现验证深复制、只读、发布代次和门状态，输出 `castle defense layout/runtime snapshots`。

本批不宣称吞吐提升。发布路径每座城堡固定扫描 20 个槽并创建两个固定数组，目标是消除后台线程对世界对象的共享读取。真实城堡数量、每 Tick 分配和 GC 影响仍由后续整服负载门禁评估；在取得数据前不引入池化可变快照。

## 验证结果

- 沙巴克防御快照专项：3/3 通过；
- 城堡防御/TXT/世界阶段兼容组合：1,454/1,454 通过；
- `--validate-global-domain-runtime-and-exit`：退出码 0，输出包含 `castle defense layout/runtime snapshots`；
- GameSvr.ScriptCompatibility：2,380/2,380 通过；
- Robot.Core：128/128 通过；
- GameSvr.Simulation：153/153 通过；
- `LyoMir2.sln` Release：0 warning / 0 error。

## 风险

- 普通 HP、死亡和幽灵变化在下一世界 Snapshots 阶段发布，后台保存可能落后最多一个 Tick；领域门操作等本批入口会立即刷新。
- 配置加载入口会清空对象槽，只适用于启动初始化，不能从后台线程作为热重载 API 使用。
- 保存的门开关状态从旧布局布尔值改为最近发布的真实运行态；这修正了旧值可能长期不更新的问题，但崩溃前最后一个未发布 Tick 不在持久化保证内。
- 本批没有引入双写开关，因为旧兼容代理会重新暴露 `TBaseObject`。回滚为版本级回退，配置文件格式保持兼容。

## 未完成边界

市场跨玩家购买仍未形成 durable 事务：买家扣款、卖家收益、买家物品、挂单提交和数据库/journal 恢复尚不能以同一事务 ID 幂等重放。Phase 4、模块边界与最终验收也仍有未完成项，根 TODO 第 144 项保持未勾选。
