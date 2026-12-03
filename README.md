# EVODYX GAMING OPTIMIZER

**Version:** 1.0  
**Developer:** EVODYX  
**Supported OS:** Windows 10 & Windows 11 (64-bit)  
**Target Emulators:** BlueStacks 5, MSI App Player, GameLoop

---

## Overview

EVODYX Gaming Optimizer is a professional Windows optimization application designed specifically for Android emulator gaming. It reduces background resource usage, improves frame-time consistency, reduces input latency, and keeps gaming sessions free from unwanted notifications — all while maintaining system stability and security.

### Key Features

- **Smart Gaming Mode** - Automatic emulator detection and one-click optimization
- **Selective Background Freeze** - Safely suspend user-selected processes (never critical system processes)
- **Performance Monitor** - Real-time CPU, GPU, RAM, and temperature tracking with live charts
- **Per-Emulator Profiles** - Independent configurable profiles for BlueStacks, MSI App Player, and GameLoop
- **Safe Optimizations** - Reversible system tweaks with full backup/restore
- **Complete Backup & Restore** - Timestamped backups with registry, power settings, and process state
- **PowerShell Toolkit** - Standalone scripts for automation and headless operation
- **Automatic Restoration** - Recovery journal survives crashes and restarts

---

## Safety First

EVODYX Gaming Optimizer follows strict safety principles:

- ✅ **Never** disables Windows Defender or antivirus
- ✅ **Never** disables Windows Update permanently
- ✅ **Never** disables essential Windows services
- ✅ **Never** modifies game/emulator memory
- ✅ **Never** injects DLLs or uses kernel drivers
- ✅ **Always** creates backups before changes
- ✅ **Always** provides one-click restore
- ✅ **Only** suspends user-selected, non-critical processes

---

## Installation

### Prerequisites

- Windows 10 (build 19041+) or Windows 11 (64-bit)
- .NET 8 Runtime (included in self-contained build)
- Administrator privileges (required for system optimizations)

### Quick Start

1. **Download** the latest release from [Releases](https://github.com/evodyx/gaming-optimizer/releases)
2. **Extract** to a folder (e.g., `C:\EVODYX`)
3. **Run** `EVODYX.App.exe` as Administrator
4. **Start** your emulator (BlueStacks, MSI App Player, or GameLoop)
5. **Click** "START GAMING" on the Dashboard

### PowerShell Toolkit

For automation or headless environments:

```powershell
# Run the interactive toolkit
.\scripts\EVODYX-Toolkit.ps1

# Or run individual tools
.\scripts\EVODYX-Optimizer.ps1 -Optimization All -Force
.\scripts\EVODYX-GamingMode.ps1 -Action Activate -Emulator Auto -Force
.\scripts\EVODYX-Backup.ps1 -Name "My Backup" -Description "Pre-gaming session"
.\scripts\EVODYX-Restore.ps1 -BackupId <ID> -Force
```

---

## Usage Guide

### Dashboard
The main dashboard shows:
- Real-time CPU, GPU, RAM usage with live charts
- Detected emulator status
- Active gaming profile
- Quick action buttons (Start Gaming, Stop Gaming, Optimize, Restore, Backup)

### Gaming Mode
1. Start your emulator
2. Click "START GAMING" or go to Gaming Mode tab
3. EVODYX detects the emulator and shows its details
4. Click "ACTIVATE GAMING MODE" to apply optimizations
5. When done gaming, click "DEACTIVATE GAMING MODE" to restore everything

### Emulator Profiles
Each emulator has its own profile with settings:
- Gaming Mode toggles (Focus Assist, Power Plan, Background Suspension)
- Emulator-specific settings (RAM, CPU cores, Resolution, DPI, FPS cap)
- Advanced options (Hyper-V, Virtualization, GPU mode, Root access)

### Process Manager
- View all running processes with memory/CPU usage
- Search and filter processes
- Select processes to suspend/resume
- Whitelist/Blacklist protection
- Safety indicators (System Critical, Emulator Process, Protected)

### Performance Monitor
- Live CPU, GPU, RAM charts (60-second history)
- Temperature monitoring (when supported)
- System information (CPU, GPU, RAM details)
- Session statistics (averages, peaks)

### Optimization
Individual toggles for each optimization:
- Power Plan (Ultimate Performance / High Performance)
- Focus Assist / Do Not Disturb
- Windows Game Mode
- Startup Application Management
- Temporary File Cleanup
- Background App Restrictions
- Network TCP Optimization
- NVIDIA Control Panel Guidance

### Backup & Restore
- Create manual backups with descriptions
- Automatic backups before Gaming Mode
- View backup history with details
- Restore individual or all backups
- Delete old backups

---

## Architecture

```
EVODYX-GAMING-OPTIMIZER/
├── src/
│   ├── EVODYX.App/           # WPF Application (MVVM)
│   ├── EVODYX.Core/          # Core interfaces, models, config
│   ├── EVODYX.Services/      # Emulator detection, gaming mode, optimizations
│   ├── EVODYX.Monitoring/    # Performance monitoring, history
│   ├── EVODYX.ProcessManager/# Process suspension/resume, filtering
│   ├── EVODYX.Profiles/      # Emulator profile management
│   └── EVODYX.Backup/        # Backup/restore, recovery journal
├── scripts/                  # PowerShell toolkit
├── profiles/                 # Default emulator profiles (JSON)
├── config/                   # Default configuration
├── logs/                     # Runtime logs
├── backups/                  # System backups
├── recovery/                 # Recovery journal
└── tests/                    # Unit tests
```

### Technology Stack

- **C# / .NET 8** - Modern, performant, cross-platform ready
- **WPF** - Native Windows desktop UI with hardware acceleration
- **MVVM** - Clean separation of concerns, testable
- **CommunityToolkit.Mvvm** - Modern MVVM helpers
- **LiveCharts2** - High-performance charts
- **MaterialDesignThemes** - Professional UI components
- **System.Management** - WMI for system info
- **PerformanceCounter** - Windows performance metrics
- **P/Invoke (ntdll)** - Safe process suspension/resume

---

## Building from Source

### Requirements

- Visual Studio 2022 17.8+ or .NET 8 SDK
- Windows 10/11 SDK

### Build Commands

```powershell
# Build solution
dotnet build EVODYX-Gaming-Optimizer.sln --configuration Release

# Publish self-contained executable
dotnet publish src/EVODYX.App/EVODYX.App.csproj \
    --configuration Release \
    --runtime win-x64 \
    --self-contained true \
    -p:PublishSingleFile=true \
    -o ./publish
```

### Build Script

```powershell
.\build.ps1 -Configuration Release -Publish
```

---

## Configuration

### Main Config (`config/evodyx-config.json`)

All settings are stored in JSON and can be edited manually or via the Settings UI:

```json
{
  "gamingMode": {
    "autoActivateOnEmulatorDetected": true,
    "preferredPowerPlan": "Ultimate Performance",
    "suspendBackgroundProcesses": true,
    "restoreOnExit": true
  },
  "monitoring": {
    "updateIntervalMs": 1000,
    "alertThresholds": {
      "cpuUsagePercent": 90,
      "ramUsagePercent": 90,
      "cpuTemperatureCelsius": 85
    }
  },
  "processManager": {
    "whitelist": ["explorer.exe", "dwm.exe", ...],
    "blacklist": ["msmpeng.exe", "windowsdefender.exe", ...],
    "protectSystemProcesses": true
  }
}
```

### Emulator Profiles (`profiles/*.json`)

Each emulator has its own profile with emulator-specific settings.

---

## PowerShell Toolkit Reference

### EVODYX-Optimizer.ps1
Apply system optimizations.

```powershell
# All optimizations
.\EVODYX-Optimizer.ps1 -Optimization All -Force

# Specific optimization
.\EVODYX-Optimizer.ps1 -Optimization PowerPlan -Force

# Without backup
.\EVODYX-Optimizer.ps1 -NoBackup -Force
```

### EVODYX-GamingMode.ps1
Manage Gaming Mode sessions.

```powershell
# Activate for auto-detected emulator
.\EVODYX-GamingMode.ps1 -Action Activate -Emulator Auto -Force

# Activate for specific emulator
.\EVODYX-GamingMode.ps1 -Action Activate -Emulator BlueStacks -Force

# Monitor and auto-deactivate on emulator exit
.\EVODYX-GamingMode.ps1 -Action Monitor -Emulator Auto

# Deactivate and restore
.\EVODYX-GamingMode.ps1 -Action Deactivate -Force

# Check status
.\EVODYX-GamingMode.ps1 -Action Status
```

### EVODYX-Backup.ps1
Manage backups.

```powershell
# Create backup
.\EVODYX-Backup.ps1 -Name "Pre-Gaming" -Description "Before session" -Force

# List backups
.\EVODYX-Backup.ps1 -List

# Delete backup
.\EVODYX-Backup.ps1 -Delete -BackupId <ID> -Force
```

### EVODYX-Restore.ps1
Restore from backups.

```powershell
# Restore specific backup
.\EVODYX-Restore.ps1 -BackupId <ID> -Force

# Restore all (newest first)
.\EVODYX-Restore.ps1 -RestoreAll -Force

# List backups
.\EVODYX-Restore.ps1 -ListOnly
```

### EVODYX-Toolkit.ps1
Interactive menu-driven launcher for all tools.

```powershell
.\EVODYX-Toolkit.ps1
```

---

## Logging

All operations are logged to:
- **GUI:** `logs/evodyx-app.log`
- **PowerShell:** `scripts/logs/EVODYX-*.log`

Logs include timestamps, operation details, warnings, and errors.

---

## Troubleshooting

### "Access Denied" Errors
- Run as Administrator
- Check antivirus isn't blocking process suspension
- Verify process isn't protected by whitelist/blacklist

### Emulator Not Detected
- Ensure emulator is running and has a visible window
- Check process names match (see profiles for exact names)
- Try "Refresh Detection" in Gaming Mode tab

### Optimizations Not Applying
- Verify Administrator privileges
- Check Windows version compatibility (Win10 19041+ / Win11)
- Review logs for specific error messages

### Performance Issues
- Reduce monitoring update interval in Settings
- Disable GPU temperature monitoring if not supported
- Check for conflicting optimization software

---

## Contributing

1. Fork the repository
2. Create a feature branch
3. Make your changes
4. Run tests: `dotnet test`
5. Submit a Pull Request

### Code Style

- Follow .NET coding conventions
- Use `async`/`await` for I/O operations
- Implement proper error handling and logging
- Write unit tests for new functionality
- Update documentation for user-facing changes

---

## License

MIT License - See [LICENSE](LICENSE) for details.

---

## Support

- **Issues:** [GitHub Issues](https://github.com/evodyx/gaming-optimizer/issues)
- **Discussions:** [GitHub Discussions](https://github.com/evodyx/gaming-optimizer/discussions)
- **Email:** support@evodyx.com

---

## Changelog

### v1.0.0 (Initial Release)
- Complete WPF application with premium dark theme
- BlueStacks 5, MSI App Player, GameLoop detection
- Gaming Mode with automatic activation/restoration
- Selective process suspension with safety filters
- Real-time performance monitoring with charts
- Per-emulator profiles with advanced settings
- Full backup/restore with recovery journal
- PowerShell toolkit (4 standalone scripts)
- Automatic crash recovery

---

**Built with ❤️ by EVODYX**

*Optimize Smart. Game Hard.*