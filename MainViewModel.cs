namespace XoneUncrownedKings;

public sealed class MainViewModel : ObservableObject
{
    string _breadcrumb = "SYSTEM CONTROL / DASHBOARD";
    public string Breadcrumb { get => _breadcrumb; set => Set(ref _breadcrumb, value); }

    string _headline = "Ready.";
    public string StatusHeadline { get => _headline; set => Set(ref _headline, value); }
    string _detail = "";
    public string StatusDetail { get => _detail; set => Set(ref _detail, value); }

    double _cpu; public double Cpu { get => _cpu; set => Set(ref _cpu, value); }
    string _cpuText = "--"; public string CpuText { get => _cpuText; set => Set(ref _cpuText, value); }
    string _cpuName = Sys.CpuName(); public string CpuName { get => _cpuName; set => Set(ref _cpuName, value); }

    double _ram; public double Ram { get => _ram; set => Set(ref _ram, value); }
    string _ramText = "--"; public string RamText { get => _ramText; set => Set(ref _ramText, value); }
    string _ramDetail = ""; public string RamDetail { get => _ramDetail; set => Set(ref _ramDetail, value); }

    double _gpu; public double Gpu { get => _gpu; set => Set(ref _gpu, value); }
    string _gpuText = "--"; public string GpuText { get => _gpuText; set => Set(ref _gpuText, value); }
    string _gpuDetail = "3D engine load"; public string GpuDetail { get => _gpuDetail; set => Set(ref _gpuDetail, value); }

    double _netPct; public double NetPct { get => _netPct; set => Set(ref _netPct, value); }
    string _netText = "--"; public string NetText { get => _netText; set => Set(ref _netText, value); }
    string _netDetail = ""; public string NetDetail { get => _netDetail; set => Set(ref _netDetail, value); }

    public string AdminText { get; } = Sys.IsAdmin() ? "Administrator rights: granted" : "Administrator rights: MISSING";

    public MainViewModel() { Refresh(); }

    public void Refresh()
    {
        int total = Catalog.All.Count();
        int active = Catalog.All.Count(m => m.IsActive);
        StatusHeadline = Engine.RestartPending ? "Restart Needed." : active > 0 ? "Optimized." : "Ready.";
        StatusDetail = $"{active} of {total} modules active" +
                       (Engine.RestartPending ? " · restart to finish applying" : " · every change is reversible");
    }

    public void Apply(Snapshot s)
    {
        Cpu = s.Cpu; CpuText = $"{s.Cpu:0}%";
        Ram = s.RamPct; RamText = $"{s.RamPct:0}%"; RamDetail = $"{s.UsedGb:0.0} / {s.TotalGb:0.0} GB used";
        if (s.Gpu is double g) { Gpu = g; GpuText = $"{g:0}%"; GpuDetail = "3D engine load"; }
        else { Gpu = 0; GpuText = "N/A"; GpuDetail = "No GPU counters available"; }
        NetText = $"↓ {s.DownMbps:0.0}  ↑ {s.UpMbps:0.0} Mb/s";
        NetPct = s.LinkMbps > 0 ? Math.Min(100, (s.DownMbps + s.UpMbps) / s.LinkMbps * 100) : 0;
        NetDetail = s.PingMs is long p ? $"Ping 1.1.1.1: {p} ms" : "Ping 1.1.1.1: --";
    }
}
