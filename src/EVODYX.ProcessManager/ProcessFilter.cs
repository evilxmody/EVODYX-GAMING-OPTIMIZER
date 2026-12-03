using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using EVODYX.Core.Interfaces;
using EVODYX.Core.Configuration;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace EVODYX.ProcessManager
{
    public class ProcessFilter : IProcessFilter
    {
        private readonly ILogger<ProcessFilter> _logger;
        private readonly ProcessManagerSettings _settings;
        private readonly HashSet<string> _whitelist;
        private readonly HashSet<string> _blacklist;
        private readonly HashSet<string> _systemCriticalProcesses;
        private readonly HashSet<string> _securityProcesses;
        private readonly HashSet<string> _graphicsProcesses;
        private readonly HashSet<string> _audioProcesses;
        private readonly HashSet<string> _networkProcesses;
        private readonly HashSet<string> _inputProcesses;
        private readonly HashSet<string> _emulatorProcesses;

        public ProcessFilter(
            ILogger<ProcessFilter> logger,
            IOptions<EVODYXConfiguration> config)
        {
            _logger = logger;
            _settings = config.Value.ProcessManager;

            _whitelist = new HashSet<string>(_settings.Whitelist.Select(p => p.ToLowerInvariant()), StringComparer.OrdinalIgnoreCase);
            _blacklist = new HashSet<string>(_settings.Blacklist.Select(p => p.ToLowerInvariant()), StringComparer.OrdinalIgnoreCase);

            _systemCriticalProcesses = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
            {
                "system", "smss.exe", "csrss.exe", "wininit.exe", "winlogon.exe",
                "services.exe", "lsass.exe", "lsm.exe", "svchost.exe", "fontdrvhost.exe",
                "dwm.exe", "taskhost.exe", "taskhostw.exe", "explorer.exe",
                "startmenuexperiencehost.exe", "textinputhost.exe", "searchindexer.exe",
                "searchprotocolhost.exe", "searchfilterhost.exe", "sihost.exe",
                "shellhost.exe", "systemsettings.exe", "runtimebroker.exe",
                "audiodg.exe", "conhost.exe", "wudfhost.exe", "spoolsv.exe",
                "spooler.exe", "msdtc.exe", "trustedinstaller.exe", "tiworker.exe",
                "vds.exe", "vmms.exe", "vmwp.exe", "vmcompute.exe"
            };

            _securityProcesses = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
            {
                "msmpeng.exe", "mrt.exe", "msascui.exe", "msascui.exe",
                "windowsdefender.exe", "mpcmdrun.exe", "nis.exe",
                "avp.exe", "avguix.exe", "avgui.exe", "avgtray.exe",
                "avastui.exe", "avastsvc.exe", "mbamtray.exe", "mbamservice.exe",
                "symcorpui.exe", "ccsvchst.exe", "mcafee.exe", "mcshield.exe"
            };

            _graphicsProcesses = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
            {
                "nvcontainer.exe", "nvsphelper64.exe", "nvcplui.exe", "nvtray.exe",
                "radeonsettings.exe", "radeonsoftware.exe", "amdow.exe",
                "igfxem.exe", "igfxext.exe", "igfxhk.exe", "igfxpers.exe",
                "igfxsrvc.exe", "igfxtray.exe", "hkcmd.exe", "igfxcmjit.exe"
            };

            _audioProcesses = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
            {
                "audiodg.exe", "audioendpointbuilder.exe", "audiosrv.exe",
                "raavhost.exe", "raavhost64.exe", "rthdvcpl.exe", "rthdcppl.exe",
                "realtek audio", "sonicsuite", "sonicstudio", "nahlite.exe"
            };

            _networkProcesses = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
            {
                "dhcpclient.exe", "dnscache.exe", "netman.exe", "nlasvc.exe",
                "wlanext.exe", "wlanautoconfig.exe", "dot3svc.exe",
                "lanmanserver.exe", "lanmanworkstation.exe", "browser.exe"
            };

            _inputProcesses = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
            {
                "tabtip.exe", "tabtip32.exe", "touchkeyboard.exe",
                "mousecenter.exe", "keytweak.exe", "xmouse.exe"
            };

            _emulatorProcesses = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
            {
                "hd-player.exe", "bluestacks.exe", "bstksvc.exe", "hd-agent.exe",
                "hd-logrotator.exe", "hd-updater.exe", "msiappplayer.exe",
                "appplayer.exe", "nox.exe", "noxvmhandle.exe", "noxadb.exe",
                "noxkeyboard.exe", "gameloop.exe", "txgameassistant.exe",
                "androideremulator.exe", "aow_exe.exe", "gameloopvm.exe",
                "gameloopservice.exe"
            };
        }

        public bool IsWhitelisted(string processName)
        {
            var name = processName.ToLowerInvariant();
            return _whitelist.Contains(name);
        }

        public bool IsBlacklisted(string processName)
        {
            var name = processName.ToLowerInvariant();
            return _blacklist.Contains(name);
        }

        public bool IsSystemCritical(int processId, string processName)
        {
            if (processId <= 4) return true;
            var name = processName.ToLowerInvariant();
            return _systemCriticalProcesses.Contains(name);
        }

        public bool IsSecurityProcess(int processId, string processName)
        {
            var name = processName.ToLowerInvariant();
            return _securityProcesses.Contains(name);
        }

        public bool IsGraphicsProcess(int processId, string processName)
        {
            var name = processName.ToLowerInvariant();
            return _graphicsProcesses.Contains(name);
        }

        public bool IsAudioProcess(int processId, string processName)
        {
            var name = processName.ToLowerInvariant();
            return _audioProcesses.Contains(name);
        }

        public bool IsNetworkProcess(int processId, string processName)
        {
            var name = processName.ToLowerInvariant();
            return _networkProcesses.Contains(name);
        }

        public bool IsInputProcess(int processId, string processName)
        {
            var name = processName.ToLowerInvariant();
            return _inputProcesses.Contains(name);
        }

        public bool IsSelfProcess(int processId)
        {
            return processId == Process.GetCurrentProcess().Id;
        }

        public bool IsEmulatorProcess(string processName)
        {
            var name = processName.ToLowerInvariant();
            // Process.ProcessName has no ".exe" suffix, so match both forms.
            return _emulatorProcesses.Contains(name) ||
                   _emulatorProcesses.Contains(name + ".exe");
        }

        public bool CanSafelySuspend(int processId, string processName, ProcessManagerSettings settings)
        {
            if (IsSelfProcess(processId))
            {
                _logger.LogDebug("Cannot suspend self process {ProcessId}", processId);
                return false;
            }

            if (IsWhitelisted(processName))
            {
                _logger.LogDebug("Process {ProcessName} is whitelisted", processName);
                return false;
            }

            if (IsBlacklisted(processName))
            {
                _logger.LogDebug("Process {ProcessName} is blacklisted", processName);
                return false;
            }

            if (IsEmulatorProcess(processName))
            {
                _logger.LogDebug("Process {ProcessName} is an emulator process", processName);
                return false;
            }

            if (settings.ProtectSystemProcesses && IsSystemCritical(processId, processName))
            {
                _logger.LogDebug("Process {ProcessName} is system critical", processName);
                return false;
            }

            if (settings.ProtectSecurityProcesses && IsSecurityProcess(processId, processName))
            {
                _logger.LogDebug("Process {ProcessName} is a security process", processName);
                return false;
            }

            if (settings.ProtectGraphicsProcesses && IsGraphicsProcess(processId, processName))
            {
                _logger.LogDebug("Process {ProcessName} is a graphics process", processName);
                return false;
            }

            if (settings.ProtectAudioProcesses && IsAudioProcess(processId, processName))
            {
                _logger.LogDebug("Process {ProcessName} is an audio process", processName);
                return false;
            }

            if (settings.ProtectNetworkProcesses && IsNetworkProcess(processId, processName))
            {
                _logger.LogDebug("Process {ProcessName} is a network process", processName);
                return false;
            }

            if (settings.ProtectInputProcesses && IsInputProcess(processId, processName))
            {
                _logger.LogDebug("Process {ProcessName} is an input process", processName);
                return false;
            }

            try
            {
                var process = Process.GetProcessById(processId);
                if (process.SessionId == 0)
                {
                    _logger.LogDebug("Process {ProcessName} runs in session 0", processName);
                    return false;
                }

                if (string.IsNullOrEmpty(process.MainWindowTitle) && process.MainWindowHandle == IntPtr.Zero)
                {
                    var isBackgroundService = IsLikelyBackgroundService(processName);
                    if (isBackgroundService && settings.ProtectSystemProcesses)
                    {
                        _logger.LogDebug("Process {ProcessName} appears to be a background service", processName);
                        return false;
                    }
                }
            }
            catch { }

            return true;
        }

        private bool IsLikelyBackgroundService(string processName)
        {
            var serviceIndicators = new[]
            {
                "service", "svc", "daemon", "agent", "monitor", "watcher",
                "updater", "installer", "uninstaller", "crash", "report"
            };

            var name = processName.ToLowerInvariant();
            return serviceIndicators.Any(indicator => name.Contains(indicator));
        }
    }
}