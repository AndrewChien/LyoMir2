# Visual Studio 构建修复验证

日期：2026-12-10。解决方案：H:\GameSource\LyoMir2\LyoMir2\LyoMir2.sln。

环境：.NET SDK 11.0.100，Visual Studio Enterprise 2026 18.7.4，VS 自带的 64 位 MSBuild 18.7.8.30822。

截图中的首要错误已通过 VS 自带 MSBuild 复现：静态资源任务无法加载 Microsoft.Bcl.AsyncInterfaces, Version=10.0.0.10。
SDK 的 Microsoft.NET.Sdk.StaticWebAssets/tasks/net472 目录中，System.Text.Json.dll 的程序集版本为 10.0.0.10，Microsoft.Bcl.AsyncInterfaces.dll 却为 11.0.0.0。
同一 SDK 的 DotnetTools/dotnet-format/BuildHost-net472 目录提供了所需的 Microsoft.Bcl.AsyncInterfaces 10.0.0.10。

本轮源码变更仅新增根目录 Directory.Build.targets。在静态资源配置目标之前，通过内联 MSBuild 任务预加载该匹配程序集。
执行条件限制为完整 .NET Framework MSBuild、SDK 11.0.100、静态资源 SDK 项目，并遵守仓库的受保护参考工程标记。
dotnet 使用的 Core MSBuild 和其他 SDK 版本不执行此兼容逻辑。

Rebuild 已清理先前失败留下的空 rpswa.dswa.cache.json。GameSvr 和 AdminWeb 的 Debug/Release 四个缓存文件均已重新生成，长度非零且 JSON 可解析。
原先缺失的 GameSvr.dll、Performance.LoadTests.dll 引用程序集均已生成，实际 VS 重建不再出现 CS0006。

| 验证入口 | 配置 | 结果 | 日志 |
| --- | --- | --- | --- |
| VS MSBuild.exe LyoMir2.sln /restore /t:Rebuild /m /nr:false | Debug | 0 错误 | vs-debug-rebuild-standalone.log |
| devenv.com LyoMir2.sln /Rebuild | Debug/Any CPU | 28 成功、0 失败、0 跳过，退出码 0 | vs-ide-debug-rebuild.utf8.log |
| devenv.com LyoMir2.sln /Rebuild | Release/Any CPU | 28 成功、0 失败、0 跳过，退出码 0 | vs-ide-release-rebuild.utf8.log |
| dotnet build LyoMir2.sln -c Debug --no-restore | Debug | 0 错误，退出码 0 | dotnet-debug-build.log |
| dotnet build LyoMir2.sln -c Release --no-restore | Release | 0 错误，退出码 0 | dotnet-release-build.log |
| git diff --check；新增 targets 的 UTF-8 解码与 XML 解析 | — | 通过 | — |

上述日志均位于本目录。VS 的原始 /Out 日志使用本机代码页 936；另保存了 UTF-8 副本，原始文件保留。

排查日志 before.log 保留修复前的程序集加载错误。中间试验 vs-debug-rebuild.log 强制设置了 BuildingInsideVisualStudio=true，出现测试工程在 GameSvr 完成前编译而导致的 CS0006；该试验不作为实际 VS 构建的验收结果。最终由 devenv.com 调用 Visual Studio 自身完成两种配置的全部重新生成，均成功。

最终生成的 GameSvr.runtimeconfig.json 和 AdminWeb.runtimeconfig.json 均为 net11.0，Microsoft.NETCore.App / Microsoft.AspNetCore.App 版本为 11.0.0。
构建仍有既有的 BL0013 和 NU1902/NU1903 警告。本轮验证针对编译，没有再次执行前轮已记录的完整测试集，也没有启动游戏服务或部署到 G:\DotnetGames\LyoMir2\Build\。
