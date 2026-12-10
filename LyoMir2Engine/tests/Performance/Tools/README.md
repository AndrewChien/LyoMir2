# Windows 性能采集工具

- `Collect-DotNetCounters.ps1`：采集运行时计数器并输出 CSV。
- `Collect-DotNetTrace.ps1`：采集 CPU、GC、分配、锁竞争等 EventPipe 事件并输出 `.nettrace`。
- `Collect-PerfView.ps1`：通过本地 PerfView 采集 Windows ETW，PerfView 可执行文件路径由参数显式传入。

示例：

```powershell
.\Performance\Tools\Collect-DotNetCounters.ps1 -ProcessId 1234 -DurationSeconds 120
.\Performance\Tools\Collect-DotNetTrace.ps1 -ProcessId 1234 -DurationSeconds 120
.\Performance\Tools\Collect-PerfView.ps1 -ProcessId 1234 -PerfViewPath C:\Tools\PerfView.exe
```

负载结果使用统一 JSON：

```powershell
dotnet run --project .\Performance\LoadTests\Performance.LoadTests.csproj -c Release -- --scenario all --output .\artifacts\performance\result.json
```

## 运行时选项矩阵

`Measure-RuntimeOptions.ps1` 会分别发布普通 IL 与 ReadyToRun 产物，独立验证 Server GC、Tiered Compilation、Dynamic PGO 和 ReadyToRun。每轮以固定种子打乱变体顺序，保存单次原始 JSON、日志和中位数汇总：

```powershell
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\Performance\Tools\Measure-RuntimeOptions.ps1 `
  -Repetitions 11 `
  -OutputDirectory artifacts/performance/runtime-options
```

脚本会验证 Server GC 是否真正生效、R2R 产物是否发生预编译体积变化，以及所有变体的状态哈希是否一致；任一验证失败都会返回非零退出码。

## JIT+PGO、ReadyToRun 与 Native AOT

`Measure-RuntimeModes.ps1` 将同一个 `Performance.EcsComparison` 宿主发布为三个 `win-x64` self-contained 模式，以真实 26,992 怪物的 legacy 单线程负载比较四类操作吞吐、预热后启动时间、峰值 Working Set/Private Memory、运行文件数和部署字节。每种模式先启动/负载各预热一次，再按固定种子洗牌采集中位数；最终状态 SHA-256、四类操作 checksum、动态代码能力和 stderr 必须全部符合契约。

```powershell
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\Performance\Tools\Measure-RuntimeModes.ps1 `
  -Repetitions 11 `
  -OutputDirectory artifacts/performance/runtime-mode-comparison `
  -ReportPath tests/Performance/Results/runtime-mode-comparison-20260714.json
```

三种模式使用同一 self-contained 部署边界和 `LyoMir2RuntimeModeComparison` 编译切片：切片统一排除未参与 legacy 负载的 Arch/DefaultEcs 包与源文件，避免第三方 AOT 警告和无关程序集污染部署字节；各模式使用采集目录内独立的 NuGet/MSBuild project extensions 目录，不覆盖普通项目的 `obj/project.assets.json`。JIT+PGO 显式关闭 R2R，ReadyToRun 保留 Tiered Compilation 与 Dynamic PGO，Native AOT 使用速度优先 ILC。PDB 单列并从部署字节排除；报告是本机对比证据，不能直接外推到 GameSvr 或其他机器。

## CPU、分配与锁竞争热点

`Collect-Hotspots.ps1` 会恢复仓库根目录固定的 `dotnet-trace` 工具，构建固定负载器和 Trace 分析器，以 S1～S4 各重复 10 次放大采样信号，并输出负载 JSON、热点 JSON、热点 Markdown 与本地 `.nettrace`：

```powershell
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\Performance\Tools\Collect-Hotspots.ps1 `
  -ProfileRepeat 10 `
  -Top 20 `
  -OutputDirectory artifacts/performance/hotspots
```

脚本使用 `dotnet-sampled-thread-time` 与 Runtime provider `0xC003`。CPU 或分配样本为空时分析器会失败；锁竞争允许为零，并在报告中明确记录“无样本”，不会伪造排行。
