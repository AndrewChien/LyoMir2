[CmdletBinding(SupportsShouldProcess)]
param(
    [ValidateSet('DBSvr', 'LoginSvr', 'GameSvr', 'GameGate', 'LoginGate', 'SelGate', 'AdminWeb', 'RobotSvr', 'MiniResSrv', 'MiniClientTool', 'DBMigrator', 'MakePlayer')]
    [string[]]$Services = @('DBSvr', 'LoginSvr', 'GameSvr', 'GameGate', 'LoginGate', 'SelGate', 'AdminWeb'),
    [string]$OutputRoot,
    [ValidateSet('Debug', 'Release')]
    [string]$Configuration = 'Release',
    [string]$Runtime = 'win-x64'
)
$ErrorActionPreference = 'Stop'
$repoRoot = Split-Path $PSScriptRoot -Parent
if ([string]::IsNullOrWhiteSpace($OutputRoot)) {
    $OutputRoot = Join-Path $repoRoot 'artifacts/publish'
}
$OutputRoot = $ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($OutputRoot)
$directories = @{
    DBSvr = 'DBServer'; LoginSvr = 'LoginSrv'; GameSvr = 'Mir200'
    GameGate = 'RunGate'; LoginGate = 'LoginGate'; SelGate = 'SelGate'
    AdminWeb = 'AdminWeb'; RobotSvr = 'RobotSvr'; MiniResSrv = 'MiniResSrv'
    MiniClientTool = 'MiniClientTool'; DBMigrator = 'DBMigrator'; MakePlayer = 'MakePlay'
}
foreach ($service in ($Services | Select-Object -Unique)) {
    $project = Join-Path $repoRoot "src/$service/$service.csproj"
    if ($service -in @('MiniResSrv', 'MiniClientTool')) {
        $project = Join-Path $repoRoot "src/LyoMicroServer/LyoMicroServer/$service/$service.csproj"
    }
    if (-not (Test-Path -LiteralPath $project -PathType Leaf)) { throw "Project missing: $project" }
    $destination = Join-Path $OutputRoot $directories[$service]
    if ($PSCmdlet.ShouldProcess($destination, "Publish $service ($Configuration, $Runtime)")) {
        & dotnet publish $project -c $Configuration -r $Runtime --self-contained false -o $destination --nologo
        if ($LASTEXITCODE -ne 0) { throw "Publish failed: $service (exit $LASTEXITCODE)" }
    }
}
