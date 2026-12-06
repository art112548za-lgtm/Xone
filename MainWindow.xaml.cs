using System.Collections.Specialized;
using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using Microsoft.Win32;

namespace XoneUncrownedKings;

public partial class MainWindow : Window
{
    readonly MainViewModel _vm = new();
    readonly SystemMonitor _monitor = new();
    readonly DispatcherTimer _timer = new() { Interval = TimeSpan.FromSeconds(1) };
    readonly Dictionary<string, FrameworkElement> _pages;
    readonly List<double> _cpuHist = new();
    readonly List<double> _ramHist = new();
    int _tick;
    bool _sampling;
    bool _busy;

    public MainWindow()
    {
        InitializeComponent();
        DataContext = _vm;

        PagePcTweaks.DataContext = new TweakPageModel("PC Tweaks",
            "Input lag · CPU · Scheduler · Timer · Power · Devices · GPU  ·  7 modules", Catalog.PcTweaks);
        PageNetwork.DataContext = new TweakPageModel("Network",
            "TCP · DNS · Adapter · QoS  ·  3 modules", Catalog.Network);
        PageSystemTools.DataContext = new TweakPageModel("System Tools",
            "Clean Temp · Hibernation · Reserved Storage · Startup  ·  4 modules", Catalog.SystemTools);
        PageFiveM.DataContext = new TweakPageModel("FiveM",
            "FiveM cache & process priority  ·  2 modules", Catalog.FiveM);

        _pages = new()
        {
            ["Dashboard"] = PageDashboard,
            ["PcTweaks"] = PagePcTweaks,
            ["Network"] = PageNetwork,
            ["SystemTools"] = PageSystemTools,
            ["FiveM"] = PageFiveM,
            ["Settings"] = PageSettings,
        };

        LogList.ItemsSource = Logger.Entries;
        ((INotifyCollectionChanged)Logger.Entries).CollectionChanged += (_, _) =>
        {
            if (LogList.Items.Count > 0) LogList.ScrollIntoView(LogList.Items[LogList.Items.Count - 1]);
        };

        RestorePointToggle.IsChecked = AppState.Current.RestorePointEnabled;
        Engine.Changed += _vm.Refresh;

        Logger.Info($"engine ready · {Catalog.All.Count()} modules loaded");
        if (!Sys.IsAdmin()) Logger.Warn("not running as administrator; most tweaks will fail.");

        _timer.Tick += Timer_Tick;
        _timer.Start();
        _ = _monitor.PingAsync();
    }

    void Drag(object sender, MouseButtonEventArgs e)
    {
        if (e.ButtonState == MouseButtonState.Pressed) DragMove();
    }

    void Min_Click(object sender, RoutedEventArgs e) => WindowState = WindowState.Minimized;
    void Close_Click(object sender, RoutedEventArgs e) => Close();

    void Nav_Click(object sender, RoutedEventArgs e)
    {
        var rb = (RadioButton)sender;
        string key = rb.Name.Substring(3);
        foreach (var kv in _pages)
            kv.Value.Visibility = kv.Key == key ? Visibility.Visible : Visibility.Collapsed;
        _vm.Breadcrumb = "SYSTEM CONTROL / " + (rb.Content?.ToString() ?? "").ToUpperInvariant();
    }

    async void Timer_Tick(object? sender, EventArgs e)
    {
        if (_sampling) return;
        _sampling = true;
        try
        {
            _tick++;
            if (_tick % 5 == 0) _ = _monitor.PingAsync();
            var snap = await Task.Run(_monitor.Sample);
            _vm.Apply(snap);
            Push(_cpuHist, snap.Cpu);
            Push(_ramHist, snap.RamPct);
            UpdateChart();
        }
        catch { }
        finally { _sampling = false; }
    }

    static void Push(List<double> list, double v)
    {
        list.Add(v);
        if (list.Count > 90) list.RemoveAt(0);
    }

    void Chart_SizeChanged(object sender, SizeChangedEventArgs e) => UpdateChart();

    void UpdateChart()
    {
        double w = Chart.ActualWidth, h = Chart.ActualHeight;
        if (w < 10 || h < 10) return;
        CpuLine.Points = BuildPoints(_cpuHist, w, h);
        MemLine.Points = BuildPoints(_ramHist, w, h);
    }

    static PointCollection BuildPoints(List<double> data, double w, double h)
    {
        var pc = new PointCollection();
        double step = w / 89.0;
        int offset = 90 - data.Count;
        for (int i = 0; i < data.Count; i++)
            pc.Add(new Point((offset + i) * step, h - 2 - Math.Clamp(data[i], 0, 100) / 100.0 * (h - 4)));
        return pc;
    }

    async void Quick_Click(object sender, RoutedEventArgs e)
    {
        if (_busy) { Logger.Warn("Another operation is still running."); return; }
        _busy = true;
        try
        {
            switch ((string)((FrameworkElement)sender).Tag)
            {
                case "OptimizeAll":
                    Logger.Info("Optimize All: applying recommended modules...");
                    await Engine.ApplyManyAsync(Catalog.All.Where(m => m.InOptimizeAll));
                    Logger.Ok("Optimize All finished.");
                    break;
                case "GameMode":
                    try
                    {
                        using var k = Registry.CurrentUser.CreateSubKey(@"Software\Microsoft\GameBar", true);
                        k.SetValue("AutoGameModeEnabled", 1, RegistryValueKind.DWord);
                        k.SetValue("AllowAutoGameMode", 1, RegistryValueKind.DWord);
                        Logger.Ok("Windows Game Mode enabled.");
                    }
                    catch (Exception ex) { Logger.Error("Game Mode: " + ex.Message); }
                    break;
                case "NetBoost":
                    Logger.Info("Net Boost: applying network modules and flushing DNS...");
                    await Engine.ApplyManyAsync(Catalog.Network);
                    await FlushDns();
                    break;
                case "FiveMBoost":
                    Logger.Info("FiveM Boost: applying FiveM modules...");
                    await Engine.ApplyManyAsync(Catalog.FiveM);
                    break;
                case "CleanJunk":
                    await Engine.ApplyAsync(Catalog.SystemTools.First(m => m.Id == "sys.clean"));
                    break;
                case "ClearRam":
                    Logger.Info("Clearing standby working sets...");
                    var (n, mb) = await Task.Run(Sys.ClearRam);
                    Logger.Ok($"Trimmed {n} processes; ~{mb:0} MB made available.");
                    break;
                case "RestartExplorer":
                    try
                    {
                        await Sys.RunAsync("taskkill.exe", "/f /im explorer.exe");
                        Logger.Ok("Explorer restarted (Windows relaunches it automatically).");
                    }
                    catch (Exception ex) { Logger.Error("Explorer: " + ex.Message); }
                    break;
                case "FlushDns":
                    await FlushDns();
                    break;
            }
        }
        finally { _busy = false; }
    }

    static async Task FlushDns()
    {
        try
        {
            var r = await Sys.RunAsync("ipconfig.exe", "/flushdns");
            if (r.Code == 0) Logger.Ok("DNS cache flushed.");
            else Logger.Error("Flush DNS failed: " + r.Output.Trim());
        }
        catch (Exception ex) { Logger.Error("Flush DNS: " + ex.Message); }
    }

    void RestorePoint_Click(object sender, RoutedEventArgs e)
    {
        AppState.Current.RestorePointEnabled = RestorePointToggle.IsChecked == true;
        AppState.Current.Save();
        Logger.Info("Restore point before apply: " + (AppState.Current.RestorePointEnabled ? "ON" : "OFF"));
    }

    async void RestoreDefaults_Click(object sender, RoutedEventArgs e)
    {
        if (_busy) return;
        var res = MessageBox.Show("Revert all active modules to their original settings?", "Restore defaults",
            MessageBoxButton.YesNo, MessageBoxImage.Question);
        if (res != MessageBoxResult.Yes) return;
        _busy = true;
        try { await Engine.RevertAllAsync(); }
        finally { _busy = false; }
    }

    void OpenData_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            Directory.CreateDirectory(Logger.DataDir);
            Process.Start(new ProcessStartInfo("explorer.exe", $"\"{Logger.DataDir}\"") { UseShellExecute = true });
        }
        catch (Exception ex) { Logger.Error(ex.Message); }
    }

    void OpenLog_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            if (File.Exists(Logger.LogFile))
                Process.Start(new ProcessStartInfo(Logger.LogFile) { UseShellExecute = true });
            else Logger.Info("No log file yet.");
        }
        catch (Exception ex) { Logger.Error(ex.Message); }
    }

    void RestartPc_Click(object sender, RoutedEventArgs e)
    {
        var res = MessageBox.Show("Restart this PC in 10 seconds? Save your work first.", "Restart PC",
            MessageBoxButton.YesNo, MessageBoxImage.Warning);
        if (res == MessageBoxResult.Yes)
            Process.Start(new ProcessStartInfo("shutdown.exe", "/r /t 10") { CreateNoWindow = true, UseShellExecute = false });
    }
}
