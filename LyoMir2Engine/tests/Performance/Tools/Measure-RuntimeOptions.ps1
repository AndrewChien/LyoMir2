[CmdletBinding()]
param(
    [ValidateRange(3, 31)]
    [int]$Repetitions = 7,

    [string]$OutputDirectory = "artifacts/performance/runtime-options",

    [ValidateSet("all", "S1", "S2", "S3", "S4")]
    [string]$Scenario = "all"
)

$ErrorActionPreference = "Stop"
Set-StrictMode -Version Latest

$root = (Resolve-Path (Join-Path $PSScriptRoot "../../..")).Path
$project = Join-Path $root "tests/Performance/LoadTests/Performance.LoadTests.csproj"
$outputRoot = [IO.Path]::GetFullPath((Join-Path $root $OutputDirectory))
$publishRoot = Join-Path $outputRoot "publish"
$runsRoot = Join-Path $outputRoot "runs"
$utf8Bom = [Text.UTF8Encoding]::new($true)

function Invoke-DotNetChecked {
    param([string[]]$Arguments, [string]$LogPath)

    $lines = & dotnet @Arguments 2>&1
    $exitCode = $LASTEXITCODE
    [IO.File]::WriteAllLines($LogPath, [string[]]$lines, $utf8Bom)
    if ($exitCode -ne 0) {
        throw "dotnet 命令失败（退出码 $exitCode），详见 $LogPath"
    }
}

function Get-Median {
    param([double[]]$Values)

    if ($Values.Count -eq 0) {
        return 0.0
    }

    [Array]::Sort($Values)
    $middle = [int][Math]::Floor($Values.Count / 2)
    if (($Values.Count % 2) -eq 1) {
        return [double]$Values[$middle]
    }

    return ([double]$Values[$middle - 1] + [double]$Values[$middle]) / 2.0
}

function Get-DeltaPercent {
    param([double]$Baseline, [double]$Current)

    if ([Math]::Abs($Baseline) -lt 0.0000001) {
        return 0.0
    }

    return (($Current - $Baseline) / $Baseline) * 100.0
}

function Set-ProcessEnvironment {
    param([hashtable]$Values)

    $saved = @{}
    foreach ($name in $Values.Keys) {
        $saved[$name] = [Environment]::GetEnvironmentVariable($name, "Process")
        [Environment]::SetEnvironmentVariable($name, [string]$Values[$name], "Process")
    }
    return $saved
}

function Restore-ProcessEnvironment {
    param([hashtable]$Saved)

    foreach ($name in $Saved.Keys) {
        [Environment]::SetEnvironmentVariable($name, $Saved[$name], "Process")
    }
}

New-Item -ItemType Directory -Force -Path $outputRoot, $publishRoot, $runsRoot | Out-Null

$baselinePublish = Join-Path $publishRoot "baseline"
$r2rPublish = Join-Path $publishRoot "ready-to-run"
Remove-Item -Recurse -Force -LiteralPath $baselinePublish, $r2rPublish -ErrorAction SilentlyContinue
New-Item -ItemType Directory -Force -Path $baselinePublish, $r2rPublish | Out-Null

Invoke-DotNetChecked -Arguments @(
    "publish", $project, "-c", "Release", "-r", "win-x64", "--self-contained", "false",
    "-p:PublishReadyToRun=false", "-o", $baselinePublish, "--nologo"
) -LogPath (Join-Path $outputRoot "publish-baseline.log")

Invoke-DotNetChecked -Arguments @(
    "publish", $project, "-c", "Release", "-r", "win-x64", "--self-contained", "false",
    "-p:PublishReadyToRun=true", "-o", $r2rPublish, "--nologo"
) -LogPath (Join-Path $outputRoot "publish-ready-to-run.log")

$baselineDll = Join-Path $baselinePublish "Performance.LoadTests.dll"
$r2rDll = Join-Path $r2rPublish "Performance.LoadTests.dll"
if ((Get-Item -LiteralPath $r2rDll).Length -le (Get-Item -LiteralPath $baselineDll).Length) {
    throw "ReadyToRun 产物未体现预编译体积变化，拒绝产生无效结论。"
}

$common = @{
    "COMPlus_gcServer" = "0"
    "DOTNET_gcServer" = "0"
    "COMPlus_TieredCompilation" = "1"
    "DOTNET_TieredCompilation" = "1"
    "COMPlus_TieredPGO" = "1"
    "DOTNET_TieredPGO" = "1"
    "COMPlus_ReadyToRun" = "0"
    "DOTNET_ReadyToRun" = "0"
}

$variants = @(
    [pscustomobject]@{ Name = "baseline"; Description = "Workstation GC + Tiered Compilation + Dynamic PGO + 无 R2R"; Dll = $baselineDll; Overrides = @{} },
    [pscustomobject]@{ Name = "server-gc"; Description = "仅启用 Server GC"; Dll = $baselineDll; Overrides = @{ "COMPlus_gcServer" = "1"; "DOTNET_gcServer" = "1" } },
    [pscustomobject]@{ Name = "tiered-off"; Description = "关闭 Tiered Compilation（Dynamic PGO 同时失效）"; Dll = $baselineDll; Overrides = @{ "COMPlus_TieredCompilation" = "0"; "DOTNET_TieredCompilation" = "0"; "COMPlus_TieredPGO" = "0"; "DOTNET_TieredPGO" = "0" } },
    [pscustomobject]@{ Name = "dynamic-pgo-off"; Description = "仅关闭 Dynamic PGO"; Dll = $baselineDll; Overrides = @{ "COMPlus_TieredPGO" = "0"; "DOTNET_TieredPGO" = "0" } },
    [pscustomobject]@{ Name = "ready-to-run"; Description = "仅启用 ReadyToRun 发布与加载"; Dll = $r2rDll; Overrides = @{ "COMPlus_ReadyToRun" = "1"; "DOTNET_ReadyToRun" = "1" } }
)

$runRecords = [Collections.Generic.List[object]]::new()
$expectedHashes = @{}

function Invoke-VariantIteration {
    param(
        [pscustomobject]$Variant,
        [int]$Iteration
    )

    $values = @{}
    foreach ($name in $common.Keys) { $values[$name] = $common[$name] }
    foreach ($name in $Variant.Overrides.Keys) { $values[$name] = $Variant.Overrides[$name] }
    $saved = Set-ProcessEnvironment -Values $values

    try {
        $variantRoot = Join-Path $runsRoot $Variant.Name
        New-Item -ItemType Directory -Force -Path $variantRoot | Out-Null
        $label = if ($Iteration -eq 0) { "warmup" } else { "run-{0:D2}" -f $Iteration }
        $jsonPath = Join-Path $variantRoot "$label.json"
        $logPath = Join-Path $variantRoot "$label.log"
        $stopwatch = [Diagnostics.Stopwatch]::StartNew()
        $lines = & dotnet $Variant.Dll --scenario $Scenario --output $jsonPath 2>&1
        $exitCode = $LASTEXITCODE
        $stopwatch.Stop()
        [IO.File]::WriteAllLines($logPath, [string[]]$lines, $utf8Bom)
        if ($exitCode -ne 0) {
            throw "变体 $($Variant.Name) 的 $label 失败，详见 $logPath"
        }

        $report = Get-Content -Raw -LiteralPath $jsonPath | ConvertFrom-Json
        if ($Variant.Name -eq "server-gc" -and -not $report.Environment.ServerGc) {
            throw "Server GC 变体未真正启用 Server GC。"
        }
        if ($Variant.Name -ne "server-gc" -and $report.Environment.ServerGc) {
            throw "变体 $($Variant.Name) 意外启用了 Server GC。"
        }

        foreach ($result in $report.Results) {
            $hashKey = [string]$result.ScenarioId
            $hashValue = [string]$result.StateHash
            if (-not $expectedHashes.ContainsKey($hashKey)) {
                $expectedHashes[$hashKey] = $hashValue
            } elseif ($expectedHashes[$hashKey] -ne $hashValue) {
                throw "场景 $hashKey 的状态哈希在变体间不一致。"
            }
        }

        if ($Iteration -gt 0) {
            $runRecords.Add([pscustomobject]@{
                Variant = $Variant.Name
                Iteration = $Iteration
                WallClockMilliseconds = $stopwatch.Elapsed.TotalMilliseconds
                ReportPath = $jsonPath.Substring($outputRoot.Length).TrimStart([char[]]@('\', '/'))
                Report = $report
            })
        }
    } finally {
        Restore-ProcessEnvironment -Saved $saved
    }
}

# 先完成每个变体的一次预热，再按固定种子逐轮洗牌，避免固定顺序把温度、后台负载等漂移误判为选项收益。
foreach ($variant in $variants) {
    Invoke-VariantIteration -Variant $variant -Iteration 0
}

for ($iteration = 1; $iteration -le $Repetitions; $iteration++) {
    $order = [Collections.ArrayList]::new()
    foreach ($variant in $variants) { [void]$order.Add($variant) }
    $random = [Random]::new(20260712 + $iteration)
    for ($index = $order.Count - 1; $index -gt 0; $index--) {
        $swap = $random.Next($index + 1)
        $temporary = $order[$index]
        $order[$index] = $order[$swap]
        $order[$swap] = $temporary
    }
    foreach ($variant in $order) {
        Invoke-VariantIteration -Variant $variant -Iteration $iteration
    }
}
$summary = [Collections.Generic.List[object]]::new()
foreach ($variant in $variants) {
    $variantRuns = @($runRecords | Where-Object Variant -eq $variant.Name)
    $scenarioIds = @($variantRuns[0].Report.Results | ForEach-Object ScenarioId)
    $scenarioSummaries = [Collections.Generic.List[object]]::new()

    foreach ($scenarioId in $scenarioIds) {
        $results = @($variantRuns | ForEach-Object { $_.Report.Results | Where-Object ScenarioId -eq $scenarioId })
        $scenarioSummaries.Add([pscustomobject]@{
            ScenarioId = $scenarioId
            OperationsPerSecondMedian = Get-Median ([double[]]@($results | ForEach-Object { $_.Metrics.OperationsPerSecond }))
            TickP99MillisecondsMedian = Get-Median ([double[]]@($results | ForEach-Object { $_.Metrics.TickP99Milliseconds }))
            AllocatedBytesMedian = Get-Median ([double[]]@($results | ForEach-Object { $_.Metrics.AllocatedBytes }))
            CpuPercentMedian = Get-Median ([double[]]@($results | ForEach-Object { $_.Metrics.CpuPercent }))
            ElapsedMillisecondsMedian = Get-Median ([double[]]@($results | ForEach-Object { [TimeSpan]::Parse([string]$_.Elapsed).TotalMilliseconds }))
        })
    }

    $summary.Add([pscustomobject]@{
        Name = $variant.Name
        Description = $variant.Description
        Repetitions = $Repetitions
        WallClockMillisecondsMedian = Get-Median ([double[]]@($variantRuns | ForEach-Object WallClockMilliseconds))
        Scenarios = $scenarioSummaries
    })
}

$baselineSummary = $summary | Where-Object Name -eq "baseline"
foreach ($variantSummary in $summary) {
    $variantSummary | Add-Member -NotePropertyName WallClockDeltaPercent -NotePropertyValue (Get-DeltaPercent $baselineSummary.WallClockMillisecondsMedian $variantSummary.WallClockMillisecondsMedian)
    foreach ($scenarioSummary in $variantSummary.Scenarios) {
        $baselineScenario = $baselineSummary.Scenarios | Where-Object ScenarioId -eq $scenarioSummary.ScenarioId
        $scenarioSummary | Add-Member -NotePropertyName ThroughputDeltaPercent -NotePropertyValue (Get-DeltaPercent $baselineScenario.OperationsPerSecondMedian $scenarioSummary.OperationsPerSecondMedian)
        $scenarioSummary | Add-Member -NotePropertyName TickP99DeltaPercent -NotePropertyValue (Get-DeltaPercent $baselineScenario.TickP99MillisecondsMedian $scenarioSummary.TickP99MillisecondsMedian)
        $scenarioSummary | Add-Member -NotePropertyName AllocationDeltaPercent -NotePropertyValue (Get-DeltaPercent $baselineScenario.AllocatedBytesMedian $scenarioSummary.AllocatedBytesMedian)
    }
}

$baselineRecord = $runRecords | Where-Object Variant -eq "baseline" | Select-Object -First 1
$matrix = [ordered]@{
    SchemaVersion = 1
    CapturedAtUtc = [DateTimeOffset]::UtcNow
    SourceRevision = $baselineRecord.Report.SourceRevision
    Environment = $baselineRecord.Report.Environment
    Repetitions = $Repetitions
    Scenario = $Scenario
    BaselinePublishBytes = (Get-Item -LiteralPath $baselineDll).Length
    ReadyToRunPublishBytes = (Get-Item -LiteralPath $r2rDll).Length
    StateHashes = $expectedHashes
    VariantOptions = @($variants | ForEach-Object { [ordered]@{ Name = $_.Name; Description = $_.Description; Overrides = $_.Overrides } })
    Summary = $summary
    Runs = @($runRecords | ForEach-Object {
        [ordered]@{
            Variant = $_.Variant
            Iteration = $_.Iteration
            WallClockMilliseconds = $_.WallClockMilliseconds
            Results = $_.Report.Results
        }
    })
}

$jsonOutput = Join-Path $outputRoot "runtime-options-matrix.json"
[IO.File]::WriteAllText($jsonOutput, ($matrix | ConvertTo-Json -Depth 12), $utf8Bom)

$markdown = [Text.StringBuilder]::new()
[void]$markdown.AppendLine("# .NET 运行时选项实测矩阵")
[void]$markdown.AppendLine()
[void]$markdown.AppendLine("- 采集时间（UTC）：$($matrix.CapturedAtUtc.ToString('O'))")
[void]$markdown.AppendLine("- 环境：$($matrix.Environment.ProcessorName)；$($matrix.Environment.Framework)；Server GC 基线=$($matrix.Environment.ServerGc)")
[void]$markdown.AppendLine("- 每个变体：1 次预热 + $Repetitions 次独立进程采样，表内取中位数；逐轮按固定种子洗牌")
[void]$markdown.AppendLine("- 场景：$Scenario；每次状态哈希均一致")
[void]$markdown.AppendLine("- 非 R2R DLL：$($matrix.BaselinePublishBytes) bytes；R2R DLL：$($matrix.ReadyToRunPublishBytes) bytes")
[void]$markdown.AppendLine()
[void]$markdown.AppendLine("| 变体 | 进程墙钟中位数(ms) | 相对基线 |")
[void]$markdown.AppendLine("|---|---:|---:|")
foreach ($item in $summary) {
    [void]$markdown.AppendLine(("| {0} | {1:F2} | {2:+0.00;-0.00;0.00}% |" -f $item.Name, $item.WallClockMillisecondsMedian, $item.WallClockDeltaPercent))
}

foreach ($scenarioId in @($baselineSummary.Scenarios | ForEach-Object ScenarioId)) {
    [void]$markdown.AppendLine()
    [void]$markdown.AppendLine("## $scenarioId")
    [void]$markdown.AppendLine()
    [void]$markdown.AppendLine("| 变体 | ops/s | 吞吐变化 | Tick P99(ms) | P99 变化 | 分配(bytes) | 分配变化 |")
    [void]$markdown.AppendLine("|---|---:|---:|---:|---:|---:|---:|")
    foreach ($item in $summary) {
        $scenarioSummary = $item.Scenarios | Where-Object ScenarioId -eq $scenarioId
        [void]$markdown.AppendLine(("| {0} | {1:F0} | {2:+0.00;-0.00;0.00}% | {3:F4} | {4:+0.00;-0.00;0.00}% | {5:F0} | {6:+0.00;-0.00;0.00}% |" -f
            $item.Name,
            $scenarioSummary.OperationsPerSecondMedian,
            $scenarioSummary.ThroughputDeltaPercent,
            $scenarioSummary.TickP99MillisecondsMedian,
            $scenarioSummary.TickP99DeltaPercent,
            $scenarioSummary.AllocatedBytesMedian,
            $scenarioSummary.AllocationDeltaPercent))
    }
}

$markdownOutput = Join-Path $outputRoot "runtime-options-matrix.md"
[IO.File]::WriteAllText($markdownOutput, $markdown.ToString(), $utf8Bom)
Write-Host "运行时选项矩阵完成：$jsonOutput"
Write-Host "摘要：$markdownOutput"