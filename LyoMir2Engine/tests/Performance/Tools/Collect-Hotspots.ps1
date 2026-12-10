[CmdletBinding()]
param(
    [Parameter()]
    [ValidateRange(1, 1000)]
    [int]$ProfileRepeat = 10,

    [Parameter()]
    [ValidateRange(64, 4096)]
    [int]$BufferSizeMB = 1024,

    [Parameter()]
    [ValidateRange(1, 100)]
    [int]$Top = 20,

    [Parameter()]
    [string]$OutputDirectory = "artifacts/performance/hotspots"
)

$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest

$repositoryRoot = [System.IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..\..\..'))
$outputRoot = if ([System.IO.Path]::IsPathRooted($OutputDirectory)) {
    [System.IO.Path]::GetFullPath($OutputDirectory)
}
else {
    [System.IO.Path]::GetFullPath((Join-Path $repositoryRoot $OutputDirectory))
}

$tracePath = Join-Path $outputRoot 's1-s4.nettrace'
$loadResultPath = Join-Path $outputRoot 'load-result.json'
$jsonReportPath = Join-Path $outputRoot 'hotspots.json'
$markdownReportPath = Join-Path $outputRoot 'hotspots.md'
$loadTestsDll = Join-Path $repositoryRoot 'tests\Performance\LoadTests\bin\Release\net11.0\Performance.LoadTests.dll'
$traceProject = Join-Path $repositoryRoot 'tests\Performance\TraceAnalysis\Performance.TraceAnalysis.csproj'

function Invoke-Checked {
    param(
        [Parameter(Mandatory)]
        [string]$FilePath,
        [Parameter(Mandatory)]
        [string[]]$Arguments
    )

    Write-Host "> $FilePath $($Arguments -join ' ')"
    & $FilePath @Arguments
    if ($LASTEXITCODE -ne 0) {
        throw "命令执行失败（退出码 $LASTEXITCODE）：$FilePath $($Arguments -join ' ')"
    }
}

Push-Location $repositoryRoot
try {
    New-Item -ItemType Directory -Path $outputRoot -Force | Out-Null
    foreach ($path in @($tracePath, $loadResultPath, $jsonReportPath, $markdownReportPath)) {
        if (Test-Path -LiteralPath $path) {
            Remove-Item -LiteralPath $path -Force
        }
    }

    Invoke-Checked 'dotnet' @('tool', 'restore')
    Invoke-Checked 'dotnet' @('build', '.\tests\Performance\LoadTests\Performance.LoadTests.csproj', '-c', 'Release', '--nologo')
    Invoke-Checked 'dotnet' @('build', '.\tests\Performance\TraceAnalysis\Performance.TraceAnalysis.csproj', '-c', 'Release', '--nologo')

    Invoke-Checked 'dotnet' @(
        'dotnet-trace', 'collect',
        '--profile', 'dotnet-sampled-thread-time',
        '--providers', 'Microsoft-Windows-DotNETRuntime:0xC003:5',
        '--buffersize', $BufferSizeMB.ToString([Globalization.CultureInfo]::InvariantCulture),
        '--output', $tracePath,
        '--',
        'dotnet', $loadTestsDll,
        '--scenario', 'all',
        '--profile-repeat', $ProfileRepeat.ToString([Globalization.CultureInfo]::InvariantCulture),
        '--output', $loadResultPath
    )

    Invoke-Checked 'dotnet' @(
        'run', '--project', $traceProject,
        '-c', 'Release', '--no-build', '--',
        $tracePath,
        '--top', $Top.ToString([Globalization.CultureInfo]::InvariantCulture),
        '--output', $jsonReportPath,
        '--markdown', $markdownReportPath
    )

    Get-Content -Raw -LiteralPath $loadResultPath -Encoding UTF8 | ConvertFrom-Json | Out-Null
    Get-Content -Raw -LiteralPath $jsonReportPath -Encoding UTF8 | ConvertFrom-Json | Out-Null
    Write-Host "热点采集完成：$outputRoot"
}
finally {
    Pop-Location
}