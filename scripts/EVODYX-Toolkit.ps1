<#
.SYNOPSIS
    EVODYX Gaming Optimizer - Unified Toolkit Launcher
    Provides a menu-driven interface for all EVODYX PowerShell tools

.DESCRIPTION
    Interactive launcher for the EVODYX PowerShell toolkit including:
    - EVODYX-Optimizer.ps1 (Apply optimizations)
    - EVODYX-Restore.ps1 (Restore from backups)
    - EVODYX-Backup.ps1 (Manage backups)
    - EVODYX-GamingMode.ps1 (Gaming Mode manager)

.NOTES
    Author: EVODYX
    Version: 1.0
    Requires: Administrator privileges
    OS: Windows 10/11 (64-bit)
#>

[CmdletBinding()]
param(
    [Parameter(Mandatory=$false)]
    [switch]$AutoOptimize,

    [Parameter(Mandatory=$false)]
    [switch]$AutoGamingMode,

    [Parameter(Mandatory=$false)]
    [string]$Emulator = 'Auto'
)

#region Configuration
$ScriptVersion = "1.0.0"
$ScriptRoot = $PSScriptRoot
$Tools = @(
    @{ Name = "Optimize System"; Script = "EVODYX-Optimizer.ps1"; Desc = "Apply safe system optimizations for gaming"; Admin = $true },
    @{ Name = "Gaming Mode"; Script = "EVODYX-GamingMode.ps1"; Desc = "Activate/deactivate Gaming Mode for emulators"; Admin = $true },
    @{ Name = "Manage Backups"; Script = "EVODYX-Backup.ps1"; Desc = "Create, list, delete system backups"; Admin = $true },
    @{ Name = "Restore System"; Script = "EVODYX-Restore.ps1"; Desc = "Restore system from backups"; Admin = $true }
)
#endregion

#region Helpers
function Write-Header {
    Write-Host ""
    Write-Host "╔═══════════════════════════════════════════════════════════════════╗" -ForegroundColor Green
    Write-Host "║  EVODYX GAMING OPTIMIZER TOOLKIT v$ScriptVersion" -ForegroundColor Green
    Write-Host "║  Unified PowerShell Toolkit for Windows Gaming Optimization" -ForegroundColor Green
    Write-Host "╚═══════════════════════════════════════════════════════════════════╝" -ForegroundColor Green
    Write-Host ""
}

function Check-Admin {
    $currentUser = [Security.Principal.WindowsIdentity]::GetCurrent()
    $principal = [Security.Principal.WindowsPrincipal]$currentUser
    return $principal.IsInRole([Security.Principal.WindowsBuiltInRole]::Administrator)
}

function Show-Menu {
    Write-Host "Available Tools:" -ForegroundColor Cyan
    Write-Host ""
    for ($i = 0; $i -lt $Tools.Count; $i++) {
        $tool = $Tools[$i]
        $num = $i + 1
        $adminTag = if ($tool.Admin) { " [ADMIN REQUIRED]" } else { "" }
        Write-Host "  $num. $($tool.Name)$adminTag" -ForegroundColor White
        Write-Host "     $($tool.Desc)" -ForegroundColor Gray
        Write-Host ""
    }
    Write-Host "  0. Exit" -ForegroundColor Gray
    Write-Host ""
}

function Run-Tool {
    param([hashtable]$Tool, [string[]]$Args)
    $scriptPath = Join-Path $ScriptRoot $Tool.Script
    if (-not (Test-Path $scriptPath)) {
        Write-Error "Script not found: $scriptPath"
        return
    }

    Write-Host "Launching: $($Tool.Name)..." -ForegroundColor Cyan
    Write-Host ""

    try {
        & $scriptPath @Args
    }
    catch {
        Write-Error "Tool execution failed: $($_.Exception.Message)"
    }
}

function Prompt-Admin {
    if (-not (Check-Admin)) {
        Write-Warning "This tool requires Administrator privileges."
        Write-Host "Please run PowerShell as Administrator and try again." -ForegroundColor Yellow
        return $false
    }
    return $true
}
#endregion

#region Main Execution
Write-Header "TOOLKIT LAUNCHER"

if ($AutoOptimize) {
    if (Prompt-Admin) {
        Run-Tool $Tools[0] @("-Optimization", "All", "-Force")
    }
    exit 0
}

if ($AutoGamingMode) {
    if (Prompt-Admin) {
        Run-Tool $Tools[1] @("-Action", "Activate", "-Emulator", $Emulator, "-Force")
    }
    exit 0
}

while ($true) {
    Show-Menu
    $choice = Read-Host "Select tool (0-$($Tools.Count))"

    if ($choice -eq '0' -or $choice -eq '') {
        Write-Host "Goodbye!" -ForegroundColor Green
        break
    }

    $index = [int]$choice - 1
    if ($index -ge 0 -and $index -lt $Tools.Count) {
        $tool = $Tools[$index]

        if ($tool.Admin -and -not (Prompt-Admin)) {
            continue
        }

        # Tool-specific prompts
        $args = @()
        switch ($tool.Name) {
            "Optimize System" {
                Write-Host "Optimization Options:" -ForegroundColor Cyan
                Write-Host "  1. All (Recommended)"
                Write-Host "  2. Power Plan Only"
                Write-Host "  3. Focus Assist Only"
                Write-Host "  4. Game Mode Only"
                Write-Host "  5. Startup Apps Only"
                Write-Host "  6. Temp Files Only"
                Write-Host "  7. Background Apps Only"
                Write-Host "  8. Network Optimization Only"
                $optChoice = Read-Host "Select optimization (1-8, default: 1)"
                $optimizations = @{ 1='All'; 2='PowerPlan'; 3='FocusAssist'; 4='GameMode'; 5='StartupApps'; 6='TempFiles'; 7='BackgroundApps'; 8='NetworkOptimization' }
                $opt = $optimizations[$optChoice] ?? 'All'
                $args += "-Optimization", $opt
                $args += "-Force"
            }
            "Gaming Mode" {
                Write-Host "Gaming Mode Actions:" -ForegroundColor Cyan
                Write-Host "  1. Activate (Auto-detect emulator)"
                Write-Host "  2. Deactivate"
                Write-Host "  3. Status"
                Write-Host "  4. Detect Emulators"
                Write-Host "  5. Monitor (Activate + Auto-deactivate on exit)"
                $gmChoice = Read-Host "Select action (1-5, default: 1)"
                $actions = @{ 1='Activate'; 2='Deactivate'; 3='Status'; 4='Detect'; 5='Monitor' }
                $action = $actions[$gmChoice] ?? 'Activate'
                $args += "-Action", $action
                if ($action -eq 'Activate' -or $action -eq 'Monitor') {
                    Write-Host "Emulator:" -ForegroundColor Cyan
                    Write-Host "  1. Auto-detect"
                    Write-Host "  2. BlueStacks"
                    Write-Host "  3. MSI App Player"
                    Write-Host "  4. GameLoop"
                    $emuChoice = Read-Host "Select emulator (1-4, default: 1)"
                    $emulators = @{ 1='Auto'; 2='BlueStacks'; 3='MSIAppPlayer'; 4='GameLoop' }
                    $emu = $emulators[$emuChoice] ?? 'Auto'
                    $args += "-Emulator", $emu
                }
                $args += "-Force"
            }
            "Manage Backups" {
                Write-Host "Backup Actions:" -ForegroundColor Cyan
                Write-Host "  1. Create New Backup"
                Write-Host "  2. List Backups"
                Write-Host "  3. Delete Backup"
                $bkpChoice = Read-Host "Select action (1-3, default: 1)"
                switch ($bkpChoice) {
                    1 {
                        $name = Read-Host "Backup name (default: Manual Backup)"
                        if (-not $name) { $name = "Manual Backup" }
                        $desc = Read-Host "Description (optional)"
                        $args += "-Name", $name
                        if ($desc) { $args += "-Description", $desc }
                        $args += "-Force"
                    }
                    2 { $args += "-List" }
                    3 {
                        $id = Read-Host "Backup ID to delete"
                        $args += "-Delete", "-BackupId", $id, "-Force"
                    }
                }
            }
            "Restore System" {
                Write-Host "Restore Options:" -ForegroundColor Cyan
                Write-Host "  1. Restore Specific Backup"
                Write-Host "  2. Restore All Backups"
                Write-Host "  3. List Backups"
                $rstChoice = Read-Host "Select action (1-3, default: 1)"
                switch ($rstChoice) {
                    1 {
                        $id = Read-Host "Backup ID to restore"
                        $args += "-BackupId", $id, "-Force"
                    }
                    2 { $args += "-RestoreAll", "-Force" }
                    3 { $args += "-ListOnly" }
                }
            }
        }

        Run-Tool $tool $args
    }
    else {
        Write-Host "Invalid selection." -ForegroundColor Red
    }

    Write-Host ""
    Write-Host "Press any key to continue..." -ForegroundColor Gray
    $null = $Host.UI.RawUI.ReadKey("NoEcho,IncludeKeyDown")
    Clear-Host
}
#endregion