# 脚本运行时服务上下文收口验证报告（2026-07-13）

## 目标

验证首批八个生命周期一致的脚本运行时服务已从 `M2Share` 分散可写静态字段迁移到只读 `GameRuntimeServices` 上下文，并确认生产启动、脚本兼容行为、并行测试隔离和静态门禁没有回归。

## 静态迁移结果

| 项目 | 迁移前 | 迁移后 |
| --- | ---: | ---: |
| `M2Share` 中首批公开可写服务根 | 8 | 0 |
| `GameRuntimeServices` 只读服务属性 | 0 | 8 |
| 生产启动逐项替换 | 8 | 0 |
| 生产读取调用点 | 80 个旧入口 | 80 个上下文入口 |
| 脚本测试逐项赋值 | 50 个公开字段赋值 | 50 个友元测试替换调用 |
| Host singleton 注册路径 | 0/2 | 2/2 |
| 旧成员残留 | - | 0 |
| 新上下文属性赋值 | - | 0 |

生产源码扫描还确认：除 `M2Share.cs` 内部定义外，`Set*ForTesting` 调用为 0。

## 行为验证

`GameRuntimeServicesContextTests` 共 4 项：

1. 八个属性均只读且默认非空；
2. 两层测试覆盖严格按 LIFO 恢复，乱序释放被拒绝；
3. 两个并行异步流各自读取自己的 EventMap 服务，退出后默认根不变；
4. 反射和源码扫描共同阻止旧可写根、生产测试 setter 调用回归。

结果：4/4 通过。

完整脚本兼容回归：1,955/1,955 通过。

## 固定验证

首轮：

```text
dotnet test .\Robot.Core.Tests\Robot.Core.Tests.csproj -c Release --nologo
通过：122/122

dotnet test .\GameSvr.Simulation.Tests\GameSvr.Simulation.Tests.csproj -c Release --nologo
通过：127/127

dotnet test .\GameSvr.ScriptCompatibilityTests\GameSvr.ScriptCompatibilityTests.csproj -c Release --nologo
通过：1,955/1,955

dotnet build .\LyoMir2.sln -c Release --nologo
通过：0 warning / 0 error
```

`Robot.Core.Tests` 首次执行时，既有 `FleetReportsGracefulDrainAndQueueMetrics` 出现一次时序性失败；单测重跑和随后完整 122 项回归均通过，未修改相关实现。

文档完成后的第二轮再次通过：专项 4/4、Core 122/122、Simulation 127/127、脚本兼容 1,955/1,955、全解决方案 Release 0 warning / 0 error。

## 编码与范围审计

- 新增 C# 与 Markdown 文件：UTF-8 BOM、CRLF、唯一最终换行；
- 已有文件写回保留原 BOM，替换未改变非目标中文文本；
- `00-LyoCrystalServer禁止修改` 与 `01-OpenMir2-C禁止修改`：0 变更；
- 未新增生产 `lock`，锁清单无需变更；
- `git diff --check` 与文档围栏检查在最终提交前执行。

## 结论边界

首批服务身份已真正从八个公开静态可写槽收口为一个只读上下文，并由 DI 显式传入启动边界；脚本测试替换不会改写生产默认根。该结论不扩展为“`M2Share` 所有历史字段已经迁移”，也不代表 Phase 9 的竞争和稳定性阶段门禁已经完成。
