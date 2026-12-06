using System.Diagnostics;
using System.Text.RegularExpressions;

namespace XoneUncrownedKings;

public static class Catalog
{
    public static List<TweakModule> PcTweaks { get; } = new();
    public static List<TweakModule> Network { get; } = new();
    public static List<TweakModule> SystemTools { get; } = new();
    public static List<TweakModule> FiveM { get; } = new();
    public static IEnumerable<TweakModule> All => PcTweaks.Concat(Network).Concat(SystemTools).Concat(FiveM);

    const string SysProfile = @"SOFTWARE\Microsoft\Windows NT\CurrentVersion\Multimedia\SystemProfile";
    const string HighPerf = "8c5e7fda-e8bf-4a96-9a85-a6e23a8c635c";
    const string GuidRx = @"[0-9a-fA-F]{8}-([0-9a-fA-F]{4}-){3}[0-9a-fA-F]{12}";

    static RegOp D(string hive, string path, string name, int v) => new(hive, path, name, v, RegKind.DWord);
    static RegOp S(string hive, string path, string name, string v) => new(hive, path, name, v, RegKind.String);

    static Catalog()
    {
        // ---------------- PC TWEAKS ----------------
        PcTweaks.Add(new TweakModule("pc.input", "Input Lag",
            "Makes mouse movement 1:1 by turning off pointer acceleration (Enhanced Pointer Precision).", true, "\uE962")
        .With(m =>
        {
            m.RegOps.Add(S("HKCU", @"Control Panel\Mouse", "MouseSpeed", "0"));
            m.RegOps.Add(S("HKCU", @"Control Panel\Mouse", "MouseThreshold1", "0"));
            m.RegOps.Add(S("HKCU", @"Control Panel\Mouse", "MouseThreshold2", "0"));
        }));

        PcTweaks.Add(new TweakModule("pc.cpu", "CPU / Scheduler",
            "Gives games top priority for CPU time and multimedia scheduling.", true, "\uE950").With(m =>
        {
            m.RegOps.Add(D("HKLM", SysProfile, "SystemResponsiveness", 0));
            m.RegOps.Add(D("HKLM", SysProfile + @"\Tasks\Games", "GPU Priority", 8));
            m.RegOps.Add(D("HKLM", SysProfile + @"\Tasks\Games", "Priority", 6));
            m.RegOps.Add(S("HKLM", SysProfile + @"\Tasks\Games", "Scheduling Category", "High"));
            m.RegOps.Add(S("HKLM", SysProfile + @"\Tasks\Games", "SFIO Priority", "High"));
        }));

        PcTweaks.Add(new TweakModule("pc.priority", "Priority Control",
            "Tunes how Windows shares CPU time between your foreground game and background apps.", true, "\uE9D9").With(m =>
        {
            m.RegOps.Add(D("HKLM", @"SYSTEM\CurrentControlSet\Control\PriorityControl", "Win32PrioritySeparation", 38));
        }));

        PcTweaks.Add(new TweakModule("pc.timer", "Timer / Boot",
            "Requests a finer global system timer resolution for smoother frame pacing.", true, "\uE916").With(m =>
        {
            m.RegOps.Add(D("HKLM", @"SYSTEM\CurrentControlSet\Control\Session Manager\kernel", "GlobalTimerResolutionRequests", 1));
        }));

        PcTweaks.Add(new TweakModule("pc.power", "Power Plan",
            "Activates the High Performance power plan for maximum, steady performance. Your previous plan is restored on revert.", false, "\uE945")
        {
            ApplyAction = PowerApply,
            RevertAction = PowerRevert
        });

        PcTweaks.Add(new TweakModule("pc.devpower", "Device Power",
            "Stops USB devices from power-saving and sleeping to reduce micro-stutter and input drops.", false, "\uE88E")
        {
            ApplyAction = async s =>
            {
                Sys.Ensure(await Sys.RunAsync("powercfg", "/setacvalueindex SCHEME_CURRENT 2a737441-1930-4402-8d77-b2bebba308a3 48e6b7a6-50f5-4782-a5d4-53bb8f07e226 0"), "powercfg");
                Sys.Ensure(await Sys.RunAsync("powercfg", "/setactive SCHEME_CURRENT"), "powercfg");
            },
            RevertAction = async s =>
            {
                Sys.Ensure(await Sys.RunAsync("powercfg", "/setacvalueindex SCHEME_CURRENT 2a737441-1930-4402-8d77-b2bebba308a3 48e6b7a6-50f5-4782-a5d4-53bb8f07e226 1"), "powercfg");
                Sys.Ensure(await Sys.RunAsync("powercfg", "/setactive SCHEME_CURRENT"), "powercfg");
            }
        });

        PcTweaks.Add(new TweakModule("pc.gpu", "GPU / Display",
            "Enables hardware-accelerated GPU scheduling and turns off Xbox Game Bar background recording.", true, "\uE7F4").With(m =>
        {
            m.RegOps.Add(D("HKLM", @"SYSTEM\CurrentControlSet\Control\GraphicsDrivers", "HwSchMode", 2));
            m.RegOps.Add(D("HKCU", @"System\GameConfigStore", "GameDVR_Enabled", 0));
            m.RegOps.Add(D("HKCU", @"Software\Microsoft\Windows\CurrentVersion\GameDVR", "AppCaptureEnabled", 0));
        }));

        // ---------------- NETWORK ----------------
        Network.Add(new TweakModule("net.tcp", "Network / TCP",
            "Disables Windows network throttling and keeps TCP auto-tuning and RSS enabled so packets are sent right away.", true, "\uE774")
        {
            ApplyAction = async s =>
            {
                Sys.Ensure(await Sys.RunAsync("netsh", "int tcp set global rss=enabled"), "netsh rss");
                Sys.Ensure(await Sys.RunAsync("netsh", "int tcp set global autotuninglevel=normal"), "netsh autotuning");
            }
        }.With(m => m.RegOps.Add(D("HKLM", SysProfile, "NetworkThrottlingIndex", -1))));

        Network.Add(new TweakModule("net.adapter", "Adapter TCP/IP",
            "Switches active adapters to fast Cloudflare DNS (1.1.1.1 / 1.0.0.1) and flushes the DNS cache. Revert returns DNS to automatic.", false, "\uE839")
        {
            ApplyAction = async s => Sys.Ensure(await Sys.PsAsync(
                "Get-NetAdapter | Where-Object { $_.Status -eq 'Up' } | ForEach-Object { Set-DnsClientServerAddress -InterfaceIndex $_.ifIndex -ServerAddresses ('1.1.1.1','1.0.0.1') }; Clear-DnsClientCache"), "DNS change"),
            RevertAction = async s => Sys.Ensure(await Sys.PsAsync(
                "Get-NetAdapter | Where-Object { $_.Status -eq 'Up' } | ForEach-Object { Set-DnsClientServerAddress -InterfaceIndex $_.ifIndex -ResetServerAddresses }; Clear-DnsClientCache"), "DNS reset")
        });

        Network.Add(new TweakModule("net.qos", "XONE QoS",
            "Marks FiveM traffic with a high-priority DSCP tag (QoS policy) so your router can prioritise it over other apps.", false, "\uE8D4")
        {
            ApplyAction = async s => Sys.Ensure(await Sys.PsAsync(
                "Remove-NetQosPolicy -Name 'XONE FiveM' -Confirm:$false -ErrorAction SilentlyContinue; " +
                "New-NetQosPolicy -Name 'XONE FiveM' -AppPathNameMatchCondition 'FiveM.exe' -DSCPAction 46 -NetworkProfile All | Out-Null; " +
                "Remove-NetQosPolicy -Name 'XONE FiveM GTA' -Confirm:$false -ErrorAction SilentlyContinue; " +
                "try { New-NetQosPolicy -Name 'XONE FiveM GTA' -AppPathNameMatchCondition 'FiveM*GTAProcess.exe' -DSCPAction 46 -NetworkProfile All | Out-Null } catch {}"), "QoS policy"),
            RevertAction = async s => Sys.Ensure(await Sys.PsAsync(
                "Remove-NetQosPolicy -Name 'XONE FiveM' -Confirm:$false -ErrorAction SilentlyContinue; " +
                "Remove-NetQosPolicy -Name 'XONE FiveM GTA' -Confirm:$false -ErrorAction SilentlyContinue"), "QoS removal")
        });

        // ---------------- SYSTEM TOOLS ----------------
        SystemTools.Add(new TweakModule("sys.clean", "Auto Clean Temp",
            "Clears user and Windows temp files that are not in use. Files in use are skipped.", false, "\uE74D")
        {
            OneShot = true,
            ApplyAction = s =>
            {
                long freed = Sys.CleanDir(System.IO.Path.GetTempPath())
                           + Sys.CleanDir(System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), "Temp"));
                Logger.Info($"Temp cleanup freed {freed / 1048576.0:0.0} MB.");
                return Task.CompletedTask;
            }
        });

        SystemTools.Add(new TweakModule("sys.hibernate", "Disable Hibernation",
            "Turns off hibernation and Fast Startup to free disk space and avoid wake issues. Revert re-enables it.", false, "\uE708")
        {
            InOptimizeAll = false,
            ApplyAction = async s => Sys.Ensure(await Sys.RunAsync("powercfg", "-h off"), "powercfg -h off"),
            RevertAction = async s => Sys.Ensure(await Sys.RunAsync("powercfg", "-h on"), "powercfg -h on")
        });

        SystemTools.Add(new TweakModule("sys.reserved", "Disable Reserved Storage",
            "Frees the disk space Windows keeps reserved for updates. Revert re-enables it.", false, "\uEDA2")
        {
            InOptimizeAll = false,
            ApplyAction = async s => Sys.Ensure(await Sys.RunAsync("dism.exe", "/Online /Set-ReservedStorageState /State:Disabled"), "DISM"),
            RevertAction = async s => Sys.Ensure(await Sys.RunAsync("dism.exe", "/Online /Set-ReservedStorageState /State:Enabled"), "DISM")
        });

        SystemTools.Add(new TweakModule("sys.startdelay", "Remove Startup Delay",
            "Removes the artificial delay Windows adds before launching your startup apps after sign-in.", true, "\uE916").With(m =>
        {
            m.RegOps.Add(D("HKCU", @"Software\Microsoft\Windows\CurrentVersion\Explorer\Serialize", "StartupDelayInMSec", 0));
        }));

        // ---------------- FIVEM ----------------
        FiveM.Add(new TweakModule("fivem.cache", "FiveM Cache Cleanup",
            "Clears FiveM's cache, server-cache and server-cache-priv folders to fix stale-resource issues. Close FiveM first.", false, "\uE74D")
        {
            OneShot = true,
            InOptimizeAll = false,
            ApplyAction = s =>
            {
                var root = Sys.FiveMAppDir;
                if (!Directory.Exists(root))
                    throw new InvalidOperationException("FiveM install not found. Launch FiveM once first.");
                if (Process.GetProcessesByName("FiveM").Length > 0)
                    Logger.Warn("FiveM is running; locked files will be skipped.");
                long freed = 0;
                foreach (var d in new[] { "cache", "server-cache", "server-cache-priv" })
                    freed += Sys.CleanDir(System.IO.Path.Combine(root, "data", d));
                Logger.Info($"FiveM cache cleared: {freed / 1048576.0:0.0} MB.");
                return Task.CompletedTask;
            }
        });

        FiveM.Add(new TweakModule("fivem.priority", "FiveM High CPU Priority",
            "Makes Windows start FiveM and its game process with High CPU priority every time. Revert removes it.", false, "\uE945")
        {
            DynamicRegOps = () =>
            {
                var root = Sys.FiveMAppDir;
                if (!Directory.Exists(root))
                    throw new InvalidOperationException("FiveM install not found. Launch FiveM once first.");
                var names = new List<string> { "FiveM.exe" };
                names.AddRange(Directory.EnumerateFiles(root, "FiveM*GTAProcess.exe").Select(f => System.IO.Path.GetFileName(f)!));
                return names.Distinct().Select(n => D("HKLM",
                    $@"SOFTWARE\Microsoft\Windows NT\CurrentVersion\Image File Execution Options\{n}\PerfOptions",
                    "CpuPriorityClass", 3)).ToList();
            }
        });

        foreach (var m in All) m.IsSelected = m.InOptimizeAll;
        var active = AppState.Current.Active;
        foreach (var m in All) m.IsActive = active.Contains(m.Id);
    }

    // Helper used by modules that need both registry ops and a command action
    static TweakModule With(this TweakModule m, Action<TweakModule> setup)
    {
        setup(m);
        return m;
    }

    static async Task PowerApply(AppState s)
    {
        if (!s.Data.ContainsKey("prevPowerScheme"))
        {
            var cur = await Sys.RunAsync("powercfg", "/getactivescheme");
            var mm = Regex.Match(cur.Output, GuidRx);
            if (mm.Success) s.Data["prevPowerScheme"] = mm.Value;
            s.Save();
        }
        var r = await Sys.RunAsync("powercfg", "/setactive " + HighPerf);
        if (r.Code != 0)
        {
            var dup = await Sys.RunAsync("powercfg", "-duplicatescheme " + HighPerf);
            var mm = Regex.Match(dup.Output, GuidRx);
            if (!mm.Success) throw new InvalidOperationException("Could not create High Performance plan: " + dup.Output.Trim());
            Sys.Ensure(await Sys.RunAsync("powercfg", "/setactive " + mm.Value), "powercfg /setactive");
        }
    }

    static async Task PowerRevert(AppState s)
    {
        if (s.Data.TryGetValue("prevPowerScheme", out var prev))
        {
            Sys.Ensure(await Sys.RunAsync("powercfg", "/setactive " + prev), "powercfg /setactive");
            s.Data.Remove("prevPowerScheme");
            s.Save();
        }
    }
}
