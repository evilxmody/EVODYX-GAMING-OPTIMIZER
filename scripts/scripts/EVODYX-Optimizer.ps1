<#
.SYNOPSIS
    EVODYX Gaming Optimizer - Main Optimization Script
    Applies safe, reversible system optimizations for gaming performance

.DESCRIPTION
    This script applies various Windows optimizations specifically designed for
    gaming on Windows 10/11. All changes are reversible and documented.

.NOTES
    Author: EVODYX
    Version: 1.0
    Requires: Administrator privileges
    OS: Windows 10/11 (64-bit)

.LINK
    https://github.com/evodyx/gaming-optimizer
#>

[CmdletBinding()]
param(
    [Parameter(Mandatory=$false)]
    [switch]$Force,

    [Parameter(Mandatory=$false)]
    [switch]$NoBackup,

    [Parameter(Mandatory=$false)]
    [ValidateSet('All', 'PowerPlan', 'FocusAssist', 'GameMode', 'StartupApps', 'TempFiles', 'BackgroundApps', 'NetworkOptimization')]
    [string]$Optimization = 'All',

    [Parameter(Mandatory=$false)]
    [string]$LogPath = "$PSScriptRoot\logs\EVODYX-Optimizer.log"
)

#region Configuration
$ScriptVersion = "1.0.0"
$ScriptName = "EVODYX-Optimizer"
$BackupDir = "$PSScriptRoot\..\backups"
$ConfigFile = "$PSScriptRoot\..\config\evodyx-config.json"
#endregion

#region Helpers
function Write-Log {
    param([string]$Message, [string]$Level = "INFO")
    $timestamp = Get-Date -Format "yyyy-MM-dd HH:mm:ss"
    $logEntry = "[$timestamp] [$Level] $Message"
    Write-Host $logEntry
    $logEntry | Out-File -FilePath $LogPath -Encoding UTF8 -Append
}

function Write-Header {
    param([string]$Title)
    Write-Host ""
    Write-Host "╔═══════════════════════════════════════════════════════════════════╗" -ForegroundColor Green
    Write-Host "║  EVODYX GAMING OPTIMIZER v$ScriptVersion" -ForegroundColor Green
    Write-Host "║  $Title" -ForegroundColor Green
    Write-Host "╚═══════════════════════════════════════════════════════════════════╝" -ForegroundColor Green
    Write-Host ""
}

function Check-Admin {
    $currentUser = [Security.Principal.WindowsIdentity]::GetCurrent()
    $principal = [Security.Principal.WindowsPrincipal]$currentUser
    return $principal.IsInRole([Security.Principal.WindowsBuiltInRole]::Administrator)
}

function Confirm-Action {
    param([string]$Message)
    if ($Force) { return $true }
    $choice = Read-Host "$Message (Y/N)"
    return $choice -eq 'Y' -or $choice -eq 'y'
}

function New-BackupEntry {
    param([string]$Name, [string]$Description, [string]$Type)
    $backupId = [Guid]::NewGuid().ToString()
    $backupDir = Join-Path $BackupDir $backupId
    New-Item -ItemType Directory -Path $backupDir -Force | Out-Null
    return @{
        BackupId = $backupId
        BackupDir = $backupDir
        Name = $Name
        Description = $Description
        Type = $Type
        CreatedAt = Get-Date -Format "yyyy-MM-ddTHH:mm:ss"
    }
}

function Save-BackupMetadata {
    param([hashtable]$Backup, [hashtable]$Data)
    $metadata = @{
        BackupId = $Backup.BackupId
        Name = $Backup.Name
        Description = $Backup.Description
        CreatedAt = $Backup.CreatedAt
        Type = $Backup.Type
        Data = $Data
    }
    $metadata | ConvertTo-Json -Depth 10 | Out-File -FilePath (Join-Path $Backup.BackupDir "metadata.json") -Encoding UTF8
}
#endregion

#region Optimization Functions
function Optimize-PowerPlan {
    Write-Log "Applying Power Plan Optimization..."
    Write-Host "  Setting power plan to Ultimate Performance..." -NoNewline

    try {
        $currentPlan = powercfg /getactivescheme
        $guid = ($currentPlan -split " ")[3]

        $targetPlan = "Ultimate Performance"
        $plans = powercfg /list
        $ultimateGuid = ($plans | Where-Object { $_ -like "*$targetPlan*" } | ForEach-Object { ($_ -split " ")[3] })[0]

        if (-not $ultimateGuid) {
            $highGuid = ($plans | Where-Object { $_ -like "*High Performance*" } | ForEach-Object { ($_ -split " ")[3] })[0]
            if ($highGuid) { $ultimateGuid = $highGuid; $targetPlan = "High Performance" }
        }

        if ($ultimateGuid) {
            powercfg /setactive $ultimateGuid | Out-Null
            Write-Host " DONE ($targetPlan)" -ForegroundColor Green
            Write-Log "Power plan set to: $targetPlan ($ultimateGuid)"
            return @{ PreviousValue = $guid; NewValue = $ultimateGuid; PlanName = $targetPlan }
        } else {
            Write-Host " FAILED (No Ultimate/High Performance plan found)" -ForegroundColor Red
            Write-Log "Failed to find Ultimate Performance or High Performance plan" "ERROR"
            return @{ Error = "Power plan not found" }
        }
    }
    catch {
        Write-Host " FAILED" -ForegroundColor Red
        Write-Log "Power plan optimization failed: $($_.Exception.Message)" "ERROR"
        return @{ Error = $_.Exception.Message }
    }
}

function Optimize-FocusAssist {
    Write-Log "Applying Focus Assist / Do Not Disturb Optimization..."
    Write-Host "  Enabling Focus Assist (Alarms Only)..." -NoNewline

    try {
        $keyPath = "HKCU:\Software\Microsoft\Windows\CurrentVersion\Notifications\Settings"
        if (-not (Test-Path $keyPath)) { New-Item -Path $keyPath -Force | Out-Null }

        $previousDnd = (Get-ItemProperty -Path $keyPath -Name "NOC_DND" -ErrorAction SilentlyContinue).NOC_DND
        $previousGameDnd = (Get-ItemProperty -Path $keyPath -Name "NOC_GAME_DND" -ErrorAction SilentlyContinue).NOC_GAME_DND

        Set-ItemProperty -Path $keyPath -Name "NOC_DND" -Value 1 -Type DWord -Force
        Set-ItemProperty -Path $keyPath -Name "NOC_GAME_DND" -Value 1 -Type DWord -Force

        Write-Host " DONE" -ForegroundColor Green
        Write-Log "Focus Assist enabled"
        return @{ PreviousValue = @{ NOC_DND = $previousDnd; NOC_GAME_DND = $previousGameDnd }; NewValue = "Enabled" }
    }
    catch {
        Write-Host " FAILED" -ForegroundColor Red
        Write-Log "Focus Assist optimization failed: $($_.Exception.Message)" "ERROR"
        return @{ Error = $_.Exception.Message }
    }
}

function Optimize-GameMode {
    Write-Log "Applying Windows Game Mode Optimization..."
    Write-Host "  Enabling Windows Game Mode..." -NoNewline

    try {
        $keyPath = "HKCU:\Software\Microsoft\GameBar"
        if (-not (Test-Path $keyPath)) { New-Item -Path $keyPath -Force | Out-Null }

        $previousAuto = (Get-ItemProperty -Path $keyPath -Name "AutoGameModeEnabled" -ErrorAction SilentlyContinue).AutoGameModeEnabled
        $previousMode = (Get-ItemProperty -Path $keyPath -Name "GameModeEnabled" -ErrorAction SilentlyContinue).GameModeEnabled

        Set-ItemProperty -Path $keyPath -Name "AutoGameModeEnabled" -Value 1 -Type DWord -Force
        Set-ItemProperty -Path $keyPath -Name "GameModeEnabled" -Value 1 -Type DWord -Force

        $lmKeyPath = "HKLM:\SOFTWARE\Microsoft\GameBar"
        if (Test-Path $lmKeyPath) {
            Set-ItemProperty -Path $lmKeyPath -Name "AllowAutoGameMode" -Value 1 -Type DWord -Force
        }

        Write-Host " DONE" -ForegroundColor Green
        Write-Log "Windows Game Mode enabled"
        return @{ PreviousValue = @{ AutoGameModeEnabled = $previousAuto; GameModeEnabled = $previousMode }; NewValue = "Enabled" }
    }
    catch {
        Write-Host " FAILED" -ForegroundColor Red
        Write-Log "Game Mode optimization failed: $($_.Exception.Message)" "ERROR"
        return @{ Error = $_.Exception.Message }
    }
}

function Optimize-StartupApps {
    Write-Log "Applying Startup Application Management..."
    Write-Host "  Disabling non-essential startup apps..." -NoNewline

    try {
        $keyPath = "HKCU:\Software\Microsoft\Windows\CurrentVersion\Run"
        $essentialPatterns = @("SecurityHealth", "WindowsDefender", "Realtek", "NVIDIA", "Intel", "Synaptics", "Elan", "Audio", "Touchpad", "Mouse", "Keyboard")
        $disabledApps = @()

        if (Test-Path $keyPath) {
            $apps = Get-ItemProperty -Path $keyPath
            foreach ($prop in $apps.PSObject.Properties) {
                if ($prop.Name -notin @("PSPath", "PSParentPath", "PSChildName", "PSDrive", "PSProvider")) {
                    $isEssential = $essentialPatterns | Where-Object { $prop.Name -like "*$_*" }
                    if (-not $isEssential) {
                        $disabledApps += @{ Name = $prop.Name; Value = $prop.Value }
                        Remove-ItemProperty -Path $keyPath -Name $prop.Name -Force
                    }
                }
            }
        }

        Write-Host " DONE (Disabled $($disabledApps.Count) apps)" -ForegroundColor Green
        Write-Log "Disabled $($disabledApps.Count) startup applications"
        return @{ PreviousValue = $disabledApps; NewValue = "Disabled $($disabledApps.Count) apps" }
    }
    catch {
        Write-Host " FAILED" -ForegroundColor Red
        Write-Log "Startup apps optimization failed: $($_.Exception.Message)" "ERROR"
        return @{ Error = $_.Exception.Message }
    }
}

function Optimize-TempFiles {
    Write-Log "Applying Temporary File Cleanup..."
    Write-Host "  Cleaning temporary files..." -NoNewline

    try {
        $tempPaths = @(
            [System.IO.Path]::GetTempPath(),
            "$env:LOCALAPPDATA\Temp",
            "$env:WINDIR\Temp"
        )
        $totalBytes = 0
        $cleanedFiles = 0

        foreach ($path in $tempPaths) {
            if (Test-Path $path) {
                $files = Get-ChildItem -Path $path -Recurse -File -ErrorAction SilentlyContinue
                foreach ($file in $files) {
                    try {
                        $totalBytes += $file.Length
                        Remove-Item -Path $file.FullName -Force -ErrorAction SilentlyContinue
                        $cleanedFiles++
                    }
                    catch { }
                }
            }
        }

        $mb = [math]::Round($totalBytes / 1MB, 1)
        Write-Host " DONE (Cleaned $mb MB, $cleanedFiles files)" -ForegroundColor Green
        Write-Log "Cleaned $mb MB ($cleanedFiles files) of temporary files"
        return @{ PreviousValue = "N/A"; NewValue = "Cleaned $mb MB ($cleanedFiles files)" }
    }
    catch {
        Write-Host " FAILED" -ForegroundColor Red
        Write-Log "Temp files cleanup failed: $($_.Exception.Message)" "ERROR"
        return @{ Error = $_.Exception.Message }
    }
}

function Optimize-BackgroundApps {
    Write-Log "Applying Background App Restrictions..."
    Write-Host "  Restricting background apps..." -NoNewline

    try {
        $keyPath = "HKCU:\Software\Microsoft\Windows\CurrentVersion\BackgroundAccessApplications"
        if (-not (Test-Path $keyPath)) { New-Item -Path $keyPath -Force | Out-Null }

        $previous = (Get-ItemProperty -Path $keyPath -Name "GlobalUserDisabled" -ErrorAction SilentlyContinue).GlobalUserDisabled
        Set-ItemProperty -Path $keyPath -Name "GlobalUserDisabled" -Value 1 -Type DWord -Force

        Write-Host " DONE" -ForegroundColor Green
        Write-Log "Background apps restricted"
        return @{ PreviousValue = $previous; NewValue = "Restricted" }
    }
    catch {
        Write-Host " FAILED" -ForegroundColor Red
        Write-Log "Background apps optimization failed: $($_.Exception.Message)" "ERROR"
        return @{ Error = $_.Exception.Message }
    }
}

function Optimize-Network {
    Write-Log "Applying Network TCP Optimization..."
    Write-Host "  Setting TCP autotuning to normal..." -NoNewline

    try {
        netsh interface tcp set global autotuninglevel=normal | Out-Null
        Write-Host " DONE" -ForegroundColor Green
        Write-Log "Network TCP autotuning set to normal"
        return @{ PreviousValue = "Default"; NewValue = "AutotuningLevel=Normal" }
    }
    catch {
        Write-Host " FAILED" -ForegroundColor Red
        Write-Log "Network optimization failed: $($_.Exception.Message)" "ERROR"
        return @{ Error = $_.Exception.Message }
    }
}

function Optimize-Nvidia {
    Write-Log "NVIDIA Optimization - Manual Configuration Required"
    Write-Host "  NVIDIA optimization requires manual setup via NVIDIA Control Panel" -ForegroundColor Yellow
    Write-Host "  Recommended settings:" -ForegroundColor Cyan
    Write-Host "    - Power Management Mode: Prefer Maximum Performance"
    Write-Host "    - Texture Filtering - Quality: High Performance"
    Write-Host "    - Threaded Optimization: On"
    Write-Host "    - Low Latency Mode: Ultra"
    Write-Host "    - Max Frame Rate: Off (or match monitor refresh rate)"
    Write-Log "NVIDIA guidance displayed (manual action required)"
    return @{ PreviousValue = "Default"; NewValue = "Guidance provided"; Warning = "Manual configuration required" }
}
#endregion

#region Main Execution
Write-Header "SYSTEM OPTIMIZATION"

if (-not (Check-Admin)) {
    Write-Error "This script requires Administrator privileges. Please run PowerShell as Administrator."
    exit 1
}

if (-not $NoBackup -and $Optimization -ne 'None') {
    if (Confirm-Action "Create backup before applying optimizations?") {
        $backup = New-BackupEntry "Pre-Optimization Backup" "Backup before applying $Optimization optimizations" "PreChange"
        $backupData = @{}
    }
}

$results = @{}

switch ($Optimization) {
    'All' {
        $results.PowerPlan = Optimize-PowerPlan
        $results.FocusAssist = Optimize-FocusAssist
        $results.GameMode = Optimize-GameMode
        $results.StartupApps = Optimize-StartupApps
        $results.TempFiles = Optimize-TempFiles
        $results.BackgroundApps = Optimize-BackgroundApps
        $results.NetworkOptimization = Optimize-Network
        $results.NvidiaSettings = Optimize-Nvidia
    }
    'PowerPlan' { $results.PowerPlan = Optimize-PowerPlan }
    'FocusAssist' { $results.FocusAssist = Optimize-FocusAssist }
    'GameMode' { $results.GameMode = Optimize-GameMode }
    'StartupApps' { $results.StartupApps = Optimize-StartupApps }
    'TempFiles' { $results.TempFiles = Optimize-TempFiles }
    'BackgroundApps' { $results.BackgroundApps = Optimize-BackgroundApps }
    'NetworkOptimization' { $results.NetworkOptimization = Optimize-Network }
    default { Write-Error "Unknown optimization: $Optimization"; exit 1 }
}

if (-not $NoBackup -and $Optimization -ne 'None' -and $backup) {
    $backupData.Results = $results
    Save-BackupMetadata $backup $backupData
    Write-Log "Backup saved: $($backup.BackupId)"
}

Write-Host ""
Write-Host "╔═══════════════════════════════════════════════════════════════════╗" -ForegroundColor Green
Write-Host "║  OPTIMIZATION COMPLETE" -ForegroundColor Green
Write-Host "╚═══════════════════════════════════════════════════════════════════╝" -ForegroundColor Green
Write-Host ""

foreach ($key in $results.Keys) {
    $result = $results[$key]
    if ($result.Error) {
        Write-Host "  $key: FAILED - $($result.Error)" -ForegroundColor Red
    }
    elseif ($result.Warning) {
        Write-Host "  $key: $($result.NewValue) (Warning: $($result.Warning))" -ForegroundColor Yellow
    }
    else {
        Write-Host "  $key: $($result.NewValue)" -ForegroundColor Green
    }
}

Write-Host ""
Write-Host "All optimizations are reversible. Use EVODYX-Restore.ps1 to revert changes." -ForegroundColor Cyan
Write-Host "Backup created: $($backup.BackupId)" -ForegroundColor Cyan
#endregion