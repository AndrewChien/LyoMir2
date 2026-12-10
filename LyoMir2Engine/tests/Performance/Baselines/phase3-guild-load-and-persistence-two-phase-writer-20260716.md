# Phase 3 行会加载与注册表持久化两阶段 Writer 验证报告

- 日期：2026-07-16
- 对照基线提交：`ab9f73e9`（Phase 3 行会职位编辑两阶段 Writer）
- 配置：Release，目标框架 .NET 8，Windows
- 设计：`docs/Architecture/ADR/ADR-0144-phase3-guild-load-and-persistence-two-phase-writer.md`

## 完成范围

- 行会 TXT、INI、总表读取全部移出全局 Writer。
- 公告、战争、联盟、职位、成员和六个配置数值先构造成只读候选，再由 Writer 整体应用。
- 注册表全量加载在所有候选准备完成后一次发布，不暴露半加载行会。
- 新增/删除/无效剔除后的总表保存和新行会自身保存移至 Writer 返回之后。
- TXT、总表和 INI 缓存使用独立 `SemaphoreSlim` 持久化门，取得门后读取最新快照。
- `GuildConf.SaveGuildConfig` 现在实际保存文件。

## 可复现行为

- 旧格式文本恢复 1 条公告、1 个联盟、1 场战争和 2 个职位，战争加载 Tick/时长保持候选值。
- 候选公告、战争和职位集合拒绝 `Clear`；加载前职位快照在加载后仍保留旧成员。
- 真实临时 TXT 恢复公告和会长；真实临时 INI 恢复 11/12/13/14/15/16 六个数值并可将更新后的 BuildPoint 21 落盘后重新读取。
- 加载、注册表与锁架构组合专项 5/5 通过；headless 显式验证加载候选和配置候选。

本批不提供吞吐数据。行会加载和持久化属于低频控制面操作，当前证据证明 Writer 不再承载文件 I/O、候选原子发布和旧格式兼容，不用于宣称整服吞吐提升。

## 验证结果

- 行会加载专项：3/3 通过；
- 加载与注册表组合专项：5/5 通过；
- 锁分类与锁内外调专项：2/2 通过；
- 本批组合专项合计：7/7 通过；
- GameSvr.ScriptCompatibility：2,356/2,356 通过；
- `--validate-global-domain-runtime-and-exit`：退出码 0；
- Robot.Core：128/128 通过；
- GameSvr.Simulation：153/153 通过；
- `LyoMir2.sln` Release：0 warning / 0 error。

完整脚本回归期间，既有 `BoundedObjectPoolTests.HotRentReturnPathsAllocateZeroBytesAfterWarmup` 曾在并行负载下瞬时记录 5,264 B；该用例单独重跑恢复 0 B，随后完整 2,356 项通过。未修改对象池生产代码、预热流程或 0 B 断言。

## 回滚与风险

- 状态 Writer 可由 `LYOMIR2_GLOBAL_STATE_WRITER_MODE=Disabled` 回滚，文件候选与持久化门仍保留。
- 全量加载对有效候选采用一次注册表发布；任一文件读取抛出异常时不会提交本轮候选，优于旧实现可能留下部分注册表状态的行为。
- 文件保存失败仍沿用既有日志/返回语义；本批不引入跨 TXT、INI 和总表的磁盘事务。

## 未完成边界

备份解散、周期战争过期、沙巴克即时状态和市场跨资产事务仍未完成，根 TODO 第 144 项保持未勾选。
