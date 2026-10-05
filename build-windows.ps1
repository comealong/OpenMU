param(
    [ValidateSet('Debug', 'Release')]
    [string] $Configuration = 'Debug'
)

$ErrorActionPreference = 'Stop'

$repoRoot = $PSScriptRoot
$dotnetRoot = 'D:\DevTools\MuMain\dotnet'
$dotnet = Join-Path $dotnetRoot 'dotnet.exe'

if (-not (Test-Path -LiteralPath $dotnet)) {
    throw "The configured .NET SDK was not found at '$dotnet'. See docs-website/docs/development/building-on-windows.md."
}

$runningStartupProcesses = Get-Process -Name 'MUnique.OpenMU.Startup' -ErrorAction SilentlyContinue
if ($runningStartupProcesses) {
    $processIds = ($runningStartupProcesses | ForEach-Object Id) -join ', '
    throw "OpenMU Startup is running (PID $processIds) and locks build output files. Stop the server before building, then run this script again."
}

$env:DOTNET_ROOT = $dotnetRoot
$env:PATH = "$dotnetRoot;$env:PATH"
$env:NUGET_PACKAGES = 'D:\DevTools\MuMain\nuget-packages'
$env:npm_config_cache = 'D:\DevTools\MuMain\npm-cache'

function Invoke-BuildStep {
    param(
        [string] $Name,
        [string[]] $Arguments
    )

    Write-Host "`n=== $Name ===" -ForegroundColor Cyan
    & $dotnet @Arguments
    if ($LASTEXITCODE -ne 0) {
        throw "$Name failed with exit code $LASTEXITCODE."
    }
}

Push-Location $repoRoot
try {
    Write-Host "Building OpenMU ($Configuration) with tools and caches under D:\DevTools\MuMain."

    Invoke-BuildStep 'Restore solution packages' @(
        'restore',
        'src/MUnique.OpenMU.sln',
        '--force',
        '--packages', $env:NUGET_PACKAGES
    )

    Invoke-BuildStep 'Build persistence source generator' @(
        'build',
        'src/Persistence/SourceGenerator/MUnique.OpenMU.Persistence.SourceGenerator.csproj',
        '--no-restore',
        '--configuration', $Configuration
    )

    Invoke-BuildStep 'Build complete solution' @(
        'build',
        'src/MUnique.OpenMU.sln',
        '--no-restore',
        '--configuration', $Configuration,
        '-m:1'
    )

    Write-Host "`nOpenMU $Configuration build completed successfully." -ForegroundColor Green
}
finally {
    Pop-Location
}
