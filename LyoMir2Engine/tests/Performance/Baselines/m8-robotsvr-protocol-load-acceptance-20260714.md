# M8 RobotSvr 共享核心协议与压测验收（2026-07-14）

## 范围

验收 RobotSvr 的 Hosted 生命周期、真实三段协议、共享 Runtime、局部感知、统一命令编码、Fleet 有界调度/压测、重连与 Headless 退役边界。

## 运行模式

| 模式 | 条件 | 用途 |
| --- | --- | --- |
| CompatibilityValidation | 单会话 + 有限时长 | 协议兼容与端到端验证 |
| ExternalLoad | 多会话 + 有限时长 | 外部阶梯/容量压测 |
| IndependentHost | 单会话 + 无时长 | 独立生产宿主 |

真实网络必须显式 `--live`；无参数和回放不会隐式连接网关。

## 有界边界

| 资源 | 边界 |
| --- | --- |
| 连接数 | 1..10,000，且不得超过配置 MaxConnections |
| 登录并发 | 1..512 固定 worker |
| 登录/动作速率 | 各 1..100,000/s 全局 rate gate |
| 登录/动作队列 | 各 1..100,000 bounded Channel |
| 调度 | Fleet 单 `PeriodicTimer`、单动作 worker、会话单 queued/in-flight |
| 重连 | 有界次数、指数退避、登录阶段完整重建 |
| 关闭 | 停止接入→停止动作→限时 drain→abort→释放 Socket |

## 所有权

- 每个机器人身份、随机、Runtime、黑板独立，共享只读行为配置；
- 局部感知只接受服务器事实并限制可见角色容量；
- 不复制服务端地图、寻路、怪物、掉落、伤害或战斗结算；
- 无 WinForms/WPF/Windows targeting，无旧客户端对象/场景/地图树。

## 专项结果

| 专项 | 结果 |
| --- | ---: |
| RobotSvr 协议、Hosted、Fleet、重连与 Headless | 53/53 通过 |
| M8 专项合计 | 53/53 通过 |

## 完整门禁

| 门禁 | 结果 |
| --- | ---: |
| Robot.Core 完整回归 | 128/128 通过 |
| GameSvr.Simulation 完整回归 | 135/135 通过 |
| ScriptCompatibility 完整回归 | 2,047/2,047 通过 |
| 全解决方案 Release 构建 | 0 warning / 0 error |
