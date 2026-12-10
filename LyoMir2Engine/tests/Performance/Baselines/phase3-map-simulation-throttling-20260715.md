# Phase 3 空图与过载图非关键模拟降频验证报告

- 日期：2026-07-15
- 对照基线提交：`20c70574`（Phase 3 寄售市场结构所有权迁移）
- 配置：Release，目标框架 .NET 8，Windows
- 设计：`docs/Architecture/ADR/ADR-0124-phase3-map-simulation-throttling.md`

## 完成范围

- 新增默认启用、可完整关闭的 `MapSimulationThrottlePolicy`，按地图角色数和怪物数区分 Active、Empty、Overloaded。
- 空图非关键怪物 AI/视野搜索默认降至 1 秒；有角色且怪物数达到 512 的过载图默认降至 500 ms。
- 旧 `CertList` 扫描和 Authority/Shadow AI 调度器共用同一地图策略。
- 目标、消息、逃跑、死亡/复活、幽灵回收等权威工作始终旁路；玩家、战斗、Buff、脚本、结构和输出阶段不被跳过。
- 新增三个低基数指标及服务内累计快照，标签不含地图名。

## 固定负载结果

场景：10 秒业务时间、20 ms Tick，共 500 次调度机会。

| 路径 | 执行次数 | 相对旧频率减少 |
| --- | ---: | ---: |
| 旧频率/关键工作 | 500 | 0% |
| 空图非关键 AI/视野 | 10 | 98% |
| 过载图非关键 AI/视野 | 20 | 96% |

100,000 次稳态策略判定当前线程分配：0 B。旧扫描模式仍保留轻量对象头读取和原时间预算检查；上述比例只表示高成本 `Run()`/视野工作执行次数，不伪装为完整扫描 CPU 比例。

## 验证结果

- 新增地图降频专项：11/11 通过。
- 地图降频 + 既有生产 Monster AI 调度专项：15/15 通过。
- GameSvr.ScriptCompatibility：2,301/2,301 通过。
- Robot.Core：128/128 通过。
- GameSvr.Simulation：140/140 通过。
- `LyoMir2.sln` Release：0 warning / 0 error。

## 回滚与边界

设置 `LYOMIR2_MAP_SIMULATION_THROTTLE=disabled` 并重启即可恢复旧频率。Phase 3 阶段总门禁仍未完成：本报告不证明多地图长稳多核利用率，也不替代同图确定性和跨图无丢失/重复/乱序的综合压力验收。
