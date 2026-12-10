param(
    [Parameter(Mandatory = $true)]
    [int]$ProcessId,
    [int]$DurationSeconds = 60,
    [string]$OutputPath = ".\artifacts\performance\counters.csv"
)

$ErrorActionPreference = "Stop"
$directory = Split-Path -Parent ([System.IO.Path]::GetFullPath($OutputPath))
New-Item -ItemType Directory -Force -Path $directory | Out-Null

dotnet-counters collect `
    --process-id $ProcessId `
    --duration "00:00:$DurationSeconds" `
    --format csv `
    --output $OutputPath `
    --counters "System.Runtime,Microsoft.AspNetCore.Hosting"

if ($LASTEXITCODE -ne 0) { throw "dotnet-counters 采集失败，退出码: $LASTEXITCODE" }
