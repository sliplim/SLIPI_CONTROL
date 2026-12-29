using System;
using System.Collections.Generic;
using W = System.Windows;
using C = System.Windows.Controls;
using M = System.Windows.Media;
namespace SlipiControl;

public partial class MainViewModel
{
    public float CpuClock, GpuClock, VramUsed, VramTotal;
    public float? HomeCpuTemp => tempCpu;
    public float? HomeGpuTemp => tempGpu;
}

class Spark(IList<double> data) : W.FrameworkElement
{
    protected override void OnRender(M.DrawingContext dc)
    {
        var line = new M.StreamGeometry();
        using (var g = line.Open())
            for (var i = 0; i < data.Count; i++)
            {
                var p = new W.Point(ActualWidth * i / (data.Count - 1), ActualHeight * (1 - Math.Clamp(data[i], 0, 100) / 100));
                if (i == 0) g.BeginFigure(p, false, false); else g.LineTo(p, true, true);
            }
        dc.DrawGeometry(null, new M.Pen(M.Brushes.MediumPurple, 2), line);
    }
}

class HomePage : C.ScrollViewer
{
    static string L(string ru, string en) => Tr.English ? en : ru;
    readonly List<Action> refresh = new();
    readonly List<double> vram = new(new double[60]);

    public HomePage(MainViewModel vm, Action<string> go, Action widget)
    {
        VerticalScrollBarVisibility = C.ScrollBarVisibility.Auto;
        var ramGb = GC.GetGCMemoryInfo().TotalAvailableMemoryBytes / 1073741824.0;
        var top = new C.Primitives.UniformGrid { Columns = 4 };
        Metric(top, "CPU", vm.CpuHistory, () => vm.CpuLoad, () => vm.CpuClock > 0 ? $"{vm.CpuClock / 1000:0.00} GHz" : "—");
        Metric(top, "GPU", vm.GpuHistory, () => vm.GpuLoad, () => vm.GpuClock > 0 ? $"{vm.GpuClock:0} MHz" : "—");
        Metric(top, "RAM", vm.RamHistory, () => vm.RamLoad, () => $"{ramGb * vm.RamLoad / 100:0.0} / {ramGb:0} GB");
        Metric(top, "VRAM", vram, () =>
        {
            double? v = vm.VramTotal > 0 ? 100.0 * vm.VramUsed / vm.VramTotal : null;
            vram.RemoveAt(0);
            vram.Add(v ?? 0);
            return v;
        }, () => vm.VramTotal > 0 ? $"{vm.VramUsed / 1024:0.0} / {vm.VramTotal / 1024:0.0} GB" : L("нет данных", "no data"));

        var mid = new C.Primitives.UniformGrid { Columns = 2 };
        var state = Text("", 14);
        var disk = new C.ProgressBar { Height = 6, Maximum = 100, Margin = new(0, 10, 0, 0), Foreground = M.Brushes.MediumPurple };
        Card(mid, L("Состояние системы", "System status"), state, disk);
        string Temp(float? t) => t is float v ? $"{v:0} °C" : L("нет данных", "no data");
        refresh.Add(() =>
        {
            state.Text = $"{L("Температура CPU", "CPU temperature")}: {Temp(vm.HomeCpuTemp)}\n{L("Температура GPU", "GPU temperature")}: {Temp(vm.HomeGpuTemp)}\n{L("Диски заняты", "Disk usage")}: {vm.DiskLoad:0}%\n{vm.NetState}";
            disk.Value = vm.DiskLoad;
        });

        var actions = new C.WrapPanel();
        foreach (var (text, run) in new (string, Action)[] {
            (L("Открыть игры", "Open games"), () => go("Игры")),
            (L("Открыть клипы", "Open clips"), () => go("Клипы")),
            (L("Мониторинг", "Monitoring"), () => go("Мониторинг")),
            (L("Виджет FPS", "FPS widget"), widget),
            (L("Персонализация", "Personalization"), () => go("Персонализация")) })
        {
            var b = new C.Button { Content = text };
            b.Click += (_, _) => run();
            actions.Children.Add(b);
        }
        Card(mid, L("Быстрые действия", "Quick actions"), actions);

        Content = new C.StackPanel { Children = { top, mid } };
        var timer = new W.Threading.DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
        void Update() { foreach (var r in refresh) r(); }
        timer.Tick += (_, _) => { if (IsVisible) Update(); };
        Loaded += (_, _) => { Update(); timer.Start(); };
        Unloaded += (_, _) => timer.Stop();
    }

    static C.TextBlock Text(string text, double size) => new() { Text = text, FontSize = size, TextWrapping = W.TextWrapping.Wrap };

    static void Card(C.Panel into, string title, params W.UIElement[] body)
    {
        var panel = new C.StackPanel();
        panel.Children.Add(Text(title, 15));
        foreach (var item in body) panel.Children.Add(item);
        into.Children.Add(new C.Border { Style = (W.Style)W.Application.Current.FindResource("Card"), Margin = new(0, 0, 10, 10), Child = panel });
    }

    void Metric(C.Panel into, string name, IList<double> history, Func<double?> value, Func<string> sub)
    {
        var big = Text("—", 28);
        var small = Text("", 12);
        var spark = new Spark(history) { Height = 40, Margin = new(0, 8, 0, 0) };
        Card(into, name, big, small, spark);
        refresh.Add(() => { big.Text = value() is double v ? $"{v:0}%" : "—"; small.Text = sub(); spark.InvalidateVisual(); });
    }
}

class SidePanel : W.Window
{
    public SidePanel(int edge, string color, double alpha)
    {
        var side = edge > 1;
        var area = W.SystemParameters.WorkArea;
        WindowStyle = W.WindowStyle.None;
        ResizeMode = W.ResizeMode.NoResize;
        AllowsTransparency = true;
        Topmost = true;
        ShowInTaskbar = false;
        ShowActivated = false;
        Width = side ? 72 : area.Width - 16;
        Height = side ? area.Height - 16 : 40;
        Left = edge == 3 ? area.Right - Width - 8 : area.Left + 8;
        Top = edge == 1 ? area.Bottom - Height - 8 : area.Top + 8;
        var fill = (M.Color)M.ColorConverter.ConvertFromString(color);
        fill.A = (byte)(Math.Max(0.15, alpha) * 255);
        Background = M.Brushes.Transparent;
        var items = new C.StackPanel { Orientation = side ? C.Orientation.Vertical : C.Orientation.Horizontal, HorizontalAlignment = W.HorizontalAlignment.Center, VerticalAlignment = W.VerticalAlignment.Center };
        C.TextBlock Label()
        {
            var t = new C.TextBlock { Foreground = M.Brushes.White, Margin = new(10, 6, 10, 6), TextAlignment = W.TextAlignment.Center };
            items.Children.Add(t);
            return t;
        }
        var clock = Label();
        var load = Label();
        var close = new C.Button { Content = "✕", Margin = new(4) };
        close.Click += (_, _) => Close();
        items.Children.Add(close);
        Content = new C.Border { CornerRadius = new(14), Background = new M.SolidColorBrush(fill), Child = items };
        var timer = new W.Threading.DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
        void Update()
        {
            clock.Text = DateTime.Now.ToString("HH:mm");
            if (W.Application.Current.MainWindow?.DataContext is MainViewModel vm)
                load.Text = string.Join(side ? "\n" : "   ", $"CPU {vm.CpuLoad:0}%", $"GPU {vm.GpuLoad:0}%", $"RAM {vm.RamLoad:0}%");
        }
        timer.Tick += (_, _) => Update();
        Closed += (_, _) => timer.Stop();
        Update();
        timer.Start();
    }
}
