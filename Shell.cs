using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Media;
using System.Windows.Threading;
using Forms = System.Windows.Forms;
namespace SlipiControl;

public partial class MainWindow
{
    Window widget;
    [System.Runtime.InteropServices.DllImport("user32.dll")] static extern bool RegisterHotKey(nint hwnd, int id, uint modifiers, uint key);

    void InitTray()
    {
        var tray = new Forms.NotifyIcon
        {
            Icon = System.Drawing.Icon.ExtractAssociatedIcon(Environment.ProcessPath),
            Text = "SLIPI CONTROL", Visible = true, ContextMenuStrip = new Forms.ContextMenuStrip()
        };
        void Restore() { Show(); WindowState = WindowState.Normal; Activate(); }
        tray.DoubleClick += (_, _) => Restore();
        tray.ContextMenuStrip.Items.Add("Открыть", null, (_, _) => Restore());
        tray.ContextMenuStrip.Items.Add("Мини-виджет", null, (_, _) => ToggleWidget());
        tray.ContextMenuStrip.Items.Add("Выход", null, (_, _) => Close());
        StateChanged += (_, _) => { if (WindowState == WindowState.Minimized) Hide(); };
        Closed += (_, _) => tray.Dispose();

        string last = null;
        var timer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(5) };
        timer.Tick += async (_, _) =>
        {
            var vm = (MainViewModel)DataContext;
            vm.Record();
            vm.CheckGame();
            if (widget != null) await vm.PingOnce();
            if (vm.EyeBreak()) tray.ShowBalloonTip(8000, "SLIPI CONTROL", "Отдых для глаз: посмотрите вдаль 20 секунд.", Forms.ToolTipIcon.Info);
            if (vm.QuietTime()) tray.ShowBalloonTip(5000, "SLIPI CONTROL", "Вы отошли: хорошее время для очистки и обновлений.", Forms.ToolTipIcon.Info);
            var alert = vm.Alert();
            if (alert != null && alert != last) tray.ShowBalloonTip(5000, "SLIPI CONTROL", alert, Forms.ToolTipIcon.Warning);
            last = alert;
        };
        timer.Start();
        _ = Task.Run(MainViewModel.SaveState);
        SourceInitialized += (_, _) =>
        {
            var handle = new System.Windows.Interop.WindowInteropHelper(this).Handle;
            System.Windows.Interop.HwndSource.FromHwnd(handle).AddHook((nint h, int message, nint w, nint l, ref bool handled) =>
            {
                if (message == 0x0312)
                {
                    ((MainViewModel)DataContext).Hotkey();
                    tray.ShowBalloonTip(5000, "SLIPI CONTROL", "Разбор последней минуты готов: «Центр ПК».", Forms.ToolTipIcon.Info);
                }
                return 0;
            });
            RegisterHotKey(handle, 1, 3, 0x42);   // Ctrl+Alt+B
        };
        Loaded += async (_, _) => await ((MainViewModel)DataContext).CheckUpdate(false);
    }

    void ToggleWidget()
    {
        if (widget != null) { widget.Close(); widget = null; return; }
        var text = new TextBlock { Foreground = Brushes.White, Margin = new Thickness(14, 10, 14, 10), FontSize = 14 };
        text.SetBinding(TextBlock.TextProperty, new Binding("WidgetText"));
        var window = new Window
        {
            WindowStyle = WindowStyle.None, ResizeMode = ResizeMode.NoResize, Topmost = true, ShowInTaskbar = false,
            SizeToContent = SizeToContent.WidthAndHeight, Background = new SolidColorBrush(Color.FromRgb(19, 20, 24)),
            Content = text, DataContext = DataContext, Left = 20, Top = 20
        };
        window.MouseLeftButtonDown += (_, _) => window.DragMove();
        window.Show();
        widget = window;
    }

    async void Act(object s, RoutedEventArgs e)
    {
        var action = (string)((FrameworkElement)s).Tag;
        if (action == "widget") ToggleWidget();
        else if (action == "update") await ((MainViewModel)DataContext).CheckUpdate(true);
        else await ((MainViewModel)DataContext).Do(action);
    }
}
