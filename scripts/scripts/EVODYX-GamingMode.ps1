<#
.SYNOPSIS
    EVODYX Gaming Optimizer - Gaming Mode Manager
    Activates/deactivates Gaming Mode for emulators (BlueStacks, MSI App Player, GameLoop)

.DESCRIPTION
    This script manages the Gaming Mode feature, automatically detecting running emulators
    and applying optimizations. It can be used standalone or integrated with the GUI.

.NOTES
    Author: EVODYX
    Version: 1.0
    Requires: Administrator privileges
    OS: Windows 10/11 (64-bit)
#>

[CmdletBinding()]
param(
    [Parameter(Mandatory=$false)]
    [switch]$Force,

    [Parameter(Mandatory=$false)]
    [ValidateSet('Activate', 'Deactivate', 'Status', 'Detect', 'Monitor')]
    [string]$Action = 'Status',

    [Parameter(Mandatory=$false)]
    [ValidateSet('BlueStacks', 'MSIAppPlayer', 'GameLoop', 'Auto')]
    [string]$Emulator = 'Auto',

    [Parameter(Mandatory=$false)]
    [string]$LogPath = "$PSScriptRoot\logs\EVODYX-GamingMode.log",

    [Parameter(Mandatory=$false)]
    [int]$MonitorInterval = 5000,

    [Parameter(Mandatory=$false)]
    [switch]$NoOptimizations,

    [Parameter(Mandatory=$false)]
    [switch]$NoProcessSuspend
)

#region Configuration
$ScriptVersion = "1.0.0"
$ScriptName = "EVODYX-GamingMode"
$BackupRoot = "$PSScriptRoot\..\backups"
$RecoveryDir = "$PSScriptRoot\..\recovery"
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
    Write-Host "║  EVODYX GAMING MODE v$ScriptVersion" -ForegroundColor Green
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

function New-RecoveryEntry {
    param([string]$SessionId, [string]$BackupId, [string]$State)
    $entry = @{
        SessionId = $SessionId
        BackupId = $BackupId
        CreatedAt = Get-Date -Format "yyyy-MM-ddTHH:mm:ss"
        State = $State
        IsComplete = $false
    }
    $entry | ConvertTo-Json -Depth 5 | Out-File -FilePath (Join-Path $RecoveryDir "recovery_$SessionId.json") -Encoding UTF8
}

function Update-RecoveryEntry {
    param([string]$SessionId, [hashtable]$Updates)
    $path = Join-Path $RecoveryDir "recovery_$SessionId.json"
    if (Test-Path $path) {
        $entry = Get-Content $path -Raw | ConvertFrom-Json
        foreach ($key in $Updates.Keys) {
            $entry.$key = $Updates[$key]
        }
        $entry | ConvertTo-Json -Depth 5 | Out-File -FilePath $path -Encoding UTF8
    }
}

function Complete-RecoveryEntry {
    param([string]$SessionId)
    $path = Join-Path $RecoveryDir "recovery_$SessionId.json"
    if (Test-Path $path) {
        $entry = Get-Content $path -Raw | ConvertFrom-Json
        $entry.IsComplete = $true
        $entry.CompletedAt = Get-Date -Format "yyyy-MM-ddTHH:mm:ss"
        $entry | ConvertTo-Json -Depth 5 | Out-File -FilePath $path -Encoding UTF8
    }
}
#endregion

#region Emulator Detection
function Detect-Emulators {
    Write-Log "Detecting running emulators..."

    $emulators = @()

    # BlueStacks detection
    $bsProcesses = @("HD-Player", "BlueStacks", "BlueStacks X", "BstkSvc", "HD-Agent", "HD-LogRotator", "HD-Updater")
    foreach ($name in $bsProcesses) {
        $procs = Get-Process -Name $name -ErrorAction SilentlyContinue
        if ($procs) {
            $mainProc = $procs | Where-Object { $_.MainWindowHandle -ne [IntPtr]::Zero } | Select-Object -First 1
            if (-not $mainProc) { $mainProc = $procs[0] }
            $emulators += [pscustomobject]@{
                Type = "BlueStacks"
                DisplayName = "BlueStacks 5"
                ProcessId = $mainProc.Id
                ProcessName = $mainProc.ProcessName
                MainWindowTitle = $mainProc.MainWindowTitle
                MemoryMB = [math]::Round($mainProc.WorkingSet64 / 1MB, 1)
                AllProcesses = $procs.Count
            }
            break
        }
    }

    # MSI App Player detection
    $msiProcesses = @("MSIAppPlayer", "AppPlayer", "Nox", "NoxVMHandle", "NoxAdb", "NoxKeyboard")
    foreach ($name in $msiProcesses) {
        $procs = Get-Process -Name $name -ErrorAction SilentlyContinue
        if ($procs) {
            $mainProc = $procs | Where-Object { $_.MainWindowHandle -ne [IntPtr]::Zero } | Select-Object -First 1
            if (-not $mainProc) { $mainProc = $procs[0] }
            $emulators += [pscustomobject]@{
                Type = "MSIAppPlayer"
                DisplayName = "MSI App Player"
                ProcessId = $mainProc.Id
                ProcessName = $mainProc.ProcessName
                MainWindowTitle = $mainProc.MainWindowTitle
                MemoryMB = [math]::Round($mainProc.WorkingSet64 / 1MB, 1)
                AllProcesses = $procs.Count
            }
            break
        }
    }

    # GameLoop detection
    $glProcesses = @("GameLoop", "TxGameAssistant", "AndroidEmulator", "aow_exe", "GameLoopVM", "GameLoopService")
    foreach ($name in $glProcesses) {
        $procs = Get-Process -Name $name -ErrorAction SilentlyContinue
        if ($procs) {
            $mainProc = $procs | Where-Object { $_.MainWindowHandle -ne [IntPtr]::Zero } | Select-Object -First 1
            if (-not $mainProc) { $mainProc = $procs[0] }
            $emulators += [pscustomobject]@{
                Type = "GameLoop"
                DisplayName = "GameLoop"
                ProcessId = $mainProc.Id
                ProcessName = $mainProc.ProcessName
                MainWindowTitle = $mainProc.MainWindowTitle
                MemoryMB = [math]::Round($mainProc.WorkingSet64 / 1MB, 1)
                AllProcesses = $procs.Count
            }
            break
        }
    }

    return $emulators
}

function Get-EmulatorProcessTree {
    param([int]$RootPid)
    $tree = @($RootPid)
    $children = Get-CimInstance -ClassName Win32_Process -Filter "ParentProcessId = $RootPid" | Select-Object -ExpandProperty ProcessId
    foreach ($child in $children) {
        $tree += Get-EmulatorProcessTree $child
    }
    return $tree
}
#endregion

#region Optimization Functions (inline from EVODYX-Optimizer)
function Apply-GamingOptimizations {
    param([switch]$SkipProcessSuspend)
    $results = @{}

    # Power Plan
    Write-Host "  Applying power plan optimization..." -NoNewline
    try {
        $plans = powercfg /list
        $ultimateGuid = ($plans | Where-Object { $_ -like "*Ultimate Performance*" } | ForEach-Object { ($_ -split " ")[3] })[0]
        $highGuid = ($plans | Where-Object { $_ -like "*High Performance*" } | ForEach-Object { ($_ -split " ")[3] })[0]
        $target = $ultimateGuid ?? $highGuid
        if ($target) {
            powercfg /setactive $target | Out-Null
            $results.PowerPlan = @{ Success = $true; Plan = if ($ultimateGuid) { "Ultimate Performance" } else { "High Performance" } }
            Write-Host " DONE" -ForegroundColor Green
        } else {
            $results.PowerPlan = @{ Success = $false; Error = "No high performance plan found" }
            Write-Host " SKIPPED" -ForegroundColor Yellow
        }
    } catch { $results.PowerPlan = @{ Success = $false; Error = $_.Exception.Message }; Write-Host " FAILED" -ForegroundColor Red }

    # Focus Assist
    Write-Host "  Enabling Focus Assist..." -NoNewline
    try {
        $key = "HKCU:\Software\Microsoft\Windows\CurrentVersion\Notifications\Settings"
        if (-not (Test-Path $key)) { New-Item -Path $key -Force | Out-Null }
        Set-ItemProperty -Path $key -Name "NOC_DND" -Value 1 -Type DWord -Force
        Set-ItemProperty -Path $key -Name "NOC_GAME_DND" -Value 1 -Type DWord -Force
        $results.FocusAssist = @{ Success = $true }
        Write-Host " DONE" -ForegroundColor Green
    } catch { $results.FocusAssist = @{ Success = $false; Error = $_.Exception.Message }; Write-Host " FAILED" -ForegroundColor Red }

    # Game Mode
    Write-Host "  Enabling Game Mode..." -NoNewline
    try {
        $key = "HKCU:\Software\Microsoft\GameBar"
        if (-not (Test-Path $key)) { New-Item -Path $key -Force | Out-Null }
        Set-ItemProperty -Path $key -Name "AutoGameModeEnabled" -Value 1 -Type DWord -Force
        Set-ItemProperty -Path $key -Name "GameModeEnabled" -Value 1 -Type DWord -Force
        $results.GameMode = @{ Success = $true }
        Write-Host " DONE" -ForegroundColor Green
    } catch { $results.GameMode = @{ Success = $false; Error = $_.Exception.Message }; Write-Host " FAILED" -ForegroundColor Red }

    # Background Apps
    Write-Host "  Restricting background apps..." -NoNewline
    try {
        $key = "HKCU:\Software\Microsoft\Windows\CurrentVersion\BackgroundAccessApplications"
        if (-not (Test-Path $key)) { New-Item -Path $key -Force | Out-Null }
        Set-ItemProperty -Path $key -Name "GlobalUserDisabled" -Value 1 -Type DWord -Force
        $results.BackgroundApps = @{ Success = $true }
        Write-Host " DONE" -ForegroundColor Green
    } catch { $results.BackgroundApps = @{ Success = $false; Error = $_.Exception.Message }; Write-Host " FAILED" -ForegroundColor Red }

    return $results
}

function Revert-GamingOptimizations {
    param($PreviousValues)
    # Revert Power Plan
    if ($PreviousValues.PowerPlanGuid) {
        powercfg /setactive $PreviousValues.PowerPlanGuid | Out-Null
    }

    # Revert Focus Assist
    $key = "HKCU:\Software\Microsoft\Windows\CurrentVersion\Notifications\Settings"
    if (Test-Path $key) {
        Set-ItemProperty -Path $key -Name "NOC_DND" -Value 0 -Type DWord -Force
        Set-ItemProperty -Path $key -Name "NOC_GAME_DND" -Value 0 -Type DWord -Force
    }

    # Revert Game Mode
    $key = "HKCU:\Software\Microsoft\GameBar"
    if (Test-Path $key) {
        Set-ItemProperty -Path $key -Name "AutoGameModeEnabled" -Value 0 -Type DWord -Force
        Set-ItemProperty -Path $key -Name "GameModeEnabled" -Value 0 -Type DWord -Force
    }

    # Revert Background Apps
    $key = "HKCU:\Software\Microsoft\Windows\CurrentVersion\BackgroundAccessApplications"
    if (Test-Path $key) {
        Set-ItemProperty -Path $key -Name "GlobalUserDisabled" -Value 0 -Type DWord -Force
    }
}

function Suspend-BackgroundProcesses {
    Write-Host "  Suspending background processes..." -NoNewline
    # This requires the C# process manager for safe suspension
    # For PowerShell, we'll just list candidates
    $protected = @("explorer", "dwm", "csrss", "winlogon", "services", "lsass", "svchost", "wininit", "fontdrvhost", "audiodg", "conhost", "taskhostw", "startmenuexperiencehost", "textinputhost", "searchindexer", "spoolsv")
    $avProcs = @("msmpeng", "mrt", "msascui", "windowsdefender", "avp", "avguix", "avgui", "avgtray", "avastui", "avastsvc", "mbamtray", "mbamservice")

    $candidates = Get-Process | Where-Object {
        $_.Id -ne $PID -and
        $_.SessionId -ne 0 -and
        $_.MainWindowHandle -eq [IntPtr]::Zero -and
        $protected -notcontains $_.ProcessName.ToLower() -and
        $avProcs -notcontains $_.ProcessName.ToLower()
    } | Sort-Object WorkingSet64 -Descending | Select-Object -First 20

    Write-Host " FOUND $($candidates.Count) candidates (use C# app for actual suspension)" -ForegroundColor Yellow
    return $candidates | Select-Object Id, ProcessName, @{Name="MemoryMB";Expression={[math]::Round($_.WorkingSet64/1MB,1)}}
}
#endregion

#region Main Actions
function Action-Status {
    Write-Header "GAMING MODE STATUS"

    $emulators = Detect-Emulators
    if ($emulators.Count -gt 0) {
        Write-Host "Running Emulators:" -ForegroundColor Cyan
        foreach ($emu in $emulators) {
            Write-Host "  [$($emu.Type)] $($emu.DisplayName) - PID: $($emu.ProcessId) - Mem: $($emu.MemoryMB) MB - Processes: $($emu.AllProcesses)"
        }
    } else {
        Write-Host "No emulators detected" -ForegroundColor Gray
    }

    # Check recovery journal
    if (Test-Path $RecoveryDir) {
        $recoveries = Get-ChildItem -Path $RecoveryDir -Filter "recovery_*.json" | Sort-Object LastWriteTime -Descending
        if ($recoveries.Count -gt 0) {
            $latest = $recoveries[0]
            $entry = Get-Content $latest.FullName -Raw | ConvertFrom-Json
            Write-Host ""
            Write-Host "Active Recovery Session:" -ForegroundColor Cyan
            Write-Host "  Session ID: $($entry.SessionId)"
            Write-Host "  State: $($entry.State)"
            Write-Host "  Created: $($entry.CreatedAt)"
            Write-Host "  Complete: $($entry.IsComplete)"
        }
    }

    # Check optimizations
    Write-Host ""
    Write-Host "Optimization Status:" -ForegroundColor Cyan
    $faKey = "HKCU:\Software\Microsoft\Windows\CurrentVersion\Notifications\Settings"
    $faEnabled = (Get-ItemProperty -Path $faKey -Name "NOC_DND" -ErrorAction SilentlyContinue).NOC_DND -eq 1
    Write-Host "  Focus Assist: $(if ($faEnabled) { "ENABLED" -ForegroundColor Green } else { "DISABLED" -ForegroundColor Gray })"

    $gmKey = "HKCU:\Software\Microsoft\GameBar"
    $gmEnabled = (Get-ItemProperty -Path $gmKey -Name "GameModeEnabled" -ErrorAction SilentlyContinue).GameModeEnabled -eq 1
    Write-Host "  Game Mode: $(if ($gmEnabled) { "ENABLED" -ForegroundColor Green } else { "DISABLED" -ForegroundColor Gray })"

    $baKey = "HKCU:\Software\Microsoft\Windows\CurrentVersion\BackgroundAccessApplications"
    $baEnabled = (Get-ItemProperty -Path $baKey -Name "GlobalUserDisabled" -ErrorAction SilentlyContinue).GlobalUserDisabled -eq 1
    Write-Host "  Background Apps Restricted: $(if ($baEnabled) { "YES" -ForegroundColor Green } else { "NO" -ForegroundColor Gray })"

    $activePlan = powercfg /getactivescheme
    $isHighPerf = $activePlan -like "*Ultimate Performance*" -or $activePlan -like "*High Performance*"
    Write-Host "  Power Plan: $(if ($isHighPerf) { "HIGH PERFORMANCE" -ForegroundColor Green } else { "BALANCED/OTHER" -ForegroundColor Gray })"
}

function Action-Detect {
    Write-Header "EMULATOR DETECTION"
    $emulators = Detect-Emulators
    if ($emulators.Count -gt 0) {
        foreach ($emu in $emulators) {
            Write-Host "Detected: $($emu.DisplayName) ($($emu.Type))" -ForegroundColor Green
            Write-Host "  PID: $($emu.ProcessId)"
            Write-Host "  Memory: $($emu.MemoryMB) MB"
            Write-Host "  Window: $($emu.MainWindowTitle)"
            Write-Host "  Total Processes: $($emu.AllProcesses)"
        }
    } else {
        Write-Host "No emulators currently running" -ForegroundColor Yellow
    }
}

function Action-Activate {
    Write-Header "ACTIVATE GAMING MODE"

    if (-not (Check-Admin)) {
        Write-Error "Administrator privileges required for Gaming Mode activation"
        exit 1
    }

    $emulators = Detect-Emulators
    if ($emulators.Count -eq 0) {
        Write-Error "No emulator detected. Start BlueStacks, MSI App Player, or GameLoop first."
        exit 1
    }

    $targetEmulator = $null
    if ($Emulator -eq 'Auto') {
        $targetEmulator = $emulators[0]
    } else {
        $targetEmulator = $emulators | Where-Object { $_.Type -eq $Emulator } | Select-Object -First 1
        if (-not $targetEmulator) {
            Write-Error "Specified emulator '$Emulator' not running"
            exit 1
        }
    }

    Write-Host "Target: $($targetEmulator.DisplayName) (PID: $($targetEmulator.ProcessId))" -ForegroundColor Cyan
    Write-Host ""

    if (-not (Confirm-Action "Activate Gaming Mode for $($targetEmulator.DisplayName)?")) {
        Write-Host "Cancelled." -ForegroundColor Yellow
        exit 0
    }

    $sessionId = [Guid]::NewGuid().ToString()
    Write-Log "Starting Gaming Mode session: $sessionId"

    # Create backup
    Write-Host "Creating pre-change backup..." -NoNewline
    $backupId = [Guid]::NewGuid().ToString()
    $backupDir = Join-Path $BackupRoot $backupId
    New-Item -ItemType Directory -Path $backupDir -Force | Out-Null

    # Backup current state
    $currentPlan = powercfg /getactivescheme
    $currentGuid = ($currentPlan -split " ")[3]

    $faKey = "HKCU:\Software\Microsoft\Windows\CurrentVersion\Notifications\Settings"
    $faDnd = (Get-ItemProperty -Path $faKey -Name "NOC_DND" -ErrorAction SilentlyContinue).NOC_DND
    $faGameDnd = (Get-ItemProperty -Path $faKey -Name "NOC_GAME_DND" -ErrorAction SilentlyContinue).NOC_GAME_DND

    $gmKey = "HKCU:\Software\Microsoft\GameBar"
    $gmAuto = (Get-ItemProperty -Path $gmKey -Name "AutoGameModeEnabled" -ErrorAction SilentlyContinue).AutoGameModeEnabled
    $gmMode = (Get-ItemProperty -Path $gmKey -Name "GameModeEnabled" -ErrorAction SilentlyContinue).GameModeEnabled

    $baKey = "HKCU:\Software\Microsoft\Windows\CurrentVersion\BackgroundAccessApplications"
    $baDisabled = (Get-ItemProperty -Path $baKey -Name "GlobalUserDisabled" -ErrorAction SilentlyContinue).GlobalUserDisabled

    $backupData = @{
        PowerPlanGuid = $currentGuid
        FocusAssist = @{ NOC_DND = $faDnd; NOC_GAME_DND = $faGameDnd }
        GameMode = @{ AutoGameModeEnabled = $gmAuto; GameModeEnabled = $gmMode }
        BackgroundApps = $baDisabled
    }
    $backupData | ConvertTo-Json -Depth 5 | Out-File -FilePath (Join-Path $backupDir "metadata.json") -Encoding UTF8
    Write-Host " DONE ($backupId)" -ForegroundColor Green

    # Create recovery entry
    New-RecoveryEntry $sessionId $backupId "Activating"

    # Apply optimizations
    Write-Host ""
    Write-Host "Applying gaming optimizations..." -ForegroundColor Cyan
    $optResults = Apply-GamingOptimizations -SkipProcessSuspend:$NoProcessSuspend

    # Suspend processes if not skipped
    $suspendedProcs = @()
    if (-not $NoProcessSuspend) {
        Write-Host ""
        $candidates = Suspend-BackgroundProcesses
        $suspendedProcs = $candidates | Select-Object Id, ProcessName
    }

    # Update recovery
    Update-RecoveryEntry $sessionId @{
        State = "Active"
        Emulator = $targetEmulator.Type
        EmulatorPid = $targetEmulator.ProcessId
        Optimizations = $optResults
        SuspendedProcesses = $suspendedProcs
    }

    Write-Host ""
    Write-Host "╔═══════════════════════════════════════════════════════════════════╗" -ForegroundColor Green
    Write-Host "║  GAMING MODE ACTIVATED" -ForegroundColor Green
    Write-Host "╚═══════════════════════════════════════════════════════════════════╝" -ForegroundColor Green
    Write-Host ""
    Write-Host "  Session ID: $sessionId"
    Write-Host "  Emulator: $($targetEmulator.DisplayName)"
    Write-Host "  Backup ID: $backupId"
    Write-Host "  Recovery: $RecoveryDir\recovery_$sessionId.json"
    Write-Host ""
    Write-Host "To deactivate, run: .\EVODYX-GamingMode.ps1 -Action Deactivate" -ForegroundColor Cyan
    Write-Host "Or press Ctrl+C to keep running and monitor..." -ForegroundColor Gray

    # Monitor for emulator exit
    if ($Action -eq 'Monitor') {
        Write-Host ""
        Write-Host "Monitoring emulator process (PID: $($targetEmulator.ProcessId))..." -ForegroundColor Cyan
        Write-Host "Press Ctrl+C to stop monitoring and deactivate Gaming Mode" -ForegroundColor Gray

        try {
            while ($true) {
                $proc = Get-Process -Id $targetEmulator.ProcessId -ErrorAction SilentlyContinue
                if (-not $proc) {
                    Write-Host ""
                    Write-Host "Emulator process exited. Deactivating Gaming Mode..." -ForegroundColor Yellow
                    Action-Deactivate -SessionId $sessionId -BackupId $backupId -Force:$Force
                    break
                }
                Start-Sleep -Milliseconds $MonitorInterval
            }
        }
        catch {
            Write-Host ""
            Write-Host "Monitoring stopped." -ForegroundColor Yellow
        }
    }
}

function Action-Deactivate {
    param([string]$SessionId, [string]$BackupId)

    Write-Header "DEACTIVATE GAMING MODE"

    # Find recovery session if not provided
    if (-not $SessionId) {
        $recoveries = Get-ChildItem -Path $RecoveryDir -Filter "recovery_*.json" | Where-Object {
            $entry = Get-Content $_.FullName -Raw | ConvertFrom-Json
            return -not $entry.IsComplete
        } | Sort-Object LastWriteTime -Descending

        if ($recoveries.Count -gt 0) {
            $entry = Get-Content $recoveries[0].FullName -Raw | ConvertFrom-Json
            $SessionId = $entry.SessionId
            $BackupId = $entry.BackupId
        }
    }

    if (-not $BackupId) {
        Write-Error "No active Gaming Mode session found"
        exit 1
    }

    if (-not (Confirm-Action "Deactivate Gaming Mode and restore system?")) {
        Write-Host "Cancelled." -ForegroundColor Yellow
        exit 0
    }

    Write-Host "Restoring system from backup: $BackupId" -ForegroundColor Cyan

    $backupPath = Join-Path $BackupRoot $BackupId
    if (-not (Test-Path $backupPath)) {
        $zipPath = Join-Path $BackupRoot "$BackupId.zip"
        if (Test-Path $zipPath) {
            $tempDir = Join-Path $env:TEMP "evodyx_deactivate_$([Guid]::NewGuid())"
            Expand-Archive -Path $zipPath -DestinationPath $tempDir -Force
            $backupPath = $tempDir
        }
        else {
            Write-Error "Backup not found: $BackupId"
            exit 1
        }
    }

    $metaPath = Join-Path $backupPath "metadata.json"
    if (Test-Path $metaPath) {
        $meta = Get-Content $metaPath -Raw | ConvertFrom-Json
        $data = $meta.Data

        # Restore Power Plan
        if ($data.PowerPlanGuid) {
            Write-Host "  Restoring power plan..." -NoNewline
            powercfg /setactive $data.PowerPlanGuid | Out-Null
            Write-Host " DONE" -ForegroundColor Green
        }

        # Restore Focus Assist
        Write-Host "  Restoring Focus Assist..." -NoNewline
        $faKey = "HKCU:\Software\Microsoft\Windows\CurrentVersion\Notifications\Settings"
        if (Test-Path $faKey) {
            Set-ItemProperty -Path $faKey -Name "NOC_DND" -Value ($data.FocusAssist.NOC_DND ?? 0) -Type DWord -Force
            Set-ItemProperty -Path $faKey -Name "NOC_GAME_DND" -Value ($data.FocusAssist.NOC_GAME_DND ?? 0) -Type DWord -Force
        }
        Write-Host " DONE" -ForegroundColor Green

        # Restore Game Mode
        Write-Host "  Restoring Game Mode..." -NoNewline
        $gmKey = "HKCU:\Software\Microsoft\GameBar"
        if (Test-Path $gmKey) {
            Set-ItemProperty -Path $gmKey -Name "AutoGameModeEnabled" -Value ($data.GameMode.AutoGameModeEnabled ?? 0) -Type DWord -Force
            Set-ItemProperty -Path $gmKey -Name "GameModeEnabled" -Value ($data.GameMode.GameModeEnabled ?? 0) -Type DWord -Force
        }
        Write-Host " DONE" -ForegroundColor Green

        # Restore Background Apps
        Write-Host "  Restoring background apps..." -NoNewline
        $baKey = "HKCU:\Software\Microsoft\Windows\CurrentVersion\BackgroundAccessApplications"
        if (Test-Path $baKey) {
            Set-ItemProperty -Path $baKey -Name "GlobalUserDisabled" -Value ($data.BackgroundApps ?? 0) -Type DWord -Force
        }
        Write-Host " DONE" -ForegroundColor Green
    }

    # Mark recovery complete
    Complete-RecoveryEntry $SessionId

    Write-Host ""
    Write-Host "╔═══════════════════════════════════════════════════════════════════╗" -ForegroundColor Green
    Write-Host "║  GAMING MODE DEACTIVATED - SYSTEM RESTORED" -ForegroundColor Green
    Write-Host "╚═══════════════════════════════════════════════════════════════════╝" -ForegroundColor Green
}
#endregion

#region Main Execution
switch ($Action) {
    'Status' { Action-Status }
    'Detect' { Action-Detect }
    'Activate' { Action-Activate }
    'Deactivate' { Action-Deactivate }
    'Monitor' { Action-Activate }  # Monitor mode activates then monitors
    default { Write-Error "Unknown action: $Action"; exit 1 }
}
#endregion