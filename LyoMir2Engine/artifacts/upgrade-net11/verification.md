# .NET 11 升级验证记录

日期：2026-12-10。工作区：H:\GameSource\LyoMir2\LyoMir2。

已确认本机安装正式版 SDK 11.0.100，以及 Microsoft.NETCore.App / Microsoft.AspNetCore.App 11.0.0。29 个活动工程现已统一为 net11.0；ScriptSystem/ReferenceOpenMir2 下的对照源码工程未纳入升级。

global.json 固定 SDK 11.0.100，rollForward=latestPatch，allowPrerelease=false。Microsoft.Extensions 与 Microsoft.Data.Sqlite 直接依赖升级为 11.0.0；Roslyn 依赖统一为 5.12.0。移除框架已提供的冗余包引用，修正基准工程的 GameSvr 引用和热点收集脚本路径。

修复 Robots.razor 的循环变量捕获，以及机器人宿主测试依赖 BackgroundService 同步启动的时序竞争。Debug 构建遇到的两项 MSB4018 已定位至 GameSvr/AdminWeb obj/Debug/rpswa.dswa.cache.json 空文件，清理生成缓存后构建通过。

## 构建验证

| 命令 | 结果 |
| --- | --- |
| dotnet build LyoMir2.sln -c Debug | 通过，0 错误 |
| dotnet build LyoMir2.sln -c Release | 通过，0 错误 |
| dotnet build tests/Performance/Benchmarks/Performance.Benchmarks.csproj -c Debug | 通过，0 错误 |
| dotnet build tests/Performance/Benchmarks/Performance.Benchmarks.csproj -c Release | 通过，0 错误 |
| git diff --check | 通过 |

已核验 GameSvr 和 AdminWeb 的生成运行时配置，tfm=net11.0，框架版本为 11.0.0。最后一次构建为 Release。

构建仍报告现有代码的 BL0013 认证状态订阅诊断，以及 MySqlConnector 2.5.0 / SixLabors.ImageSharp 2.0.0 的 NU1902、NU1903 审计警告。未屏蔽警告，也未扩展为第三方组件或管理端认证逻辑改造。

## 测试验证

执行 dotnet test LyoMir2.sln -c Release --no-build --no-restore，TRX 位于 artifacts/tests/net11-final/。

| 测试工程 | 总数 | 通过 | 失败 |
| --- | ---: | ---: | ---: |
| GameSvr.Simulation.Tests | 161 | 161 | 0 |
| Robot.Core.Tests | 133 | 130 | 3 |
| GameSvr.ScriptCompatibilityTests | 2461 | 2373 | 88 |
| 合计 | 2755 | 2664 | 91 |

为区分已有问题，使用升级前保留的 net8.0 测试构建产物再次执行相同测试。剩余的 91 项失败均可在这些产物中复现；比较时对应了 SystemModule AOT 测试的名称变更。旧 RobotSvr 框架断言读取当前项目文件导致的 net8.0/net11.0 差异不计为新增回归。

失败主要涉及目录迁移后仍引用旧源码路径、缺少旧对照资料和 CI 工作流文件，以及已有断言/日志格式问题。原始对照 TRX 位于 artifacts/tests/net8-baseline/，最终失败清单位于 artifacts/tests/net11-final/failures.json。

本次验证覆盖源码构建和现有测试，没有向 G:\DotnetGames\LyoMir2\Build\ 部署，也没有启动真实游戏环境或操作生产数据库。
