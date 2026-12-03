<#
.SYNOPSIS
    EVODYX Gaming Optimizer - Build Script
    Builds and publishes the complete solution

.DESCRIPTION
    This script builds the EVODYX Gaming Optimizer solution, runs tests,
    and creates a publish-ready self-contained executable.

.NOTES
    Author: EVODYX
    Version: 1.0
    Requires: .NET 8 SDK
#>

[CmdletBinding()]
param(
    [Parameter(Mandatory=$false)]
    [ValidateSet('Debug', 'Release')]
    [string]$Configuration = 'Release',

    [Parameter(Mandatory=$false)]
    [switch]$Publish,

    [Parameter(Mandatory=$false)]
    [switch]$RunTests,

    [Parameter(Mandatory=$false)]
    [switch]$Clean,

    [Parameter(Mandatory=$false)]
    [string]$OutputDir = "publish",

    [Parameter(Mandatory=$false)]
    [string]$Runtime = "win-x64"
)

#region Helpers
function Write-Header {
    param([string]$Title)
    Write-Host ""
    Write-Host "╔═══════════════════════════════════════════════════════════════════╗" -ForegroundColor Green
    Write-Host "║  EVODYX GAMING OPTIMIZER - BUILD" -ForegroundColor Green
    Write-Host "║  $Title" -ForegroundColor Green
    Write-Host "╚═══════════════════════════════════════════════════════════════════╝" -ForegroundColor Green
    Write-Host ""
}

function Write-Step {
    param([string]$Message)
    Write-Host "▶ $Message" -ForegroundColor Cyan
}

function Write-Success {
    param([string]$Message)
    Write-Host "✓ $Message" -ForegroundColor Green
}

function Write-Error {
    param([string]$Message)
    Write-Host "✗ $Message" -ForegroundColor Red
}

function Write-Warning {
    param([string]$Message)
    Write-Host "⚠ $Message" -ForegroundColor Yellow
}
#endregion

#region Main
Write-Header "Configuration: $Configuration"

$SolutionPath = "EVODYX-Gaming-Optimizer.sln"
$AppProject = "src/EVODYX.App/EVODYX.App.csproj"
$TestProject = "tests/EVODYX.Tests/EVODYX.Tests.csproj"
$PublishDir = Join-Path $PSScriptRoot $OutputDir

if ($Clean) {
    Write-Step "Cleaning previous builds..."
    dotnet clean $SolutionPath --configuration $Configuration
    if (Test-Path $PublishDir) { Remove-Item -Path $PublishDir -Recurse -Force }
    Write-Success "Clean complete"
}

# Restore
Write-Step "Restoring NuGet packages..."
$restoreResult = dotnet restore $SolutionPath --runtime $Runtime
if ($LASTEXITCODE -ne 0) {
    Write-Error "Restore failed"
    exit $LASTEXITCODE
}
Write-Success "Packages restored"

# Build
Write-Step "Building solution ($Configuration)..."
$buildResult = dotnet build $SolutionPath --configuration $Configuration --runtime $Runtime --no-restore
if ($LASTEXITCODE -ne 0) {
    Write-Error "Build failed"
    exit $LASTEXITCODE
}
Write-Success "Build complete"

# Run Tests
if ($RunTests) {
    Write-Step "Running tests..."
    $testResult = dotnet test $TestProject --configuration $Configuration --runtime $Runtime --no-build --no-restore --verbosity normal
    if ($LASTEXITCODE -ne 0) {
        Write-Error "Some tests failed (check output above)"
        exit $LASTEXITCODE
    }
    else {
        Write-Success "All tests passed"
    }
}

# Publish
if ($Publish) {
    Write-Step "Publishing self-contained executable ($Runtime)..."

    $publishArgs = @(
        "publish", $AppProject,
        "--configuration", $Configuration,
        "--runtime", $Runtime,
        "--self-contained", "true",
        "-p:PublishSingleFile=true",
        "-p:EnableCompressionInSingleFile=true",
        "-p:PublishReadyToRun=true",
        "-p:PublishTrimmed=false",
        "-o", $PublishDir,
        "--no-build"
    )

    $publishResult = dotnet @publishArgs
    if ($LASTEXITCODE -ne 0) {
        Write-Error "Publish failed"
        exit $LASTEXITCODE
    }

    Write-Success "Publish complete: $PublishDir"

    # Verify output - the EXE is now named EVODYX-GAMING-OPTIMIZER.exe due to AssemblyName in csproj
    $exePath = Join-Path $PublishDir "EVODYX-GAMING-OPTIMIZER.exe"
    if (Test-Path $exePath) {
        $size = [math]::Round((Get-Item $exePath).Length / 1MB, 1)
        Write-Host "  Executable: EVODYX-GAMING-OPTIMIZER.exe ($size MB)" -ForegroundColor Gray
    } else {
        Write-Error "EXE not found at $exePath"
        exit 1
    }

    # Copy scripts and configs
    Write-Step "Copying scripts and configuration..."
    $scriptsDest = Join-Path $PublishDir "scripts"
    $profilesDest = Join-Path $PublishDir "profiles"
    $configDest = Join-Path $PublishDir "config"

    Copy-Item -Path (Join-Path $PSScriptRoot "scripts") -Destination $scriptsDest -Recurse -Force -ErrorAction SilentlyContinue
    Copy-Item -Path (Join-Path $PSScriptRoot "profiles") -Destination $profilesDest -Recurse -Force -ErrorAction SilentlyContinue
    Copy-Item -Path (Join-Path $PSScriptRoot "config") -Destination $configDest -Recurse -Force -ErrorAction SilentlyContinue

    New-Item -ItemType Directory -Path (Join-Path $PublishDir "logs") -Force | Out-Null
    New-Item -ItemType Directory -Path (Join-Path $PublishDir "backups") -Force | Out-Null
    New-Item -ItemType Directory -Path (Join-Path $PublishDir "recovery") -Force | Out-Null

    Write-Success "Assets copied"

    # Create full ZIP
    Write-Step "Creating full distribution ZIP..."
    Compress-Archive -Path (Join-Path $PublishDir "*") -DestinationPath (Join-Path $PSScriptRoot "EVODYX-GAMING-OPTIMIZER-FULL.zip") -Force
    Write-Success "ZIP created: EVODYX-GAMING-OPTIMIZER-FULL.zip"
}

Write-Host ""
Write-Host "╔═══════════════════════════════════════════════════════════════════╗" -ForegroundColor Green
Write-Host "║  BUILD COMPLETE" -ForegroundColor Green
Write-Host "╚═══════════════════════════════════════════════════════════════════╝" -ForegroundColor Green
Write-Host ""

if ($Publish) {
    Write-Host "Output: $PublishDir" -ForegroundColor Cyan
    Write-Host "Run: $PublishDir\EVODYX-GAMING-OPTIMIZER.exe (as Administrator)" -ForegroundColor Cyan
}
#endregion
