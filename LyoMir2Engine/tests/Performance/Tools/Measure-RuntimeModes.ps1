[CmdletBinding()]
param(
    [ValidateRange(3, 15)]
    [int]$Repetitions = 11,

    [string]$OutputDirectory = "artifacts/performance/runtime-mode-comparison",

    [string]$ReportPath = "tests/Performance/Results/runtime-mode-comparison-20260714.json"
)

$ErrorActionPreference = "Stop"
Set-StrictMode -Version Latest

$root = (Resolve-Path (Join-Path $PSScriptRoot "../../..")).Path
$project = Join-Path $root "tests/Performance/EcsComparison/Performance.EcsComparison.csproj"
$inputPath = Join-Path $root "src/GameSvr/DataAssets/Envir/MonGen.txt"
$outputRoot = if ([IO.Path]::IsPathRooted($OutputDirectory)) {
    [IO.Path]::GetFullPath($OutputDirectory)
} else {
    [IO.Path]::GetFullPath((Join-Path $root $OutputDirectory))
}
$reportOutput = if ([IO.Path]::IsPathRooted($ReportPath)) {
    [IO.Path]::GetFullPath($ReportPath)
} else {
    [IO.Path]::GetFullPath((Join-Path $root $ReportPath))
}
$publishRoot = Join-Path $outputRoot "publish"
$runsRoot = Join-Path $outputRoot "runs"
$objRoot = Join-Path $outputRoot "obj"
$utf8Bom = [Text.UTF8Encoding]::new($true)
$utf8NoBom = [Text.UTF8Encoding]::new($false)

function Reset-ChildDirectory {
    param([string]$Path)

    $fullPath = [IO.Path]::GetFullPath($Path)
    $requiredPrefix = $outputRoot.TrimEnd([IO.Path]::DirectorySeparatorChar) + [IO.Path]::DirectorySeparatorChar
    if (-not $fullPath.StartsWith($requiredPrefix, [StringComparison]::OrdinalIgnoreCase)) {
        throw "拒绝清理输出根目录之外的路径: $fullPath"
    }

    if (Test-Path -LiteralPath $fullPath) {
        Remove-Item -Recurse -Force -LiteralPath $fullPath
    }
    New-Item -ItemType Directory -Force -Path $fullPath | Out-Null
}

function Invoke-DotNetChecked {
    param(
        [string[]]$Arguments,
        [string]$LogPath
    )

    $lines = @(& dotnet @Arguments 2>&1 | ForEach-Object ToString)
    $exitCode = $LASTEXITCODE
    [IO.File]::WriteAllLines($LogPath, [string[]]$lines, $utf8Bom)
    if ($exitCode -ne 0) {
        throw "dotnet 命令失败（退出码 $exitCode），详见 $LogPath"
    }

    $warnings = @($lines | Select-String -Pattern ": warning " -SimpleMatch)
    if ($warnings.Count -ne 0) {
        throw "dotnet 命令产生 $($warnings.Count) 个警告，详见 $LogPath"
    }
}

function Get-Median {
    param([double[]]$Values)

    if ($Values.Count -eq 0) {
        throw "无法计算空样本的中位数。"
    }

    [Array]::Sort($Values)
    $middle = [int][Math]::Floor($Values.Count / 2)
    if (($Values.Count % 2) -eq 1) {
        return [double]$Values[$middle]
    }

    return ([double]$Values[$middle - 1] + [double]$Values[$middle]) / 2.0
}

function Get-DeltaPercent {
    param(
        [double]$Baseline,
        [double]$Current
    )

    if ([Math]::Abs($Baseline) -lt 0.0000001) {
        return 0.0
    }

    return (($Current - $Baseline) / $Baseline) * 100.0
}

function Get-DeploymentInfo {
    param([string]$Directory)

    $files = @(Get-ChildItem -LiteralPath $Directory -Recurse -File)
    $symbols = @($files | Where-Object Extension -eq ".pdb")
    $runtimeFiles = @($files | Where-Object Extension -ne ".pdb")
    $executable = Join-Path $Directory "Performance.EcsComparison.exe"
    if (-not (Test-Path -LiteralPath $executable)) {
        throw "发布目录缺少入口 EXE: $executable"
    }

    return [pscustomobject]@{
        RuntimeFileCount = $runtimeFiles.Count
        RuntimeBytes = [long](($runtimeFiles | Measure-Object Length -Sum).Sum)
        SymbolFileCount = $symbols.Count
        SymbolBytes = [long](($symbols | Measure-Object Length -Sum).Sum)
        MainExecutableBytes = (Get-Item -LiteralPath $executable).Length
        MainExecutableSha256 = (Get-FileHash -LiteralPath $executable -Algorithm SHA256).Hash
        SelfContained = $true
        RequiresInstalledDotNetRuntime = $false
    }
}

function Invoke-MeasuredProcess {
    param(
        [pscustomobject]$Mode,
        [string[]]$Arguments,
        [string]$LogPrefix,
        [int]$TimeoutSeconds
    )

    $stdoutPath = "$LogPrefix.stdout.log"
    $stderrPath = "$LogPrefix.stderr.log"
    $start = [Diagnostics.ProcessStartInfo]::new()
    $start.FileName = $Mode.Executable
    $start.Arguments = (($Arguments | ForEach-Object { '"' + ([string]$_).Replace('"', '\"') + '"' }) -join ' ')
    $start.WorkingDirectory = $root
    $start.UseShellExecute = $false
    $start.CreateNoWindow = $true
    $start.RedirectStandardOutput = $true
    $start.RedirectStandardError = $true
    foreach ($name in $Mode.Environment.Keys) {
        $start.EnvironmentVariables[$name] = [string]$Mode.Environment[$name]
    }

    $process = [Diagnostics.Process]::new()
    $process.StartInfo = $start
    $stopwatch = [Diagnostics.Stopwatch]::StartNew()
    if (-not $process.Start()) {
        throw "无法启动 $($Mode.Name)。"
    }

    $peakWorkingSet = 0L
    $peakPrivateMemory = 0L
    try {
        try {
            $process.Refresh()
            $peakWorkingSet = [Math]::Max([long]$process.WorkingSet64, [long]$process.PeakWorkingSet64)
            $peakPrivateMemory = [long]$process.PrivateMemorySize64
        } catch [InvalidOperationException] {
            # 极短启动探针可能在首次采样前退出，墙钟与退出码仍有效。
        }

        while (-not $process.WaitForExit(10)) {
            if ($stopwatch.Elapsed.TotalSeconds -gt $TimeoutSeconds) {
                $process.Kill()
                throw "$($Mode.Name) 运行超过 $TimeoutSeconds 秒。"
            }

            try {
                $process.Refresh()
                $peakWorkingSet = [Math]::Max($peakWorkingSet, [long]$process.WorkingSet64)
                $peakWorkingSet = [Math]::Max($peakWorkingSet, [long]$process.PeakWorkingSet64)
                $peakPrivateMemory = [Math]::Max($peakPrivateMemory, [long]$process.PrivateMemorySize64)
            } catch [InvalidOperationException] {
                # 进程可能在 WaitForExit 与 Refresh 之间结束。
            }
        }
        $process.WaitForExit()
    } finally {
        $stopwatch.Stop()
    }

    $stdout = $process.StandardOutput.ReadToEnd()
    $stderr = $process.StandardError.ReadToEnd()
    [IO.File]::WriteAllText($stdoutPath, $stdout, $utf8Bom)
    [IO.File]::WriteAllText($stderrPath, $stderr, $utf8Bom)
    if ($process.ExitCode -ne 0) {
        throw "$($Mode.Name) 退出码为 $($process.ExitCode)，详见 $stderrPath"
    }

    return [pscustomobject]@{
        WallClockMilliseconds = $stopwatch.Elapsed.TotalMilliseconds
        PeakWorkingSetBytes = $peakWorkingSet
        PeakPrivateMemoryBytes = $peakPrivateMemory
        Stdout = $stdout
        Stderr = $stderr
        StdoutBytes = [Text.Encoding]::UTF8.GetByteCount($stdout)
        StderrBytes = [Text.Encoding]::UTF8.GetByteCount($stderr)
    }
}

New-Item -ItemType Directory -Force -Path $outputRoot, $publishRoot, $runsRoot, $objRoot | Out-Null
Reset-ChildDirectory -Path $publishRoot
Reset-ChildDirectory -Path $runsRoot
Reset-ChildDirectory -Path $objRoot

$modes = @(
    [pscustomobject]@{
        Name = "jit-pgo"
        Description = "禁用 ReadyToRun，启用 Tiered Compilation + Dynamic PGO"
        PublishProperties = @("-p:PublishReadyToRun=false")
        Environment = [ordered]@{
            "COMPlus_ReadyToRun" = "0"
            "DOTNET_ReadyToRun" = "0"
            "COMPlus_TieredCompilation" = "1"
            "DOTNET_TieredCompilation" = "1"
            "COMPlus_TieredPGO" = "1"
            "DOTNET_TieredPGO" = "1"
        }
        ExpectedDynamicCode = $true
    },
    [pscustomobject]@{
        Name = "ready-to-run"
        Description = "启用 ReadyToRun，并保留 Tiered Compilation + Dynamic PGO"
        PublishProperties = @("-p:PublishReadyToRun=true")
        Environment = [ordered]@{
            "COMPlus_ReadyToRun" = "1"
            "DOTNET_ReadyToRun" = "1"
            "COMPlus_TieredCompilation" = "1"
            "DOTNET_TieredCompilation" = "1"
            "COMPlus_TieredPGO" = "1"
            "DOTNET_TieredPGO" = "1"
        }
        ExpectedDynamicCode = $true
    },
    [pscustomobject]@{
        Name = "native-aot"
        Description = "Native AOT，速度优先 ILC，运行时不支持动态代码"
        PublishProperties = @(
            "-p:PublishAot=true",
            "-p:StripSymbols=true",
            "-p:InvariantGlobalization=false",
            "-p:IlcOptimizationPreference=Speed"
        )
        Environment = [ordered]@{
            "COMPlus_ReadyToRun" = "0"
            "DOTNET_ReadyToRun" = "0"
            "COMPlus_TieredCompilation" = "0"
            "DOTNET_TieredCompilation" = "0"
            "COMPlus_TieredPGO" = "0"
            "DOTNET_TieredPGO" = "0"
        }
        ExpectedDynamicCode = $false
    }
)

foreach ($mode in $modes) {
    $publishDirectory = Join-Path $publishRoot $mode.Name
    $intermediateDirectory = (Join-Path $objRoot $mode.Name).TrimEnd([IO.Path]::DirectorySeparatorChar) + [IO.Path]::DirectorySeparatorChar
    New-Item -ItemType Directory -Force -Path $publishDirectory | Out-Null
    New-Item -ItemType Directory -Force -Path $intermediateDirectory | Out-Null
    $publishArguments = @(
        "publish", $project,
        "-c", "Release",
        "-r", "win-x64",
        "--self-contained", "true",
        "-p:PublishSingleFile=false",
        "-p:LyoMir2RuntimeModeComparison=true",
        "-p:MSBuildProjectExtensionsPath=$intermediateDirectory",
        "-o", $publishDirectory,
        "--nologo"
    ) + $mode.PublishProperties
    Invoke-DotNetChecked -Arguments $publishArguments -LogPath (Join-Path $outputRoot "publish-$($mode.Name).log")

    $mode | Add-Member -NotePropertyName Executable -NotePropertyValue (Join-Path $publishDirectory "Performance.EcsComparison.exe")
    $mode | Add-Member -NotePropertyName Deployment -NotePropertyValue (Get-DeploymentInfo -Directory $publishDirectory)
}

$runRecords = [Collections.Generic.List[object]]::new()
$expectedStateHash = $null
$expectedChecksums = @{}
$runtimeProof = @{}

function Invoke-StartupSample {
    param(
        [pscustomobject]$Mode,
        [string]$Label,
        [bool]$Record
    )

    $modeRoot = Join-Path $runsRoot $Mode.Name
    New-Item -ItemType Directory -Force -Path $modeRoot | Out-Null
    $sample = Invoke-MeasuredProcess -Mode $Mode -Arguments @("--startup-probe") -LogPrefix (Join-Path $modeRoot "startup-$Label") -TimeoutSeconds 30
    if ($sample.Stdout.Trim() -ne "RUNTIME_MODE_STARTUP_READY" -or $sample.StderrBytes -ne 0) {
        throw "$($Mode.Name) 的启动探针输出不符合契约。"
    }

    if ($Record) {
        $runRecords.Add([pscustomobject]@{
            Mode = $Mode.Name
            Kind = "startup"
            Iteration = [int]$Label.Substring(4)
            WallClockMilliseconds = $sample.WallClockMilliseconds
            PeakWorkingSetBytes = $sample.PeakWorkingSetBytes
            PeakPrivateMemoryBytes = $sample.PeakPrivateMemoryBytes
            StdoutBytes = $sample.StdoutBytes
            StderrBytes = $sample.StderrBytes
            Operations = @()
            RetainedManagedBytes = $null
        })
    }
}

function Invoke-WorkloadSample {
    param(
        [pscustomobject]$Mode,
        [string]$Label,
        [bool]$Record
    )

    $modeRoot = Join-Path $runsRoot $Mode.Name
    New-Item -ItemType Directory -Force -Path $modeRoot | Out-Null
    $jsonPath = Join-Path $modeRoot "workload-$Label.json"
    $sample = Invoke-MeasuredProcess -Mode $Mode -Arguments @(
        "--candidate", "legacy",
        "--skip-parallel",
        "--input", $inputPath,
        "--output", $jsonPath
    ) -LogPrefix (Join-Path $modeRoot "workload-$Label") -TimeoutSeconds 180
    if ($sample.StderrBytes -ne 0) {
        throw "$($Mode.Name) 的负载样本写入了 stderr。"
    }

    $report = Get-Content -LiteralPath $jsonPath -Raw -Encoding UTF8 | ConvertFrom-Json
    $candidate = @($report.candidates)[0]
    if (@($report.candidates).Count -ne 1 -or $candidate.name -ne "旧式可变对象基线") {
        throw "$($Mode.Name) 未运行预期的 legacy 单候选负载。"
    }
    if ([bool]$report.environment.dynamicCodeSupported -ne $Mode.ExpectedDynamicCode -or
        [bool]$report.environment.dynamicCodeCompiled -ne $Mode.ExpectedDynamicCode) {
        throw "$($Mode.Name) 的动态代码运行时证明与发布模式不一致。"
    }
    if ([string]$report.environment.tieredPgo -ne [string]$Mode.Environment["DOTNET_TieredPGO"] -or
        [string]$report.environment.readyToRun -ne [string]$Mode.Environment["DOTNET_ReadyToRun"]) {
        throw "$($Mode.Name) 没有观察到预期的 TieredPGO/ReadyToRun 环境。"
    }

    $stateHash = [string]$candidate.validationStateSha256
    if ($null -eq $script:expectedStateHash) {
        $script:expectedStateHash = $stateHash
    } elseif ($script:expectedStateHash -ne $stateHash) {
        throw "$($Mode.Name) 的最终状态哈希与其他模式不一致。"
    }

    $operations = @($candidate.operations | ForEach-Object {
        $operationName = [string]$_.operation
        $checksum = [long]$_.checksum
        if (-not $script:expectedChecksums.ContainsKey($operationName)) {
            $script:expectedChecksums[$operationName] = $checksum
        } elseif ([long]$script:expectedChecksums[$operationName] -ne $checksum) {
            throw "$($Mode.Name) 的操作 $operationName checksum 与其他模式不一致。"
        }
        [pscustomobject]@{
            Operation = $operationName
            OperationsPerSecond = [double]$_.operationsPerSecond
            MedianMilliseconds = [double]$_.medianMilliseconds
            MedianAllocatedBytes = [long]$_.medianAllocatedBytes
            Checksum = $checksum
        }
    })
    if ($operations.Count -ne 4) {
        throw "$($Mode.Name) 的 legacy 负载应包含四类操作。"
    }

    $script:runtimeProof[$Mode.Name] = [pscustomobject]@{
        Framework = [string]$report.environment.framework
        RuntimeVersion = [string]$report.environment.runtimeVersion
        DynamicCodeSupported = [bool]$report.environment.dynamicCodeSupported
        DynamicCodeCompiled = [bool]$report.environment.dynamicCodeCompiled
        TieredPgo = [string]$report.environment.tieredPgo
        ReadyToRun = [string]$report.environment.readyToRun
    }

    if ($Record) {
        $runRecords.Add([pscustomobject]@{
            Mode = $Mode.Name
            Kind = "workload"
            Iteration = [int]$Label.Substring(4)
            WallClockMilliseconds = $sample.WallClockMilliseconds
            PeakWorkingSetBytes = $sample.PeakWorkingSetBytes
            PeakPrivateMemoryBytes = $sample.PeakPrivateMemoryBytes
            StdoutBytes = $sample.StdoutBytes
            StderrBytes = $sample.StderrBytes
            Operations = $operations
            RetainedManagedBytes = [long]$candidate.retainedManagedBytes
        })
    }
}

# 每种模式各预热一个启动进程和一个完整负载进程，再按固定种子逐轮洗牌。
foreach ($mode in $modes) {
    Invoke-StartupSample -Mode $mode -Label "warmup" -Record $false
    Invoke-WorkloadSample -Mode $mode -Label "warmup" -Record $false
}

for ($iteration = 1; $iteration -le $Repetitions; $iteration++) {
    $order = [Collections.ArrayList]::new()
    foreach ($mode in $modes) {
        [void]$order.Add($mode)
    }
    $random = [Random]::new(20260714 + $iteration)
    for ($index = $order.Count - 1; $index -gt 0; $index--) {
        $swap = $random.Next($index + 1)
        $temporary = $order[$index]
        $order[$index] = $order[$swap]
        $order[$swap] = $temporary
    }

    foreach ($mode in $order) {
        $label = "run-{0:D2}" -f $iteration
        Invoke-StartupSample -Mode $mode -Label $label -Record $true
        Invoke-WorkloadSample -Mode $mode -Label $label -Record $true
    }
}

$summary = [Collections.Generic.List[object]]::new()
foreach ($mode in $modes) {
    $startupRuns = @($runRecords | Where-Object { $_.Mode -eq $mode.Name -and $_.Kind -eq "startup" })
    $workloadRuns = @($runRecords | Where-Object { $_.Mode -eq $mode.Name -and $_.Kind -eq "workload" })
    $operationNames = @($workloadRuns[0].Operations | ForEach-Object Operation)
    $operationSummary = @($operationNames | ForEach-Object {
        $operationName = $_
        $samples = @($workloadRuns | ForEach-Object { $_.Operations | Where-Object Operation -eq $operationName })
        [pscustomobject]@{
            Operation = $operationName
            OperationsPerSecondMedian = Get-Median ([double[]]@($samples | ForEach-Object OperationsPerSecond))
            MedianMilliseconds = Get-Median ([double[]]@($samples | ForEach-Object MedianMilliseconds))
            MedianAllocatedBytes = Get-Median ([double[]]@($samples | ForEach-Object MedianAllocatedBytes))
            Checksum = [long]$samples[0].Checksum
        }
    })

    $summary.Add([pscustomobject]@{
        Name = $mode.Name
        Description = $mode.Description
        PublishProperties = $mode.PublishProperties
        RuntimeEnvironment = $mode.Environment
        RuntimeProof = $runtimeProof[$mode.Name]
        Deployment = $mode.Deployment
        Startup = [pscustomobject]@{
            WallClockMillisecondsMedian = Get-Median ([double[]]@($startupRuns | ForEach-Object WallClockMilliseconds))
            PeakWorkingSetBytesMedian = Get-Median ([double[]]@($startupRuns | ForEach-Object PeakWorkingSetBytes))
            PeakPrivateMemoryBytesMedian = Get-Median ([double[]]@($startupRuns | ForEach-Object PeakPrivateMemoryBytes))
        }
        Workload = [pscustomobject]@{
            WallClockMillisecondsMedian = Get-Median ([double[]]@($workloadRuns | ForEach-Object WallClockMilliseconds))
            PeakWorkingSetBytesMedian = Get-Median ([double[]]@($workloadRuns | ForEach-Object PeakWorkingSetBytes))
            PeakPrivateMemoryBytesMedian = Get-Median ([double[]]@($workloadRuns | ForEach-Object PeakPrivateMemoryBytes))
            RetainedManagedBytesMedian = Get-Median ([double[]]@($workloadRuns | ForEach-Object RetainedManagedBytes))
            ValidationStateSha256 = $expectedStateHash
            Operations = $operationSummary
        }
    })
}

$baseline = $summary | Where-Object Name -eq "jit-pgo"
foreach ($item in $summary) {
    $item.Deployment | Add-Member -NotePropertyName RuntimeBytesDeltaPercent -NotePropertyValue (Get-DeltaPercent $baseline.Deployment.RuntimeBytes $item.Deployment.RuntimeBytes)
    $item.Startup | Add-Member -NotePropertyName WallClockDeltaPercent -NotePropertyValue (Get-DeltaPercent $baseline.Startup.WallClockMillisecondsMedian $item.Startup.WallClockMillisecondsMedian)
    $item.Workload | Add-Member -NotePropertyName PeakWorkingSetDeltaPercent -NotePropertyValue (Get-DeltaPercent $baseline.Workload.PeakWorkingSetBytesMedian $item.Workload.PeakWorkingSetBytesMedian)
    $item.Workload | Add-Member -NotePropertyName PeakPrivateMemoryDeltaPercent -NotePropertyValue (Get-DeltaPercent $baseline.Workload.PeakPrivateMemoryBytesMedian $item.Workload.PeakPrivateMemoryBytesMedian)
    foreach ($operation in $item.Workload.Operations) {
        $baselineOperation = $baseline.Workload.Operations | Where-Object Operation -eq $operation.Operation
        $operation | Add-Member -NotePropertyName ThroughputDeltaPercent -NotePropertyValue (Get-DeltaPercent $baselineOperation.OperationsPerSecondMedian $operation.OperationsPerSecondMedian)
    }
}

$processor = Get-CimInstance Win32_Processor | Select-Object -First 1
$sourceRevision = (& git -C $root rev-parse HEAD).Trim()
$sourceTreeModified = @(& git -C $root status --porcelain).Count -ne 0
$report = [ordered]@{
    SchemaVersion = 1
    CapturedAtUtc = [DateTimeOffset]::UtcNow.ToString("O")
    SourceRevision = $sourceRevision
    SourceWorkingTreeModified = $sourceTreeModified
    Passed = $true
    Environment = [ordered]@{
        MachineName = [Environment]::MachineName
        ProcessorName = [string]$processor.Name
        LogicalProcessorCount = [Environment]::ProcessorCount
        OperatingSystem = [Runtime.InteropServices.RuntimeInformation]::OSDescription
        OsArchitecture = [Runtime.InteropServices.RuntimeInformation]::OSArchitecture.ToString()
        SdkVersion = (& dotnet --version).Trim()
        RuntimeIdentifier = "win-x64"
        Configuration = "Release"
    }
    Policy = [ordered]@{
        RepetitionsPerMode = $Repetitions
        WarmupProcessesPerModeAndKind = 1
        VariantOrder = "fixed-seed shuffle per iteration"
        StartupProbe = "entry point to RUNTIME_MODE_STARTUP_READY with warmed OS file cache"
        Workload = "26,992 real MonGen monsters; legacy candidate; sequential, random, structural, cached query; controlled parallel disabled"
        CompileSlice = "LyoMir2RuntimeModeComparison excludes unused Arch/DefaultEcs packages and sources from all three modes"
        SelfContained = $true
        SymbolsExcludedFromDeploymentBytes = $true
        PeakMemoryPollMilliseconds = 10
    }
    Input = [ordered]@{
        Path = "src/GameSvr/DataAssets/Envir/MonGen.txt"
        Sha256 = (Get-FileHash -LiteralPath $inputPath -Algorithm SHA256).Hash
        MonsterCount = 26992
    }
    StateHash = $expectedStateHash
    OperationChecksums = $expectedChecksums
    Summary = $summary
    Runs = @($runRecords | ForEach-Object {
        [ordered]@{
            Mode = $_.Mode
            Kind = $_.Kind
            Iteration = $_.Iteration
            WallClockMilliseconds = $_.WallClockMilliseconds
            PeakWorkingSetBytes = $_.PeakWorkingSetBytes
            PeakPrivateMemoryBytes = $_.PeakPrivateMemoryBytes
            RetainedManagedBytes = $_.RetainedManagedBytes
            StdoutBytes = $_.StdoutBytes
            StderrBytes = $_.StderrBytes
            Operations = $_.Operations
        }
    })
    Limitations = @(
        "Results are machine-local medians and are not portable across SDK, CPU, OS, thermal state, or source revision.",
        "Startup samples use a warmed OS file cache after one warmup process; cold boot and antivirus effects are outside this report.",
        "The single-thread legacy ECS proxy isolates runtime code generation effects but does not represent full GameSvr networking, Roslyn scripting, or database work.",
        "All three modes use the same explicit comparison compile slice, excluding unused third-party ECS candidates so their AOT warnings and deployment bytes cannot contaminate the legacy workload.",
        "ReadyToRun retains Tiered Compilation and Dynamic PGO, representing the deployable mixed mode rather than permanently pinning all methods to R2R code.",
        "Native AOT cannot be applied to GameSvr because its Roslyn runtime compilation remains a functional requirement."
    )
}

$reportDirectory = Split-Path -Parent $reportOutput
New-Item -ItemType Directory -Force -Path $reportDirectory | Out-Null
$json = ($report | ConvertTo-Json -Depth 20).Replace("`r`n", "`n") + "`n"
[IO.File]::WriteAllText($reportOutput, $json, $utf8NoBom)
Write-Host "运行时模式对比完成: $reportOutput"
foreach ($item in $summary) {
    Write-Host ("{0}: startup={1:F2} ms, private={2:N0} B, deployment={3:N0} B/{4} files" -f
        $item.Name,
        $item.Startup.WallClockMillisecondsMedian,
        $item.Workload.PeakPrivateMemoryBytesMedian,
        $item.Deployment.RuntimeBytes,
        $item.Deployment.RuntimeFileCount)
}
