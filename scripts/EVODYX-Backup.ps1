<#
.SYNOPSIS
    EVODYX Gaming Optimizer - Backup Management Script
    Creates and manages system state backups

.DESCRIPTION
    This script creates comprehensive backups of system settings including
    registry, power plans, process states, and optimization configurations.

.NOTES
    Author: EVODYX
    Version: 1.0
    Requires: Administrator privileges (for some operations)
    OS: Windows 10/11 (64-bit)
#>

[CmdletBinding()]
param(
    [Parameter(Mandatory=$false)]
    [switch]$Force,

    [Parameter(Mandatory=$false)]
    [string]$Name = "Manual Backup",

    [Parameter(Mandatory=$false)]
    [string]$Description = "User initiated backup",

    [Parameter(Mandatory=$false)]
    [ValidateSet('Manual', 'Automatic', 'PreChange', 'GamingModeSession')]
    [string]$Type = 'Manual',

    [Parameter(Mandatory=$false)]
    [switch]$List,

    [Parameter(Mandatory=$false)]
    [switch]$Delete,

    [Parameter(Mandatory=$false)]
    [string]$BackupId,

    [Parameter(Mandatory=$false)]
    [switch]$Compress,

    [Parameter(Mandatory=$false)]
    [string]$LogPath = "$PSScriptRoot\logs\EVODYX-Backup.log",

    [Parameter(Mandatory=$false)]
    [string]$BackupRoot = "$PSScriptRoot\..\backups",

    [Parameter(Mandatory=$false)]
    [string]$ConfigRoot = "$PSScriptRoot\..\config"
)

#region Configuration
$ScriptVersion = "1.0.0"
$ScriptName = "EVODYX-Backup"
$IncludeRegistry = $true
$IncludeProcesses = $true
$IncludePower = $true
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
    Write-Host "║  EVODYX GAMING OPTIMIZER - BACKUP v$ScriptVersion" -ForegroundColor Green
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
    $backupDir = Join-Path $BackupRoot $backupId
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
        $zips = Get-ChildItem -Path $BackupRoot -Filter "*.zip"
        foreach ($zip in $zips) {
            $tempDir = Join-Path $env:TEMP "evodyx_backup_check_$([Guid]::NewGuid())"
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
#endregion

#region Backup Functions
function Backup-Registry {
    param([string]$BackupDir)
    Write-Host "  Backing up registry settings..." -NoNewline
    $regDir = Join-Path $BackupDir "registry"
    New-Item -ItemType Directory -Path $regDir -Force | Out-Null

    $registryPaths = @(
        "HKCU:\Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced",
        "HKCU:\Control Panel\Desktop",
        "HKLM:\SYSTEM\CurrentControlSet\Control\Power",
        "HKLM:\SYSTEM\CurrentControlSet\Control\Session Manager\Power",
        "HKLM:\SOFTWARE\Microsoft\Windows\CurrentVersion\GameDVR",
        "HKCU:\Software\Microsoft\GameBar",
        "HKLM:\SOFTWARE\Policies\Microsoft\Windows\GameDVR"
    )

    $backedUp = 0
    foreach ($path in $registryPaths) {
        try {
            $key = Get-Item -Path $path -ErrorAction SilentlyContinue
            if ($key) {
                $values = @{}
                foreach ($prop in $key.Property) {
                    $values[$prop] = $key.GetValue($prop)
                }
                $fileName = $path.Replace(':', '').Replace('\', '_') + ".json"
                $values | ConvertTo-Json -Depth 5 | Out-File -FilePath (Join-Path $regDir $fileName) -Encoding UTF8
                $backedUp++
            }
        }
        catch { }
    }
    Write-Host " DONE ($backedUp keys)" -ForegroundColor Green
    return $backedUp
}

function Backup-Processes {
    param([string]$BackupDir)
    Write-Host "  Backing up process state..." -NoNewline
    $procDir = Join-Path $BackupDir "processes"
    New-Item -ItemType Directory -Path $procDir -Force | Out-Null

    try {
        $processes = Get-Process
        $procList = @()
        foreach ($proc in $processes) {
            try {
                $procList += [pscustomobject]@{
                    ProcessId = $proc.Id
                    ProcessName = $proc.ProcessName
                    Priority = $proc.BasePriority
                    StartTime = $proc.StartTime
                    WorkingSet64 = $proc.WorkingSet64
                    HasMainWindow = $proc.MainWindowHandle -ne [IntPtr]::Zero
                }
            }
            catch { }
        }
        $procList | ConvertTo-Json -Depth 5 | Out-File -FilePath (Join-Path $procDir "process_snapshot.json") -Encoding UTF8
        Write-Host " DONE ($($procList.Count) processes)" -ForegroundColor Green
        return $procList.Count
    }
    catch {
        Write-Host " FAILED" -ForegroundColor Red
        return 0
    }
}

function Backup-Power {
    param([string]$BackupDir)
    Write-Host "  Backing up power settings..." -NoNewline
    $powerDir = Join-Path $BackupDir "power"
    New-Item -ItemType Directory -Path $powerDir -Force | Out-Null

    try {
        $activePlan = powercfg /getactivescheme
        $guid = ($activePlan -split " ")[3]

        $powerInfo = [pscustomobject]@{
            ActivePowerPlan = (powercfg /list | Where-Object { $_ -like "*$guid*" } | ForEach-Object { $_.Trim() })[0]
            PowerPlanGuid = $guid
        }
        $powerInfo | ConvertTo-Json -Depth 5 | Out-File -FilePath (Join-Path $powerDir "power_settings.json") -Encoding UTF8
        Write-Host " DONE" -ForegroundColor Green
        return 1
    }
    catch {
        Write-Host " FAILED" -ForegroundColor Red
        return 0
    }
}

function Backup-Config {
    param([string]$BackupDir)
    Write-Host "  Backing up EVODYX configuration..." -NoNewline
    $configDir = Join-Path $BackupDir "config"
    New-Item -ItemType Directory -Path $configDir -Force | Out-Null

    try {
        if (Test-Path $ConfigRoot) {
            Copy-Item -Path (Join-Path $ConfigRoot "*") -Destination $configDir -Recurse -Force
            Write-Host " DONE" -ForegroundColor Green
            return 1
        }
    }
    catch { }
    Write-Host " SKIPPED" -ForegroundColor Yellow
    return 0
}
#endregion

#region Main Execution
Write-Header "BACKUP MANAGEMENT"

if ($List) {
    $backups = Get-BackupList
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
    exit 0
}

if ($Delete) {
    if (-not $BackupId) {
        Write-Error "BackupId is required for delete operation. Use -BackupId <ID>"
        exit 1
    }

    $backupPath = Join-Path $BackupRoot $BackupId
    $zipPath = Join-Path $BackupRoot "$BackupId.zip"

    if (-not (Test-Path $backupPath) -and -not (Test-Path $zipPath)) {
        Write-Error "Backup not found: $BackupId"
        exit 1
    }

    if (-not (Confirm-Action "Delete backup '$BackupId'? This cannot be undone.")) {
        Write-Host "Cancelled." -ForegroundColor Yellow
        exit 0
    }

    if (Test-Path $backupPath) { Remove-Item -Path $backupPath -Recurse -Force }
    if (Test-Path $zipPath) { Remove-Item -Path $zipPath -Force }
    Write-Host "Backup deleted: $BackupId" -ForegroundColor Green
    exit 0
}

# Create new backup
if (-not (Check-Admin)) {
    Write-Warning "Some backup operations require Administrator privileges. Running with current permissions."
}

$backup = New-BackupEntry $Name $Description $Type
Write-Host "Creating backup: $($backup.Name) ($($backup.BackupId))" -ForegroundColor Cyan
Write-Host ""

$data = @{}
$items = @()

if ($IncludeRegistry) {
    $count = Backup-Registry $backup.BackupDir
    $items += "registry ($count keys)"
    $data.RegistryKeys = $count
}

if ($IncludeProcesses) {
    $count = Backup-Processes $backup.BackupDir
    $items += "processes ($count processes)"
    $data.ProcessCount = $count
}

if ($IncludePower) {
    $count = Backup-Power $backup.BackupDir
    $items += "power settings"
    $data.PowerBackedUp = $true
}

$configCount = Backup-Config $backup.BackupDir
if ($configCount -gt 0) {
    $items += "config"
    $data.ConfigBackedUp = $true
}

$totalSize = [math]::Round((Get-ChildItem -Path $backup.BackupDir -Recurse -File | Measure-Object -Property Length -Sum).Sum / 1KB, 1)

if ($Compress) {
    Write-Host "  Compressing backup..." -NoNewline
    $zipPath = $backup.BackupDir + ".zip"
    Compress-Archive -Path $backup.BackupDir -DestinationPath $zipPath -CompressionLevel Optimal -Force
    Remove-Item -Path $backup.BackupDir -Recurse -Force
    $totalSize = [math]::Round((Get-Item $zipPath).Length / 1KB, 1)
    Write-Host " DONE ($totalSize KB)" -ForegroundColor Green
    $data.Compressed = $true
}
else {
    $data.Compressed = $false
}

$data.TotalSizeKB = $totalSize
$data.Items = $items

Save-BackupMetadata $backup $data

Write-Host ""
Write-Host "╔═══════════════════════════════════════════════════════════════════╗" -ForegroundColor Green
Write-Host "║  BACKUP CREATED SUCCESSFULLY" -ForegroundColor Green
Write-Host "╚═══════════════════════════════════════════════════════════════════╝" -ForegroundColor Green
Write-Host ""
Write-Host "  Backup ID: $($backup.BackupId)"
Write-Host "  Name: $($backup.Name)"
Write-Host "  Type: $($backup.Type)"
Write-Host "  Size: $totalSize KB"
Write-Host "  Items: $($items -join ', ')"
Write-Host ""
Write-Host "Use EVODYX-Restore.ps1 -BackupId $($backup.BackupId) to restore this backup."
#endregion