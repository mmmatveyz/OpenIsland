param(
    [switch]$Run,
    [switch]$SelfTest,
    [switch]$Test,
    [switch]$Installer,
    [switch]$NoStop,
    [switch]$Clean
)

$ErrorActionPreference = 'Stop'

$root = Split-Path -Parent $PSScriptRoot
$project = Join-Path $root 'desktop\OpenIsland\OpenIsland.csproj'
$output = Join-Path $root 'bin\OpenIsland'
$exe = Join-Path $output 'OpenIsland.exe'
$log = Join-Path $env:LOCALAPPDATA 'OpenIsland\logs\app.log'

function Resolve-Dotnet {
    $local = Join-Path $root '.dotnet\dotnet.exe'
    if (Test-Path $local) {
        $sdks = & $local --list-sdks 2>$null
        if ($LASTEXITCODE -eq 0 -and ($sdks | Select-String '^10\.')) { return $local }
        Write-Host 'Local .NET 10 SDK not found; installing into .dotnet ...' -ForegroundColor Yellow
    } else {
        $command = Get-Command dotnet -ErrorAction SilentlyContinue
        if ($command) {
            $sdks = & $command.Source --list-sdks 2>$null
            if ($LASTEXITCODE -eq 0 -and ($sdks | Select-String '^10\.')) { return $command.Source }
        }
        Write-Host 'Local .NET 10 SDK not found. Installing into .dotnet ...' -ForegroundColor Yellow
    }

    $installer = Join-Path $root 'dotnet-install.ps1'
    if (-not (Test-Path $installer)) {
        throw "Missing $installer. Install .NET 10 SDK manually: https://dot.net/download"
    }

    # Out-Host keeps the installer log on screen instead of returning it from this function:
    # otherwise $dotnet becomes a multi-line string and the build fails after a fresh install.
    & powershell -NoProfile -ExecutionPolicy Bypass -File $installer -Channel 10.0 -InstallDir (Join-Path $root '.dotnet') | Out-Host
    if (-not (Test-Path $local)) { throw 'Failed to install .NET 10 SDK.' }
    return $local
}

function Find-Iscc {
    $command = Get-Command ISCC.exe -ErrorAction SilentlyContinue
    if ($command) { return $command.Source }

    foreach ($candidate in @(
        "${env:ProgramFiles(x86)}\Inno Setup 6\ISCC.exe",
        "$env:ProgramFiles\Inno Setup 6\ISCC.exe")) {
        if (Test-Path $candidate) { return $candidate }
    }
    return $null
}

function Stop-RunningApp {
    $running = @(Get-Process OpenIsland -ErrorAction SilentlyContinue)
    foreach ($process in $running) {
        try { Stop-Process -Id $process.Id -Force -ErrorAction SilentlyContinue } catch { }
        try { Wait-Process -Id $process.Id -Timeout 10 -ErrorAction SilentlyContinue } catch { }
    }
    if ($running.Count -gt 0) { Start-Sleep -Milliseconds 300 }
}

$dotnet = Resolve-Dotnet
Write-Host "SDK: $dotnet"

if ($NoStop -and (Get-Process OpenIsland -ErrorAction SilentlyContinue)) {
    Write-Host 'Warning: OpenIsland is running and -NoStop was passed; the build may fail on a locked output file.' -ForegroundColor Yellow
}
if (-not $NoStop) { Stop-RunningApp }

if ($Clean) {
    Remove-Item (Join-Path $root 'desktop\OpenIsland\obj') -Recurse -Force -ErrorAction SilentlyContinue
    Remove-Item (Join-Path $root 'desktop\OpenIsland\bin') -Recurse -Force -ErrorAction SilentlyContinue
    Remove-Item $output -Recurse -Force -ErrorAction SilentlyContinue
}

Write-Host 'Building OpenIsland (Release) ...' -ForegroundColor Cyan
& $dotnet build $project -c Release -o $output -warnaserror --nologo
if ($LASTEXITCODE -ne 0) { throw "Build failed with exit code $LASTEXITCODE" }

Write-Host "Ready: $exe" -ForegroundColor Green

if ($Test) {
    Write-Host 'Running unit tests ...' -ForegroundColor Cyan
    & $dotnet test (Join-Path $root 'tests\OpenIsland.Tests\OpenIsland.Tests.csproj') -c Release -warnaserror --nologo
    if ($LASTEXITCODE -ne 0) { throw "Tests failed with exit code $LASTEXITCODE" }
}

if ($Installer) {
    $version = (Select-String -Path $project -Pattern '<Version>([^<]+)</Version>').Matches[0].Groups[1].Value
    $portable = Join-Path $root 'bin\installer-input'

    Write-Host 'Publishing portable single-file exe ...' -ForegroundColor Cyan
    & $dotnet publish $project -c Release -r win-x64 --self-contained true `
        -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true `
        -p:EnableCompressionInSingleFile=true -p:DebugType=none -o $portable --nologo
    if ($LASTEXITCODE -ne 0) { throw "Publish failed with exit code $LASTEXITCODE" }

    $iscc = Find-Iscc
    if (-not $iscc) {
        throw 'Inno Setup (ISCC.exe) not found. Install it: winget install JRSoftware.InnoSetup'
    }

    Write-Host "Building installer v$version ..." -ForegroundColor Cyan
    & $iscc (Join-Path $root 'installer\OpenIsland.iss') "/DMyAppVersion=$version" "/DSourceDir=$portable"
    if ($LASTEXITCODE -ne 0) { throw "ISCC failed with exit code $LASTEXITCODE" }

    $setup = Join-Path $root "bin\installer-out\OpenIslandSetup-$version.exe"
    Write-Host "Installer ready: $setup" -ForegroundColor Green
}

if ($SelfTest) {
    Write-Host 'Running OpenCode self-test ...' -ForegroundColor Cyan
    $process = Start-Process -FilePath $exe -ArgumentList '--selftest' -WorkingDirectory $output -PassThru
    if (-not $process.WaitForExit(300000)) {
        try { $process.Kill() } catch { }
        try { $process.WaitForExit(5000) } catch { }
        Write-Host 'Self-test timed out.' -ForegroundColor Red
        if (Test-Path $log) { Get-Content $log -Tail 20 }
        exit 124
    }
    if (Test-Path $log) { Get-Content $log -Tail 20 }
    exit $process.ExitCode
}

if ($Run) {
    Start-Process -FilePath $exe -WorkingDirectory $output
    Write-Host 'OpenIsland started.' -ForegroundColor Green
}
