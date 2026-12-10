param(
    [Parameter(Mandatory = $true)]
    [int]$ProcessId,
    [int]$DurationSeconds = 60,
    [string]$PerfViewPath = ".\tools\PerfView.exe",
    [string]$OutputPath = ".\artifacts\performance\perfview.etl.zip"
)

$ErrorActionPreference = "Stop"
$resolvedPerfView = [System.IO.Path]::GetFullPath($PerfViewPath)
if (-not (Test-Path -LiteralPath $resolvedPerfView)) {
    throw "找不到 PerfView: $resolvedPerfView"
}

$resolvedOutput = [System.IO.Path]::GetFullPath($OutputPath)
New-Item -ItemType Directory -Force -Path (Split-Path -Parent $resolvedOutput) | Out-Null
& $resolvedPerfView /AcceptEula /NoGui /CircularMB:2048 /DataFile:$resolvedOutput /Process:$ProcessId collect
Start-Sleep -Seconds $DurationSeconds
& $resolvedPerfView /AcceptEula /NoGui stop
if ($LASTEXITCODE -ne 0) { throw "PerfView 采集失败，退出码: $LASTEXITCODE" }
