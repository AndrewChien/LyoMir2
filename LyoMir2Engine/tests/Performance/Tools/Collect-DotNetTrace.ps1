param(
    [Parameter(Mandatory = $true)]
    [int]$ProcessId,
    [int]$DurationSeconds = 60,
    [string]$OutputPath = ".\artifacts\performance\server.nettrace"
)

$ErrorActionPreference = "Stop"
$directory = Split-Path -Parent ([System.IO.Path]::GetFullPath($OutputPath))
New-Item -ItemType Directory -Force -Path $directory | Out-Null

dotnet-trace collect `
    --process-id $ProcessId `
    --duration "00:00:$DurationSeconds" `
    --output $OutputPath `
    --providers "Microsoft-Windows-DotNETRuntime:0x1C000080018:5"

if ($LASTEXITCODE -ne 0) { throw "dotnet-trace 采集失败，退出码: $LASTEXITCODE" }
