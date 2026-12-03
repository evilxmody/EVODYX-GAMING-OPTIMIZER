<#
.SYNOPSIS
    EVODYX Gaming Optimizer - System Restore Script
    Reverts all optimizations applied by EVODYX-Optimizer.ps1

.DESCRIPTION
    This script restores system settings from backups created by the optimizer.
    It can restore specific backups or all backups in sequence.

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
    [string]$BackupId,

    [Parameter(Mandatory=$false)]
    [switch]$RestoreAll,

    [Parameter(Mandatory=$false)]
    [switch]$ListOnly,

    [Parameter(Mandatory=$false)]
    [string]$LogPath = "$PSScriptRoot\logs\EVODYX-Restore.log",

    [Parameter(Mandatory=$false)]
    [string]$BackupRoot = "$PSScriptRoot\..\backups"
)

#region Configuration
$ScriptVersion = "1.0.0"
$ScriptName = "EVODYX-Restore"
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
    Write-Host "║  EVODYX GAMING OPTIMIZER - RESTORE v$ScriptVersion" -ForegroundColor Green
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

function Get-BackupList {
    $backups = @()
    if (Test-Path $BackupRoot) {
        $dirs = Get-ChildItem -Path $BackupRoot -Directory
        foreach ($dir in $dirs) {
            $metaPath = Join-Path $dir.FullName "metadata.json"
            if (Test-Path $metaPath) {
                try {
                    $meta = Get-Content $metaPath -Raw | ConvertFrom-Json
                    $backups += [pscustomobject]@{
                        BackupId = $dir.Name
                        Name = $meta.Name
                        Description = $meta.Description
                        CreatedAt = $meta.CreatedAt
                        Type = $meta.Type
                        Size = [math]::Round((Get-ChildItem -Path $dir.FullName -Recurse -File | Measure-Object -Property Length -Sum).Sum / 1KB, 1)
                    }
                }
                catch { }
            }
        }
        # Also check for zip files
        $zips = Get-ChildItem -Path $BackupRoot -Filter "*.zip"
        foreach ($zip in $zips) {
            $tempDir = Join-Path $env:TEMP "evodyx_restore_check_$([Guid]::NewGuid())"
            try {
                Expand-Archive -Path $zip.FullName -DestinationPath $tempDir -Force
                $metaPath = Join-Path $tempDir "metadata.json"
                if (Test-Path $metaPath) {
                    $meta = Get-Content $metaPath -Raw | ConvertFrom-Json
                    $backups += [pscustomobject]@{
                        BackupId = $meta.BackupId
                        Name = $meta.Name
                        Description = $meta.Description
                        CreatedAt = $meta.CreatedAt
                        Type = $meta.Type
                        Size = [math]::Round($zip.Length / 1KB, 1)
                        IsZip = $true
                        ZipPath = $zip.FullName
                    }
                }
            }
            catch { }
            finally {
                if (Test-Path $tempDir) { Remove-Item -Path $tempDir -Recurse -Force -ErrorAction SilentlyContinue }
            }
        }
    }
    return $backups | Sort-Object CreatedAt -Descending
}

function Restore-Backup {
    param([string]$BackupId)

    Write-Log "Restoring backup: $BackupId"

    $backupPath = Join-Path $BackupRoot $BackupId
    $isZip = $false
    $extractDir = $null

    if (-not (Test-Path $backupPath)) {
        $zipPath = Join-Path $BackupRoot "$BackupId.zip"
        if (Test-Path $zipPath) {
            $isZip = $true
            $extractDir = Join-Path $env:TEMP "evodyx_restore_$([Guid]::NewGuid())"
            Expand-Archive -Path $zipPath -DestinationPath $extractDir -Force
            $backupPath = $extractDir
        }
        else {
            Write-Log "Backup not found: $BackupId" "ERROR"
            return $false
        }
    }

    $metaPath = Join-Path $backupPath "metadata.json"
    if (-not (Test-Path $metaPath)) {
        Write-Log "Invalid backup: metadata.json missing" "ERROR"
        if ($extractDir) { Remove-Item -Path $extractDir -Recurse -Force -ErrorAction SilentlyContinue }
        return $false
    }

    $meta = Get-Content $metaPath -Raw | ConvertFrom-Json
    $success = $true

    # Restore Registry
    $regDir = Join-Path $backupPath "registry"
    if (Test-Path $regDir) {
        Write-Host "  Restoring registry settings..." -NoNewline
        $files = Get-ChildItem -Path $regDir -Filter "*.json"
        foreach ($file in $files) {
            try {
                $data = Get-Content $file.FullName -Raw | ConvertFrom-Json
                $subKey = $file.BaseName.Replace('_', '\\')
                $rootKey = if ($subKey.StartsWith("HKEY_LOCAL_MACHINE")) { "HKLM:" } else { "HKCU:" }
                $actualKey = $subKey.Substring($subKey.IndexOf(':') + 1)
                if (-not (Test-Path "$rootKey\$actualKey")) { New-Item -Path "$rootKey\$actualKey" -Force | Out-Null }
                foreach ($prop in $data.PSObject.Properties) {
                    Set-ItemProperty -Path "$rootKey\$actualKey" -Name $prop.Name -Value $prop.Value -Force
                }
            }
            catch {
                Write-Log "Failed to restore registry $($file.Name): $($_.Exception.Message)" "WARNING"
                $success = $false
            }
        }
        Write-Host " DONE" -ForegroundColor Green
    }

    # Restore Power Plan
    $powerDir = Join-Path $backupPath "power"
    if (Test-Path $powerDir) {
        $powerMetaPath = Join-Path $powerDir "power_settings.json"
        if (Test-Path $powerMetaPath) {
            Write-Host "  Restoring power plan..." -NoNewline
            try {
                $powerData = Get-Content $powerMetaPath -Raw | ConvertFrom-Json
                if ($powerData.PowerPlanGuid) {
                    powercfg /setactive $powerData.PowerPlanGuid | Out-Null
                }
                Write-Host " DONE" -ForegroundColor Green
            }
            catch {
                Write-Host " FAILED" -ForegroundColor Red
                $success = $false
            }
        }
    }

    # Restore Process Priorities
    $procDir = Join-Path $backupPath "processes"
    if (Test-Path $procDir) {
        $procMetaPath = Join-Path $procDir "process_snapshot.json"
        if (Test-Path $procMetaPath) {
            Write-Host "  Restoring process priorities..." -NoNewline
            try {
                $procs = Get-Content $procMetaPath -Raw | ConvertFrom-Json
                foreach ($proc in $procs) {
                    try {
                        $p = Get-Process -Id $proc.ProcessId -ErrorAction SilentlyContinue
                        if ($p -and $p.ProcessName -eq $proc.ProcessName) {
                            $p.PriorityClass = $proc.Priority
                        }
                    }
                    catch { }
                }
                Write-Host " DONE" -ForegroundColor Green
            }
            catch {
                Write-Host " FAILED" -ForegroundColor Red
                $success = $false
            }
        }
    }

    if ($extractDir) { Remove-Item -Path $extractDir -Recurse -Force -ErrorAction SilentlyContinue }

    return $success
}
#endregion

#region Main Execution
Write-Header "SYSTEM RESTORE"

if (-not (Check-Admin)) {
    Write-Error "This script requires Administrator privileges. Please run PowerShell as Administrator."
    exit 1
}

$backups = Get-BackupList

if ($ListOnly -or (-not $BackupId -and -not $RestoreAll)) {
    Write-Host "Available Backups:" -ForegroundColor Cyan
    Write-Host ""
    if ($backups.Count -eq 0) {
        Write-Host "  No backups found." -ForegroundColor Gray
    }
    else {
        foreach ($b in $backups) {
            $typeColor = switch ($b.Type) {
                'Manual' { 'Green' }
                'Automatic' { 'Blue' }
                'PreChange' { 'Yellow' }
                'GamingModeSession' { 'Magenta' }
                default { 'Gray' }
            }
            Write-Host "  [$($b.BackupId)]" -NoNewline
            Write-Host "  $($b.Name)" -ForegroundColor $typeColor -NoNewline
            Write-Host "  ($($b.Type))" -ForegroundColor Gray -NoNewline
            Write-Host "  $($b.CreatedAt)" -ForegroundColor Gray -NoNewline
            Write-Host "  $($b.Size) KB"
            if ($b.Description) { Write-Host "    $($b.Description)" -ForegroundColor Gray }
        }
    }
    Write-Host ""
    Write-Host "Usage:" -ForegroundColor Cyan
    Write-Host "  .\EVODYX-Restore.ps1 -BackupId <ID>        # Restore specific backup"
    Write-Host "  .\EVODYX-Restore.ps1 -RestoreAll          # Restore all backups (newest first)"
    Write-Host "  .\EVODYX-Restore.ps1 -ListOnly            # List backups only"
    exit 0
}

if ($RestoreAll) {
    if (-not (Confirm-Action "Restore ALL backups? This will apply multiple restorations in sequence.")) {
        Write-Host "Cancelled." -ForegroundColor Yellow
        exit 0
    }

    Write-Host "Restoring $($backups.Count) backups..." -ForegroundColor Cyan
    $restored = 0
    $failed = 0

    foreach ($b in $backups) {
        Write-Host "Restoring: $($b.Name) ($($b.BackupId))" -ForegroundColor Cyan
        if (Restore-Backup $b.BackupId) {
            Write-Host "  SUCCESS" -ForegroundColor Green
            $restored++
        }
        else {
            Write-Host "  FAILED" -ForegroundColor Red
            $failed++
        }
    }

    Write-Host ""
    Write-Host "Restore complete: $restored succeeded, $failed failed" -ForegroundColor Cyan
}
elseif ($BackupId) {
    $backup = $backups | Where-Object { $_.BackupId -eq $BackupId }
    if (-not $backup) {
        Write-Error "Backup not found: $BackupId"
        exit 1
    }

    if (-not (Confirm-Action "Restore backup '$($backup.Name)' ($BackupId)? This will revert system changes.")) {
        Write-Host "Cancelled." -ForegroundColor Yellow
        exit 0
    }

    Write-Host "Restoring: $($backup.Name) ($BackupId)" -ForegroundColor Cyan
    if (Restore-Backup $BackupId) {
        Write-Host "SUCCESS: Backup restored" -ForegroundColor Green
    }
    else {
        Write-Host "FAILED: Restore incomplete" -ForegroundColor Red
        exit 1
    }
}

Write-Host ""
Write-Host "System restore complete. Some changes may require a reboot to take full effect." -ForegroundColor Cyan
#endregion