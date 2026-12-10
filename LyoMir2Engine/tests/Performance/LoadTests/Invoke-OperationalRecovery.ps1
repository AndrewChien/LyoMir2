[CmdletBinding()]
param(
    [string]$RunId = ("operational-recovery-{0}" -f [DateTime]::UtcNow.ToString("yyyyMMddTHHmmssZ")),
    [string]$OutputDirectory,
    [string]$PublishRoot,
    [string]$DeploymentConfigRoot,
    [string]$MariaDbRuntimeRoot = (Join-Path ([IO.Path]::GetTempPath()) "LyoMir2-game-test-runtime"),
    [ValidateRange(60, 3600)]
    [int]$TimeoutSeconds = 900
)

Set-StrictMode -Version Latest
$ErrorActionPreference = "Stop"

$MariaDbVersion = "11.4.5"
$MariaDbPackage = "mariadb-$MariaDbVersion-winx64"
$MariaDbArchiveSha256 = "B7C11D38657F16B837E68199D73670510AADB78F42DFA5D5FDEA31A7AAB342E3"
$MariaDbArchiveUrl = "https://archive.mariadb.org/mariadb-$MariaDbVersion/winx64-packages/$MariaDbPackage.zip"
$RequiredGameConfigs = @("Server.conf", "Command.conf", "String.conf", "Exps.conf", "Global.conf")

$repoRoot = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot "..\.."))
if ([string]::IsNullOrWhiteSpace($OutputDirectory)) {
    $OutputDirectory = Join-Path $repoRoot ".game-test\artifacts\$RunId"
}
if ([string]::IsNullOrWhiteSpace($PublishRoot)) {
    $PublishRoot = Join-Path $repoRoot ".game-test\publish"
}
if ([string]::IsNullOrWhiteSpace($DeploymentConfigRoot)) {
    $DeploymentConfigRoot = Join-Path (Split-Path -Parent $repoRoot) "Build\Mir200"
}

$OutputDirectory = [IO.Path]::GetFullPath($OutputDirectory)
$PublishRoot = [IO.Path]::GetFullPath($PublishRoot)
$DeploymentConfigRoot = [IO.Path]::GetFullPath($DeploymentConfigRoot)
$MariaDbRuntimeRoot = [IO.Path]::GetFullPath($MariaDbRuntimeRoot)

function Assert-ChildPath {
    param(
        [Parameter(Mandatory)] [string]$Path,
        [Parameter(Mandatory)] [string]$Root,
        [Parameter(Mandatory)] [string]$Description
    )

    $fullPath = [IO.Path]::GetFullPath($Path)
    $fullRoot = [IO.Path]::GetFullPath($Root).TrimEnd([IO.Path]::DirectorySeparatorChar) + [IO.Path]::DirectorySeparatorChar
    if (-not $fullPath.StartsWith($fullRoot, [StringComparison]::OrdinalIgnoreCase)) {
        throw "$Description 必须位于 $fullRoot 下，实际为 $fullPath。"
    }
}

function Remove-OwnedDirectory {
    param(
        [Parameter(Mandatory)] [string]$Path,
        [Parameter(Mandatory)] [string]$Root,
        [Parameter(Mandatory)] [string]$Description
    )

    Assert-ChildPath -Path $Path -Root $Root -Description $Description
    if (Test-Path -LiteralPath $Path) {
        Remove-Item -LiteralPath $Path -Recurse -Force
    }
}

function Invoke-DotNet {
    param([Parameter(Mandatory)] [string[]]$Arguments)

    & dotnet @Arguments
    if ($LASTEXITCODE -ne 0) {
        throw "dotnet 命令失败，ExitCode=$LASTEXITCODE，Arguments=$($Arguments -join ' ')"
    }
}

function Get-FileEvidence {
    param([Parameter(Mandatory)] [string]$Path)

    $item = Get-Item -LiteralPath $Path
    $hash = Get-FileHash -Algorithm SHA256 -LiteralPath $item.FullName
    [ordered]@{
        path = [IO.Path]::GetRelativePath($repoRoot, $item.FullName).Replace('\', '/')
        length = $item.Length
        sha256 = $hash.Hash
    }
}

if (-not (Get-Command dotnet.exe -ErrorAction SilentlyContinue)) {
    throw "找不到 dotnet.exe。"
}

foreach ($configName in $RequiredGameConfigs) {
    $configPath = Join-Path $DeploymentConfigRoot $configName
    if (-not (Test-Path -LiteralPath $configPath -PathType Leaf)) {
        throw "缺少 GameSvr 部署配置：$configPath。可通过 -DeploymentConfigRoot 指定配置目录。"
    }
    if ((Get-Item -LiteralPath $configPath).Length -eq 0) {
        throw "GameSvr 部署配置为空：$configPath。"
    }
}

New-Item -ItemType Directory -Force -Path $MariaDbRuntimeRoot | Out-Null
$archivePath = Join-Path $MariaDbRuntimeRoot "$MariaDbPackage.zip"
$mariaDbRoot = Join-Path $MariaDbRuntimeRoot $MariaDbPackage
$installDbPath = Join-Path $mariaDbRoot "bin\mariadb-install-db.exe"
$serverPath = Join-Path $mariaDbRoot "bin\mariadbd.exe"

if (-not (Test-Path -LiteralPath $installDbPath) -or -not (Test-Path -LiteralPath $serverPath)) {
    if (-not (Test-Path -LiteralPath $archivePath)) {
        $partialArchive = "$archivePath.partial"
        if (Test-Path -LiteralPath $partialArchive) {
            Remove-Item -LiteralPath $partialArchive -Force
        }
        Invoke-WebRequest -Uri $MariaDbArchiveUrl -OutFile $partialArchive
        Move-Item -LiteralPath $partialArchive -Destination $archivePath
    }

    $archiveHash = (Get-FileHash -Algorithm SHA256 -LiteralPath $archivePath).Hash
    if (-not [string]::Equals($archiveHash, $MariaDbArchiveSha256, [StringComparison]::OrdinalIgnoreCase)) {
        throw "MariaDB 归档 SHA-256 不匹配，Expected=$MariaDbArchiveSha256 Actual=$archiveHash。"
    }

    $extractRoot = Join-Path $MariaDbRuntimeRoot "extract-$RunId"
    Remove-OwnedDirectory -Path $extractRoot -Root $MariaDbRuntimeRoot -Description "MariaDB 解压暂存目录"
    try {
        Expand-Archive -LiteralPath $archivePath -DestinationPath $extractRoot
        $extractedPackage = Join-Path $extractRoot $MariaDbPackage
        if (-not (Test-Path -LiteralPath $extractedPackage -PathType Container)) {
            throw "MariaDB 归档未包含预期目录：$MariaDbPackage。"
        }
        Remove-OwnedDirectory -Path $mariaDbRoot -Root $MariaDbRuntimeRoot -Description "MariaDB 便携运行时目录"
        Move-Item -LiteralPath $extractedPackage -Destination $mariaDbRoot
    }
    finally {
        Remove-OwnedDirectory -Path $extractRoot -Root $MariaDbRuntimeRoot -Description "MariaDB 解压暂存目录"
    }
}

if (-not (Test-Path -LiteralPath $archivePath)) {
    throw "缺少用于校验的 MariaDB 归档：$archivePath。"
}
$resolvedArchiveHash = (Get-FileHash -Algorithm SHA256 -LiteralPath $archivePath).Hash
if (-not [string]::Equals($resolvedArchiveHash, $MariaDbArchiveSha256, [StringComparison]::OrdinalIgnoreCase)) {
    throw "MariaDB 归档 SHA-256 不匹配，Expected=$MariaDbArchiveSha256 Actual=$resolvedArchiveHash。"
}

$publishBase = Join-Path $PublishRoot "operational-drills\release\windows-x64"
Remove-OwnedDirectory -Path $publishBase -Root $PublishRoot -Description "运维演练发布目录"
$gamePublish = Join-Path $publishBase "Mir200"
$dbPublish = Join-Path $publishBase "DBServer"
$loginPublish = Join-Path $publishBase "LoginSrv"

Invoke-DotNet -Arguments @(
    "publish", (Join-Path $repoRoot "src\GameSvr\GameSvr.csproj"),
    "-c", "Release", "-r", "win-x64", "--self-contained", "false", "--nologo",
    "-o", $gamePublish
)
Invoke-DotNet -Arguments @(
    "publish", (Join-Path $repoRoot "src\DBSvr\DBSvr.csproj"),
    "-c", "Release", "-r", "win-x64", "--self-contained", "false", "--nologo",
    "-o", $dbPublish
)
Invoke-DotNet -Arguments @(
    "publish", (Join-Path $repoRoot "src\LoginSvr\LoginSvr.csproj"),
    "-c", "Release", "-r", "win-x64", "--self-contained", "false", "--nologo",
    "-o", $loginPublish
)

foreach ($configName in $RequiredGameConfigs) {
    Copy-Item -LiteralPath (Join-Path $DeploymentConfigRoot $configName) -Destination (Join-Path $gamePublish $configName) -Force
}

$gameDll = Join-Path $gamePublish "GameSvr.dll"
$dbDll = Join-Path $dbPublish "DBSvr.dll"
$loginDll = Join-Path $loginPublish "LoginSvr.dll"
foreach ($artifact in @($gameDll, $dbDll, $loginDll, $installDbPath, $serverPath)) {
    if (-not (Test-Path -LiteralPath $artifact -PathType Leaf)) {
        throw "发布或运行时产物不存在：$artifact。"
    }
}

New-Item -ItemType Directory -Force -Path $OutputDirectory | Out-Null
$gitCommit = (& git -C $repoRoot rev-parse HEAD).Trim()
$gitDirty = $false
& git -C $repoRoot diff --quiet --ignore-submodules --
if ($LASTEXITCODE -ne 0) {
    $gitDirty = $true
}

$inputEvidence = [ordered]@{
    schemaVersion = 1
    runId = $RunId
    capturedAtUtc = [DateTimeOffset]::UtcNow.ToString("O")
    repositoryCommit = $gitCommit
    repositoryWorkingTreeDirty = $gitDirty
    configuration = "Release"
    runtimeIdentifier = "win-x64"
    mariaDb = [ordered]@{
        version = $MariaDbVersion
        archiveUrl = $MariaDbArchiveUrl
        archiveSha256 = $MariaDbArchiveSha256
    }
    publishedArtifacts = @(
        Get-FileEvidence -Path $gameDll
        Get-FileEvidence -Path $dbDll
        Get-FileEvidence -Path $loginDll
    )
    deploymentConfigs = @($RequiredGameConfigs | ForEach-Object {
        Get-FileEvidence -Path (Join-Path $gamePublish $_)
    })
}
$inputEvidence | ConvertTo-Json -Depth 8 | Set-Content -LiteralPath (Join-Path $OutputDirectory "automation-input.json") -Encoding utf8NoBOM

$runnerStdout = Join-Path $OutputDirectory "runner.stdout.log"
$runnerStderr = Join-Path $OutputDirectory "runner.stderr.log"
$startInfo = [Diagnostics.ProcessStartInfo]::new()
$startInfo.FileName = (Get-Command dotnet.exe).Source
$startInfo.WorkingDirectory = $gamePublish
$startInfo.UseShellExecute = $false
$startInfo.CreateNoWindow = $true
$startInfo.RedirectStandardOutput = $true
$startInfo.RedirectStandardError = $true
foreach ($argument in @(
    $gameDll,
    "--validate-operational-recovery-and-exit",
    "--run-id", $RunId,
    "--output-directory", $OutputDirectory,
    "--mariadb-install-db", $installDbPath,
    "--mariadbd", $serverPath
)) {
    $startInfo.ArgumentList.Add($argument)
}

$process = [Diagnostics.Process]::new()
$process.StartInfo = $startInfo
try {
    if (-not $process.Start()) {
        throw "无法启动运维恢复演练。"
    }
    $stdoutTask = $process.StandardOutput.ReadToEndAsync()
    $stderrTask = $process.StandardError.ReadToEndAsync()
    if (-not $process.WaitForExit($TimeoutSeconds * 1000)) {
        & taskkill.exe /PID $process.Id /T /F | Out-Null
        throw "运维恢复演练超过 $TimeoutSeconds 秒，已仅终止本轮 runner 进程树。"
    }
    $process.WaitForExit()
    $stdout = $stdoutTask.GetAwaiter().GetResult()
    $stderr = $stderrTask.GetAwaiter().GetResult()
    [IO.File]::WriteAllText($runnerStdout, $stdout, [Text.UTF8Encoding]::new($false))
    [IO.File]::WriteAllText($runnerStderr, $stderr, [Text.UTF8Encoding]::new($false))
    Write-Output $stdout
    if (-not [string]::IsNullOrWhiteSpace($stderr)) {
        [Console]::Error.Write($stderr)
    }
    if ($process.ExitCode -ne 0) {
        throw "运维恢复演练失败，ExitCode=$($process.ExitCode)，证据目录=$OutputDirectory。"
    }
}
finally {
    $process.Dispose()
}

$summaryPath = Join-Path $OutputDirectory "summary.json"
if (-not (Test-Path -LiteralPath $summaryPath -PathType Leaf)) {
    throw "演练未生成 summary.json：$summaryPath。"
}
$summary = Get-Content -Raw -LiteralPath $summaryPath | ConvertFrom-Json
if (-not $summary.Passed -or -not $summary.OwnedProcessCleanupPassed) {
    throw "演练或 owned-process 清理未通过：$summaryPath。"
}

Write-Output "Operational recovery passed. RunId=$RunId Summary=$summaryPath"
