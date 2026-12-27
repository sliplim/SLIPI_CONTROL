
using System.Collections.Concurrent;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Net.Http;
using System.Runtime.InteropServices;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;

namespace SlipiControl;

// Живой FPS: PresentMon пишет кадры в поток, считаем их для активного окна.
static class Fps
{
    static Process process;
    static readonly ConcurrentQueue<(int Pid, double Ms, long At)> Frames = new();

    [DllImport("user32.dll")]
    static extern nint GetForegroundWindow();

    [DllImport("user32.dll")]
    static extern uint GetWindowThreadProcessId(nint window, out int pid);

    public static async Task<string> Start()
    {
        if (process is { HasExited: false }) return null;
        if (!Environment.IsPrivilegedProcess)
            return "FPS: нужны права администратора";

        var tool = Path.Combine(App.DataDir, "PresentMon.exe");

        if (!File.Exists(tool))
        {
            if (MessageBox.Show(
                "Для FPS скачать PresentMon (Intel) с официального GitHub?",
                "SLIPI CONTROL",
                MessageBoxButton.YesNo) != MessageBoxResult.Yes)
                return "FPS: PresentMon не установлен";

            using var http = new HttpClient();
            http.DefaultRequestHeaders.UserAgent.ParseAdd("SLIPI-CONTROL");

            using var json = JsonDocument.Parse(
                await http.GetStringAsync(
                    "https://api.github.com/repos/GameTechDev/PresentMon/releases/latest"));

            var url = json.RootElement.GetProperty("assets")
                .EnumerateArray()
                .Where(a => a.GetProperty("name").GetString() is var n
                    && n.StartsWith("PresentMon-")
                    && n.EndsWith("-x64.exe"))
                .Select(a => a.GetProperty("browser_download_url").GetString())
                .First();

            await File.WriteAllBytesAsync(
                tool,
                await http.GetByteArrayAsync(url));
        }

        process = Process.Start(
            new ProcessStartInfo(
                tool,
                "--output_stdout --stop_existing_session --session_name SLIPI_CONTROL")
            {
                CreateNoWindow = true,
                RedirectStandardOutput = true
            });

        int pidColumn = -1;
        int timeColumn = -1;

        // ИСПРАВЛЕНО: sender вместо _, чтобы out _ работал как discard.
        process.OutputDataReceived += (sender, e) =>
        {
            if (e.Data == null) return;

            var cells = e.Data.Split(',');

            if (timeColumn < 0)
            {
                pidColumn = Array.IndexOf(cells, "ProcessID");

                timeColumn = Array.FindIndex(
                    cells,
                    h => h is "MsBetweenPresents"
                        or "msBetweenPresents"
                        or "FrameTime");
            }
            else if (pidColumn >= 0
                && cells.Length > timeColumn
                && int.TryParse(cells[pidColumn], out var pid)
                && double.TryParse(
                    cells[timeColumn],
                    NumberStyles.Float,
                    CultureInfo.InvariantCulture,
                    out var ms)
                && ms > 0)
            {
                Frames.Enqueue((
                    pid,
                    ms,
                    Environment.TickCount64));

                while (Frames.TryPeek(out var old)
                    && Environment.TickCount64 - old.At > 2000)
                {
                    Frames.TryDequeue(out _);
                }
            }
        };

        process.BeginOutputReadLine();

        return null;
    }

    public static string Current()
    {
        GetWindowThreadProcessId(
            GetForegroundWindow(),
            out var pid);

        var recent = Frames
            .Where(f => f.Pid == pid
                && Environment.TickCount64 - f.At < 2000)
            .Select(f => f.Ms)
            .ToList();

        return recent.Count == 0
            ? "—"
            : $"{1000 / recent.Average():0}";
    }

    public static void Stop()
    {
        try
        {
            if (process is { HasExited: false })
                process.Kill();
        }
        catch (System.ComponentModel.Win32Exception)
        {
        }

        process = null;
        Frames.Clear();
    }
}

public partial class MainWindow
{
    Window widget;

    async void ToggleWidget()
    {
        if (widget != null)
        {
            widget.Close();
            return;
        }

        var vm = (MainViewModel)DataContext;

        var fps = new TextBlock
        {
            Text = "FPS —",
            FontSize = 18,
            FontWeight = FontWeights.Bold,
            Foreground = new SolidColorBrush(
                Color.FromRgb(167, 139, 250))
        };

        var load = new TextBlock
        {
            FontSize = 11,
            Foreground = Brushes.White
        };

        var net = new TextBlock
        {
            FontSize = 11,
            Foreground = Brushes.White,
            Opacity = 0.75
        };

        var panel = new StackPanel();

        panel.Children.Add(fps);
        panel.Children.Add(load);
        panel.Children.Add(net);

        var window = new Window
        {
            WindowStyle = WindowStyle.None,
            AllowsTransparency = true,
            Background = Brushes.Transparent,
            ResizeMode = ResizeMode.NoResize,
            Topmost = true,
            ShowInTaskbar = false,
            ShowActivated = false,
            SizeToContent = SizeToContent.WidthAndHeight,
            Left = 16,
            Top = 16,

            Content = new Border
            {
                CornerRadius = new CornerRadius(12),
                Padding = new Thickness(11, 7, 11, 8),
                Child = panel,

                Background = new SolidColorBrush(
                    Color.FromArgb(190, 22, 19, 31)),

                BorderBrush = new SolidColorBrush(
                    Color.FromArgb(90, 139, 92, 246)),

                BorderThickness = new Thickness(1)
            }
        };

        string problem = "FPS: запуск…";

        var timer = new DispatcherTimer
        {
            Interval = TimeSpan.FromSeconds(1)
        };

        var ticks = 0;

        timer.Tick += async (_, _) =>
        {
            fps.Text = problem ?? $"FPS {Fps.Current()}";
            fps.FontSize = problem == null ? 18 : 11;

            load.Text = vm.WidgetText;
            net.Text = vm.PingText;

            window.Topmost = true;

            if (ticks++ % 2 == 0)
                await vm.PingOnce();
        };

        window.MouseLeftButtonDown += (_, _) => window.DragMove();

        window.Closed += (_, _) =>
        {
            timer.Stop();
            Fps.Stop();
            widget = null;
        };

        widget = window;

        window.Show();
        timer.Start();

        try
        {
            problem = await Fps.Start();

            if (widget != window)
                Fps.Stop();
            else if (!Environment.IsPrivilegedProcess
                && MessageBox.Show(
                    "Для счётчика FPS нужны права администратора. Перезапустить программу?",
                    "SLIPI CONTROL",
                    MessageBoxButton.YesNo) == MessageBoxResult.Yes)
            {
                vm.Admin.Execute(null);
            }
        }
        catch (Exception e)
        {
            problem = "FPS: " + e.Message;
        }
    }

    // Панель справа: название, пояснение и только нужное поле выбранной функции.
    async void Card(object s, RoutedEventArgs e)
    {
        var button = (Button)s;
        var tag = (string)button.Tag;

        var texts = ((StackPanel)((DockPanel)button.Parent).Children[1]).Children;

        PanelTitle.Text = ((TextBlock)texts[1]).Text;
        PanelHelp.Text = ((TextBlock)texts[2]).Text;

        TargetField.Visibility =
            tag is "freeze" or "thaw"
                ? Visibility.Visible
                : Visibility.Collapsed;

        GameField.Visibility =
            tag is "game" or "session" or "games"
                ? Visibility.Visible
                : Visibility.Collapsed;

        SinceField.Visibility =
            tag == "after"
                ? Visibility.Visible
                : Visibility.Collapsed;

        var vm = (MainViewModel)DataContext;

        if (tag.Contains(';'))
        {
            vm.Show("Откроется отдельное окно с результатом после подтверждения.");
            Run(s, e);
        }
        else if (tag == "widget")
        {
            ToggleWidget();

            vm.Show(widget == null
                ? "Виджет выключен."
                : "Виджет включён. Его можно перетащить мышью. В игре используйте оконный режим без рамки.");
        }
        else if (tag == "update")
        {
            vm.Show("Проверяю обновление…");

            await vm.CheckUpdate(true);

            vm.Show("Проверка завершена.");
        }
        else
        {
            await vm.Do(tag);
        }
    }
}
